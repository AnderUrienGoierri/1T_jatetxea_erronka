package java_fx.txataplikazioa.server;

import java_fx.txataplikazioa.model.AppMode;
import java_fx.txataplikazioa.model.ChatMessage;
import java_fx.txataplikazioa.model.ChatRoom;
import java_fx.txataplikazioa.model.Department;
import java_fx.txataplikazioa.model.User;
import java_fx.txataplikazioa.protocol.Packet;
import java_fx.txataplikazioa.protocol.PacketType;
import java_fx.txataplikazioa.service.AuthService;
import java_fx.txataplikazioa.service.HistoryService;

import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.stream.Collectors;

/**
 * Saio, gela eta mezuen bideratze-kudeatzaile zentrala (Thread-Safe).
 * `ConcurrentHashMap` erabiltzen du hari anitzeko konexioak modu seguruan kudeatzeko.
 */
public class RoomManager {
    private final AuthService authService;
    private final HistoryService historyService;

    // Modu bakoitzeko konektatutako bezeroak: AppMode -> (userId -> ClientHandler)
    private final Map<AppMode, Map<String, ClientHandler>> activeClients = new ConcurrentHashMap<>();
    // Bertsio Irekian erregistratu diren erabiltzaileen memoria (offline kontaktuak ere gogoratzeko)
    private final Map<String, User> knownOpenUsers = new ConcurrentHashMap<>();

    public RoomManager(AuthService authService, HistoryService historyService) {
        this.authService = authService;
        this.historyService = historyService;
        activeClients.put(AppMode.JATETXEA_1T, new ConcurrentHashMap<>());
        activeClients.put(AppMode.OPEN, new ConcurrentHashMap<>());
    }

    public AuthService getAuthService() {
        return authService;
    }

    public HistoryService getHistoryService() {
        return historyService;
    }

    public synchronized boolean registerSession(AppMode mode, ClientHandler handler) {
        Map<String, ClientHandler> modeMap = activeClients.get(mode);
        String userId = handler.getUser().getId().toLowerCase();

        // Saio zaharra badago (adib. berriz konektatzean), txukun itxi
        ClientHandler existing = modeMap.get(userId);
        if (existing != null && existing != handler) {
            existing.forceClose("Beste gailu batetik saioa hasi da erabiltzaile honekin.");
        }

        modeMap.put(userId, handler);
        if (mode == AppMode.OPEN) {
            knownOpenUsers.put(userId, handler.getUser());
        }

        broadcastUserList(mode);
        broadcastSystemNotice(mode, mode == AppMode.JATETXEA_1T ? Department.OROKORRA.getCode() : Department.PUBLIKOA.getCode(),
                handler.getUser().getDisplayName() + " konektatu da.");
        return true;
    }

    public void unregisterSession(ClientHandler handler) {
        if (handler == null || handler.getUser() == null || handler.getMode() == null) {
            return;
        }
        AppMode mode = handler.getMode();
        String userId = handler.getUser().getId().toLowerCase();
        Map<String, ClientHandler> modeMap = activeClients.get(mode);
        boolean removed = modeMap.remove(userId, handler);
        if (removed) {
            broadcastUserList(mode);
            broadcastSystemNotice(mode, mode == AppMode.JATETXEA_1T ? Department.OROKORRA.getCode() : Department.PUBLIKOA.getCode(),
                    handler.getUser().getDisplayName() + " deskonektatu da.");
        }
    }

    public void routeGroupMessage(ClientHandler sender, Packet incoming) {
        AppMode mode = sender.getMode();
        String roomId = incoming.getTargetId();
        if (roomId == null || roomId.isBlank() || incoming.getContent() == null || incoming.getContent().isBlank()) {
            return;
        }
        if (!sender.hasRoomAccess(roomId)) {
            return;
        }

        String msgId = incoming.getMessageId() != null ? incoming.getMessageId() : Packet.newMessageId();
        String ts = Packet.nowTimestamp();

        ChatMessage cm = new ChatMessage(
                msgId,
                roomId,
                false,
                sender.getUser().getId(),
                sender.getUser().getDisplayName(),
                sender.getUser().getRole(),
                roomId,
                incoming.getContent().trim(),
                ts
        );
        historyService.saveMessage(mode, sender.getUser().getDbId(), cm);

        Packet out = new Packet(PacketType.MSG_GROUP);
        out.setMode(mode);
        out.setMessageId(msgId);
        out.setRoomId(roomId);
        out.setTargetId(roomId);
        out.setSenderId(cm.getSenderId());
        out.setSenderName(cm.getSenderName());
        out.setSenderRole(cm.getSenderRole());
        out.setContent(cm.getContent());
        out.setTimestamp(ts);

        for (ClientHandler client : activeClients.get(mode).values()) {
            if (client.hasRoomAccess(roomId)) {
                client.sendPacket(out);
            }
        }
    }

    public void routePrivateMessage(ClientHandler sender, Packet incoming) {
        AppMode mode = sender.getMode();
        String targetUserId = incoming.getTargetId();
        if (targetUserId == null || targetUserId.isBlank() || incoming.getContent() == null || incoming.getContent().isBlank()) {
            return;
        }
        String normalizedTarget = targetUserId.trim().toLowerCase();
        String roomId = ChatRoom.buildPrivateRoomId(sender.getUser().getId(), normalizedTarget);

        String msgId = incoming.getMessageId() != null ? incoming.getMessageId() : Packet.newMessageId();
        String ts = Packet.nowTimestamp();

        ChatMessage cm = new ChatMessage(
                msgId,
                roomId,
                true,
                sender.getUser().getId(),
                sender.getUser().getDisplayName(),
                sender.getUser().getRole(),
                normalizedTarget,
                incoming.getContent().trim(),
                ts
        );
        historyService.saveMessage(mode, sender.getUser().getDbId(), cm);

        Packet out = new Packet(PacketType.MSG_PRIVATE);
        out.setMode(mode);
        out.setMessageId(msgId);
        out.setRoomId(roomId);
        out.setTargetId(normalizedTarget);
        out.setSenderId(cm.getSenderId());
        out.setSenderName(cm.getSenderName());
        out.setSenderRole(cm.getSenderRole());
        out.setContent(cm.getContent());
        out.setTimestamp(ts);

        // Igorleari beti bidali (oihartzun berretsia)
        sender.sendPacket(out);

        // Hartzailea konektatuta badago, bidali
        ClientHandler target = activeClients.get(mode).get(normalizedTarget);
        if (target != null && target != sender) {
            target.sendPacket(out);
        }
    }

    public void routeTyping(ClientHandler sender, Packet incoming) {
        AppMode mode = sender.getMode();
        String roomId = incoming.getRoomId();
        String targetId = incoming.getTargetId();
        if (roomId == null && targetId == null) {
            return;
        }

        Packet out = new Packet(PacketType.TYPING);
        out.setMode(mode);
        out.setRoomId(roomId);
        out.setTargetId(targetId);
        out.setSenderId(sender.getUser().getId());
        out.setSenderName(sender.getUser().getDisplayName());
        out.setTyping(incoming.isTyping());

        if (roomId != null && roomId.startsWith("DM:") && targetId != null) {
            ClientHandler target = activeClients.get(mode).get(targetId.toLowerCase());
            if (target != null && target != sender) {
                target.sendPacket(out);
            }
        } else if (roomId != null) {
            for (ClientHandler client : activeClients.get(mode).values()) {
                if (client != sender && client.hasRoomAccess(roomId)) {
                    client.sendPacket(out);
                }
            }
        }
    }

    public void routeReadReceipt(ClientHandler reader, Packet incoming) {
        AppMode mode = reader.getMode();
        String targetSenderId = incoming.getTargetId();
        if (targetSenderId == null || targetSenderId.isBlank()) {
            return;
        }
        ClientHandler originalSender = activeClients.get(mode).get(targetSenderId.toLowerCase());
        if (originalSender != null && originalSender != reader) {
            Packet out = new Packet(PacketType.READ_RECEIPT);
            out.setMode(mode);
            out.setRoomId(incoming.getRoomId());
            out.setMessageId(incoming.getMessageId());
            out.setSenderId(reader.getUser().getId());
            originalSender.sendPacket(out);
        }
    }

    public void sendHistory(ClientHandler requester, String roomId) {
        if (!requester.hasRoomAccess(roomId)) {
            return;
        }
        List<ChatMessage> history = historyService.getHistory(requester.getMode(), roomId);
        Packet res = new Packet(PacketType.HISTORY_RES);
        res.setMode(requester.getMode());
        res.setRoomId(roomId);
        res.setHistory(history);
        requester.sendPacket(res);
    }

    public void broadcastUserList(AppMode mode) {
        List<User> users = buildUserDirectory(mode);
        Packet packet = new Packet(PacketType.USER_LIST);
        packet.setMode(mode);
        packet.setUsers(users);

        for (ClientHandler client : activeClients.get(mode).values()) {
            client.sendPacket(packet);
        }
    }

    public List<User> buildUserDirectory(AppMode mode) {
        Map<String, ClientHandler> onlineMap = activeClients.get(mode);
        Set<String> onlineIds = onlineMap.keySet();

        if (mode == AppMode.JATETXEA_1T) {
            List<User> all = authService.getAll1TEmployees();
            List<User> result = new ArrayList<>();
            for (User u : all) {
                User copy = new User(u.getDbId(), u.getId(), u.getDisplayName(), u.getPhone(),
                        u.getRole(), u.getDepartment(), u.getPosition(), u.getAvatarColor(),
                        onlineIds.contains(u.getId().toLowerCase()));
                result.add(copy);
            }
            result.sort(Comparator.comparing(User::isOnline).reversed()
                    .thenComparing(User::getDisplayName, String.CASE_INSENSITIVE_ORDER));
            return result;
        } else {
            return knownOpenUsers.values().stream()
                    .map(u -> new User(u.getDbId(), u.getId(), u.getDisplayName(), u.getPhone(),
                            u.getRole(), u.getDepartment(), u.getPosition(), u.getAvatarColor(),
                            onlineIds.contains(u.getId().toLowerCase())))
                    .sorted(Comparator.comparing(User::isOnline).reversed()
                            .thenComparing(User::getDisplayName, String.CASE_INSENSITIVE_ORDER))
                    .collect(Collectors.toList());
        }
    }

    private void broadcastSystemNotice(AppMode mode, String roomId, String text) {
        Packet notice = new Packet(PacketType.SYSTEM_NOTICE);
        notice.setMode(mode);
        notice.setRoomId(roomId);
        notice.setContent(text);
        notice.setTimestamp(Packet.nowTimestamp());

        for (ClientHandler client : activeClients.get(mode).values()) {
            if (client.hasRoomAccess(roomId)) {
                client.sendPacket(notice);
            }
        }
    }

    public int getActiveClientCount() {
        return activeClients.get(AppMode.JATETXEA_1T).size() + activeClients.get(AppMode.OPEN).size();
    }
}

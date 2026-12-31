package java_fx.txataplikazioa.server;

import java_fx.txataplikazioa.model.AppMode;
import java_fx.txataplikazioa.model.Department;
import java_fx.txataplikazioa.model.User;
import java_fx.txataplikazioa.protocol.JsonCodec;
import java_fx.txataplikazioa.protocol.Packet;
import java_fx.txataplikazioa.protocol.PacketType;
import java_fx.txataplikazioa.util.AvatarUtil;
import java_fx.txataplikazioa.util.ValidationUtil;

import java.io.BufferedInputStream;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.OutputStreamWriter;
import java.io.PrintWriter;
import java.net.Socket;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashSet;
import java.util.List;
import java.util.Locale;
import java.util.Set;
import java.util.regex.Pattern;

/**
 * Bezero bakoitzeko TCP socket kudeatzailea (bere hari propioan exekutatzen den Runnable).
 */
public class ClientHandler implements Runnable {
    private static final int SOCKET_READ_TIMEOUT_MS = 300_000;
    private static final int MAX_LINE_BYTES = 64 * 1024;
    private static final Pattern HEX_COLOR_PATTERN = Pattern.compile("^#[0-9A-Fa-f]{6}$");

    private final Socket socket;
    private final RoomManager roomManager;
    private final Object writeLock = new Object();

    private PrintWriter out;
    private BufferedInputStream in;
    private volatile boolean running = true;

    private AppMode mode;
    private User user;
    private final Set<String> allowedRooms = Collections.synchronizedSet(new HashSet<>());

    public ClientHandler(Socket socket, RoomManager roomManager) {
        this.socket = socket;
        this.roomManager = roomManager;
    }

    @Override
    public void run() {
        try {
            socket.setTcpNoDelay(true);
            socket.setSoTimeout(SOCKET_READ_TIMEOUT_MS);
            in = new BufferedInputStream(socket.getInputStream());
            out = new PrintWriter(new OutputStreamWriter(socket.getOutputStream(), StandardCharsets.UTF_8), true);

            String line;
            while (running && (line = readBoundedLine(in, MAX_LINE_BYTES)) != null) {
                Packet packet = JsonCodec.decode(line);
                if (packet == null || packet.getType() == null) {
                    continue;
                }
                handlePacket(packet);
            }
        } catch (IOException ignored) {
            // Bezeroa deskonektatu da edo lerro/denbora muga gainditu da
        } finally {
            cleanup();
        }
    }

    private static String readBoundedLine(BufferedInputStream input, int maxBytes) throws IOException {
        ByteArrayOutputStream buffer = new ByteArrayOutputStream(Math.min(256, maxBytes));
        int b;
        boolean readAny = false;
        while ((b = input.read()) != -1) {
            readAny = true;
            if (b == '\n') {
                break;
            }
            if (b == '\r') {
                input.mark(1);
                int next = input.read();
                if (next != '\n' && next != -1) {
                    input.reset();
                }
                break;
            }
            if (buffer.size() >= maxBytes) {
                throw new IOException("Paketeak gehienezko tamaina gainditu du (" + maxBytes + " byte).");
            }
            buffer.write(b);
        }
        if (!readAny) {
            return null;
        }
        return buffer.toString(StandardCharsets.UTF_8);
    }

    private void handlePacket(Packet packet) {
        PacketType type = packet.getType();
        if (type == PacketType.PING) {
            sendPacket(new Packet(PacketType.PONG));
            return;
        }
        if (type == PacketType.DISCONNECT) {
            running = false;
            return;
        }

        // Autentifikatu gabe badago, AUTH paketeak bakarrik onartu
        if (user == null) {
            if (type == PacketType.AUTH_1T) {
                handleAuth1T(packet);
            } else if (type == PacketType.AUTH_OPEN) {
                handleAuthOpen(packet);
            } else {
                sendAuthError("Saioa hasi behar da lehenik.");
            }
            return;
        }

        switch (type) {
            case MSG_GROUP -> roomManager.routeGroupMessage(this, packet);
            case MSG_PRIVATE -> roomManager.routePrivateMessage(this, packet);
            case HISTORY_REQ -> roomManager.sendHistory(this, packet.getRoomId());
            case TYPING -> roomManager.routeTyping(this, packet);
            case READ_RECEIPT -> roomManager.routeReadReceipt(this, packet);
            default -> {
            }
        }
    }

    private void handleAuth1T(Packet packet) {
        User authenticated = roomManager.getAuthService().authenticate1T(packet.getUsername(), packet.getPassword());
        if (authenticated == null) {
            sendAuthError("Erabiltzailea edo pasahitza/PINa okerra da.");
            return;
        }

        this.mode = AppMode.JATETXEA_1T;
        this.user = authenticated;

        List<Department> allowed = Department.allowedFor1T(user.getRole(), user.getDepartment());
        List<String> roomCodes = new ArrayList<>();
        allowedRooms.clear();
        for (Department dept : allowed) {
            allowedRooms.add(dept.getCode());
            roomCodes.add(dept.getCode());
        }

        Packet ok = new Packet(PacketType.AUTH_OK);
        ok.setMode(AppMode.JATETXEA_1T);
        ok.setUser(user);
        ok.setAllowedRooms(roomCodes);
        ok.setUsers(roomManager.buildUserDirectory(AppMode.JATETXEA_1T));
        sendPacket(ok);

        roomManager.registerSession(AppMode.JATETXEA_1T, this);
    }

    private void handleAuthOpen(Packet packet) {
        String rawPhone = packet.getPhone();
        String name = packet.getDisplayName();
        if (!ValidationUtil.isValidPhone(rawPhone)) {
            sendAuthError("Telefono zenbaki baliogabea (gutxienez 6 digitu).");
            return;
        }
        String normalizedPhone = ValidationUtil.normalizePhone(rawPhone);
        String displayName = (name == null || name.isBlank()) ? normalizedPhone : name.trim();
        String rawColor = packet.getAvatarColor();
        String color = (rawColor != null && HEX_COLOR_PATTERN.matcher(rawColor.trim()).matches())
                ? rawColor.trim()
                : AvatarUtil.colorForKey(normalizedPhone);

        this.mode = AppMode.OPEN;
        this.user = new User(0, normalizedPhone, displayName, normalizedPhone,
                "Erabiltzailea", "Sare Lokala", "Txat Irekia", color, true);

        allowedRooms.clear();
        allowedRooms.add(Department.PUBLIKOA.getCode());

        Packet ok = new Packet(PacketType.AUTH_OK);
        ok.setMode(AppMode.OPEN);
        ok.setUser(user);
        ok.setAllowedRooms(List.of(Department.PUBLIKOA.getCode()));
        ok.setUsers(roomManager.buildUserDirectory(AppMode.OPEN));
        sendPacket(ok);

        roomManager.registerSession(AppMode.OPEN, this);
    }

    private void sendAuthError(String reason) {
        Packet err = new Packet(PacketType.AUTH_ERROR);
        err.setErrorMessage(reason);
        sendPacket(err);
    }

    public void sendPacket(Packet packet) {
        synchronized (writeLock) {
            if (out != null && !socket.isClosed()) {
                out.println(JsonCodec.encode(packet));
            }
        }
    }

    public void forceClose(String reason) {
        Packet notice = new Packet(PacketType.SYSTEM_NOTICE);
        notice.setContent(reason);
        sendPacket(notice);
        running = false;
        closeSocketQuietly();
    }

    public boolean hasRoomAccess(String roomId) {
        if (roomId == null || roomId.isBlank() || user == null || user.getId() == null) {
            return false;
        }
        String trimmed = roomId.trim();
        if (trimmed.startsWith("DM:")) {
            String[] parts = trimmed.split(":", -1);
            if (parts.length != 3) {
                return false;
            }
            String currentId = user.getId().trim().toLowerCase(Locale.ROOT);
            String userA = parts[1].trim().toLowerCase(Locale.ROOT);
            String userB = parts[2].trim().toLowerCase(Locale.ROOT);
            return !currentId.isEmpty() && (currentId.equals(userA) || currentId.equals(userB));
        }
        return allowedRooms.contains(trimmed) || allowedRooms.contains(trimmed.toUpperCase(Locale.ROOT));
    }

    public AppMode getMode() {
        return mode;
    }

    public User getUser() {
        return user;
    }

    private void cleanup() {
        running = false;
        roomManager.unregisterSession(this);
        closeSocketQuietly();
    }

    private void closeSocketQuietly() {
        try {
            if (socket != null && !socket.isClosed()) {
                socket.close();
            }
        } catch (IOException ignored) {
        }
    }
}

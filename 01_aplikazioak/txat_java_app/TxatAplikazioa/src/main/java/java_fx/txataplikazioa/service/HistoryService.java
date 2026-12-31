package java_fx.txataplikazioa.service;

import com.google.gson.reflect.TypeToken;
import java_fx.txataplikazioa.model.AppMode;
import java_fx.txataplikazioa.model.ChatMessage;
import java_fx.txataplikazioa.protocol.JsonCodec;

import java.io.IOException;
import java.lang.reflect.Type;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.Paths;
import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.CopyOnWriteArrayList;

/**
 * Mezu-historialaren kudeatzailea (Thread-Safe).
 * - 1T Jatetxea moduan: MySQL `txat_mezuak` taulan gordetzen saiatzen da.
 * - Bi moduetan: memoria-cachea eta tokiko JSON fitxategia (`data/txat_history.json`) mantentzen ditu
 *   MySQL erabilgarri ez dagoenean ere historiala galtzeko arriskurik egon ez dadin.
 */
public class HistoryService {
    private static final int MAX_MESSAGES_PER_ROOM = 100;
    private static final Path HISTORY_FILE = Paths.get("data", "txat_history.json");

    private final Map<String, List<ChatMessage>> memoryStore = new ConcurrentHashMap<>();
    private final Object fileLock = new Object();

    public HistoryService() {
        loadFromDisk();
    }

    public void saveMessage(AppMode mode, int senderDbId, ChatMessage msg) {
        if (msg == null || msg.getRoomId() == null) {
            return;
        }
        String key = buildStoreKey(mode, msg.getRoomId());
        List<ChatMessage> list = memoryStore.computeIfAbsent(key, k -> new CopyOnWriteArrayList<>());
        synchronized (list) {
            list.add(msg);
            while (list.size() > MAX_MESSAGES_PER_ROOM) {
                list.remove(0);
            }
        }

        if (mode == AppMode.JATETXEA_1T && senderDbId > 0) {
            saveToMySql(senderDbId, msg);
        }
        saveToDisk();
    }

    public List<ChatMessage> getHistory(AppMode mode, String roomId) {
        if (roomId == null || roomId.isBlank()) {
            return Collections.emptyList();
        }
        String key = buildStoreKey(mode, roomId);
        List<ChatMessage> cached = memoryStore.get(key);
        if (cached != null && !cached.isEmpty()) {
            return new ArrayList<>(cached);
        }

        if (mode == AppMode.JATETXEA_1T) {
            List<ChatMessage> dbMessages = loadFromMySql(roomId);
            if (!dbMessages.isEmpty()) {
                memoryStore.put(key, new CopyOnWriteArrayList<>(dbMessages));
                return dbMessages;
            }
        }
        return Collections.emptyList();
    }

    private String buildStoreKey(AppMode mode, String roomId) {
        return (mode == null ? "OPEN" : mode.name()) + "::" + roomId;
    }

    private void saveToMySql(int senderDbId, ChatMessage msg) {
        String gela = msg.getRoomId();
        if (gela.length() > 40) {
            gela = gela.substring(0, 40);
        }
        String sql = "INSERT INTO txat_mezuak (langilea_id, gela, testua) VALUES (?, ?, ?)";
        try (Connection conn = DatabaseConfig.openConnection();
             PreparedStatement ps = conn.prepareStatement(sql)) {
            ps.setInt(1, senderDbId);
            ps.setString(2, gela);
            ps.setString(3, msg.getContent());
            ps.executeUpdate();
        } catch (SQLException ignored) {
            // Fallback lokala jada gordeta dago
        }
    }

    private List<ChatMessage> loadFromMySql(String roomId) {
        List<ChatMessage> result = new ArrayList<>();
        String gela = roomId.length() > 40 ? roomId.substring(0, 40) : roomId;
        String sql = "SELECT m.id, m.gela, m.testua, m.sortze_data, " +
                "l.erabiltzailea, l.izena, l.abizena, l.rola " +
                "FROM txat_mezuak m " +
                "JOIN langileak l ON l.id = m.langilea_id " +
                "WHERE m.gela = ? " +
                "ORDER BY m.sortze_data ASC LIMIT " + MAX_MESSAGES_PER_ROOM;
        try (Connection conn = DatabaseConfig.openConnection();
             PreparedStatement ps = conn.prepareStatement(sql)) {
            ps.setString(1, gela);
            try (ResultSet rs = ps.executeQuery()) {
                while (rs.next()) {
                    String fullName = (rs.getString("izena") + " " +
                            (rs.getString("abizena") != null ? rs.getString("abizena") : "")).trim();
                    java.sql.Timestamp sortzeData = rs.getTimestamp("sortze_data");
                    String ts = sortzeData != null ? sortzeData.toLocalDateTime().toString() : "";
                    boolean isPrivate = roomId.startsWith("DM:");
                    ChatMessage cm = new ChatMessage(
                            "db-" + rs.getInt("id"),
                            roomId,
                            isPrivate,
                            rs.getString("erabiltzailea"),
                            fullName,
                            rs.getString("rola"),
                            roomId,
                            rs.getString("testua"),
                            ts
                    );
                    result.add(cm);
                }
            }
        } catch (SQLException ignored) {
            return Collections.emptyList();
        }
        return result;
    }

    private void loadFromDisk() {
        synchronized (fileLock) {
            if (!Files.exists(HISTORY_FILE)) {
                return;
            }
            try {
                String json = Files.readString(HISTORY_FILE, StandardCharsets.UTF_8);
                Type type = new TypeToken<Map<String, List<ChatMessage>>>() {
                }.getType();
                Map<String, List<ChatMessage>> parsed = JsonCodec.gson().fromJson(json, type);
                if (parsed != null) {
                    for (Map.Entry<String, List<ChatMessage>> entry : parsed.entrySet()) {
                        memoryStore.put(entry.getKey(), new CopyOnWriteArrayList<>(entry.getValue()));
                    }
                }
            } catch (Exception ignored) {
                // Fitxategia hondatuta badago, hutsik hasi
            }
        }
    }

    private void saveToDisk() {
        synchronized (fileLock) {
            try {
                if (HISTORY_FILE.getParent() != null) {
                    Files.createDirectories(HISTORY_FILE.getParent());
                }
                String json = JsonCodec.gson().toJson(memoryStore);
                Files.writeString(HISTORY_FILE, json, StandardCharsets.UTF_8);
            } catch (IOException ignored) {
                // Diskoan idazteko baimenik ez badago, memorian jarraitzen du
            }
        }
    }
}

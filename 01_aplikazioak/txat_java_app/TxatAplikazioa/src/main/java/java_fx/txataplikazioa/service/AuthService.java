package java_fx.txataplikazioa.service;

import java_fx.txataplikazioa.model.User;
import java_fx.txataplikazioa.util.AvatarUtil;
import org.mindrot.jbcrypt.BCrypt;

import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.util.ArrayList;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * 1T Jatetxea langileen autentifikazio-zerbitzua.
 * - Lehenik MySQL `jatetxea_db.langileak` taula kontsultatzen du (BCrypt egiaztapenarekin).
 * - TPV/KDS/PDA aplikazioetako 4 digituko PIN ofizialak eta pasahitz korporatiboak ere onartzen ditu.
 * - MySQL erabilgarri ez badago, `02_hasierako_datuak.sql`-eko 15 langile ofizialak kargatzen ditu memorian.
 */
public class AuthService {

    private record DemoEmployee(User user, String pin, String fallbackPass) {
    }

    private record DbAuthResult(boolean dbUnavailable, User user) {
    }

    private final Map<String, DemoEmployee> demoDirectory = new LinkedHashMap<>();

    public AuthService() {
        loadDemoEmployees();
    }

    private void loadDemoEmployees() {
        registerDemo(1, "anderu", "Ander Urien Telleria", "688112233", "AdminIT", "Sistemak_IT", "IT Lead / Arkitekto Nagusia", "0001", "Admin1234!");
        registerDemo(2, "julen", "Julen Aguado Fernández", "688112234", "AdminIT", "Sistemak_IT", "Sare eta Suebaki Ingeniaria", "0002", "admin");
        registerDemo(3, "iker", "Iker Araujo Dominguez", "688112235", "AdminIT", "Sistemak_IT", "Sistema Eragileak eta Birtualizazioa", "0003", "admin");
        registerDemo(4, "aratz", "Aratz Huegun Flores", "688112236", "AdminIT", "Sistemak_IT", "Zibersegurtasun eta Auditoritza Burua", "0004", "admin");
        registerDemo(5, "ainhoa_chef", "Ainhoa Goikoetxea", "677112233", "Sukaldaria", "Sukaldea", "Chef Burua / Sukaldari Nagusia", "3001", "admin");
        registerDemo(6, "eneko_suk", "Eneko Otegi", "677112234", "Sukaldaria", "Sukaldea", "Bigarren Sukaldaria / Parrilleroa", "3002", "admin");
        registerDemo(7, "mikel_zerb", "Mikel Arregi", "666112233", "Zerbitzaria", "Jantokia", "Maître / Zerbitzari Burua", "1001", "admin");
        registerDemo(8, "maite_zerb", "Maite Zabaleta", "666112234", "Zerbitzaria", "Jantokia", "Jantokiko Zerbitzaria", "1002", "admin");
        registerDemo(9, "unai_zerb", "Unai Lasa", "666112235", "Zerbitzaria", "Jantokia", "Jantokiko Zerbitzaria", "1003", "admin");
        registerDemo(10, "gorka_barra", "Gorka Mendizabal", "655112233", "Barrakoa", "Barra", "Barman / Barrako Arduraduna", "2001", "admin");
        registerDemo(11, "uxue_barra", "Uxue Etxarri", "655112234", "Barrakoa", "Barra", "Barrako Zerbitzaria", "2002", "admin");
        registerDemo(12, "kepa_biltegi", "Kepa Aldasoro", "644112233", "Biltegikoa", "Biltegia", "Biltegi eta Stock Burua", "4001", "admin");
        registerDemo(13, "ander_m_zuz", "Ander Madinabeitia", "633112233", "Kudeatzailea", "Zuzendaritza", "Zuzendaritza Kontseilukoa / Zuzendaria", "5001", "admin");
        registerDemo(14, "joseba_r_zuz", "Joseba Ramos", "633112234", "Kudeatzailea", "Zuzendaritza", "Zuzendaritza Kontseilukoa / Zuzendaria", "5002", "admin");
        registerDemo(15, "estebe_o_zuz", "Estebe Ormazabal", "633112235", "Kudeatzailea", "Zuzendaritza", "Zuzendaritza Kontseilukoa / Zuzendaria", "5003", "admin");
    }

    private void registerDemo(int dbId, String username, String fullName, String phone,
                              String role, String department, String position, String pin, String fallbackPass) {
        User user = new User(dbId, username, fullName, phone, role, department, position,
                AvatarUtil.colorForKey(username), false);
        demoDirectory.put(username.toLowerCase(), new DemoEmployee(user, pin, fallbackPass));
    }

    /**
     * 1T Jatetxeko langile bat autentifikatzen du (erabiltzailea + pasahitza edo 4 digituko PINa).
     */
    public User authenticate1T(String username, String credential) {
        if (username == null || username.isBlank() || credential == null || credential.isBlank()) {
            return null;
        }
        String cleanUser = username.trim().toLowerCase();
        String cleanCred = credential.trim();

        // 1. Saiatu MySQL datu-basearekin (jatetxea_db.langileak)
        DbAuthResult dbResult = authenticateFromDatabase(cleanUser, cleanCred);
        if (dbResult.user() != null) {
            return dbResult.user();
        }

        // 2. Demo fallback soilik DB konexioak huts egin badu ETA TXAT_ALLOW_DEMO_FALLBACK=true badago
        if (dbResult.dbUnavailable() && "true".equalsIgnoreCase(System.getenv("TXAT_ALLOW_DEMO_FALLBACK"))) {
            DemoEmployee emp = demoDirectory.get(cleanUser);
            if (emp != null) {
                boolean matchesPin = emp.pin().equals(cleanCred);
                boolean matchesPass = emp.fallbackPass().equals(cleanCred);
                if (matchesPin || matchesPass) {
                    User copy = copyUser(emp.user());
                    copy.setOnline(true);
                    return copy;
                }
            }
        }
        return null;
    }

    private DbAuthResult authenticateFromDatabase(String username, String credential) {
        String sql = "SELECT id, erabiltzailea, pasahitza_hash, izena, abizena, telefonoa, rola, saila, kargua " +
                "FROM langileak WHERE LOWER(erabiltzailea) = ? AND aktibo = 1 AND txata_aktibo = 1 AND ezabatua = 0";
        try (Connection conn = DatabaseConfig.openConnection();
             PreparedStatement ps = conn.prepareStatement(sql)) {
            ps.setString(1, username);
            try (ResultSet rs = ps.executeQuery()) {
                if (!rs.next()) {
                    return new DbAuthResult(false, null);
                }
                String hash = rs.getString("pasahitza_hash");
                boolean valid = verifyBcrypt(credential, hash);

                // TPV / KDS aplikazioetako 4 digituko PIN ofiziala ere onartu
                if (!valid) {
                    DemoEmployee known = demoDirectory.get(username);
                    if (known != null && known.pin().equals(credential)) {
                        valid = true;
                    }
                }
                if (!valid) {
                    return new DbAuthResult(false, null);
                }

                String izena = rs.getString("izena");
                String abizena = rs.getString("abizena");
                String fullName = (izena + " " + (abizena != null ? abizena : "")).trim();
                String uname = rs.getString("erabiltzailea");
                return new DbAuthResult(false, new User(
                        rs.getInt("id"),
                        uname,
                        fullName,
                        rs.getString("telefonoa"),
                        rs.getString("rola"),
                        rs.getString("saila"),
                        rs.getString("kargua"),
                        AvatarUtil.colorForKey(uname),
                        true
                ));
            }
        } catch (SQLException ignored) {
            return new DbAuthResult(true, null);
        }
    }

    private boolean verifyBcrypt(String plain, String hash) {
        if (hash == null || hash.isBlank()) {
            return false;
        }
        try {
            // jBCrypt-ek $2a$ eta $2b$ onartzen ditu; $2y$ bada bihurtu
            String normalized = hash.startsWith("$2y$") ? "$2a$" + hash.substring(4) : hash;
            return BCrypt.checkpw(plain, normalized);
        } catch (IllegalArgumentException ex) {
            return false;
        }
    }

    /**
     * 1T Jatetxeko langile guztien zerrenda itzultzen du (MySQL edo Demo fallback).
     */
    public List<User> getAll1TEmployees() {
        List<User> fromDb = fetchAllFromDatabase();
        if (!fromDb.isEmpty()) {
            return fromDb;
        }
        List<User> list = new ArrayList<>();
        for (DemoEmployee emp : demoDirectory.values()) {
            list.add(copyUser(emp.user()));
        }
        return Collections.unmodifiableList(list);
    }

    private List<User> fetchAllFromDatabase() {
        List<User> list = new ArrayList<>();
        String sql = "SELECT id, erabiltzailea, izena, abizena, telefonoa, rola, saila, kargua " +
                "FROM langileak WHERE aktibo = 1 AND txata_aktibo = 1 AND ezabatua = 0 ORDER BY saila, izena";
        try (Connection conn = DatabaseConfig.openConnection();
             PreparedStatement ps = conn.prepareStatement(sql);
             ResultSet rs = ps.executeQuery()) {
            while (rs.next()) {
                String uname = rs.getString("erabiltzailea");
                String izena = rs.getString("izena");
                String abizena = rs.getString("abizena");
                String fullName = (izena + " " + (abizena != null ? abizena : "")).trim();
                list.add(new User(
                        rs.getInt("id"),
                        uname,
                        fullName,
                        rs.getString("telefonoa"),
                        rs.getString("rola"),
                        rs.getString("saila"),
                        rs.getString("kargua"),
                        AvatarUtil.colorForKey(uname),
                        false
                ));
            }
        } catch (SQLException ignored) {
            return Collections.emptyList();
        }
        return list;
    }

    private User copyUser(User src) {
        return new User(src.getDbId(), src.getId(), src.getDisplayName(), src.getPhone(),
                src.getRole(), src.getDepartment(), src.getPosition(), src.getAvatarColor(), src.isOnline());
    }
}

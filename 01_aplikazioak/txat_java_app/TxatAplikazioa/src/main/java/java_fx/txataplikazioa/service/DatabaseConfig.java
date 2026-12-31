package java_fx.txataplikazioa.service;

import java.sql.Connection;
import java.sql.DriverManager;
import java.sql.SQLException;

/**
 * MySQL datu-basearen konexio-konfigurazioa (jatetxea_db).
 * Ingurune-aldagaien bidez konfigura daiteke Ubuntu zerbitzarian:
 *   TXAT_DB_URL  (lehenetsia: jdbc:mysql://127.0.0.1:3308/jatetxea_db?useSSL=false&allowPublicKeyRetrieval=true&connectTimeout=2000&socketTimeout=3000)
 *   TXAT_DB_USER (lehenetsia: jatetxea_user)
 *   TXAT_DB_PASS (lehenetsia: hutsik; ingurune-aldagai bidez ezarri)
 */
public final class DatabaseConfig {
    private static final String DEFAULT_URL =
            "jdbc:mysql://127.0.0.1:3308/jatetxea_db?useSSL=false&allowPublicKeyRetrieval=true&connectTimeout=1500&socketTimeout=3000&serverTimezone=Europe/Madrid";
    private static final String DEFAULT_USER = "jatetxea_user";
    private static final String DEFAULT_PASS = "";

    private DatabaseConfig() {
    }

    public static String getUrl() {
        String env = System.getenv("TXAT_DB_URL");
        return (env != null && !env.isBlank()) ? env.trim() : DEFAULT_URL;
    }

    public static String getUser() {
        String env = System.getenv("TXAT_DB_USER");
        return (env != null && !env.isBlank()) ? env.trim() : DEFAULT_USER;
    }

    public static String getPassword() {
        String env = System.getenv("TXAT_DB_PASS");
        return env != null ? env : DEFAULT_PASS;
    }

    public static Connection openConnection() throws SQLException {
        return DriverManager.getConnection(getUrl(), getUser(), getPassword());
    }
}

package java_fx.txataplikazioa.util;

/**
 * Erabiltzaileen avatar zirkularrentzat inizialak eta 1T Jatetxeko kolore harmonikoak sortzen ditu.
 */
public final class AvatarUtil {
    private static final String[] PALETTE = {
            "#881337", // Chianti / Ardo Gorria
            "#9F1239", // Pomodoro Rustico
            "#15803D", // Baso / Albahaka Berdea
            "#C2410C", // Toskana Terrakota
            "#0284C7", // Mediterraneo Urdina
            "#4C0519", // Erromatar Borgoina
            "#B45309", // Urre Iluna
            "#0F766E"  // Oliba Iluna
    };

    private AvatarUtil() {
    }

    public static String initials(String fullName) {
        if (fullName == null || fullName.isBlank()) {
            return "?";
        }
        String[] parts = fullName.trim().split("\\s+");
        if (parts.length == 1) {
            String p = parts[0];
            return p.substring(0, Math.min(2, p.length())).toUpperCase();
        }
        return (parts[0].substring(0, 1) + parts[parts.length - 1].substring(0, 1)).toUpperCase();
    }

    public static String colorForKey(String key) {
        if (key == null || key.isBlank()) {
            return PALETTE[0];
        }
        int idx = Math.floorMod(key.hashCode(), PALETTE.length);
        return PALETTE[idx];
    }
}

package eus.goierri.jatetxea.core.session;

import eus.goierri.jatetxea.core.model.Langilea;

public class Sesioa {
    private static Langilea unekoLangilea;
    private static String unekoPina;
    private static volatile String jwtToken;

    public static Langilea getUnekoLangilea() {
        return unekoLangilea;
    }

    public static void setUnekoLangilea(Langilea langilea) {
        unekoLangilea = langilea;
    }

    public static void setUnekoSaioa(Langilea langilea, String pinEdoPasahitza) {
        unekoLangilea = langilea;
        unekoPina = pinEdoPasahitza;
    }

    public static String getUnekoPina() {
        return unekoPina;
    }

    public static String getJwtToken() {
        return jwtToken;
    }

    public static void setJwtToken(String token) {
        jwtToken = (token != null && !token.isBlank()) ? token : null;
    }

    public static boolean isSaioaHasita() {
        return unekoLangilea != null;
    }

    public static void itxiSaioa() {
        unekoLangilea = null;
        unekoPina = null;
        jwtToken = null;
    }

    public static boolean isSukaldaria() {
        if (unekoLangilea == null) return false;
        String r = unekoLangilea.getRola().toLowerCase();
        return r.contains("sukaldari") || isAdminEdoKudeatzailea();
    }

    public static boolean isBarrakoa() {
        if (unekoLangilea == null) return false;
        String r = unekoLangilea.getRola().toLowerCase();
        return r.contains("barra") || isAdminEdoKudeatzailea();
    }

    public static boolean isBiltegikoa() {
        if (unekoLangilea == null) return false;
        String r = unekoLangilea.getRola().toLowerCase();
        return r.contains("biltegi") || isAdminEdoKudeatzailea();
    }

    public static boolean isAdminEdoKudeatzailea() {
        if (unekoLangilea == null) return false;
        String r = unekoLangilea.getRola().toLowerCase();
        return r.contains("admin") || r.contains("it") || r.contains("kudeatzaile");
    }
}

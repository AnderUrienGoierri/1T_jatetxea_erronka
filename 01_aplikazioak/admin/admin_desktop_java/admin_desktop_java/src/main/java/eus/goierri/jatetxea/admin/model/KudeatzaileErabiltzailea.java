package eus.goierri.jatetxea.admin.model;

import java.util.Locale;
import java.util.Set;

public final class KudeatzaileErabiltzailea {
    public int id;
    public String erabiltzailea;
    public String izena;
    public String rola;
    public boolean aktibo;
    public boolean txataAktibo = true;

    /**
     * Langileak back-office kudeaketa-aplikaziora sartzeko baimendutako rola duen egiaztatzen du
     * (Admin, AdminIT, Administrator, Kudeatzailea, Jabea edo Owner).
     */
    public boolean daKudeatzailea() {
        if (rola == null) {
            return false;
        }
        return Set.of("admin", "adminit", "administrator", "kudeatzailea", "kudeatzaile", "jabea", "jabe", "owner")
                .contains(rola.trim().toLowerCase(Locale.ROOT));
    }

    /**
     * Interfazean erakusteko izen nagusia itzultzen du (izena hutsik badago, erabiltzaile-izena).
     */
    public String bistaratzekoIzena() {
        return izena == null || izena.isBlank() ? erabiltzailea : izena;
    }
}

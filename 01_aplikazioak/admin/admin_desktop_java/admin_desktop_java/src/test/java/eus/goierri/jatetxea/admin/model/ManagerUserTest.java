package eus.goierri.jatetxea.admin.model;

import org.junit.jupiter.api.Test;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

class ManagerUserTest {
    @Test
    void kudeatzaileRolakBaimendutaDaude() {
        KudeatzaileErabiltzailea erabiltzailea = new KudeatzaileErabiltzailea();
        erabiltzailea.rola = "Kudeatzailea";

        assertTrue(erabiltzailea.daKudeatzailea());
    }

    @Test
    void adminItRolaBaimendutaDago() {
        KudeatzaileErabiltzailea erabiltzailea = new KudeatzaileErabiltzailea();
        erabiltzailea.rola = "AdminIT";

        assertTrue(erabiltzailea.daKudeatzailea());
    }

    @Test
    void langileArruntakEzinDiraSartu() {
        KudeatzaileErabiltzailea erabiltzailea = new KudeatzaileErabiltzailea();
        erabiltzailea.rola = "Zerbitzaria";

        assertFalse(erabiltzailea.daKudeatzailea());
    }
}

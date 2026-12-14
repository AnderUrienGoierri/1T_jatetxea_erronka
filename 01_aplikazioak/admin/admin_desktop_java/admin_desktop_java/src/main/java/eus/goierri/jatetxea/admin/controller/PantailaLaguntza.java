package eus.goierri.jatetxea.admin.controller;

import javafx.scene.control.Alert;
import javafx.scene.control.ButtonType;

import java.util.Optional;

final class PantailaLaguntza {
    private PantailaLaguntza() {
    }

    static double parseatuEzNegatiboa(String balioa, String eremuIzena) {
        try {
            double zenbakia = Double.parseDouble(balioa.trim().replace(',', '.'));
            if (!Double.isFinite(zenbakia) || zenbakia < 0) {
                throw new NumberFormatException();
            }
            return zenbakia;
        } catch (NumberFormatException ex) {
            throw new IllegalArgumentException(eremuIzena + ": sartu zero edo handiagoa den zenbaki bat.");
        }
    }

    static double parseatuPositiboa(String balioa, String eremuIzena) {
        double zenbakia = parseatuEzNegatiboa(balioa, eremuIzena);
        if (zenbakia == 0) {
            throw new IllegalArgumentException(eremuIzena + ": zero baino handiagoa izan behar du.");
        }
        return zenbakia;
    }

    static boolean baieztatu(String izenburua, String mezua) {
        Alert alert = new Alert(Alert.AlertType.CONFIRMATION, mezua, ButtonType.CANCEL, ButtonType.OK);
        alert.setTitle(izenburua);
        alert.setHeaderText(null);
        Optional<ButtonType> erantzuna = alert.showAndWait();
        return erantzuna.orElse(ButtonType.CANCEL) == ButtonType.OK;
    }
}

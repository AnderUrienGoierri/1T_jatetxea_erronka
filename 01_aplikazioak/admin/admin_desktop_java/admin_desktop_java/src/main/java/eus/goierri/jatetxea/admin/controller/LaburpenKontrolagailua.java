package eus.goierri.jatetxea.admin.controller;

import eus.goierri.jatetxea.admin.api.ApiKontratua;
import eus.goierri.jatetxea.admin.api.EkintzaAsinkronoak;
import eus.goierri.jatetxea.admin.model.Langilea;
import eus.goierri.jatetxea.admin.model.Lehengaia;
import eus.goierri.jatetxea.admin.model.Mahaia;
import eus.goierri.jatetxea.admin.model.Platera;
import javafx.fxml.FXML;
import javafx.scene.control.Label;

public final class LaburpenKontrolagailua extends BaseAdminKontrolagailua {
    @FXML private Label staffCountLabel;
    @FXML private Label menuCountLabel;
    @FXML private Label lowStockCountLabel;
    @FXML private Label tableCountLabel;
    @FXML private Label dashboardMessage;

    public LaburpenKontrolagailua() {
        this(null);
    }

    public LaburpenKontrolagailua(ApiKontratua apiClient) {
        super(apiClient, null);
    }

    @Override
    public String lortuPantailaIzena() {
        return "Laburpena";
    }

    @FXML
    private void initialize() {
        if (apiPrestDago()) {
            freskatu();
        }
    }

    @FXML
    @Override
    public void freskatu() {
        dashboardMessage.setText("Datuak APItik kargatzen...");
        EkintzaAsinkronoak.exekutatu(() -> {
                    var langileak = apiClient.lortuZerrenda("/langileak", Langilea.class);
                    var platerak = apiClient.lortuZerrenda("/platerak", Platera.class);
                    var osagaiak = apiClient.lortuZerrenda("/lehengaiak", Lehengaia.class);
                    return new LaburpenDatuak(
                            (int) langileak.stream().filter(langilea -> langilea.aktibo).count(),
                            (int) platerak.stream().filter(platera -> platera.aktibo).count(),
                            osagaiak.stream()
                                    .filter(osagaia -> osagaia.unekoStocka <= osagaia.gutxienekoStocka).count(),
                            apiClient.lortuZerrenda("/mahaiak", Mahaia.class).size());
                },
                datuak -> {
                    staffCountLabel.setText(Integer.toString(datuak.langileKopurua()));
                    menuCountLabel.setText(Integer.toString(datuak.platerKopurua()));
                    lowStockCountLabel.setText(Long.toString(datuak.stockBaxuKopurua()));
                    tableCountLabel.setText(Integer.toString(datuak.mahaiKopurua()));
                    dashboardMessage.setText("Datuak azken aldiz APItik eguneratu dira.");
                },
                errorea -> dashboardMessage.setText("Ezin izan dira laburpen-datuak kargatu: " + errorea.getMessage()));
    }

    private record LaburpenDatuak(int langileKopurua, int platerKopurua, long stockBaxuKopurua, int mahaiKopurua) {
    }
}

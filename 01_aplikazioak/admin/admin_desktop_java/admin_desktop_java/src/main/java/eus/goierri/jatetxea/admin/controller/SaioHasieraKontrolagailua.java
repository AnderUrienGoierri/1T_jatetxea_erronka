package eus.goierri.jatetxea.admin.controller;

import eus.goierri.jatetxea.admin.JatetxeaKudeaketaAplikazioa;
import eus.goierri.jatetxea.admin.KudeatzaileSaioa;
import eus.goierri.jatetxea.admin.api.ApiBezeroa;
import eus.goierri.jatetxea.admin.api.EkintzaAsinkronoak;
import javafx.animation.Animation;
import javafx.animation.KeyFrame;
import javafx.animation.Timeline;
import javafx.fxml.FXML;
import javafx.scene.control.Button;
import javafx.scene.control.Label;
import javafx.scene.control.PasswordField;
import javafx.scene.control.TextField;
import javafx.scene.paint.Color;
import javafx.scene.shape.Circle;
import javafx.util.Duration;

import java.io.IOException;
import java.util.concurrent.atomic.AtomicBoolean;

public final class SaioHasieraKontrolagailua {
    private final ApiBezeroa apiClient;
    private final JatetxeaKudeaketaAplikazioa application;

    @FXML private TextField usernameField;
    @FXML private PasswordField pinField;
    @FXML private Button signInButton;
    @FXML private Label errorLabel;
    @FXML private Circle apiStatusDot;
    @FXML private Label apiStatusLabel;
    @FXML private Button refreshApiButton;

    private final AtomicBoolean healthCheckInProgress = new AtomicBoolean();
    private Timeline healthCheckTimeline;

    public SaioHasieraKontrolagailua() {
        this(null, null);
    }

    public SaioHasieraKontrolagailua(ApiBezeroa apiClient, JatetxeaKudeaketaAplikazioa application) {
        this.apiClient = apiClient;
        this.application = application;
    }

    /**
     * FXML kargatzean automatikoki exekutatzen da: APIaren egoera berehala egiaztatzen du
     * eta 10 segundoro errepikatuko den Timeline tenporizadorea abiarazten du.
     */
    @FXML
    private void initialize() {
        if (apiClient == null) {
            return;
        }
        eguneratuApiEgoera();
        healthCheckTimeline = new Timeline(new KeyFrame(Duration.seconds(10), event -> eguneratuApiEgoera()));
        healthCheckTimeline.setCycleCount(Animation.INDEFINITE);
        healthCheckTimeline.play();
    }

    /**
     * Atzeko planoan (EkintzaAsinkronoak bidez) REST APIaren eta MySQL datu-basearen osasuna
     * egiaztatzen du (GET /health) eta goiko egoera-adierazlea (apiStatusDot/Label) eguneratzen du.
     */
    @FXML
    private void eguneratuApiEgoera() {
        if (apiClient == null || !healthCheckInProgress.compareAndSet(false, true)) {
            return;
        }
        refreshApiButton.setDisable(true);
        apiStatusDot.setFill(Color.web("#d97706"));
        apiStatusLabel.setText("API egiaztatzen...");
        apiStatusLabel.getStyleClass().setAll("api-status-pending");
        EkintzaAsinkronoak.exekutatu(apiClient::egiaztatuOsasuna,
                osasuna -> {
                    healthCheckInProgress.set(false);
                    refreshApiButton.setDisable(false);
                    apiStatusDot.setFill(Color.web(osasuna.datuBaseaKonektatuta() ? "#15803d"
                            : osasuna.apiKonektatuta() ? "#d97706" : "#dc2626"));
                    apiStatusLabel.setText(osasuna.mezua());
                    apiStatusLabel.getStyleClass().setAll(
                            osasuna.datuBaseaKonektatuta() ? "api-status-online"
                                    : osasuna.apiKonektatuta() ? "api-status-degraded" : "api-status-offline");
                },
                errorea -> {
                    healthCheckInProgress.set(false);
                    refreshApiButton.setDisable(false);
                    apiStatusDot.setFill(Color.web("#dc2626"));
                    String xehetasuna = errorea.getMessage();
                    apiStatusLabel.setText("APIra konektatu ezinik"
                            + (xehetasuna == null || xehetasuna.isBlank() ? "" : " · " + xehetasuna));
                    apiStatusLabel.getStyleClass().setAll("api-status-offline");
                });
    }

    /**
     * Erabiltzaileak "Saioa hasi" sakatzean exekutatzen da: eremuak hutsik ez daudela balidatu,
     * atzeko hari batean apiClient.saioaHasi(erabiltzailea, pina) deitu, eta arrakastatsua bada
     * KudeatzaileSaioa sortu eta lan-eremu nagusira (erakutsiLanEremua) nabigatzen du.
     */
    @FXML
    private void hasiSaioa() {
        String erabiltzailea = usernameField.getText().trim();
        String pina = pinField.getText();
        if (erabiltzailea.isBlank() || pina.isBlank()) {
            erakutsiErrorea("Sartu erabiltzailea eta PINa.");
            return;
        }

        signInButton.setDisable(true);
        errorLabel.setText("Saioa egiaztatzen...");
        errorLabel.getStyleClass().setAll("inline-message");
        EkintzaAsinkronoak.exekutatu(
                () -> apiClient.saioaHasi(erabiltzailea, pina),
                langilea -> {
                    try {
                        if (healthCheckTimeline != null) {
                            healthCheckTimeline.stop();
                        }
                        application.erakutsiLanEremua(new KudeatzaileSaioa(langilea, pina));
                    } catch (IOException ex) {
                        erakutsiErrorea("Ezin izan da kudeaketa-pantaila ireki: " + ex.getMessage());
                        signInButton.setDisable(false);
                    }
                },
                errorea -> {
                    erakutsiErrorea(errorea.getMessage());
                    signInButton.setDisable(false);
                });
    }

    public void garbitu() {
        if (healthCheckTimeline != null) {
            healthCheckTimeline.stop();
        }
    }

    /**
     * Balidazio- edo autentifikazio-errorearen mezua gorriz bistaratzen du formularioan.
     */
    private void erakutsiErrorea(String mezua) {
        String testua = (mezua == null || mezua.isBlank()) ? "Erabiltzailea edo pasahitza okerra da." : mezua;
        if (testua.contains("401") || testua.toLowerCase().contains("oker") || testua.toLowerCase().contains("unauthorized") || testua.toLowerCase().contains("invalid")) {
            testua = "Erabiltzailea edo pasahitza okerra da.";
        }
        errorLabel.setText(testua);
        errorLabel.getStyleClass().setAll("error-message");
    }
}

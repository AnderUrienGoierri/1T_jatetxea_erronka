package eus.goierri.jatetxea.admin.controller;

import eus.goierri.jatetxea.admin.JatetxeaKudeaketaAplikazioa;
import eus.goierri.jatetxea.admin.KudeatzaileSaioa;
import eus.goierri.jatetxea.admin.api.ApiBezeroa;
import eus.goierri.jatetxea.admin.api.EkintzaAsinkronoak;
import javafx.fxml.FXML;
import javafx.fxml.FXMLLoader;
import javafx.scene.Parent;
import javafx.scene.control.Button;
import javafx.scene.control.Label;
import javafx.scene.layout.StackPane;
import javafx.stage.Stage;

import java.io.IOException;
import java.net.URI;

public final class DiseinuNagusiaKontrolagailua {
    private final ApiBezeroa apiClient;
    private final KudeatzaileSaioa session;
    private final JatetxeaKudeaketaAplikazioa application;
    private final Stage stage;
    private PantailaFreskagarria activeController;

    @FXML private StackPane contentHost;
    @FXML private Label titleLabel;
    @FXML private Label userLabel;
    @FXML private Label serviceStatusLabel;
    @FXML private Button refreshStatusButton;
    @FXML private Button chatNavButton;

    public DiseinuNagusiaKontrolagailua() {
        this(null, null, null, null);
    }

    public DiseinuNagusiaKontrolagailua(ApiBezeroa apiClient, KudeatzaileSaioa session, JatetxeaKudeaketaAplikazioa application, Stage stage) {
        this.apiClient = apiClient;
        this.session = session;
        this.application = application;
        this.stage = stage;
    }

    /**
     * Lan-eremu nagusia hasieratzen du: autentifikatutako erabiltzailea bistaratu,
     * barne txateko TCP presentzia abiarazi, laburpen pantaila ireki eta zerbitzu-egoera egiaztatzen du.
     */
    @FXML
    private void initialize() {
        if (session == null) {
            return;
        }
        userLabel.setText(session.lortuErabiltzailea().bistaratzekoIzena() + "  ·  " + session.lortuErabiltzailea().rola);
        serviceStatusLabel.textProperty().bind(session.zerbitzuEgoeraTestuaPropietatea());
        if (chatNavButton != null) {
            eguneratuTxatBotoia(session.irakurriGabekoTxatKopuruaPropietatea().get());
            session.irakurriGabekoTxatKopuruaPropietatea().addListener((obs, oldV, newV) ->
                    eguneratuTxatBotoia(newV == null ? 0 : newV.intValue()));
        }
        session.hasiTxatPresentzia(ebatziTxatOstalaria());
        erakutsiLaburpena();
        eguneratuZerbitzuEgoera();
    }

    private void eguneratuTxatBotoia(int irakurriGabeak) {
        if (chatNavButton == null) {
            return;
        }
        if (irakurriGabeak > 0) {
            chatNavButton.setText("Barne Txata (" + irakurriGabeak + ")");
            chatNavButton.setStyle("-fx-background-color: #fde8e8; -fx-text-fill: #b42318; -fx-font-weight: bold;");
        } else {
            chatNavButton.setText("Barne Txata");
            chatNavButton.setStyle("");
        }
    }

    private String ebatziTxatOstalaria() {
        String envHost = System.getenv("TXAT_HOST");
        if (envHost != null && !envHost.isBlank()) {
            return envHost.trim();
        }
        if (apiClient != null && apiClient.lortuOinarriUrla() != null) {
            try {
                String host = URI.create(apiClient.lortuOinarriUrla()).getHost();
                if (host != null && !host.isBlank() && !host.equals("localhost") && !host.equals("127.0.0.1")) {
                    return host;
                }
            } catch (Exception ignored) {
            }
        }
        return "192.168.20.5";
    }

    @FXML private void erakutsiLaburpena() { kargatuPantaila("laburpena.fxml", "Laburpena"); }
    @FXML private void erakutsiLangileak() { kargatuPantaila("langileak.fxml", "Langileak"); }
    @FXML private void erakutsiMenua() { kargatuPantaila("menua.fxml", "Menua eta errezetak"); }
    @FXML private void erakutsiOsagaiak() { kargatuPantaila("osagaiak.fxml", "Osagaiak eta inbentarioa"); }
    @FXML private void erakutsiMahaiak() { kargatuPantaila("mahaiak.fxml", "Mahaiak"); }
    @FXML private void erakutsiFakturak() { kargatuPantaila("fakturak.fxml", "Fakturak eta Finantzak"); }
    @FXML private void erakutsiTxata() { kargatuPantaila("txata.fxml", "Barne Txata"); }

    /**
     * REST APIko /system/service-status kontsultatzen du zerbitzua irekita ala itxita dagoen jakiteko
     * (mahai irekirik badago, konfigurazio-aldaketak blokeatzen dira).
     */
    @FXML
    private void eguneratuZerbitzuEgoera() {
        refreshStatusButton.setDisable(true);
        serviceStatusLabel.getStyleClass().setAll("status-warning");
        session.ezarriZerbitzuEgoera(false, "Zerbitzu-egoera egiaztatzen...");
        EkintzaAsinkronoak.exekutatu(
                apiClient::lortuZerbitzuEgoera,
                egoera -> {
                    boolean aldagarria = !egoera.aktibo() && egoera.mahaiIrekiak() == 0;
                    String mezua = aldagarria
                            ? "Zerbitzua itxita · konfigurazio-aldaketak baimenduta"
                            : "Zerbitzua irekita (" + egoera.mahaiIrekiak()
                                    + " mahai) · menuaren eta konfigurazio orokorraren aldaketak blokeatuta";
                    session.ezarriZerbitzuEgoera(aldagarria, mezua);
                    serviceStatusLabel.getStyleClass().setAll(aldagarria ? "status-ok" : "status-warning");
                    refreshStatusButton.setDisable(false);
                },
                errorea -> {
                    session.ezarriZerbitzuEgoera(false,
                            "Ezin da zerbitzu-egoera egiaztatu. Konfigurazio-aldaketak blokeatuta daude.");
                    serviceStatusLabel.getStyleClass().setAll("status-error");
                    refreshStatusButton.setDisable(false);
                });
    }

    /**
     * Uneko saioa ixten du: azpi-pantaila garbitu, barne txateko TCP konexioa gelditu
     * eta login pantailara (erakutsiSaioHasiera) itzultzen da.
     */
    public void garbitu() {
        if (activeController != null) {
            activeController.garbitu();
            activeController = null;
        }
        if (session != null) {
            session.geldituTxatPresentzia();
        }
        if (apiClient != null) {
            apiClient.garbituTokena();
        }
    }

    @FXML
    private void itxiSaioa() {
        try {
            garbitu();
            application.erakutsiSaioHasiera();
        } catch (IOException ex) {
            serviceStatusLabel.setText("Ezin izan da saioa itxi: " + ex.getMessage());
            serviceStatusLabel.getStyleClass().setAll("status-error");
        }
    }

    private void kargatuPantaila(String fitxategiIzena, String izenburua) {
        try {
            if (activeController != null) {
                activeController.garbitu();
                activeController = null;
            }
            FXMLLoader loader = new FXMLLoader(DiseinuNagusiaKontrolagailua.class.getResource(
                    "/eus/goierri/jatetxea/admin/fxml/" + fitxategiIzena));
            loader.setControllerFactory(new KontrolagailuFabrika(apiClient, stage, session));
            Parent page = loader.load();
            Object controller = loader.getController();
            if (controller instanceof PantailaFreskagarria freskagarria) {
                activeController = freskagarria;
            }
            contentHost.getChildren().setAll(page);
            titleLabel.setText(izenburua);
        } catch (IOException ex) {
            contentHost.getChildren().setAll(new Label("Ezin izan da pantaila kargatu: " + ex.getMessage()));
        }
    }
}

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

    @FXML
    private void initialize() {
        if (session == null) {
            return;
        }
        userLabel.setText(session.getUser().displayName() + "  ·  " + session.getUser().rola);
        serviceStatusLabel.textProperty().bind(session.serviceStatusTextProperty());
        if (chatNavButton != null) {
            updateChatNavButton(session.unreadChatCountProperty().get());
            session.unreadChatCountProperty().addListener((obs, oldV, newV) ->
                    updateChatNavButton(newV == null ? 0 : newV.intValue()));
        }
        session.startChatPresence(resolveTxatHost());
        showDashboard();
        refreshServiceStatus();
    }

    private void updateChatNavButton(int unreadCount) {
        if (chatNavButton == null) {
            return;
        }
        if (unreadCount > 0) {
            chatNavButton.setText("Barne Txata (" + unreadCount + ")");
            chatNavButton.setStyle("-fx-background-color: #fde8e8; -fx-text-fill: #b42318; -fx-font-weight: bold;");
        } else {
            chatNavButton.setText("Barne Txata");
            chatNavButton.setStyle("");
        }
    }

    private String resolveTxatHost() {
        String envHost = System.getenv("TXAT_HOST");
        if (envHost != null && !envHost.isBlank()) {
            return envHost.trim();
        }
        if (apiClient != null && apiClient.getBaseUrl() != null) {
            try {
                String host = URI.create(apiClient.getBaseUrl()).getHost();
                if (host != null && !host.isBlank() && !host.equals("localhost") && !host.equals("127.0.0.1")) {
                    return host;
                }
            } catch (Exception ignored) {
            }
        }
        return "192.168.20.5";
    }

    @FXML private void showDashboard() { loadScreen("laburpena.fxml", "Laburpena"); }
    @FXML private void showStaff() { loadScreen("langileak.fxml", "Langileak"); }
    @FXML private void showMenu() { loadScreen("menua.fxml", "Menua eta errezetak"); }
    @FXML private void showIngredients() { loadScreen("osagaiak.fxml", "Osagaiak eta inbentarioa"); }
    @FXML private void showTables() { loadScreen("mahaiak.fxml", "Mahaiak"); }
    @FXML private void showInvoices() { loadScreen("fakturak.fxml", "Fakturak eta Finantzak"); }
    @FXML private void showChat() { loadScreen("txata.fxml", "Barne Txata"); }

    @FXML
    private void refreshServiceStatus() {
        refreshStatusButton.setDisable(true);
        serviceStatusLabel.getStyleClass().setAll("status-warning");
        session.setServiceState(false, "Zerbitzu-egoera egiaztatzen...");
        EkintzaAsinkronoak.run(
                apiClient::getServiceStatus,
                status -> {
                    boolean writable = !status.active() && status.openTables() == 0;
                    String message = writable
                            ? "Zerbitzua itxita · konfigurazio-aldaketak baimenduta"
                            : "Zerbitzua irekita (" + status.openTables()
                                    + " mahai) · menuaren eta konfigurazio orokorraren aldaketak blokeatuta";
                    session.setServiceState(writable, message);
                    serviceStatusLabel.getStyleClass().setAll(writable ? "status-ok" : "status-warning");
                    refreshStatusButton.setDisable(false);
                },
                error -> {
                    session.setServiceState(false,
                            "Ezin da zerbitzu-egoera egiaztatu. Konfigurazio-aldaketak blokeatuta daude.");
                    serviceStatusLabel.getStyleClass().setAll("status-error");
                    refreshStatusButton.setDisable(false);
                });
    }

    @FXML
    private void signOut() {
        try {
            if (activeController != null) {
                activeController.garbitu();
                activeController = null;
            }
            if (session != null) {
                session.stopChatPresence();
            }
            application.showLogin();
        } catch (IOException ex) {
            serviceStatusLabel.setText("Ezin izan da saioa itxi: " + ex.getMessage());
            serviceStatusLabel.getStyleClass().setAll("status-error");
        }
    }

    private void loadScreen(String fileName, String title) {
        try {
            if (activeController != null) {
                activeController.garbitu();
                activeController = null;
            }
            FXMLLoader loader = new FXMLLoader(DiseinuNagusiaKontrolagailua.class.getResource(
                    "/eus/goierri/jatetxea/admin/fxml/" + fileName));
            loader.setControllerFactory(new KontrolagailuFabrika(apiClient, stage, session));
            Parent page = loader.load();
            Object controller = loader.getController();
            if (controller instanceof PantailaFreskagarria freskagarria) {
                activeController = freskagarria;
            }
            contentHost.getChildren().setAll(page);
            titleLabel.setText(title);
        } catch (IOException ex) {
            contentHost.getChildren().setAll(new Label("Ezin izan da pantaila kargatu: " + ex.getMessage()));
        }
    }
}

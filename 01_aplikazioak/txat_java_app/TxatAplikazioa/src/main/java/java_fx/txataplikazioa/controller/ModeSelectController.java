package java_fx.txataplikazioa.controller;

import java_fx.txataplikazioa.server.TxatZerbitzaria;
import java_fx.txataplikazioa.util.SceneManager;
import java_fx.txataplikazioa.util.ValidationUtil;
import javafx.application.Platform;
import javafx.fxml.FXML;
import javafx.scene.control.Button;
import javafx.scene.control.Label;
import javafx.scene.control.TextField;
import org.kordamp.ikonli.fontawesome5.FontAwesomeSolid;
import org.kordamp.ikonli.javafx.FontIcon;

import java.io.IOException;
import java.net.InetSocketAddress;
import java.net.Socket;

/**
 * Hasierako pantailako kontroladorea:
 * - 1T Jatetxea Barne Txata vs Txat Irekia hautaketa.
 * - Ubuntu / TCP zerbitzariaren IP eta portua konfiguratzea.
 * - Zerbitzari lokala klik bakarrean abiarazi / gelditzea (demo eta probetarako).
 */
public class ModeSelectController implements SceneManager.SceneAware {
    @FXML
    private TextField hostField;
    @FXML
    private TextField portField;
    @FXML
    private Label localServerStatusBadge;
    @FXML
    private Label serverInfoLabel;
    @FXML
    private Button toggleLocalServerButton;
    @FXML
    private Button themeToggleButton;
    @FXML
    private Button open1TButton;
    @FXML
    private Button openPublicButton;

    private SceneManager sceneManager;

    @FXML
    private void initialize() {
        open1TButton.setGraphic(createIcon(FontAwesomeSolid.UTENSILS, "#ffffff"));
        openPublicButton.setGraphic(createIcon(FontAwesomeSolid.COMMENTS, "#ffffff"));
        toggleLocalServerButton.setGraphic(createIcon(FontAwesomeSolid.SERVER, "#881337"));
    }

    @Override
    public void setSceneManager(SceneManager sceneManager) {
        this.sceneManager = sceneManager;
        hostField.setText(sceneManager.getServerHost());
        portField.setText(String.valueOf(sceneManager.getServerPort()));
        hostField.focusedProperty().addListener((obs, wasFocused, isFocused) -> {
            if (!isFocused) refreshServerUi();
        });
        portField.focusedProperty().addListener((obs, wasFocused, isFocused) -> {
            if (!isFocused) refreshServerUi();
        });
        refreshServerUi();
        refreshThemeButton();
    }

    @FXML
    private void onSelect1TMode() {
        applyServerTarget();
        sceneManager.showLogin1T();
    }

    @FXML
    private void onSelectOpenMode() {
        applyServerTarget();
        sceneManager.showLoginOpen();
    }

    @FXML
    private void onToggleLocalServer() {
        int port = ValidationUtil.parsePortOrDefault(portField.getText(), TxatZerbitzaria.DEFAULT_PORT);
        if (sceneManager.isLocalServerRunning()) {
            sceneManager.stopLocalServer();
            serverInfoLabel.setText("Zerbitzari lokala gelditu da.");
        } else {
            try {
                sceneManager.startLocalServer(port);
                hostField.setText("127.0.0.1");
                portField.setText(String.valueOf(port));
                serverInfoLabel.setText("Zerbitzari lokala martxan 0.0.0.0:" + port + " portuan (TCP/NDJSON).");
            } catch (IOException ex) {
                serverInfoLabel.setText("Ezin izan da zerbitzaria abiarazi " + port + " portuan: " + ex.getMessage());
            }
        }
        refreshServerUi();
    }

    @FXML
    private void onToggleTheme() {
        sceneManager.toggleTheme();
        refreshThemeButton();
    }

    private void applyServerTarget() {
        String host = hostField.getText();
        int port = ValidationUtil.parsePortOrDefault(portField.getText(), TxatZerbitzaria.DEFAULT_PORT);
        sceneManager.setServerHost(host);
        sceneManager.setServerPort(port);
    }

    private void refreshServerUi() {
        boolean running = sceneManager.isLocalServerRunning();
        localServerStatusBadge.getStyleClass().removeAll("status-pill-online", "status-pill-offline");
        if (running) {
            localServerStatusBadge.getStyleClass().add("status-pill-online");
            localServerStatusBadge.setText("● Zerbitzari lokala martxan");
            toggleLocalServerButton.setText("Zerbitzari Lokala Gelditu");
            return;
        }

        toggleLocalServerButton.setText("Zerbitzari Lokala Abiarazi");
        String host = hostField.getText() == null || hostField.getText().isBlank()
                ? sceneManager.getServerHost()
                : hostField.getText().trim();
        int port = ValidationUtil.parsePortOrDefault(portField.getText(), TxatZerbitzaria.DEFAULT_PORT);

        localServerStatusBadge.getStyleClass().add("status-pill-offline");
        localServerStatusBadge.setText("● Egiaztatzen (" + host + ":" + port + ")...");

        Thread probe = new Thread(() -> {
            boolean reachable = false;
            try (Socket socket = new Socket()) {
                socket.connect(new InetSocketAddress(host, port), 1500);
                reachable = true;
            } catch (IOException ignored) {
            }
            boolean isOnline = reachable;
            Platform.runLater(() -> {
                if (sceneManager.isLocalServerRunning()) return;
                localServerStatusBadge.getStyleClass().removeAll("status-pill-online", "status-pill-offline");
                if (isOnline) {
                    localServerStatusBadge.getStyleClass().add("status-pill-online");
                    localServerStatusBadge.setText("● Zerbitzaria konektatuta (" + host + ":" + port + ")");
                } else {
                    localServerStatusBadge.getStyleClass().add("status-pill-offline");
                    localServerStatusBadge.setText("● Zerbitzaria ezin da atzitu (" + host + ":" + port + ")");
                }
            });
        }, "txat-server-probe");
        probe.setDaemon(true);
        probe.start();
    }

    private void refreshThemeButton() {
        boolean dark = sceneManager.isDarkMode();
        themeToggleButton.setText(dark ? "Gai Argia (1T)" : "Gai Iluna");
        themeToggleButton.setGraphic(createIcon(dark ? FontAwesomeSolid.SUN : FontAwesomeSolid.MOON,
                dark ? "#f8fafc" : "#1e293b"));
    }

    private FontIcon createIcon(FontAwesomeSolid iconCode, String color) {
        FontIcon icon = new FontIcon(iconCode);
        icon.setIconSize(14);
        icon.setStyle("-fx-icon-color: " + color + ";");
        return icon;
    }
}

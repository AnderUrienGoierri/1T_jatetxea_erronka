package eus.goierri.jatetxea.core.controller;

import eus.goierri.jatetxea.core.api.ApiZerbitzua;
import eus.goierri.jatetxea.core.model.Eskaera;
import eus.goierri.jatetxea.core.model.EskaeraLerroa;
import javafx.animation.KeyFrame;
import javafx.animation.Timeline;
import javafx.application.Platform;
import javafx.collections.FXCollections;
import javafx.fxml.FXML;
import javafx.scene.control.*;
import javafx.scene.control.cell.PropertyValueFactory;
import javafx.util.Duration;

import java.io.BufferedReader;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.time.LocalTime;
import java.time.format.DateTimeFormatter;
import java.util.Collections;
import java.util.List;
import java.util.concurrent.atomic.AtomicBoolean;

public abstract class BaseEskaeraController extends BaseController {

    @FXML protected TableView<Eskaera> tblEskaerak;
    @FXML protected TableColumn<Eskaera, Integer> colEskaeraId;
    @FXML protected TableColumn<Eskaera, String> colMahaia;
    @FXML protected TableColumn<Eskaera, String> colLangilea;
    @FXML protected TableColumn<Eskaera, String> colEgoera;
    @FXML protected TableColumn<Eskaera, String> colOrdua;

    @FXML protected TableView<EskaeraLerroa> tblLerroak;
    @FXML protected TableColumn<EskaeraLerroa, String> colLerroPlatera;
    @FXML protected TableColumn<EskaeraLerroa, Integer> colLerroKop;
    @FXML protected TableColumn<EskaeraLerroa, String> colLerroOharrak;
    @FXML protected TableColumn<EskaeraLerroa, String> colLerroEgoera;
    @FXML protected TableColumn<EskaeraLerroa, Void> colLerroEkintza;

    @FXML protected Label lblEskaeraKopurua;
    @FXML protected Label lblHautatutakoEskaera;
    @FXML protected Label lblKonexioa;
    @FXML protected Label lblEgoeraMezua;
    @FXML protected Label lblAzkenFreskatzea;
    @FXML protected CheckBox chkAutoRefresh;

    protected final ApiZerbitzua api = new ApiZerbitzua();
    protected Timeline tenporizadorea;
    private final AtomicBoolean sseMartxan = new AtomicBoolean(false);
    private volatile boolean autoRefreshEnabled = true;
    private Thread sseThread;

    protected void hasieratuBaseEskaera() {
        if (chkAutoRefresh != null) {
            autoRefreshEnabled = chkAutoRefresh.isSelected();
            chkAutoRefresh.selectedProperty().addListener((obs, oldV, newV) ->
                    autoRefreshEnabled = Boolean.TRUE.equals(newV));
        }
        if (colEskaeraId != null) colEskaeraId.setCellValueFactory(new PropertyValueFactory<>("id"));
        if (colMahaia != null) colMahaia.setCellValueFactory(new PropertyValueFactory<>("mahaiaTestua"));
        if (colLangilea != null) colLangilea.setCellValueFactory(new PropertyValueFactory<>("langileIzena"));
        if (colOrdua != null) colOrdua.setCellValueFactory(new PropertyValueFactory<>("sortzeData"));

        if (colLerroPlatera != null) colLerroPlatera.setCellValueFactory(new PropertyValueFactory<>("platerIzena"));
        if (colLerroKop != null) colLerroKop.setCellValueFactory(new PropertyValueFactory<>("kantitatea"));
        if (colLerroOharrak != null) colLerroOharrak.setCellValueFactory(new PropertyValueFactory<>("oharrak"));

        if (tblEskaerak != null) {
            tblEskaerak.getSelectionModel().selectedItemProperty().addListener((obs, zaharra, berria) -> {
                erakutsiEskaeraXehetasunak(berria);
            });
        }

        // SSE bidez freskatu bakarrik aldaketa bat dagoenean (10s polling gabe)
        hasiSseEntzulea();

        konfiguratuSaioaEtaRola();
    }

    private void hasiSseEntzulea() {
        if (!sseMartxan.compareAndSet(false, true)) return;
        sseThread = new Thread(() -> {
            HttpClient sseClient = HttpClient.newBuilder()
                    .connectTimeout(java.time.Duration.ofSeconds(5))
                    .build();
            String streamUrl = ApiZerbitzua.getBaseUrl() + "/events/stream";

            while (sseMartxan.get()) {
                try {
                    HttpRequest req = HttpRequest.newBuilder()
                            .uri(URI.create(streamUrl))
                            .header("Accept", "text/event-stream")
                            .header("X-App-Id", ApiZerbitzua.getAppId())
                            .GET()
                            .build();

                    HttpResponse<InputStream> resp = sseClient.send(req, HttpResponse.BodyHandlers.ofInputStream());
                    if (resp.statusCode() == 200) {
                        try (BufferedReader reader = new BufferedReader(new InputStreamReader(resp.body(), StandardCharsets.UTF_8))) {
                            String line;
                            while (sseMartxan.get() && (line = reader.readLine()) != null) {
                                if (line.startsWith("event:")) {
                                    if (autoRefreshEnabled) {
                                        kargatuDatuak();
                                    }
                                }
                            }
                        }
                    }
                } catch (Exception ignored) {
                    // APIa ez badago eskuragarri, itxaron eta berriz saiatu
                }
                if (sseMartxan.get()) {
                    try {
                        Thread.sleep(5000);
                    } catch (InterruptedException ie) {
                        Thread.currentThread().interrupt();
                        break;
                    }
                }
            }
        }, "jatetxea-sse-listener");
        sseThread.setDaemon(true);
        sseThread.start();
    }

    @Override
    protected void garbituBaliabideak() {
        super.garbituBaliabideak();
        sseMartxan.set(false);
        if (sseThread != null) {
            sseThread.interrupt();
        }
        if (tenporizadorea != null) {
            tenporizadorea.stop();
        }
    }

    public void kargatuDatuak() {
        new Thread(() -> {
            ApiZerbitzua.HealthResult health = api.egiaztatuOsasuna();
            if (!health.apiMartxan) {
                Platform.runLater(() -> {
                    if (lblKonexioa != null) lblKonexioa.setText("DESKONEKTATUTA");
                    if (lblEgoeraMezua != null) lblEgoeraMezua.setText("APIa ez dago erabilgarri (" + ApiZerbitzua.getBaseUrl() + ")");
                });
                return;
            }

            try {
                List<Eskaera> zerrenda = api.lortuEskaeraAktiboak();
                List<Eskaera> iragaziak = iragaziEskaerak(zerrenda);

                Platform.runLater(() -> {
                    if (lblKonexioa != null) lblKonexioa.setText("KONEKTATUTA (" + ApiZerbitzua.getBaseUrl() + ")");
                    if (tblEskaerak != null) {
                        Eskaera hautatua = tblEskaerak.getSelectionModel().getSelectedItem();
                        int hautatuId = hautatua != null ? hautatua.getId() : -1;

                        tblEskaerak.setItems(FXCollections.observableArrayList(iragaziak));

                        if (hautatuId != -1) {
                            for (Eskaera e : iragaziak) {
                                if (e.getId() == hautatuId) {
                                    tblEskaerak.getSelectionModel().select(e);
                                    break;
                                }
                            }
                        } else if (!iragaziak.isEmpty()) {
                            tblEskaerak.getSelectionModel().selectFirst();
                        }
                    }

                    if (lblEskaeraKopurua != null) {
                        lblEskaeraKopurua.setText(iragaziak.size() + " eskaera");
                    }
                    if (lblAzkenFreskatzea != null) {
                        lblAzkenFreskatzea.setText("Azken eguneratzea: " + LocalTime.now().format(DateTimeFormatter.ofPattern("HH:mm:ss")));
                    }
                });

            } catch (Exception ex) {
                Platform.runLater(() -> {
                    if (lblEgoeraMezua != null) lblEgoeraMezua.setText("Errorea: " + ex.getMessage());
                });
            }
        }).start();
    }

    protected abstract List<Eskaera> iragaziEskaerak(List<Eskaera> guztiak);

    protected void erakutsiEskaeraXehetasunak(Eskaera e) {
        if (e == null) {
            if (lblHautatutakoEskaera != null) lblHautatutakoEskaera.setText("Ez da eskaerarik hautatu");
            if (tblLerroak != null) tblLerroak.setItems(FXCollections.observableArrayList());
            return;
        }

        if (lblHautatutakoEskaera != null) {
            lblHautatutakoEskaera.setText("Eskaera #" + e.getId() + " - " + e.getMahaiaTestua() + " (" + e.getLangileIzena() + ")");
        }

        List<EskaeraLerroa> lerroak = iragaziLerroak(e.getLerroak());
        if (tblLerroak != null) {
            tblLerroak.setItems(FXCollections.observableArrayList(lerroak));
        }
    }

    protected List<EskaeraLerroa> iragaziLerroak(List<EskaeraLerroa> guztiak) {
        return guztiak != null ? guztiak : Collections.emptyList();
    }

    @FXML
    protected void onFreskatuClick() {
        kargatuDatuak();
    }
}

package eus.goierri.jatetxea.admin;

import atlantafx.base.theme.PrimerLight;
import eus.goierri.jatetxea.admin.api.ApiBezeroa;
import eus.goierri.jatetxea.admin.controller.DiseinuNagusiaKontrolagailua;
import eus.goierri.jatetxea.admin.controller.KontrolagailuFabrika;
import eus.goierri.jatetxea.admin.controller.SaioHasieraKontrolagailua;
import javafx.application.Application;
import javafx.application.Platform;
import javafx.fxml.FXMLLoader;
import javafx.scene.Parent;
import javafx.scene.Scene;
import javafx.stage.Stage;

import java.io.IOException;

public final class JatetxeaKudeaketaAplikazioa extends Application {
    private ApiBezeroa apiClient;
    private Stage stage;
    private KudeatzaileSaioa activeSession;
    private Object activeController;

    /**
     * JavaFX aplikazioaren sarrera-puntua: ApiBezeroa ingurunetik sortu,
     * gaia eta leihoaren ezarpenak konfiguratu, eta login pantaila erakusten du.
     */
    @Override
    public void start(Stage primaryStage) throws IOException {
        stage = primaryStage;
        stage.setUserData(this);
        apiClient = ApiBezeroa.ingurunetikSortu();
        Application.setUserAgentStylesheet(new PrimerLight().getUserAgentStylesheet());
        stage.setTitle("T1 Jatetxea | Kudeaketa");
        stage.setMinWidth(1000);
        stage.setMinHeight(680);
        stage.setOnCloseRequest(event -> garbituBaliabideak());
        erakutsiSaioHasiera();
        stage.show();
        Platform.runLater(() -> stage.setMaximized(true));
    }

    /**
     * Saio-hasiera (login) pantaila (saio-hasiera.fxml) kargatzen du saiorik gabe.
     */
    public void erakutsiSaioHasiera() throws IOException {
        garbituBaliabideak();
        kargatuEszena("/eus/goierri/jatetxea/admin/fxml/saio-hasiera.fxml", null, 1180, 760);
    }

    /**
     * Login arrakastatsuaren ondoren kudeaketa lan-eremu nagusia (diseinu-nagusia.fxml)
     * kargatzen du, autentifikatutako KudeatzaileSaioa pasatuz.
     */
    public void erakutsiLanEremua(KudeatzaileSaioa saioa) throws IOException {
        kargatuEszena("/eus/goierri/jatetxea/admin/fxml/diseinu-nagusia.fxml", saioa, 1440, 900);
    }

    /**
     * Aplikazioa ixtean edo saioa amaitzean hariak, tenporizadoreak, TCP txat konexioa
     * eta memoria-tokenak garbitzen ditu.
     */
    private void garbituBaliabideak() {
        if (activeController instanceof DiseinuNagusiaKontrolagailua diseinua) {
            diseinua.garbitu();
        } else if (activeController instanceof SaioHasieraKontrolagailua saioHasiera) {
            saioHasiera.garbitu();
        }
        activeController = null;
        if (activeSession != null) {
            activeSession.geldituTxatPresentzia();
            activeSession = null;
        }
        if (apiClient != null) {
            apiClient.garbituTokena();
        }
    }

    /**
     * FXML baliabidea KontrolagailuFabrika bidez kargatzen du (ApiBezeroa eta saioa injektatuz)
     * eta leiho nagusiko eszena eguneratzen du.
     */
    private void kargatuEszena(String baliabidea, KudeatzaileSaioa saioa, double zabalera, double altuera) throws IOException {
        if (activeController instanceof DiseinuNagusiaKontrolagailua diseinua) {
            diseinua.garbitu();
        } else if (activeController instanceof SaioHasieraKontrolagailua saioHasiera) {
            saioHasiera.garbitu();
        }
        FXMLLoader loader = new FXMLLoader(JatetxeaKudeaketaAplikazioa.class.getResource(baliabidea));
        loader.setControllerFactory(new KontrolagailuFabrika(apiClient, stage, saioa));
        Parent root = loader.load();
        activeController = loader.getController();
        activeSession = saioa;
        if (stage.getScene() == null) {
            Scene scene = new Scene(root, zabalera, altuera);
            stage.setScene(scene);
        } else {
            stage.getScene().setRoot(root);
        }
        Platform.runLater(() -> stage.setMaximized(true));
    }
}

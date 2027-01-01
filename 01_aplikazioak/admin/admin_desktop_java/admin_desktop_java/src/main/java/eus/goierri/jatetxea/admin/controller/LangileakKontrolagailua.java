package eus.goierri.jatetxea.admin.controller;

import eus.goierri.jatetxea.admin.KudeatzaileSaioa;
import eus.goierri.jatetxea.admin.api.ApiKontratua;
import eus.goierri.jatetxea.admin.api.EkintzaAsinkronoak;
import eus.goierri.jatetxea.admin.model.Langilea;
import javafx.beans.property.ReadOnlyObjectWrapper;
import javafx.beans.property.ReadOnlyStringWrapper;
import javafx.collections.FXCollections;
import javafx.collections.ObservableList;
import javafx.fxml.FXML;
import javafx.scene.control.Button;
import javafx.scene.control.ComboBox;
import javafx.scene.control.Label;
import javafx.scene.control.PasswordField;
import javafx.scene.control.TableColumn;
import javafx.scene.control.TableView;
import javafx.scene.control.TextField;
import javafx.scene.image.Image;
import javafx.scene.image.ImageView;
import javafx.scene.shape.Circle;
import javafx.stage.FileChooser;

import java.io.File;
import java.util.LinkedHashMap;
import java.util.Map;

public final class LangileakKontrolagailua extends BaseAdminKontrolagailua {
    private final ObservableList<Langilea> employees = FXCollections.observableArrayList();

    @FXML private TableView<Langilea> staffTable;
    @FXML private TableColumn<Langilea, Integer> idColumn;
    @FXML private TableColumn<Langilea, String> nameColumn;
    @FXML private TableColumn<Langilea, String> usernameColumn;
    @FXML private TableColumn<Langilea, String> roleColumn;
    @FXML private TableColumn<Langilea, String> activeColumn;
    @FXML private TableColumn<Langilea, String> chatColumn;
    @FXML private TextField nameField;
    @FXML private TextField surnameField;
    @FXML private TextField usernameField;
    @FXML private TextField nationalIdField;
    @FXML private TextField emailField;
    @FXML private PasswordField pinField;
    @FXML private ComboBox<String> roleCombo;
    @FXML private Label formTitle;
    @FXML private Button createButton;
    @FXML private Button editButton;
    @FXML private Button cancelEditButton;
    @FXML private Button toggleChatButton;
    @FXML private Button toggleActiveButton;
    @FXML private Button deactivateButton;
    @FXML private Label staffMessage;
    @FXML private ImageView avatarPreview;
    @FXML private Label avatarFallbackLabel;
    @FXML private Label avatarStatusLabel;
    @FXML private Button uploadAvatarButton;
    @FXML private Button removeAvatarButton;
    private int editingEmployeeId;

    public LangileakKontrolagailua() {
        this(null, null);
    }

    public LangileakKontrolagailua(ApiKontratua apiClient) {
        this(apiClient, null);
    }

    public LangileakKontrolagailua(ApiKontratua apiClient, KudeatzaileSaioa session) {
        super(apiClient, session);
    }

    @Override
    public String lortuPantailaIzena() {
        return "Langileak";
    }

    @FXML
    private void initialize() {
        idColumn.setCellValueFactory(cell -> new ReadOnlyObjectWrapper<>(cell.getValue().id));
        nameColumn.setCellValueFactory(cell -> new ReadOnlyStringWrapper(cell.getValue().izena));
        usernameColumn.setCellValueFactory(cell -> new ReadOnlyStringWrapper(cell.getValue().erabiltzailea));
        roleColumn.setCellValueFactory(cell -> new ReadOnlyStringWrapper(cell.getValue().rola));
        activeColumn.setCellValueFactory(cell -> new ReadOnlyStringWrapper(
                cell.getValue().aktibo ? "Bai" : "Ez"));
        chatColumn.setCellValueFactory(cell -> new ReadOnlyStringWrapper(
                cell.getValue().txataAktibo ? "Aktibatuta" : "Desaktibatuta"));
        staffTable.setItems(employees);
        roleCombo.setItems(FXCollections.observableArrayList(
                "Zerbitzaria", "Sukaldaria", "Barrakoa", "Biltegikoa",
                "Kudeatzailea", "AdminIT", "Admin"));
        roleCombo.getSelectionModel().selectFirst();
        staffTable.getSelectionModel().selectedItemProperty().addListener(
                (observable, oldValue, selected) -> {
                    eguneratuHautapenBotoiak();
                    eguneratuAvatarAurrebista(selected);
                });
        if (avatarPreview != null) {
            Circle clip = new Circle(32, 32, 32);
            avatarPreview.setClip(clip);
        }
        hasiLangileBerria();
        eguneratuHautapenBotoiak();
        eguneratuAvatarAurrebista(null);
        if (apiPrestDago()) {
            freskatu();
        }
    }

    @FXML
    @Override
    public void freskatu() {
        if (!apiPrestDago()) {
            return;
        }
        ezarriMezua(staffMessage, "Langileak kargatzen...", null);
        EkintzaAsinkronoak.exekutatu(() -> apiClient.lortuZerrenda("/langileak", Langilea.class),
                data -> {
                    employees.setAll(data);
                    ezarriMezua(staffMessage, data.size() + " langile.", null);
                    eguneratuHautapenBotoiak();
                },
                error -> ezarriMezua(staffMessage, "Ezin izan dira langileak kargatu: " + error.getMessage(), "status-error"));
    }

    @FXML
    private void gordeLangilea() {
        String name = nameField.getText().trim();
        String surname = surnameField.getText().trim();
        String username = usernameField.getText().trim();
        String nationalId = nationalIdField.getText().trim();
        String email = emailField.getText().trim();
        String pin = pinField.getText();
        String role = roleCombo.getValue();
        if (name.isBlank() || surname.isBlank() || username.isBlank() || nationalId.isBlank()
                || email.isBlank() || role == null) {
            ezarriMezua(staffMessage, "Bete izena, abizenak, erabiltzailea, NANa, emaila eta rola.", "status-warning");
            return;
        }
        if (!email.matches("^[^\\s@]+@[^\\s@]+\\.[^\\s@]+$")) {
            ezarriMezua(staffMessage, "Email helbidea ez da baliozkoa.", "status-warning");
            return;
        }
        if ((editingEmployeeId == 0 && pin.isBlank())
                || (!pin.isBlank() && pin.length() < 4)) {
            ezarriMezua(staffMessage, "PINak gutxienez 4 karaktere izan behar ditu.", "status-warning");
            return;
        }

        int targetEmployeeId = editingEmployeeId;
        boolean creating = targetEmployeeId == 0;
        createButton.setDisable(true);
        editButton.setDisable(true);
        cancelEditButton.setDisable(true);
        ezarriMezua(staffMessage, creating ? "Langilea sortzen..." : "Langilea eguneratzen...", null);
        EkintzaAsinkronoak.exekutatu(() -> {
                    Map<String, Object> body = new LinkedHashMap<>();
                    body.put("izena", name);
                    body.put("abizena", surname);
                    body.put("erabiltzailea", username);
                    body.put("nanDni", nationalId);
                    body.put("emaila", email);
                    body.put("rola", role);
                    if (!pin.isBlank()) {
                        body.put("pasahitza", pin);
                    }
                    if (creating) {
                        apiClient.bidaliPost("/langileak", body);
                    } else {
                        apiClient.bidaliPut("/langileak/" + targetEmployeeId, body);
                    }
                    return null;
                },
                ignored -> {
                    hasiLangileBerria();
                    ezarriMezua(staffMessage, creating ? "Langilea sortu da." : "Langilearen datuak eguneratu dira.", "status-ok");
                    createButton.setDisable(false);
                    freskatu();
                },
                error -> {
                    ezarriMezua(staffMessage, "Ezin izan da langilea gorde: " + error.getMessage(), "status-error");
                    createButton.setDisable(false);
                    cancelEditButton.setDisable(false);
                    eguneratuHautapenBotoiak();
                });
    }

    @FXML
    private void editatuLangilea() {
        Langilea selected = staffTable.getSelectionModel().getSelectedItem();
        if (selected == null) {
            ezarriMezua(staffMessage, "Hautatu editatu nahi duzun langilea.", "status-warning");
            return;
        }
        editingEmployeeId = selected.id;
        nameField.setText(selected.izena);
        surnameField.setText(selected.abizena);
        usernameField.setText(selected.erabiltzailea);
        nationalIdField.setText(selected.nanDni);
        emailField.setText(selected.emaila);
        pinField.clear();
        roleCombo.setValue(selected.rola);
        formTitle.setText("Langilea editatzen");
        createButton.setText("Gorde aldaketak");
        pinField.setPromptText("Utzi hutsik PINa mantentzeko");
        cancelEditButton.setVisible(true);
        cancelEditButton.setManaged(true);
        ezarriMezua(staffMessage, selected.izena + " editatzeko prest.", null);
    }

    @FXML
    private void ezeztatuEdizioa() {
        hasiLangileBerria();
        ezarriMezua(staffMessage, "Langile berria sortzeko formularioa prest.", null);
    }

    @FXML
    private void aldatuLangileTxata() {
        Langilea selected = staffTable.getSelectionModel().getSelectedItem();
        if (selected == null) {
            ezarriMezua(staffMessage, "Hautatu langile bat txata aktibatu edo desaktibatzeko.", "status-warning");
            return;
        }
        boolean egoeraBerria = !selected.txataAktibo;
        toggleChatButton.setDisable(true);
        ezarriMezua(staffMessage, egoeraBerria ? "Txata aktibatzen..." : "Txata desaktibatzen...", null);
        EkintzaAsinkronoak.exekutatu(() -> {
                    apiClient.eguneratuLangileTxata(selected.id, egoeraBerria);
                    return null;
                },
                ignored -> {
                    ezarriMezua(staffMessage, selected.izena + " langilearen txata "
                            + (egoeraBerria ? "aktibatu" : "desaktibatu") + " da.", "status-ok");
                    freskatu();
                },
                error -> {
                    ezarriMezua(staffMessage, "Ezin izan da txat-egoera aldatu: " + error.getMessage(), "status-error");
                    eguneratuHautapenBotoiak();
                });
    }

    @FXML
    private void aldatuLangileAktibo() {
        Langilea selected = staffTable.getSelectionModel().getSelectedItem();
        if (selected == null) {
            ezarriMezua(staffMessage, "Hautatu langile bat aktibatu edo desaktibatzeko.", "status-warning");
            return;
        }
        if (saioaAktiboDago() && selected.id == session.lortuErabiltzailea().id && selected.aktibo) {
            ezarriMezua(staffMessage, "Ezin duzu zure erabiltzailea desaktibatu saioa irekita dagoen bitartean.", "status-warning");
            return;
        }
        boolean egoeraBerria = !selected.aktibo;
        toggleActiveButton.setDisable(true);
        ezarriMezua(staffMessage, egoeraBerria ? "Langilea aktibatzen..." : "Langilea desaktibatzen...", null);
        EkintzaAsinkronoak.exekutatu(() -> {
                    apiClient.eguneratuLangileAktibo(selected.id, egoeraBerria);
                    return null;
                },
                ignored -> {
                    ezarriMezua(staffMessage, selected.izena + " langilea "
                            + (egoeraBerria ? "aktibatu da (TPV login baimenduta)." : "desaktibatu da (TPV login blokeatuta)."),
                            "status-ok");
                    freskatu();
                },
                error -> {
                    ezarriMezua(staffMessage, "Ezin izan da aktibo-egoera aldatu: " + error.getMessage(), "status-error");
                    eguneratuHautapenBotoiak();
                });
    }

    @FXML
    private void desaktibatuLangilea() {
        Langilea selected = staffTable.getSelectionModel().getSelectedItem();
        if (selected == null) {
            ezarriMezua(staffMessage, "Hautatu desgaitu nahi duzun langilea.", "status-warning");
            return;
        }
        if (saioaAktiboDago() && selected.id == session.lortuErabiltzailea().id) {
            ezarriMezua(staffMessage, "Ezin duzu zure erabiltzailea desgaitu saioa irekita dagoen bitartean.", "status-warning");
            return;
        }
        if (!PantailaLaguntza.baieztatu("Langilea desgaitu",
                selected.izena + " langilea desgaitu egingo da eta saioa hasteko baimena galduko du.")) {
            return;
        }

        deactivateButton.setDisable(true);
        ezarriMezua(staffMessage, "Langilea desgaitzen...", null);
        EkintzaAsinkronoak.exekutatu(() -> {
                    apiClient.ezabatu("/langileak/" + selected.id);
                    return null;
                },
                ignored -> {
                    ezarriMezua(staffMessage, "Langilea desgaitu da.", "status-ok");
                    freskatu();
                },
                error -> {
                    ezarriMezua(staffMessage, "Ezin izan da langilea desgaitu: " + error.getMessage(), "status-error");
                    eguneratuHautapenBotoiak();
                });
    }

    @FXML
    private void igoLangileIrudia() {
        Langilea target = lortuAvatarHelburuLangilea();
        if (target == null) {
            ezarriMezua(staffMessage, "Hautatu langile bat irudia aldatzeko.", "status-warning");
            return;
        }
        FileChooser chooser = new FileChooser();
        chooser.setTitle("Hautatu langilearen irudia");
        chooser.getExtensionFilters().add(
                new FileChooser.ExtensionFilter("Irudiak (PNG, JPG, WEBP)", "*.png", "*.jpg", "*.jpeg", "*.webp"));
        File file = chooser.showOpenDialog(staffTable.getScene().getWindow());
        if (file == null) {
            return;
        }
        if (uploadAvatarButton != null) uploadAvatarButton.setDisable(true);
        if (removeAvatarButton != null) removeAvatarButton.setDisable(true);
        ezarriMezua(staffMessage, "Langilearen irudia igotzen...", null);
        EkintzaAsinkronoak.exekutatu(() -> apiClient.igoLangileIrudia(target.id, file.toPath()),
                updated -> {
                    target.irudiErreferentzia = updated.irudiErreferentzia;
                    eguneratuAvatarAurrebista(target);
                    ezarriMezua(staffMessage, target.izena + " langilearen irudia eguneratu da.", "status-ok");
                    eguneratuHautapenBotoiak();
                    freskatu();
                },
                error -> {
                    ezarriMezua(staffMessage, "Ezin izan da irudia igo: " + error.getMessage(), "status-error");
                    eguneratuHautapenBotoiak();
                });
    }

    @FXML
    private void kenduLangileIrudia() {
        Langilea target = lortuAvatarHelburuLangilea();
        if (target == null) {
            ezarriMezua(staffMessage, "Hautatu langile bat irudia kentzeko.", "status-warning");
            return;
        }
        if (uploadAvatarButton != null) uploadAvatarButton.setDisable(true);
        if (removeAvatarButton != null) removeAvatarButton.setDisable(true);
        ezarriMezua(staffMessage, "Langilearen irudia kentzen...", null);
        EkintzaAsinkronoak.exekutatu(() -> apiClient.ezabatuLangileIrudia(target.id),
                updated -> {
                    target.irudiErreferentzia = null;
                    eguneratuAvatarAurrebista(target);
                    ezarriMezua(staffMessage, target.izena + " langilearen irudia kendu da.", "status-ok");
                    eguneratuHautapenBotoiak();
                    freskatu();
                },
                error -> {
                    ezarriMezua(staffMessage, "Ezin izan da irudia kendu: " + error.getMessage(), "status-error");
                    eguneratuHautapenBotoiak();
                });
    }

    private Langilea lortuAvatarHelburuLangilea() {
        if (editingEmployeeId > 0) {
            for (Langilea l : employees) {
                if (l.id == editingEmployeeId) return l;
            }
        }
        return staffTable.getSelectionModel().getSelectedItem();
    }

    private void eguneratuAvatarAurrebista(Langilea langilea) {
        if (avatarPreview == null || avatarFallbackLabel == null || avatarStatusLabel == null) {
            return;
        }
        if (langilea == null) {
            avatarPreview.setImage(null);
            avatarPreview.setVisible(false);
            avatarFallbackLabel.setText("T1");
            avatarFallbackLabel.setVisible(true);
            avatarStatusLabel.setText("Hautatu langilea irudia ikusteko edo aldatzeko");
            if (uploadAvatarButton != null) uploadAvatarButton.setDisable(true);
            if (removeAvatarButton != null) removeAvatarButton.setDisable(true);
            return;
        }

        String initials = "";
        if (langilea.izena != null && !langilea.izena.isBlank()) initials += langilea.izena.trim().substring(0, 1).toUpperCase();
        if (langilea.abizena != null && !langilea.abizena.isBlank()) initials += langilea.abizena.trim().substring(0, 1).toUpperCase();
        if (initials.isBlank()) initials = "T1";
        avatarFallbackLabel.setText(initials);

        String url = apiPrestDago() ? apiClient.lortuMediaUrla(langilea.irudiErreferentzia) : null;
        if (url != null && !url.isBlank()) {
            String cacheBusted = url + (url.contains("?") ? "&" : "?") + "t=" + System.currentTimeMillis();
            Image img = new Image(cacheBusted, 128, 128, false, true, true);
            avatarPreview.setImage(img);
            avatarPreview.setVisible(true);
            avatarFallbackLabel.setVisible(false);
            img.errorProperty().addListener((obs, oldErr, hasErr) -> {
                if (Boolean.TRUE.equals(hasErr)) {
                    avatarPreview.setVisible(false);
                    avatarFallbackLabel.setVisible(true);
                }
            });
            avatarStatusLabel.setText(langilea.izena + " · " + langilea.irudiErreferentzia);
        } else {
            avatarPreview.setImage(null);
            avatarPreview.setVisible(false);
            avatarFallbackLabel.setVisible(true);
            avatarStatusLabel.setText(langilea.izena + " · Irudirik ez");
        }
        boolean canEdit = session != null;
        if (uploadAvatarButton != null) uploadAvatarButton.setDisable(!canEdit);
        if (removeAvatarButton != null) {
            removeAvatarButton.setDisable(!canEdit || langilea.irudiErreferentzia == null || langilea.irudiErreferentzia.isBlank());
        }
    }

    private void eguneratuHautapenBotoiak() {
        Langilea selected = staffTable.getSelectionModel().getSelectedItem();
        boolean hasSelection = selected != null;
        boolean enabled = session != null && hasSelection;
        editButton.setDisable(!enabled);
        toggleChatButton.setDisable(!enabled);
        toggleActiveButton.setDisable(!enabled);
        deactivateButton.setDisable(!enabled);
        if (uploadAvatarButton != null) uploadAvatarButton.setDisable(!enabled);
        if (removeAvatarButton != null) {
            removeAvatarButton.setDisable(!enabled || selected.irudiErreferentzia == null || selected.irudiErreferentzia.isBlank());
        }
        if (hasSelection) {
            toggleChatButton.setText(selected.txataAktibo ? "Txata desaktibatu" : "Txata aktibatu");
            toggleActiveButton.setText(selected.aktibo ? "Desaktibatu (TPV)" : "Aktibatu (TPV)");
        } else {
            toggleChatButton.setText("Txata aktibatu / desaktibatu");
            toggleActiveButton.setText("Aktibatu / Desaktibatu");
        }
    }

    private void hasiLangileBerria() {
        editingEmployeeId = 0;
        nameField.clear();
        surnameField.clear();
        usernameField.clear();
        nationalIdField.clear();
        emailField.clear();
        pinField.clear();
        pinField.setPromptText("Gutxienez 4 karaktere");
        roleCombo.getSelectionModel().selectFirst();
        formTitle.setText("Langile berria");
        createButton.setText("Langilea sortu");
        cancelEditButton.setVisible(false);
        cancelEditButton.setManaged(false);
        cancelEditButton.setDisable(false);
    }
}

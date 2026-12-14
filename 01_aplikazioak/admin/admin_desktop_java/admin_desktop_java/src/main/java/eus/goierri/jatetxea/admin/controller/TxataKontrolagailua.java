package eus.goierri.jatetxea.admin.controller;

import eus.goierri.jatetxea.admin.KudeatzaileSaioa;
import eus.goierri.jatetxea.admin.api.ApiKontratua;
import eus.goierri.jatetxea.admin.api.EkintzaAsinkronoak;
import eus.goierri.jatetxea.admin.model.KudeatzaileErabiltzailea;
import eus.goierri.jatetxea.admin.model.TxatEgoera;
import eus.goierri.jatetxea.admin.model.TxatMezua;
import java_fx.txataplikazioa.TxatEmbed;
import java_fx.txataplikazioa.client.MessageListener;
import java_fx.txataplikazioa.client.TxatBezeroa;
import java_fx.txataplikazioa.model.ChatMessage;
import java_fx.txataplikazioa.model.ChatRoom;
import java_fx.txataplikazioa.model.Department;
import java_fx.txataplikazioa.model.User;
import java_fx.txataplikazioa.protocol.Packet;
import javafx.animation.Animation;
import javafx.animation.KeyFrame;
import javafx.animation.Timeline;
import javafx.application.Platform;
import javafx.collections.FXCollections;
import javafx.collections.ObservableList;
import javafx.fxml.FXML;
import javafx.scene.control.Button;
import javafx.scene.control.ComboBox;
import javafx.scene.control.Label;
import javafx.scene.control.ListCell;
import javafx.scene.control.ListView;
import javafx.scene.control.TextField;
import javafx.util.Duration;
import javafx.util.StringConverter;

import java.net.URI;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Objects;

/**
 * Gerente aplikazioko barne-txat kontroladorea (BaseAdminKontrolagailua klase abstraktuaren azpiklasea).
 * TCP Socket (:5555) bezeroarekin denbora errealean sinkronizatzen da (TPV, TxatAplikazioa eta gainerako
 * bezeroekin zuzenean), eta TCP erabilgarri ez badago REST APIa erabiltzen du fallback gisa.
 */
public final class TxataKontrolagailua extends BaseAdminKontrolagailua {
    private final ObservableList<TxatMezua> messages = FXCollections.observableArrayList();
    private final Map<String, List<TxatMezua>> tcpRoomCache = new LinkedHashMap<>();
    private final List<WorkerEntry> workerEntries = new ArrayList<>();

    private Timeline autoRefreshTimeline;
    private TxatBezeroa tcpClient;
    private volatile boolean tcpConnected;
    private boolean loading;
    private boolean chatAllowed = true;
    private boolean rebuildingCombo;

    @FXML private ComboBox<RoomOption> roomCombo;
    @FXML private ListView<TxatMezua> messagesList;
    @FXML private TextField messageField;
    @FXML private Button sendButton;
    @FXML private Label chatStatusLabel;
    @FXML private Label chatMessage;

    public TxataKontrolagailua() {
        this(null, null);
    }

    public TxataKontrolagailua(ApiKontratua apiClient, KudeatzaileSaioa session) {
        super(apiClient, session);
    }

    @Override
    public String lortuPantailaIzena() {
        return "Barne Txata";
    }

    @FXML
    private void initialize() {
        roomCombo.setConverter(new StringConverter<>() {
            @Override
            public String toString(RoomOption option) {
                return option == null ? "" : option.displayName();
            }

            @Override
            public RoomOption fromString(String s) {
                return null;
            }
        });
        berreraikiGelaHautatzailea("OROKORRA");
        roomCombo.valueProperty().addListener((obs, oldVal, newVal) -> {
            if (rebuildingCombo || newVal == null) {
                return;
            }
            if (tcpConnected) {
                erakutsiCacheTcpMezuak(newVal);
                tcpClient.requestHistory(newVal.code());
            } else if (apiPrestDago()) {
                freskatu();
            }
        });

        messagesList.setItems(messages);
        messagesList.setCellFactory(list -> new ListCell<>() {
            @Override
            protected void updateItem(TxatMezua item, boolean empty) {
                super.updateItem(item, empty);
                if (empty || item == null) {
                    setText(null);
                    setStyle("");
                    return;
                }
                setText(item.toString());
                boolean isOwn = saioaAktiboDago() && (item.langileaId == session.lortuErabiltzailea().id
                        || (item.erabiltzailea != null
                        && session.lortuErabiltzailea().erabiltzailea != null
                        && item.erabiltzailea.equalsIgnoreCase(session.lortuErabiltzailea().erabiltzailea)));
                setStyle(isOwn
                        ? "-fx-font-weight: bold; -fx-text-fill: #881337; -fx-padding: 6 8 6 8;"
                        : "-fx-text-fill: #1e293b; -fx-padding: 6 8 6 8;");
            }
        });

        if (apiPrestDago()) {
            kargatuLangileakFallback();
            konektatuTcpSocketa();
            freskatu();
            autoRefreshTimeline = new Timeline(new KeyFrame(Duration.seconds(3), e -> freskatuIsilean()));
            autoRefreshTimeline.setCycleCount(Animation.INDEFINITE);
            autoRefreshTimeline.play();
        }
    }

    @Override
    public void garbitu() {
        if (autoRefreshTimeline != null) {
            autoRefreshTimeline.stop();
        }
        if (session != null) {
            session.ezarriTxatPantailaAktibo(false, null);
        }
        tcpClient = null;
        tcpConnected = false;
    }

    private void konektatuTcpSocketa() {
        if (!saioaAktiboDago()) {
            return;
        }
        String host = ebatziTxatOstalaria();
        session.hasiTxatPresentzia(host);
        TxatBezeroa client = session.lortuTcpBezeroa();
        if (client == null) {
            return;
        }
        this.tcpClient = client;

        MessageListener viewListener = new MessageListener() {
            @Override
            public void onAuthSuccess(Packet packet) {
                Platform.runLater(() -> {
                    tcpConnected = true;
                    RoomOption selected = hautatutakoGela();
                    chatStatusLabel.setText("TCP Konektatuta · " + selected.displayName());
                    chatStatusLabel.getStyleClass().setAll("status-ok");
                    client.requestHistory(selected.code());
                });
            }

            @Override
            public void onAuthError(String reason) {
                Platform.runLater(() -> {
                    tcpConnected = false;
                    ezarriMezua(chatMessage, "TCP txat errorea: " + reason, "status-warning");
                });
            }

            @Override
            public void onUserListUpdated(List<User> users) {
                Platform.runLater(() -> {
                    String myUsername = saioaAktiboDago() ? session.lortuErabiltzailea().erabiltzailea : "";
                    workerEntries.clear();
                    for (User u : users) {
                        if (u.getId() == null || u.getId().isBlank()) {
                            continue;
                        }
                        if (u.getId().equalsIgnoreCase(myUsername)) {
                            continue;
                        }
                        String name = (u.getDisplayName() != null && !u.getDisplayName().isBlank())
                                ? u.getDisplayName() : u.getId();
                        workerEntries.add(new WorkerEntry(u.getId(), name, u.getRole(), u.isOnline()));
                    }
                    workerEntries.sort(Comparator.comparing(WorkerEntry::online).reversed()
                            .thenComparing(WorkerEntry::displayName, String.CASE_INSENSITIVE_ORDER));
                    berreraikiGelaHautatzailea(hautatutakoGela().code());
                });
            }

            @Override
            public void onHistoryReceived(String roomId, List<ChatMessage> history) {
                Platform.runLater(() -> {
                    if (roomId == null) {
                        return;
                    }
                    List<TxatMezua> converted = new ArrayList<>(history.size());
                    for (ChatMessage cm : history) {
                        converted.add(txatMezuaBihurtu(cm));
                    }
                    tcpRoomCache.put(roomId, converted);
                    RoomOption selected = hautatutakoGela();
                    if (roomId.equalsIgnoreCase(selected.code())) {
                        messages.setAll(converted);
                        if (!messages.isEmpty()) {
                            messagesList.scrollTo(messages.size() - 1);
                        }
                        chatStatusLabel.setText("TCP Konektatuta · " + selected.displayName());
                        chatStatusLabel.getStyleClass().setAll("status-ok");
                        ezarriMezua(chatMessage, converted.size() + " mezu '" + selected.displayName() + "' gelan.", "status-ok");
                    }
                });
            }

            @Override
            public void onMessageReceived(ChatMessage message) {
                Platform.runLater(() -> {
                    if (message == null || message.getRoomId() == null) {
                        return;
                    }
                    TxatMezua dto = txatMezuaBihurtu(message);
                    List<TxatMezua> roomList = tcpRoomCache.computeIfAbsent(message.getRoomId(), k -> new ArrayList<>());
                    roomList.add(dto);
                    RoomOption selected = hautatutakoGela();
                    if (message.getRoomId().equalsIgnoreCase(selected.code())) {
                        messages.add(dto);
                        messagesList.scrollTo(messages.size() - 1);
                    }
                });
            }

            @Override
            public void onDisconnected(String reason) {
                Platform.runLater(() -> {
                    tcpConnected = false;
                });
            }
        };

        session.ezarriTxatPantailaAktibo(true, viewListener);
        if (session.daTcpKonektatuta()) {
            tcpConnected = true;
            List<User> cachedUsers = session.lortuAzkenErabiltzaileak();
            if (!cachedUsers.isEmpty()) {
                viewListener.onUserListUpdated(cachedUsers);
            }
            RoomOption selected = hautatutakoGela();
            chatStatusLabel.setText("TCP Konektatuta · " + selected.displayName());
            chatStatusLabel.getStyleClass().setAll("status-ok");
            client.requestHistory(selected.code());
        }
    }

    private void kargatuLangileakFallback() {
        EkintzaAsinkronoak.exekutatu(() -> apiClient.lortuZerrenda("/langileak", KudeatzaileErabiltzailea.class),
                list -> {
                    if (!workerEntries.isEmpty() || list == null) {
                        return;
                    }
                    String myUsername = saioaAktiboDago() ? session.lortuErabiltzailea().erabiltzailea : "";
                    for (KudeatzaileErabiltzailea l : list) {
                        if (!l.aktibo || l.erabiltzailea == null || l.erabiltzailea.isBlank()) {
                            continue;
                        }
                        if (l.erabiltzailea.equalsIgnoreCase(myUsername)) {
                            continue;
                        }
                        workerEntries.add(new WorkerEntry(l.erabiltzailea, l.bistaratzekoIzena(), l.rola, false));
                    }
                    workerEntries.sort(Comparator.comparing(WorkerEntry::displayName, String.CASE_INSENSITIVE_ORDER));
                    berreraikiGelaHautatzailea(hautatutakoGela().code());
                },
                err -> {
                });
    }

    private void berreraikiGelaHautatzailea(String preferredCode) {
        rebuildingCombo = true;
        try {
            List<RoomOption> options = new ArrayList<>();
            for (Department dept : Department.allowedFor1T("admin", "sistemak_it")) {
                options.add(new RoomOption(dept.getCode(), "# " + dept.getDisplayName(), false, null));
            }
            String myUsername = saioaAktiboDago() && session.lortuErabiltzailea().erabiltzailea != null
                    ? session.lortuErabiltzailea().erabiltzailea : "";
            for (WorkerEntry w : workerEntries) {
                String dmRoom = ChatRoom.buildPrivateRoomId(myUsername, w.username());
                String dot = w.online() ? "● " : "○ ";
                String roleSuffix = (w.role() == null || w.role().isBlank()) ? "" : " (" + w.role() + ")";
                options.add(new RoomOption(dmRoom, dot + w.displayName() + roleSuffix, true, w.username()));
            }
            roomCombo.setItems(FXCollections.observableArrayList(options));
            RoomOption match = options.stream()
                    .filter(o -> Objects.equals(o.code(), preferredCode))
                    .findFirst()
                    .orElse(options.isEmpty() ? null : options.get(0));
            if (match != null) {
                roomCombo.getSelectionModel().select(match);
            }
        } finally {
            rebuildingCombo = false;
        }
    }

    private void erakutsiCacheTcpMezuak(RoomOption room) {
        List<TxatMezua> cached = tcpRoomCache.getOrDefault(room.code(), List.of());
        messages.setAll(cached);
        if (!messages.isEmpty()) {
            messagesList.scrollTo(messages.size() - 1);
        }
    }

    private RoomOption hautatutakoGela() {
        RoomOption val = roomCombo.getValue();
        return val != null ? val : new RoomOption("OROKORRA", "# Talde Orokorra", false, null);
    }

    private static TxatMezua txatMezuaBihurtu(ChatMessage cm) {
        TxatMezua m = new TxatMezua();
        m.erabiltzailea = cm.getSenderId();
        m.langileIzena = cm.getSenderName();
        m.rola = cm.getSenderRole();
        m.gela = cm.getRoomId();
        m.testua = cm.getContent();
        m.sortzeData = cm.getTimestamp();
        return m;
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

    @FXML
    @Override
    public void freskatu() {
        RoomOption selected = hautatutakoGela();
        if (tcpConnected && tcpClient != null) {
            ezarriMezua(chatMessage, "Mezuak sinkronizatzen...", null);
            tcpClient.requestHistory(selected.code());
            return;
        }
        if (!apiPrestDago()) {
            return;
        }
        ezarriMezua(chatMessage, "Mezuak kargatzen...", null);
        kargatuMezuak(false);
    }

    private void freskatuIsilean() {
        if (tcpConnected) {
            return;
        }
        if (!apiPrestDago() || loading) {
            return;
        }
        kargatuMezuak(true);
    }

    private void kargatuMezuak(boolean silent) {
        if (loading) {
            return;
        }
        RoomOption selected = hautatutakoGela();
        if (selected.isPrivate()) {
            return;
        }
        loading = true;
        String roomCode = selected.code();
        String roomLabel = selected.displayName();
        Integer userId = saioaAktiboDago() ? session.lortuErabiltzailea().id : null;

        EkintzaAsinkronoak.exekutatu(() -> {
                    TxatEgoera egoera = userId != null ? apiClient.lortuTxatEgoera(userId) : null;
                    if (egoera != null && !egoera.baimenduta) {
                        return new ChatLoadResult(false, List.of(), "Txata desaktibatuta daukazu.");
                    }
                    List<TxatMezua> list = apiClient.lortuTxatMezuak(roomCode, userId);
                    return new ChatLoadResult(true, list, null);
                },
                result -> {
                    loading = false;
                    chatAllowed = result.allowed();
                    eguneratuSarreraEgoera();
                    if (!result.allowed()) {
                        messages.clear();
                        chatStatusLabel.setText("Txata DESAKTIBATUTA");
                        chatStatusLabel.getStyleClass().setAll("status-error");
                        ezarriMezua(chatMessage, result.reason(), "status-error");
                        return;
                    }
                    if (tcpConnected) {
                        return;
                    }
                    boolean changed = messages.size() != result.messages().size()
                            || (!messages.isEmpty() && !result.messages().isEmpty()
                            && messages.get(messages.size() - 1).id != result.messages().get(result.messages().size() - 1).id);
                    if (changed || !silent) {
                        messages.setAll(result.messages());
                        if (!messages.isEmpty()) {
                            messagesList.scrollTo(messages.size() - 1);
                        }
                    }
                    chatStatusLabel.setText("Txata AKTIBATUTA · " + roomLabel);
                    chatStatusLabel.getStyleClass().setAll("status-ok");
                    if (!silent) {
                        ezarriMezua(chatMessage, result.messages().size() + " mezu '" + roomLabel + "' gelan.", "status-ok");
                    }
                },
                error -> {
                    loading = false;
                    if (!tcpConnected) {
                        chatStatusLabel.setText("Konexio errorea");
                        chatStatusLabel.getStyleClass().setAll("status-error");
                        ezarriMezua(chatMessage, "Ezin izan dira mezuak kargatu: " + error.getMessage(), "status-error");
                    }
                });
    }

    @FXML
    private void bidaliMezua() {
        if (!saioaAktiboDago()) {
            return;
        }
        if (!chatAllowed) {
            ezarriMezua(chatMessage, "Txata desaktibatuta daukazu eta ezin duzu mezurik bidali.", "status-error");
            return;
        }
        String text = messageField.getText() == null ? "" : messageField.getText().trim();
        if (text.isBlank()) {
            ezarriMezua(chatMessage, "Idatzi mezu bat bidali aurretik.", "status-warning");
            return;
        }

        RoomOption selected = hautatutakoGela();
        if (tcpConnected && tcpClient != null) {
            if (selected.isPrivate() && selected.peerUserId() != null) {
                tcpClient.sendPrivateMessage(selected.peerUserId(), text);
            } else {
                tcpClient.sendGroupMessage(selected.code(), text);
            }
            messageField.clear();
            ezarriMezua(chatMessage, "Mezua denbora errealean bidali da (TCP :5555).", "status-ok");
            return;
        }

        if (!apiPrestDago()) {
            ezarriMezua(chatMessage, "Ez dago konexiorik TCP edo REST zerbitzariarekin.", "status-error");
            return;
        }
        if (selected.isPrivate()) {
            ezarriMezua(chatMessage, "1-1 txat pribatuetarako TCP :5555 zerbitzariarekin konektatuta egon behar da.", "status-warning");
            return;
        }

        String room = selected.code();
        int userId = session.lortuErabiltzailea().id;
        sendButton.setDisable(true);
        ezarriMezua(chatMessage, "Mezua bidaltzen...", null);

        EkintzaAsinkronoak.exekutatu(() -> {
                    apiClient.bidaliTxatMezua(userId, room, text);
                    return null;
                },
                ignored -> {
                    messageField.clear();
                    sendButton.setDisable(false);
                    ezarriMezua(chatMessage, "Mezua bidali da.", "status-ok");
                    kargatuMezuak(false);
                },
                error -> {
                    sendButton.setDisable(false);
                    ezarriMezua(chatMessage, "Ezin izan da mezua bidali: " + error.getMessage(), "status-error");
                });
    }

    @FXML
    private void irekiSocketTxata() {
        String user = (session != null && session.lortuErabiltzailea() != null) ? session.lortuErabiltzailea().erabiltzailea : null;
        String pin = session != null ? session.lortuPina() : null;
        TxatEmbed.openChatWindow(ebatziTxatOstalaria(), 5555, user, pin);
    }

    private void eguneratuSarreraEgoera() {
        boolean disabled = !chatAllowed || !saioaAktiboDago();
        messageField.setDisable(disabled);
        sendButton.setDisable(disabled);
    }

    private record RoomOption(String code, String displayName, boolean isPrivate, String peerUserId) {
    }

    private record WorkerEntry(String username, String displayName, String role, boolean online) {
    }

    private record ChatLoadResult(boolean allowed, List<TxatMezua> messages, String reason) {
    }
}

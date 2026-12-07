package java_fx.txataplikazioa.controller;

import java_fx.txataplikazioa.client.MessageListener;
import java_fx.txataplikazioa.client.TxatBezeroa;
import java_fx.txataplikazioa.model.AppMode;
import java_fx.txataplikazioa.model.ChatMessage;
import java_fx.txataplikazioa.model.ChatRoom;
import java_fx.txataplikazioa.model.Department;
import java_fx.txataplikazioa.model.User;
import java_fx.txataplikazioa.protocol.Packet;
import java_fx.txataplikazioa.util.AvatarUtil;
import java_fx.txataplikazioa.util.SceneManager;
import java_fx.txataplikazioa.util.ValidationUtil;
import javafx.animation.PauseTransition;
import javafx.application.Platform;
import javafx.event.ActionEvent;
import javafx.fxml.FXML;
import javafx.fxml.FXMLLoader;
import javafx.scene.Node;
import javafx.scene.control.Button;
import javafx.scene.control.Label;
import javafx.scene.control.ScrollPane;
import javafx.scene.control.TextField;
import javafx.scene.control.TextInputDialog;
import javafx.scene.control.Tooltip;
import javafx.scene.layout.BorderPane;
import javafx.scene.layout.HBox;
import javafx.scene.layout.StackPane;
import javafx.scene.layout.VBox;
import javafx.scene.paint.Color;
import javafx.scene.shape.SVGPath;
import javafx.scene.shape.StrokeLineCap;
import javafx.scene.shape.StrokeLineJoin;
import javafx.util.Duration;
import org.kordamp.ikonli.fontawesome5.FontAwesomeSolid;
import org.kordamp.ikonli.javafx.FontIcon;

import java.io.IOException;
import java.net.URL;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;

/**
 * Txat leiho nagusiaren kontroladorea (1T Jatetxea eta Bertsio Irekia partekatzen dituena).
 * Sareko gertaera guztiak `Platform.runLater(...)` bidez kudeatzen dira JavaFX UI haria babesteko.
 */
public class ChatMainController implements MessageListener {
    @FXML
    private BorderPane rootPane;
    @FXML
    private Label modeBadgeLabel;
    @FXML
    private Label appTitleLabel;
    @FXML
    private Label serverEndpointLabel;
    @FXML
    private Label connectionStatusLabel;
    @FXML
    private Button themeToggleButton;
    @FXML
    private Button logoutButton;

    @FXML
    private StackPane myAvatarCircle;
    @FXML
    private Label myAvatarInitials;
    @FXML
    private Label myNameLabel;
    @FXML
    private Label myRoleLabel;
    @FXML
    private TextField searchField;
    @FXML
    private Button newPhoneChatButton;
    @FXML
    private Label groupsHeaderLabel;
    @FXML
    private VBox groupRoomsContainer;
    @FXML
    private Label privateHeaderLabel;
    @FXML
    private VBox privateRoomsContainer;

    @FXML
    private StackPane activeRoomAvatar;
    @FXML
    private Label activeRoomInitials;
    @FXML
    private Label activeRoomTitleLabel;
    @FXML
    private Label activeRoomSubtitleLabel;
    @FXML
    private Label onlineCountLabel;

    @FXML
    private ScrollPane messagesScrollPane;
    @FXML
    private VBox messagesContainer;
    @FXML
    private Label typingIndicatorLabel;
    @FXML
    private HBox quickTemplatesBar;
    @FXML
    private TextField messageInputField;
    @FXML
    private Button sendButton;

    private SceneManager sceneManager;
    private TxatBezeroa client;
    private AppMode mode;
    private User currentUser;

    private final Map<String, ChatRoom> rooms = new LinkedHashMap<>();
    private final Map<String, List<ChatMessage>> roomMessages = new HashMap<>();
    private final Map<String, MessageBubbleController> renderedBubbles = new HashMap<>();

    private String activeRoomId;
    private boolean currentlyTyping;
    private PauseTransition typingStopTimer;
    private PauseTransition remoteTypingClearTimer;

    @FXML
    private void initialize() {
        SVGPath sendIcon = new SVGPath();
        sendIcon.setContent("M4.5 4.5 L19.5 12 L4.5 19.5 L7.5 12 Z M7.5 12 L12.5 12");
        sendIcon.setFill(Color.TRANSPARENT);
        sendIcon.setStroke(Color.WHITE);
        sendIcon.setStrokeWidth(2.1);
        sendIcon.setStrokeLineCap(StrokeLineCap.ROUND);
        sendIcon.setStrokeLineJoin(StrokeLineJoin.ROUND);
        sendButton.setGraphic(sendIcon);
        sendButton.setText("");
        sendButton.setMinWidth(44);
        sendButton.setPrefWidth(46);
        sendButton.setTooltip(new Tooltip("Bidali mezua"));

        FontIcon exitIcon = new FontIcon(FontAwesomeSolid.SIGN_OUT_ALT);
        exitIcon.setIconSize(13);
        exitIcon.setStyle("-fx-icon-color: #dc2626;");
        logoutButton.setGraphic(exitIcon);

        searchField.textProperty().addListener((obs, oldVal, newVal) -> renderSidebar());

        typingStopTimer = new PauseTransition(Duration.seconds(1.8));
        typingStopTimer.setOnFinished(e -> stopLocalTyping());

        remoteTypingClearTimer = new PauseTransition(Duration.seconds(3.0));
        remoteTypingClearTimer.setOnFinished(e -> {
            typingIndicatorLabel.setVisible(false);
            typingIndicatorLabel.setManaged(false);
        });

        messageInputField.textProperty().addListener((obs, oldVal, newVal) -> handleTypingInput(newVal));
    }

    public void initializeSession(SceneManager sceneManager, TxatBezeroa client, Packet authOk) {
        this.sceneManager = sceneManager;
        this.client = client;
        this.mode = authOk.getMode();
        this.currentUser = authOk.getUser();

        client.setListener(this);

        configureModeHeader();
        configureProfileCard();
        refreshThemeButton();

        // Talde baimenduak sortu
        if (authOk.getAllowedRooms() != null) {
            for (String roomCode : authOk.getAllowedRooms()) {
                Department dept = Department.fromCode(roomCode);
                if (dept != null) {
                    ChatRoom room = new ChatRoom(
                            dept.getCode(),
                            "# " + dept.getDisplayName(),
                            dept.getDescription(),
                            ChatRoom.RoomType.GROUP,
                            null,
                            dept.getAccentColor()
                    );
                    rooms.put(room.getId(), room);
                }
            }
        }

        // Hasierako erabiltzaile-zerrenda prozesatu
        if (authOk.getUsers() != null) {
            mergeUsersIntoRooms(authOk.getUsers());
        }

        renderSidebar();

        // Lehen talde baimendua automatikoki ireki
        if (!rooms.isEmpty()) {
            String firstRoomId = rooms.keySet().iterator().next();
            selectRoom(firstRoomId);
        }
    }

    private void configureModeHeader() {
        serverEndpointLabel.setText("TCP Socket: " + client.getHost() + ":" + client.getPort());
        if (mode == AppMode.JATETXEA_1T) {
            modeBadgeLabel.setText("1T BARNE");
            appTitleLabel.setText("1T Jatetxea · Barne Txata");
            groupsHeaderLabel.setText("SAILAK ETA TALDEAK");
            privateHeaderLabel.setText("1-1 LANKIDEAK");
            newPhoneChatButton.setVisible(false);
            newPhoneChatButton.setManaged(false);
            quickTemplatesBar.setVisible(true);
            quickTemplatesBar.setManaged(true);
        } else {
            modeBadgeLabel.setText("IREKIA");
            modeBadgeLabel.getStyleClass().setAll("status-pill-online");
            appTitleLabel.setText("Txat Irekia · Sare Lokala");
            groupsHeaderLabel.setText("GELA IREKIA");
            privateHeaderLabel.setText("KONTAKTUAK (TELEFONOZ)");
            newPhoneChatButton.setVisible(true);
            newPhoneChatButton.setManaged(true);
            quickTemplatesBar.setVisible(false);
            quickTemplatesBar.setManaged(false);
            sendButton.getStyleClass().setAll("btn-success");
        }
    }

    private void configureProfileCard() {
        String color = currentUser.getAvatarColor() != null ? currentUser.getAvatarColor() : "#881337";
        myAvatarCircle.setStyle("-fx-background-color: " + color + ";");
        myAvatarInitials.setText(AvatarUtil.initials(currentUser.getDisplayName()));
        myNameLabel.setText(currentUser.getDisplayName());
        if (mode == AppMode.JATETXEA_1T) {
            myRoleLabel.setText(currentUser.getRole() + " · " + currentUser.getDepartment());
        } else {
            myRoleLabel.setText("Tel: " + currentUser.getPhone());
        }
    }

    private void mergeUsersIntoRooms(List<User> users) {
        long onlineCount = users.stream().filter(User::isOnline).count();
        onlineCountLabel.setText(onlineCount + " online");

        for (User u : users) {
            if (u.getId() == null || u.getId().equalsIgnoreCase(currentUser.getId())) {
                continue;
            }
            String dmRoomId = ChatRoom.buildPrivateRoomId(currentUser.getId(), u.getId());
            ChatRoom existing = rooms.get(dmRoomId);
            String subtitle = mode == AppMode.JATETXEA_1T
                    ? (u.getRole() + " · " + u.getDepartment())
                    : ("Tel: " + u.getPhone());
            if (existing == null) {
                ChatRoom dm = new ChatRoom(
                        dmRoomId,
                        u.getDisplayName(),
                        subtitle,
                        ChatRoom.RoomType.PRIVATE,
                        u.getId(),
                        u.getAvatarColor() != null ? u.getAvatarColor() : AvatarUtil.colorForKey(u.getId())
                );
                dm.setOnline(u.isOnline());
                rooms.put(dmRoomId, dm);
            } else {
                existing.setName(u.getDisplayName());
                existing.setSubtitle(subtitle);
                existing.setOnline(u.isOnline());
            }
        }
    }

    private void renderSidebar() {
        String query = searchField.getText() == null ? "" : searchField.getText().trim().toLowerCase();
        groupRoomsContainer.getChildren().clear();
        privateRoomsContainer.getChildren().clear();

        List<ChatRoom> privateList = new ArrayList<>();
        for (ChatRoom room : rooms.values()) {
            boolean matches = query.isEmpty()
                    || room.getName().toLowerCase().contains(query)
                    || (room.getSubtitle() != null && room.getSubtitle().toLowerCase().contains(query))
                    || (room.getPeerUserId() != null && room.getPeerUserId().toLowerCase().contains(query));
            if (!matches) {
                continue;
            }
            if (room.getType() == ChatRoom.RoomType.GROUP) {
                groupRoomsContainer.getChildren().add(createRoomListNode(room));
            } else {
                privateList.add(room);
            }
        }

        // 1-1 gelak ordenatu: online eta irakurri gabeak goian
        privateList.sort((a, b) -> {
            if (a.getUnreadCount() != b.getUnreadCount()) {
                return Integer.compare(b.getUnreadCount(), a.getUnreadCount());
            }
            if (a.isOnline() != b.isOnline()) {
                return Boolean.compare(b.isOnline(), a.isOnline());
            }
            return a.getName().compareToIgnoreCase(b.getName());
        });

        for (ChatRoom dm : privateList) {
            privateRoomsContainer.getChildren().add(createRoomListNode(dm));
        }
    }

    private Node createRoomListNode(ChatRoom room) {
        try {
            URL url = getClass().getResource("/java_fx/txataplikazioa/fxml/components/chat-list-item.fxml");
            FXMLLoader loader = new FXMLLoader(url);
            Node node = loader.load();
            ChatListItemController ctrl = loader.getController();
            ctrl.bind(room, room.getId().equals(activeRoomId), () -> selectRoom(room.getId()));
            return node;
        } catch (IOException ex) {
            Label fallback = new Label(room.getName());
            fallback.setOnMouseClicked(e -> selectRoom(room.getId()));
            return fallback;
        }
    }

    private void selectRoom(String roomId) {
        ChatRoom room = rooms.get(roomId);
        if (room == null) {
            return;
        }
        stopLocalTyping();
        activeRoomId = roomId;
        room.setUnreadCount(0);

        // Goiburua eguneratu
        String color = room.getAccentColor() != null ? room.getAccentColor() : "#881337";
        activeRoomAvatar.setStyle("-fx-background-color: " + color + ";");
        activeRoomInitials.setText(room.getType() == ChatRoom.RoomType.GROUP ? "#" : AvatarUtil.initials(room.getName()));
        activeRoomTitleLabel.setText(room.getName());
        if (room.getType() == ChatRoom.RoomType.PRIVATE) {
            activeRoomSubtitleLabel.setText((room.isOnline() ? "● Linean" : "○ Deskonektatuta") + " · " + room.getSubtitle());
        } else {
            activeRoomSubtitleLabel.setText(room.getSubtitle());
        }

        typingIndicatorLabel.setVisible(false);
        typingIndicatorLabel.setManaged(false);

        renderSidebar();
        renderMessagesForActiveRoom();

        // Zerbitzariari historiala eskatu
        client.requestHistory(roomId);
        messageInputField.requestFocus();
    }

    private void renderMessagesForActiveRoom() {
        messagesContainer.getChildren().clear();
        renderedBubbles.clear();

        List<ChatMessage> list = roomMessages.getOrDefault(activeRoomId, List.of());
        for (ChatMessage msg : list) {
            appendBubbleNode(msg);
        }
        scrollToBottom();
    }

    private void appendBubbleNode(ChatMessage msg) {
        try {
            URL url = getClass().getResource("/java_fx/txataplikazioa/fxml/components/message-bubble.fxml");
            FXMLLoader loader = new FXMLLoader(url);
            Node node = loader.load();
            MessageBubbleController ctrl = loader.getController();
            boolean mine = msg.getSenderId() != null && msg.getSenderId().equalsIgnoreCase(currentUser.getId());
            ChatRoom active = rooms.get(activeRoomId);
            boolean showHeader = !mine && (active == null || active.getType() == ChatRoom.RoomType.GROUP);
            ctrl.bind(msg, mine, showHeader);
            if (msg.getMessageId() != null) {
                renderedBubbles.put(msg.getMessageId(), ctrl);
            }
            messagesContainer.getChildren().add(node);
        } catch (IOException ex) {
            messagesContainer.getChildren().add(new Label(msg.getSenderName() + ": " + msg.getContent()));
        }
    }

    private void scrollToBottom() {
        Platform.runLater(() -> {
            messagesScrollPane.layout();
            messagesScrollPane.setVvalue(1.0);
        });
    }

    @FXML
    private void onSendMessage() {
        if (activeRoomId == null || !client.isConnected()) {
            return;
        }
        String text = messageInputField.getText();
        if (text == null || text.isBlank()) {
            return;
        }
        String clean = text.trim();
        ChatRoom room = rooms.get(activeRoomId);
        if (room == null) {
            return;
        }

        stopLocalTyping();
        if (room.getType() == ChatRoom.RoomType.GROUP) {
            client.sendGroupMessage(room.getId(), clean);
        } else {
            client.sendPrivateMessage(room.getPeerUserId(), clean);
        }
        messageInputField.clear();
    }

    @FXML
    private void onQuickTemplate(ActionEvent event) {
        if (event.getSource() instanceof Button btn) {
            String current = messageInputField.getText();
            if (current == null || current.isBlank()) {
                messageInputField.setText(btn.getText());
            } else {
                messageInputField.setText(current.trim() + " " + btn.getText());
            }
            messageInputField.requestFocus();
            messageInputField.positionCaret(messageInputField.getText().length());
        }
    }

    @FXML
    private void onNewPhoneChat() {
        TextInputDialog dialog = new TextInputDialog();
        dialog.setTitle("Txat Pribatu Berria");
        dialog.setHeaderText("Hasi 1-1 elkarrizketa telefono zenbaki batekin");
        dialog.setContentText("Telefono zenbakia:");
        Optional<String> result = dialog.showAndWait();
        result.ifPresent(raw -> {
            if (!ValidationUtil.isValidPhone(raw)) {
                return;
            }
            String targetPhone = ValidationUtil.normalizePhone(raw);
            if (targetPhone.equalsIgnoreCase(currentUser.getId())) {
                return;
            }
            String dmRoomId = ChatRoom.buildPrivateRoomId(currentUser.getId(), targetPhone);
            rooms.computeIfAbsent(dmRoomId, id -> new ChatRoom(
                    dmRoomId,
                    targetPhone,
                    "Tel: " + targetPhone,
                    ChatRoom.RoomType.PRIVATE,
                    targetPhone,
                    AvatarUtil.colorForKey(targetPhone)
            ));
            selectRoom(dmRoomId);
        });
    }

    @FXML
    private void onToggleTheme() {
        sceneManager.toggleTheme();
        refreshThemeButton();
    }

    @FXML
    private void onLogout() {
        sceneManager.showModeSelect();
    }

    private void refreshThemeButton() {
        boolean dark = sceneManager.isDarkMode();
        themeToggleButton.setText(dark ? "Gai Argia (1T)" : "Gai Iluna");
        FontIcon icon = new FontIcon(dark ? FontAwesomeSolid.SUN : FontAwesomeSolid.MOON);
        icon.setIconSize(13);
        icon.setStyle("-fx-icon-color: " + (dark ? "#f8fafc" : "#1e293b") + ";");
        themeToggleButton.setGraphic(icon);
    }

    private void handleTypingInput(String text) {
        if (activeRoomId == null || client == null || !client.isConnected()) {
            return;
        }
        ChatRoom room = rooms.get(activeRoomId);
        if (room == null) {
            return;
        }
        if (text != null && !text.isBlank()) {
            if (!currentlyTyping) {
                currentlyTyping = true;
                client.sendTyping(room.getId(), room.getPeerUserId(), true);
            }
            typingStopTimer.playFromStart();
        } else {
            stopLocalTyping();
        }
    }

    private void stopLocalTyping() {
        typingStopTimer.stop();
        if (currentlyTyping && activeRoomId != null && client != null && client.isConnected()) {
            ChatRoom room = rooms.get(activeRoomId);
            if (room != null) {
                client.sendTyping(room.getId(), room.getPeerUserId(), false);
            }
        }
        currentlyTyping = false;
    }

    // ==================== MessageListener (Sareko haritik -> Platform.runLater) ====================

    @Override
    public void onMessageReceived(ChatMessage message) {
        Platform.runLater(() -> {
            String roomId = message.getRoomId();
            if (roomId == null) {
                return;
            }

            // 1-1 mezu berri bat badator eta gela oraindik ez badago zerrendan, sortu
            if (message.isPrivateMessage() && !rooms.containsKey(roomId)) {
                boolean mine = message.getSenderId().equalsIgnoreCase(currentUser.getId());
                String peerId = mine ? message.getTargetId() : message.getSenderId();
                String peerName = mine ? peerId : (message.getSenderName() != null ? message.getSenderName() : peerId);
                rooms.put(roomId, new ChatRoom(
                        roomId,
                        peerName,
                        message.getSenderRole() != null ? message.getSenderRole() : "Pribatua",
                        ChatRoom.RoomType.PRIVATE,
                        peerId,
                        AvatarUtil.colorForKey(peerId)
                ));
            }

            List<ChatMessage> list = roomMessages.computeIfAbsent(roomId, k -> new ArrayList<>());
            boolean duplicate = list.stream().anyMatch(m ->
                    m.getMessageId() != null && m.getMessageId().equals(message.getMessageId()));
            if (!duplicate) {
                list.add(message);
            }

            ChatRoom room = rooms.get(roomId);
            if (room != null) {
                room.setLastMessage(message.getContent());
                room.setLastTime(message.getShortTime());
                if (!roomId.equals(activeRoomId)) {
                    room.incrementUnread();
                }
            }

            if (roomId.equals(activeRoomId) && !duplicate) {
                appendBubbleNode(message);
                scrollToBottom();
                boolean mine = message.getSenderId() != null && message.getSenderId().equalsIgnoreCase(currentUser.getId());
                if (!mine && message.getMessageId() != null) {
                    client.sendReadReceipt(roomId, message.getMessageId(), message.getSenderId());
                }
            }

            renderSidebar();
        });
    }

    @Override
    public void onUserListUpdated(List<User> users) {
        Platform.runLater(() -> {
            mergeUsersIntoRooms(users);
            renderSidebar();
            if (activeRoomId != null) {
                ChatRoom active = rooms.get(activeRoomId);
                if (active != null && active.getType() == ChatRoom.RoomType.PRIVATE) {
                    activeRoomSubtitleLabel.setText((active.isOnline() ? "● Linean" : "○ Deskonektatuta") + " · " + active.getSubtitle());
                }
            }
        });
    }

    @Override
    public void onHistoryReceived(String roomId, List<ChatMessage> history) {
        Platform.runLater(() -> {
            if (roomId == null) {
                return;
            }
            List<ChatMessage> list = new ArrayList<>(history);
            roomMessages.put(roomId, list);
            ChatRoom room = rooms.get(roomId);
            if (room != null && !list.isEmpty()) {
                ChatMessage last = list.get(list.size() - 1);
                room.setLastMessage(last.getContent());
                room.setLastTime(last.getShortTime());
            }
            if (roomId.equals(activeRoomId)) {
                renderMessagesForActiveRoom();
            }
            renderSidebar();
        });
    }

    @Override
    public void onTypingReceived(String roomId, String senderId, String senderName, boolean typing) {
        Platform.runLater(() -> {
            if (roomId == null || !roomId.equals(activeRoomId)) {
                return;
            }
            if (typing) {
                typingIndicatorLabel.setText((senderName != null ? senderName : senderId) + " idazten ari da...");
                typingIndicatorLabel.setVisible(true);
                typingIndicatorLabel.setManaged(true);
                remoteTypingClearTimer.playFromStart();
            } else {
                typingIndicatorLabel.setVisible(false);
                typingIndicatorLabel.setManaged(false);
                remoteTypingClearTimer.stop();
            }
        });
    }

    @Override
    public void onReadReceiptReceived(String roomId, String messageId, String readerId) {
        Platform.runLater(() -> {
            if (messageId == null) {
                return;
            }
            MessageBubbleController ctrl = renderedBubbles.get(messageId);
            if (ctrl != null) {
                ctrl.updateDeliveryStatus(ChatMessage.DeliveryStatus.READ);
            }
            List<ChatMessage> list = roomMessages.get(roomId);
            if (list != null) {
                for (ChatMessage m : list) {
                    if (messageId.equals(m.getMessageId())) {
                        m.setStatus(ChatMessage.DeliveryStatus.READ);
                    }
                }
            }
        });
    }

    @Override
    public void onSystemNotice(String roomId, String notice) {
        Platform.runLater(() -> {
            if (notice == null || notice.isBlank()) {
                return;
            }
            String targetRoom = (roomId != null && rooms.containsKey(roomId)) ? roomId : activeRoomId;
            if (targetRoom == null) {
                return;
            }
            ChatMessage sys = new ChatMessage();
            sys.setRoomId(targetRoom);
            sys.setContent(notice);
            sys.setSystemMessage(true);

            roomMessages.computeIfAbsent(targetRoom, k -> new ArrayList<>()).add(sys);
            if (targetRoom.equals(activeRoomId)) {
                appendBubbleNode(sys);
                scrollToBottom();
            }
        });
    }

    @Override
    public void onDisconnected(String reason) {
        Platform.runLater(() -> {
            connectionStatusLabel.getStyleClass().removeAll("status-pill-online", "status-pill-offline");
            connectionStatusLabel.getStyleClass().add("status-pill-offline");
            connectionStatusLabel.setText("● Deskonektatuta");
            sendButton.setDisable(true);
            messageInputField.setDisable(true);
            onSystemNotice(activeRoomId, reason);
        });
    }
}

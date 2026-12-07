package eus.goierri.jatetxea.admin;

import eus.goierri.jatetxea.admin.model.KudeatzaileErabiltzailea;
import java_fx.txataplikazioa.client.MessageListener;
import java_fx.txataplikazioa.client.TxatBezeroa;
import java_fx.txataplikazioa.model.ChatMessage;
import java_fx.txataplikazioa.model.User;
import java_fx.txataplikazioa.protocol.Packet;
import javafx.application.Platform;
import javafx.beans.property.BooleanProperty;
import javafx.beans.property.IntegerProperty;
import javafx.beans.property.SimpleBooleanProperty;
import javafx.beans.property.SimpleIntegerProperty;
import javafx.beans.property.SimpleStringProperty;
import javafx.beans.property.StringProperty;

import java.util.List;

public final class KudeatzaileSaioa {
    private final KudeatzaileErabiltzailea user;
    private final String pinOrPassword;
    private final BooleanProperty configurationWritable = new SimpleBooleanProperty(false);
    private final StringProperty serviceStatusText = new SimpleStringProperty("Zerbitzu-egoera egiaztatzen...");
    private final IntegerProperty unreadChatCount = new SimpleIntegerProperty(0);

    private TxatBezeroa tcpClient;
    private volatile boolean tcpConnected;
    private volatile boolean chatScreenActive;
    private volatile MessageListener chatViewListener;
    private volatile List<User> latestUsers = List.of();

    public KudeatzaileSaioa(KudeatzaileErabiltzailea user) {
        this(user, null);
    }

    public KudeatzaileSaioa(KudeatzaileErabiltzailea user, String pinOrPassword) {
        this.user = user;
        this.pinOrPassword = pinOrPassword;
    }

    public KudeatzaileErabiltzailea getUser() {
        return user;
    }

    public String getPinOrPassword() {
        return pinOrPassword;
    }

    public BooleanProperty configurationWritableProperty() {
        return configurationWritable;
    }

    public boolean isConfigurationWritable() {
        return configurationWritable.get();
    }

    public void setServiceState(boolean writable, String message) {
        configurationWritable.set(writable);
        serviceStatusText.set(message);
    }

    public StringProperty serviceStatusTextProperty() {
        return serviceStatusText;
    }

    public IntegerProperty unreadChatCountProperty() {
        return unreadChatCount;
    }

    public TxatBezeroa getTcpClient() {
        return tcpClient;
    }

    public boolean isTcpConnected() {
        return tcpConnected;
    }

    public List<User> getLatestUsers() {
        return latestUsers;
    }

    public void setChatScreenActive(boolean active, MessageListener listener) {
        this.chatScreenActive = active;
        this.chatViewListener = listener;
        if (active) {
            Runnable reset = () -> unreadChatCount.set(0);
            if (Platform.isFxApplicationThread()) {
                reset.run();
            } else {
                Platform.runLater(reset);
            }
        }
    }

    public void startChatPresence(String host) {
        if (tcpClient != null || user == null || user.erabiltzailea == null || user.erabiltzailea.isBlank()) {
            return;
        }
        String pin = (pinOrPassword == null || pinOrPassword.isBlank()) ? "admin" : pinOrPassword;
        TxatBezeroa client = new TxatBezeroa();
        client.setListener(new MessageListener() {
            @Override
            public void onAuthSuccess(Packet packet) {
                tcpConnected = true;
                MessageListener delegate = chatViewListener;
                if (delegate != null) {
                    delegate.onAuthSuccess(packet);
                }
            }

            @Override
            public void onAuthError(String reason) {
                tcpConnected = false;
                MessageListener delegate = chatViewListener;
                if (delegate != null) {
                    delegate.onAuthError(reason);
                }
            }

            @Override
            public void onUserListUpdated(List<User> users) {
                latestUsers = users != null ? List.copyOf(users) : List.of();
                MessageListener delegate = chatViewListener;
                if (delegate != null) {
                    delegate.onUserListUpdated(users);
                }
            }

            @Override
            public void onHistoryReceived(String roomId, List<ChatMessage> history) {
                MessageListener delegate = chatViewListener;
                if (delegate != null) {
                    delegate.onHistoryReceived(roomId, history);
                }
            }

            @Override
            public void onMessageReceived(ChatMessage message) {
                if (!chatScreenActive && message != null && message.getSenderId() != null
                        && !message.getSenderId().equalsIgnoreCase(user.erabiltzailea)) {
                    Platform.runLater(() -> unreadChatCount.set(unreadChatCount.get() + 1));
                }
                MessageListener delegate = chatViewListener;
                if (delegate != null) {
                    delegate.onMessageReceived(message);
                }
            }

            @Override
            public void onSystemNotice(String roomId, String notice) {
                MessageListener delegate = chatViewListener;
                if (delegate != null) {
                    delegate.onSystemNotice(roomId, notice);
                }
            }

            @Override
            public void onError(String error) {
                MessageListener delegate = chatViewListener;
                if (delegate != null) {
                    delegate.onError(error);
                }
            }

            @Override
            public void onDisconnected(String reason) {
                tcpConnected = false;
                MessageListener delegate = chatViewListener;
                if (delegate != null) {
                    delegate.onDisconnected(reason);
                }
            }
        });
        this.tcpClient = client;
        Thread t = new Thread(() -> {
            try {
                client.connect(host, 5555);
                client.authenticate1T(user.erabiltzailea, pin);
            } catch (Exception ignored) {
                tcpConnected = false;
            }
        }, "admin-chat-presence");
        t.setDaemon(true);
        t.start();
    }

    public void stopChatPresence() {
        chatViewListener = null;
        chatScreenActive = false;
        tcpConnected = false;
        if (tcpClient != null) {
            tcpClient.disconnect();
            tcpClient = null;
        }
    }
}

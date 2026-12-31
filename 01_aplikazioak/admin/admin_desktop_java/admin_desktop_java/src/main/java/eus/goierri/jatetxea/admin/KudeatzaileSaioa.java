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

    /**
     * Autentifikatutako kudeatzailearen saioa sortzen du, erabiltzailea eta PINa gordez
     * (ondoren barne txateko TCP zerbitzarian autentifikatzeko erabiliko dena).
     */
    public KudeatzaileSaioa(KudeatzaileErabiltzailea user, String pinOrPassword) {
        this.user = user;
        this.pinOrPassword = pinOrPassword;
    }

    public KudeatzaileErabiltzailea lortuErabiltzailea() {
        return user;
    }

    public String lortuPina() {
        return pinOrPassword;
    }

    public BooleanProperty konfigurazioaAldagarriaPropietatea() {
        return configurationWritable;
    }

    public boolean daKonfigurazioaAldagarria() {
        return configurationWritable.get();
    }

    public void ezarriZerbitzuEgoera(boolean aldagarria, String mezua) {
        configurationWritable.set(aldagarria);
        serviceStatusText.set(mezua);
    }

    public StringProperty zerbitzuEgoeraTestuaPropietatea() {
        return serviceStatusText;
    }

    public IntegerProperty irakurriGabekoTxatKopuruaPropietatea() {
        return unreadChatCount;
    }

    public TxatBezeroa lortuTcpBezeroa() {
        return tcpClient;
    }

    public boolean daTcpKonektatuta() {
        return tcpConnected;
    }

    public List<User> lortuAzkenErabiltzaileak() {
        return latestUsers;
    }

    public void ezarriTxatPantailaAktibo(boolean aktibo, MessageListener entzulea) {
        this.chatScreenActive = aktibo;
        this.chatViewListener = entzulea;
        if (aktibo) {
            Runnable reset = () -> unreadChatCount.set(0);
            if (Platform.isFxApplicationThread()) {
                reset.run();
            } else {
                Platform.runLater(reset);
            }
        }
    }

    /**
     * Atzeko daemon hari batean TCP 5555 portuko barne txat zerbitzarira konektatzen da
     * eta saioa hasi duen langilearen kredentzialekin autentifikatzen du (authenticate1T).
     */
    public void hasiTxatPresentzia(String host) {
        if (user == null || user.erabiltzailea == null || user.erabiltzailea.isBlank()) {
            return;
        }
        if (pinOrPassword == null || pinOrPassword.isBlank()) {
            return;
        }
        if (tcpConnected || (tcpClient != null && tcpClient.isConnected())) {
            return;
        }
        if (tcpClient != null) {
            tcpClient.disconnect();
            tcpClient = null;
        }
        String pin = pinOrPassword;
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

    /**
     * Saioa ixtean barne txateko TCP konexioa itxi eta entzuleak garbitzen ditu.
     */
    public void geldituTxatPresentzia() {
        chatViewListener = null;
        chatScreenActive = false;
        tcpConnected = false;
        if (tcpClient != null) {
            tcpClient.disconnect();
            tcpClient = null;
        }
    }
}

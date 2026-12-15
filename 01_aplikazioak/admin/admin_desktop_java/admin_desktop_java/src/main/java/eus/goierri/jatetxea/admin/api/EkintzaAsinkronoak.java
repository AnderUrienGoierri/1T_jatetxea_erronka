package eus.goierri.jatetxea.admin.api;

import javafx.concurrent.Task;

import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.function.Consumer;

public final class EkintzaAsinkronoak {
    private static final ExecutorService EXECUTOR = Executors.newFixedThreadPool(4, runnable -> {
        Thread thread = new Thread(runnable, "jatetxea-api");
        thread.setDaemon(true);
        return thread;
    });

    private EkintzaAsinkronoak() {
    }

    /**
     * Sare- edo API-ekintza bat atzeko hari batean (JavaFX Task + 4 hariko daemon pool) exekutatzen du,
     * JavaFX UI haria blokeatu gabe, eta emaitza edo errorea UI harian itzultzen du.
     */
    public static <T> void exekutatu(HornitzaileEgiaztatua<T> ekintza, Consumer<T> arrakasta, Consumer<Throwable> errorea) {
        Task<T> task = new Task<>() {
            @Override
            protected T call() throws Exception {
                return ekintza.lortu();
            }
        };
        task.setOnSucceeded(event -> arrakasta.accept(task.getValue()));
        task.setOnFailed(event -> errorea.accept(task.getException()));
        EXECUTOR.execute(task);
    }

    @FunctionalInterface
    public interface HornitzaileEgiaztatua<T> {
        T lortu() throws Exception;
    }
}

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

package eus.goierri.jatetxea.admin.api;

import eus.goierri.jatetxea.admin.model.PlaterEskandalloa;
import org.junit.jupiter.api.Test;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.ServerSocket;
import java.net.Socket;
import java.nio.charset.StandardCharsets;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;
import java.util.concurrent.TimeUnit;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

class ApiClientHealthTest {
    @Test
    void apiEtaDatuBaseKonektatutaIdentifikatzenDitu() throws Exception {
        ApiBezeroa.ApiOsasuna osasuna = egiaztatuOsasuna(200,
                "{\"status\":\"Healthy\",\"database\":\"Connected\",\"engine\":\"MySQL\"}");

        assertTrue(osasuna.apiKonektatuta());
        assertTrue(osasuna.datuBaseaKonektatuta());
        assertEquals("API martxan · DB konektatuta", osasuna.mezua());
    }

    @Test
    void apiMartxanEtaDatuBaseaDeskonektatutaBereiztenDitu() throws Exception {
        ApiBezeroa.ApiOsasuna osasuna = egiaztatuOsasuna(503,
                "{\"status\":\"Unhealthy\",\"database\":\"Disconnected\","
                        + "\"exceptionType\":\"MySqlException\"}");

        assertTrue(osasuna.apiKonektatuta());
        assertFalse(osasuna.datuBaseaKonektatuta());
        assertEquals("API martxan · DB: MySqlException", osasuna.mezua());
    }

    @Test
    void datuBaseaDeskonektatutaErakustenDuSalbuespenikGabe() throws Exception {
        ApiBezeroa.ApiOsasuna osasuna = egiaztatuOsasuna(503,
                "{\"status\":\"Unhealthy\",\"database\":\"Disconnected\"}");

        assertTrue(osasuna.apiKonektatuta());
        assertFalse(osasuna.datuBaseaKonektatuta());
        assertEquals("API martxan · DB deskonektatuta", osasuna.mezua());
    }

    @Test
    void besteZerbitzuBatBaztertzenDu() throws Exception {
        ApiBezeroa.ApiOsasuna osasuna = egiaztatuOsasuna(200,
                "{\"status\":\"OK\",\"app\":\"Admin IT Zentrala\"}");

        assertFalse(osasuna.apiKonektatuta());
        assertFalse(osasuna.datuBaseaKonektatuta());
    }

    @Test
    void apiErantzunetikDatuTipatuaErauztenDu() throws Exception {
        String body = "{\"status\":\"success\",\"data\":{\"plateraId\":7,\"prezioa\":10.25}}";
        try (ServerSocket server = new ServerSocket(0);
             ExecutorService executor = Executors.newSingleThreadExecutor()) {
            Future<?> response = executor.submit(() -> erantzunBehin(server, 200, body));
            ApiBezeroa bezeroa = new ApiBezeroa("http://127.0.0.1:" + server.getLocalPort() + "/api/v1");

            PlaterEskandalloa errezeta = bezeroa.lortuDatua("/platerak/7/eskandalloa", PlaterEskandalloa.class);

            assertEquals(7, errezeta.plateraId);
            assertEquals(10.25, errezeta.prezioa);
            response.get(5, TimeUnit.SECONDS);
        }
    }

    @Test
    void ordezkoHelbideraAldatzenDaAutomatikoki() throws Exception {
        String body = "{\"status\":\"Healthy\",\"database\":\"Connected\",\"engine\":\"MySQL\"}";
        int closedPort;
        try (ServerSocket tmp = new ServerSocket(0)) {
            closedPort = tmp.getLocalPort();
        }
        try (ServerSocket server = new ServerSocket(0);
             ExecutorService executor = Executors.newSingleThreadExecutor()) {
            Future<?> response = executor.submit(() -> erantzunBehin(server, 200, body));
            String fallbackUrl = "http://127.0.0.1:" + server.getLocalPort() + "/api/v1";
            ApiBezeroa bezeroa = new ApiBezeroa(
                    "http://127.0.0.1:" + closedPort + "/api/v1",
                    java.util.List.of(fallbackUrl));

            ApiBezeroa.ApiOsasuna osasuna = bezeroa.egiaztatuOsasuna();

            assertTrue(osasuna.apiKonektatuta());
            assertTrue(osasuna.datuBaseaKonektatuta());
            assertEquals(fallbackUrl, bezeroa.lortuOinarriUrla());
            response.get(5, TimeUnit.SECONDS);
        }
    }

    private ApiBezeroa.ApiOsasuna egiaztatuOsasuna(int status, String body) throws Exception {
        try (ServerSocket server = new ServerSocket(0);
             ExecutorService executor = Executors.newSingleThreadExecutor()) {
            Future<?> response = executor.submit(() -> erantzunBehin(server, status, body));
            ApiBezeroa bezeroa = new ApiBezeroa("http://127.0.0.1:" + server.getLocalPort() + "/api/v1");
            ApiBezeroa.ApiOsasuna osasuna = bezeroa.egiaztatuOsasuna();
            response.get(5, TimeUnit.SECONDS);
            return osasuna;
        }
    }

    private void erantzunBehin(ServerSocket server, int status, String body) {
        try (Socket socket = server.accept();
             BufferedReader reader = new BufferedReader(
                     new InputStreamReader(socket.getInputStream(), StandardCharsets.US_ASCII))) {
            while (true) {
                String line = reader.readLine();
                if (line == null || line.isEmpty()) {
                    break;
                }
            }
            byte[] content = body.getBytes(StandardCharsets.UTF_8);
            OutputStream output = socket.getOutputStream();
            output.write(("HTTP/1.1 " + status + " Test\r\n"
                    + "Content-Type: application/json; charset=utf-8\r\n"
                    + "Content-Length: " + content.length + "\r\n"
                    + "Connection: close\r\n\r\n").getBytes(StandardCharsets.US_ASCII));
            output.write(content);
            output.flush();
        } catch (Exception ex) {
            throw new IllegalStateException(ex);
        }
    }
}

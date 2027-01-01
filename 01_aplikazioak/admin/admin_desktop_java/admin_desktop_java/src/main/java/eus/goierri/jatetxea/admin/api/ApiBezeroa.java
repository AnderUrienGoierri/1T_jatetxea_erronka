package eus.goierri.jatetxea.admin.api;

import com.google.gson.Gson;
import com.google.gson.JsonElement;
import com.google.gson.JsonObject;
import com.google.gson.JsonParser;
import com.google.gson.reflect.TypeToken;
import eus.goierri.jatetxea.admin.model.*;

import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.lang.reflect.Type;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Properties;
import java.util.Set;
import java.util.UUID;

public final class ApiBezeroa implements ApiKontratua {
    private static final String DEFAULT_PRIMARY_URL = "http://192.168.20.5:5050/api/v1";
    private static final List<String> DEFAULT_FALLBACK_URLS = List.of(
            "http://127.0.0.1:5051/api/v1",
            "http://127.0.0.1:5050/api/v1"
    );
    private static final long MAX_IMAGE_UPLOAD_BYTES = 5L * 1024L * 1024L;

    private volatile String baseUrl;
    private volatile String jwtToken;
    private final List<String> candidateUrls;
    private final HttpClient httpClient;
    private final HttpClient probeClient;
    private final Gson gson = new Gson();

    public ApiBezeroa(String baseUrl) {
        this(baseUrl, List.of());
    }

    public ApiBezeroa(String baseUrl, List<String> fallbackUrls) {
        String normalizedPrimary = normalizatuOinarriUrla(baseUrl);
        this.baseUrl = normalizedPrimary;

        Set<String> unique = new LinkedHashSet<>();
        unique.add(normalizedPrimary);
        if (fallbackUrls != null) {
            for (String candidate : fallbackUrls) {
                if (candidate != null && !candidate.isBlank()) {
                    unique.add(normalizatuOinarriUrla(candidate));
                }
            }
        }
        this.candidateUrls = List.copyOf(unique);
        this.httpClient = HttpClient.newBuilder()
                .connectTimeout(Duration.ofSeconds(5))
                .build();
        this.probeClient = HttpClient.newBuilder()
                .connectTimeout(Duration.ofSeconds(2))
                .build();
    }

    private static String normalizatuOinarriUrla(String url) {
        return url.trim().replaceAll("/+$", "");
    }

    /**
     * api.properties fitxategitik eta API_BASE_URL ingurune-aldagaitik ApiBezeroa sortzen du,
     * konexio-hutsegiteetarako ordezko (fallback) URL zerrenda prestatuz.
     */
    public static ApiBezeroa ingurunetikSortu() {
        Properties properties = new Properties();
        try (InputStream input = ApiBezeroa.class.getResourceAsStream(
                "/eus/goierri/jatetxea/admin/api.properties")) {
            if (input != null) {
                properties.load(input);
            }
        } catch (IOException ex) {
            throw new IllegalStateException("Ezin izan da API konfigurazioa irakurri.", ex);
        }

        String envUrl = System.getenv("API_BASE_URL");
        String configuredUrl = properties.getProperty("api.base.url", DEFAULT_PRIMARY_URL).trim();

        List<String> fallbacks = new ArrayList<>();
        if (envUrl != null && !envUrl.isBlank()) {
            fallbacks.add(configuredUrl);
        }

        String configuredFallbacks = properties.getProperty("api.fallback.urls", "");
        if (!configuredFallbacks.isBlank()) {
            for (String entry : configuredFallbacks.split(",")) {
                if (!entry.isBlank()) {
                    fallbacks.add(entry.trim());
                }
            }
        }
        fallbacks.addAll(DEFAULT_FALLBACK_URLS);

        String primary = (envUrl != null && !envUrl.isBlank()) ? envUrl.trim() : configuredUrl;
        return new ApiBezeroa(primary, fallbacks);
    }

    @Override
    public String lortuOinarriUrla() {
        return baseUrl;
    }

    public void garbituTokena() {
        this.jwtToken = null;
    }

    @Override
    public String lortuMediaUrla(String irudiErreferentzia) {
        if (irudiErreferentzia == null || irudiErreferentzia.isBlank()) {
            return null;
        }
        String apiRoot = baseUrl.replaceFirst("(?i)/api/v1/?$", "");
        String cleanRef = irudiErreferentzia.trim().replaceFirst("^/+", "");
        return apiRoot + "/media/public/" + cleanRef;
    }

    /**
     * REST APIaren eta MySQL datu-basearen osasuna egiaztatzen du (GET /health).
     * Helbide nagusiak huts egiten badu, fallback URL zerrendako gainerakoak probatzen ditu
     * eta erantzuten duen lehen helbidera aldatzen du baseUrl automatikoki.
     */
    @Override
    public ApiOsasuna egiaztatuOsasuna() throws IOException, InterruptedException {
        String current = this.baseUrl;
        IOException primaryException = null;
        ApiOsasuna primaryHealth = null;

        try {
            HttpClient client = candidateUrls.size() > 1 ? probeClient : httpClient;
            Duration timeout = candidateUrls.size() > 1 ? Duration.ofSeconds(2) : Duration.ofSeconds(4);
            primaryHealth = egiaztatuOsasunaHelbidean(current, client, timeout);
            if (primaryHealth.apiKonektatuta()) {
                return primaryHealth;
            }
        } catch (IOException ex) {
            primaryException = ex;
        }

        if (candidateUrls.size() > 1) {
            for (String candidate : candidateUrls) {
                if (candidate.equals(current)) {
                    continue;
                }
                try {
                    ApiOsasuna candidateHealth = egiaztatuOsasunaHelbidean(candidate, probeClient, Duration.ofSeconds(2));
                    if (candidateHealth.apiKonektatuta()) {
                        this.baseUrl = candidate;
                        return candidateHealth;
                    }
                } catch (IOException ignored) {
                    // Hurrengo helbidea probatu
                }
            }
        }

        if (primaryException != null) {
            throw primaryException;
        }
        return primaryHealth;
    }

    private ApiOsasuna egiaztatuOsasunaHelbidean(String targetBaseUrl, HttpClient client, Duration timeout)
            throws IOException, InterruptedException {
        String apiRoot = targetBaseUrl.replaceFirst("(?i)/api/v1/?$", "");
        URI healthUri = URI.create(apiRoot + "/health");
        HttpRequest request = HttpRequest.newBuilder()
                .uri(healthUri)
                .timeout(timeout)
                .header("Accept", "application/json")
                .header("X-App-Id", "kudeaketa_desktop_java")
                .header("X-App-Name", "T1 Jatetxea Kudeaketa Desktop")
                .GET()
                .build();

        HttpResponse<String> response = client.send(request, HttpResponse.BodyHandlers.ofString());
        if (response.statusCode() != 200 && response.statusCode() != 503) {
            return new ApiOsasuna(false, false,
                    "REST APIa ez dago helbide honetan (" + response.statusCode() + "): " + healthUri);
        }

        JsonObject health = parseatuObjektua(response.body());
        JsonElement database = health.get("database");
        if (database == null || !database.isJsonPrimitive()) {
            return new ApiOsasuna(false, false,
                    "Helbidea erantzuten ari da, baina ez da jatetxearen REST APIa: " + healthUri);
        }

        boolean databaseConnected = response.statusCode() == 200
                && "connected".equalsIgnoreCase(database.getAsString());
        String exceptionType = health.has("exceptionType") && health.get("exceptionType").isJsonPrimitive()
                ? health.get("exceptionType").getAsString() : null;
        String message = databaseConnected
                ? "API martxan · DB konektatuta"
                : exceptionType == null || exceptionType.isBlank()
                        ? "API martxan · DB deskonektatuta"
                        : "API martxan · DB: " + exceptionType;
        return new ApiOsasuna(true, databaseConnected, message);
    }

    /**
     * POST /api/v1/langileak/login endpoint-era kredentzialak bidaltzen ditu,
     * erantzuneko langilea Gson bidez KudeatzaileErabiltzailea eredura bihurtzen du
     * eta kudeatzaile/administratzaile rola (daKudeatzailea()) egiaztatzen du.
     */
    @Override
    public KudeatzaileErabiltzailea saioaHasi(String erabiltzailea, String pasahitza) throws IOException, InterruptedException {
        JsonObject response = bidali("POST", "/langileak/login",
                Map.of("erabiltzailea", erabiltzailea, "pasahitza", pasahitza));
        JsonObject data = erantzunObjektua(response, "data");
        JsonObject employee = data.has("langilea") && data.get("langilea").isJsonObject()
                ? data.getAsJsonObject("langilea") : null;
        if (employee == null) {
            throw new IOException("APIaren login erantzunak ez du langilearen informaziorik.");
        }

        KudeatzaileErabiltzailea user = gson.fromJson(employee, KudeatzaileErabiltzailea.class);
        if (!user.daKudeatzailea()) {
            throw new IOException("Kudeatzaile edo administratzaile baimena behar da.");
        }
        String token = data.has("token") && !data.get("token").isJsonNull() && data.get("token").isJsonPrimitive()
                ? data.get("token").getAsString() : null;
        this.jwtToken = (token != null && !token.isBlank()) ? token : null;
        return user;
    }

    @Override
    public <T> List<T> lortuZerrenda(String bidea, Class<T> mota) throws IOException, InterruptedException {
        JsonObject response = bidali("GET", bidea, null);
        JsonElement list = response.get("dataList");
        if (list == null || !list.isJsonArray()) {
            throw new IOException("APIaren erantzunak ez du zerrenda-daturik: " + bidea);
        }
        Type listType = TypeToken.getParameterized(List.class, mota).getType();
        return gson.fromJson(list, listType);
    }

    @Override
    public <T> T lortuDatua(String bidea, Class<T> mota) throws IOException, InterruptedException {
        JsonObject response = bidali("GET", bidea, null);
        JsonElement data = response.get("data");
        if (data == null || !data.isJsonObject()) {
            throw new IOException("APIaren erantzunak ez du objektu-daturik: " + bidea);
        }
        return gson.fromJson(data, mota);
    }

    @Override
    public void bidaliPost(String bidea, Object gorputza) throws IOException, InterruptedException {
        bidali("POST", bidea, gorputza);
    }

    @Override
    public <T> T bidaliPostDatua(String bidea, Object gorputza, Class<T> mota) throws IOException, InterruptedException {
        JsonObject response = bidali("POST", bidea, gorputza);
        JsonElement data = response.get("data");
        if (data == null || !data.isJsonObject()) {
            throw new IOException("APIaren erantzunak ez du objektu-daturik: " + bidea);
        }
        return gson.fromJson(data, mota);
    }

    @Override
    public void bidaliPut(String bidea, Object gorputza) throws IOException, InterruptedException {
        bidali("PUT", bidea, gorputza);
    }

    @Override
    public void ezabatu(String bidea) throws IOException, InterruptedException {
        bidali("DELETE", bidea, null);
    }

    @Override
    public Platera igoPlaterIrudia(int plateraId, Path fitxategia) throws IOException, InterruptedException {
        if (fitxategia == null || !Files.isRegularFile(fitxategia)) {
            throw new IOException("Irudi-fitxategia ez da aurkitu.");
        }
        long fileSize = Files.size(fitxategia);
        if (fileSize > MAX_IMAGE_UPLOAD_BYTES) {
            throw new IOException("Irudi-fitxategia handiegia da (gehienez 5 MB).");
        }
        byte[] fileBytes = Files.readAllBytes(fitxategia);
        String fileName = fitxategia.getFileName().toString()
                .replace("\"", "")
                .replace("\r", "")
                .replace("\n", "");
        String lowerName = fileName.toLowerCase(Locale.ROOT);
        String contentType = lowerName.endsWith(".png") ? "image/png"
                : lowerName.endsWith(".webp") ? "image/webp"
                : "image/jpeg";

        String boundary = "----JatetxeaBoundary" + UUID.randomUUID().toString().replace("-", "");
        ByteArrayOutputStream payload = new ByteArrayOutputStream();
        payload.write(("--" + boundary + "\r\n").getBytes(StandardCharsets.UTF_8));
        payload.write(("Content-Disposition: form-data; name=\"fitxategia\"; filename=\"" + fileName + "\"\r\n")
                .getBytes(StandardCharsets.UTF_8));
        payload.write(("Content-Type: " + contentType + "\r\n\r\n").getBytes(StandardCharsets.UTF_8));
        payload.write(fileBytes);
        payload.write(("\r\n--" + boundary + "--\r\n").getBytes(StandardCharsets.UTF_8));

        HttpRequest.Builder requestBuilder = HttpRequest.newBuilder()
                .uri(URI.create(baseUrl + "/platerak/" + plateraId + "/irudia"))
                .timeout(Duration.ofSeconds(20))
                .header("Accept", "application/json")
                .header("Content-Type", "multipart/form-data; boundary=" + boundary)
                .header("X-App-Id", "kudeaketa_desktop_java")
                .header("X-App-Name", "T1 Jatetxea Kudeaketa Desktop")
                .header("X-Client-Host", lortuMakinaIzena())
                .header("X-Client-User", System.getProperty("user.name", "-"));
        String token = this.jwtToken;
        if (token != null && !token.isBlank()) {
            requestBuilder.header("Authorization", "Bearer " + token);
        }
        HttpRequest request = requestBuilder
                .POST(HttpRequest.BodyPublishers.ofByteArray(payload.toByteArray()))
                .build();

        HttpResponse<String> response = httpClient.send(request, HttpResponse.BodyHandlers.ofString());
        JsonObject json = balidatuErantzuna(response);
        JsonElement data = json.get("data");
        if (data == null || !data.isJsonObject()) {
            throw new IOException("APIaren erantzunak ez du plateraren daturik irudia igotzean.");
        }
        return gson.fromJson(data, Platera.class);
    }

    @Override
    public Platera ezabatuPlaterIrudia(int plateraId) throws IOException, InterruptedException {
        JsonObject response = bidali("DELETE", "/platerak/" + plateraId + "/irudia", null);
        JsonElement data = response.get("data");
        if (data == null || !data.isJsonObject()) {
            throw new IOException("APIaren erantzunak ez du plateraren daturik irudia kentzean.");
        }
        return gson.fromJson(data, Platera.class);
    }

    @Override
    public Langilea igoLangileIrudia(int langileaId, Path fitxategia) throws IOException, InterruptedException {
        if (fitxategia == null || !Files.isRegularFile(fitxategia)) {
            throw new IOException("Irudi-fitxategia ez da aurkitu.");
        }
        long fileSize = Files.size(fitxategia);
        if (fileSize > MAX_IMAGE_UPLOAD_BYTES) {
            throw new IOException("Irudi-fitxategia handiegia da (gehienez 5 MB).");
        }
        byte[] fileBytes = Files.readAllBytes(fitxategia);
        String fileName = fitxategia.getFileName().toString()
                .replace("\"", "")
                .replace("\r", "")
                .replace("\n", "");
        String lowerName = fileName.toLowerCase(Locale.ROOT);
        String contentType = lowerName.endsWith(".png") ? "image/png"
                : lowerName.endsWith(".webp") ? "image/webp"
                : "image/jpeg";

        String boundary = "----JatetxeaBoundary" + UUID.randomUUID().toString().replace("-", "");
        ByteArrayOutputStream payload = new ByteArrayOutputStream();
        payload.write(("--" + boundary + "\r\n").getBytes(StandardCharsets.UTF_8));
        payload.write(("Content-Disposition: form-data; name=\"fitxategia\"; filename=\"" + fileName + "\"\r\n")
                .getBytes(StandardCharsets.UTF_8));
        payload.write(("Content-Type: " + contentType + "\r\n\r\n").getBytes(StandardCharsets.UTF_8));
        payload.write(fileBytes);
        payload.write(("\r\n--" + boundary + "--\r\n").getBytes(StandardCharsets.UTF_8));

        HttpRequest.Builder requestBuilder = HttpRequest.newBuilder()
                .uri(URI.create(baseUrl + "/langileak/" + langileaId + "/irudia"))
                .timeout(Duration.ofSeconds(20))
                .header("Accept", "application/json")
                .header("Content-Type", "multipart/form-data; boundary=" + boundary)
                .header("X-App-Id", "kudeaketa_desktop_java")
                .header("X-App-Name", "T1 Jatetxea Kudeaketa Desktop")
                .header("X-Client-Host", lortuMakinaIzena())
                .header("X-Client-User", System.getProperty("user.name", "-"));
        String token = this.jwtToken;
        if (token != null && !token.isBlank()) {
            requestBuilder.header("Authorization", "Bearer " + token);
        }
        HttpRequest request = requestBuilder
                .POST(HttpRequest.BodyPublishers.ofByteArray(payload.toByteArray()))
                .build();

        HttpResponse<String> response = httpClient.send(request, HttpResponse.BodyHandlers.ofString());
        JsonObject json = balidatuErantzuna(response);
        JsonElement data = json.get("data");
        if (data == null || !data.isJsonObject()) {
            throw new IOException("APIaren erantzunak ez du langilearen daturik irudia igotzean.");
        }
        return gson.fromJson(data, Langilea.class);
    }

    @Override
    public Langilea ezabatuLangileIrudia(int langileaId) throws IOException, InterruptedException {
        JsonObject response = bidali("DELETE", "/langileak/" + langileaId + "/irudia", null);
        JsonElement data = response.get("data");
        if (data == null || !data.isJsonObject()) {
            throw new IOException("APIaren erantzunak ez du langilearen daturik irudia kentzean.");
        }
        return gson.fromJson(data, Langilea.class);
    }

    @Override
    public List<Faktura> lortuFakturak(String mota) throws IOException, InterruptedException {
        String path = "/fakturak";
        if (mota != null && !mota.isBlank() && !"Guztiak".equalsIgnoreCase(mota)) {
            path += "?mota=" + java.net.URLEncoder.encode(mota, StandardCharsets.UTF_8);
        }
        return lortuZerrenda(path, Faktura.class);
    }

    @Override
    public FinantzaLaburpena lortuFinantzaLaburpena() throws IOException, InterruptedException {
        return lortuDatua("/fakturak/laburpena", FinantzaLaburpena.class);
    }

    @Override
    public void sortuFaktura(Object gorputza) throws IOException, InterruptedException {
        bidaliPost("/fakturak", gorputza);
    }

    @Override
    public void aldatuFakturaEgoera(int id, String egoera) throws IOException, InterruptedException {
        bidaliPut("/fakturak/" + id + "/egoera", Map.of("egoera", egoera));
    }

    @Override
    public void eguneratuLangileTxata(int id, boolean txataAktibo) throws IOException, InterruptedException {
        bidaliPut("/langileak/" + id + "/txata", Map.of("txataAktibo", txataAktibo));
    }

    @Override
    public void eguneratuLangileAktibo(int id, boolean aktibo) throws IOException, InterruptedException {
        bidaliPut("/langileak/" + id + "/aktibo", Map.of("aktibo", aktibo));
    }

    @Override
    public TxatEgoera lortuTxatEgoera(int langileaId) throws IOException, InterruptedException {
        return lortuDatua("/txata/egoera/" + langileaId, TxatEgoera.class);
    }

    @Override
    public List<TxatMezua> lortuTxatMezuak(String gela, Integer langileaId) throws IOException, InterruptedException {
        String encodedGela = java.net.URLEncoder.encode(
                gela == null || gela.isBlank() ? "OROKORRA" : gela,
                java.nio.charset.StandardCharsets.UTF_8);
        String path = "/txata/mezuak?gela=" + encodedGela + "&limit=80";
        if (langileaId != null && langileaId > 0) {
            path += "&langileaId=" + langileaId;
        }
        return lortuZerrenda(path, TxatMezua.class);
    }

    @Override
    public void bidaliTxatMezua(int langileaId, String gela, String testua) throws IOException, InterruptedException {
        bidaliPost("/txata/mezuak", Map.of(
                "langileaId", langileaId,
                "gela", gela == null || gela.isBlank() ? "OROKORRA" : gela,
                "testua", testua));
    }

    @Override
    public ZerbitzuEgoera lortuZerbitzuEgoera() throws IOException, InterruptedException {
        JsonObject response = bidali("GET", "/system/service-status", null);
        JsonObject status = response.has("data") && response.get("data").isJsonObject()
                ? response.getAsJsonObject("data") : response;
        JsonElement activeElement = lehenEremua(status, "serviceActive", "service_active", "martxan");
        JsonElement openTablesElement = lehenEremua(status, "openTables", "open_tables", "mahaiIrekiak");
        if (activeElement == null || openTablesElement == null
                || !activeElement.isJsonPrimitive() || !openTablesElement.isJsonPrimitive()) {
            throw new IOException("Zerbitzu-egoeraren erantzunak serviceActive eta openTables eremuak behar ditu.");
        }
        return new ZerbitzuEgoera(activeElement.getAsBoolean(), openTablesElement.getAsInt());
    }

    private JsonObject bidali(String method, String path, Object body) throws IOException, InterruptedException {
        HttpRequest.Builder request = HttpRequest.newBuilder()
                .uri(URI.create(baseUrl + path))
                .timeout(Duration.ofSeconds(10))
                .header("Accept", "application/json")
                .header("X-App-Id", "kudeaketa_desktop_java")
                .header("X-App-Name", "T1 Jatetxea Kudeaketa Desktop")
                .header("X-Client-Host", lortuMakinaIzena())
                .header("X-Client-User", System.getProperty("user.name", "-"));

        String token = this.jwtToken;
        if (token != null && !token.isBlank()) {
            request.header("Authorization", "Bearer " + token);
        }

        if (body != null) {
            request.header("Content-Type", "application/json");
        }
        switch (method) {
            case "GET" -> request.GET();
            case "POST" -> request.POST(HttpRequest.BodyPublishers.ofString(gson.toJson(body)));
            case "PUT" -> request.PUT(HttpRequest.BodyPublishers.ofString(gson.toJson(body)));
            case "DELETE" -> request.DELETE();
            default -> throw new IllegalArgumentException("HTTP metodoa ez da onartzen: " + method);
        }

        HttpResponse<String> response = httpClient.send(request.build(), HttpResponse.BodyHandlers.ofString());
        return balidatuErantzuna(response);
    }

    private static String lortuMakinaIzena() {
        String host = System.getenv("COMPUTERNAME");
        if (host == null || host.isBlank()) host = System.getenv("HOSTNAME");
        return (host == null || host.isBlank()) ? "unknown" : host.trim();
    }

    private JsonObject balidatuErantzuna(HttpResponse<String> response) throws IOException {
        JsonObject json;
        try {
            json = parseatuObjektua(response.body());
        } catch (IOException ex) {
            if (response.statusCode() >= 200 && response.statusCode() < 300) {
                throw ex;
            }
            String detail = response.body().isBlank() ? response.statusCode() + " erantzuna" : response.body();
            throw new ApiSalbuespena(response.statusCode(), detail);
        }
        if (response.statusCode() < 200 || response.statusCode() >= 300) {
            String message = json.has("message") ? json.get("message").getAsString() : response.body();
            throw new ApiSalbuespena(response.statusCode(), message);
        }
        if (json.has("status") && "error".equalsIgnoreCase(json.get("status").getAsString())) {
            String message = json.has("message") ? json.get("message").getAsString() : "API errorea.";
            throw new IOException(message);
        }
        return json;
    }

    private JsonObject parseatuObjektua(String body) throws IOException {
        try {
            JsonElement parsed = JsonParser.parseString(body);
            if (!parsed.isJsonObject()) {
                throw new IOException("APIaren erantzuna ez da JSON objektu bat.");
            }
            return parsed.getAsJsonObject();
        } catch (RuntimeException ex) {
            throw new IOException("APIak JSON erantzun baliogabea bidali du.", ex);
        }
    }

    private JsonObject erantzunObjektua(JsonObject response, String name) throws IOException {
        JsonElement value = response.get(name);
        if (value == null || !value.isJsonObject()) {
            throw new IOException("APIaren login erantzunak ez du '" + name + "' objekturik.");
        }
        return value.getAsJsonObject();
    }

    private JsonElement lehenEremua(JsonObject object, String... names) {
        for (String name : names) {
            if (object.has(name)) {
                return object.get(name);
            }
        }
        return null;
    }

    public record ZerbitzuEgoera(boolean aktibo, int mahaiIrekiak) {
    }

    public record ApiOsasuna(boolean apiKonektatuta, boolean datuBaseaKonektatuta, String mezua) {
    }
}

package eus.goierri.jatetxea.komandera.data.api

import eus.goierri.jatetxea.komandera.data.model.*
import kotlinx.coroutines.isActive
import okhttp3.OkHttpClient
import okhttp3.logging.HttpLoggingInterceptor
import org.json.JSONObject
import retrofit2.Response
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory
import retrofit2.http.*
import java.net.URI
import java.util.concurrent.TimeUnit

/**
 * Retrofit-ek interfazeko anotazioetatik REST endpoint bakoitza sortzen du.
 * suspend funtzioek sare-deiak coroutine barruan egitea ahalbidetzen dute UI haria blokeatu gabe.
 */
interface JatetxeaApiService {
    @GET("langileak")
    suspend fun getLangileak(): Response<ApiResponse<LangileaDto>>

    @POST("langileak/login")
    suspend fun login(@Body req: LoginRequestDto): Response<ApiResponse<LoginEmaitzaDto>>

    @GET("mahaiak")
    suspend fun getMahaiak(): Response<ApiResponse<MahaiaDto>>

    @PUT("mahaiak/{id}/egoera")
    suspend fun eguneratuMahaiarenEgoera(
        @Path("id") id: Int,
        @Body req: EgoeraEguneratuRequest
    ): Response<ApiResponse<Any>>

    @GET("platerak")
    suspend fun getPlaterak(@Query("kategoria") kategoria: String? = null): Response<ApiResponse<PlateraDto>>

    @GET("platerak/{id}")
    suspend fun getPlatera(@Path("id") id: Int): Response<ApiResponse<PlateraDto>>

    @GET("platerak/erabilgarritasuna")
    suspend fun getPlaterenStockAhalmena(): Response<ApiResponse<ErabilgarritasunaDto>>

    @GET("eskaerak")
    suspend fun getEskaerakMahaia(@Query("mahaiaId") mahaiaId: Int): Response<ApiResponse<EskaeraDto>>

    @GET("eskaerak/{id}")
    suspend fun getEskaeraXehetasunak(@Path("id") id: Int): Response<ApiResponse<EskaeraDto>>

    @POST("eskaerak")
    suspend fun sortuEskaera(@Body req: SortuEskaeraRequest): Response<ApiResponse<EskaeraDto>>

    @POST("eskaerak/{id}/lerroak")
    suspend fun gehituPlatera(
        @Path("id") eskaeraId: Int,
        @Body req: GehituPlateraRequest
    ): Response<ApiResponse<Any>>

    @POST("eskaerak/{id}/sukaldera")
    suspend fun bidaliSukaldera(@Path("id") eskaeraId: Int): Response<ApiResponse<Any>>

    @PUT("eskaerak/lerroak/{lerroId}/egoera")
    suspend fun eguneratuLerroEgoera(
        @Path("lerroId") lerroId: Int,
        @Body req: EgoeraEguneratuRequest
    ): Response<ApiResponse<Any>>

    @PUT("eskaerak/{id}/egoera")
    suspend fun eguneratuEskaerarenEgoera(
        @Path("id") eskaeraId: Int,
        @Body req: EgoeraEguneratuRequest
    ): Response<ApiResponse<Any>>

    @DELETE("eskaerak/lerroak/{lerroId}")
    suspend fun ezabatuLerroa(@Path("lerroId") lerroId: Int): Response<ApiResponse<Any>>

    @DELETE("eskaerak/{id}")
    suspend fun ezabatuEskaera(@Path("id") eskaeraId: Int): Response<ApiResponse<Any>>

    @POST("fakturak/kobratu")
    suspend fun prozesatuOrdainketa(@Body req: OrdainketaEskaeraDto): Response<ApiResponse<OrdainketaErantzunaDto>>

    @GET("erreserbak")
    suspend fun getErreserbak(
        @Query("data") data: String? = null,
        @Query("txanda") txanda: String? = null
    ): Response<ApiResponse<ErreserbaDto>>

    @POST("erreserbak")
    suspend fun sortuErreserba(@Body req: ErreserbaSortuDto): Response<ApiResponse<ErreserbaDto>>

    @GET("health")
    suspend fun getHealth(): Response<Map<String, Any>>
}

fun parseApiError(errorBody: String?, fallback: String): String {
    if (errorBody.isNullOrBlank()) return fallback
    return try {
        val json = JSONObject(errorBody)
        val msg = json.optString("message").takeIf { it.isNotBlank() }
            ?: json.optString("error").takeIf { it.isNotBlank() }
        msg ?: fallback
    } catch (_: Exception) {
        fallback
    }
}

object ApiClient {
    private const val PREFS_NAME = "komandera_prefs"
    private const val KEY_BASE_URL = "api_base_url"

    // Lehenetsia: Tailscale DMZ Fisikoa (edo Taldea1 Wi-Fi detektatzean 192.168.20.5)
    var baseUrl: String = "http://100.123.223.123:5050/api/v1/"

    @Volatile
    var authToken: String? = null

    @Volatile
    var currentUserName: String? = null

    fun isValidBaseUrl(url: String): Boolean {
        val trimmed = url.trim()
        if (!trimmed.startsWith("http://", ignoreCase = true) &&
            !trimmed.startsWith("https://", ignoreCase = true)
        ) {
            return false
        }
        return try {
            val uri = URI(trimmed)
            val scheme = uri.scheme?.lowercase()
            (scheme == "http" || scheme == "https") &&
                !uri.host.isNullOrBlank() &&
                (uri.port == -1 || uri.port in 1..65535)
        } catch (_: Exception) {
            false
        }
    }

    fun init(context: android.content.Context) {
        val prefs = context.getSharedPreferences(PREFS_NAME, android.content.Context.MODE_PRIVATE)
        val gordetakoUrl = prefs.getString(KEY_BASE_URL, null)
        val networkProfiles = eus.goierri.jatetxea.komandera.data.network.NetworkProfiles
        val recommendedProfile = networkProfiles.lortuGomendatutakoProfila(context)
        val savedUrl = gordetakoUrl?.trimEnd('/')
        val zaharkitutakoUrlak = setOf(
            "http://192.168.5.166:5050/api/v1",
            "http://10.100.30.101:5050/api/v1",
            "http://172.16.243.221:5050/api/v1"
        )
        val daZaharkitua = savedUrl in zaharkitutakoUrlak ||
            (savedUrl == "http://10.0.2.2:5050/api/v1" && recommendedProfile.id != "emuladorea") ||
            (recommendedProfile.id == "taldea1_dmz" && savedUrl != recommendedProfile.baseUrl.trimEnd('/')) ||
            (recommendedProfile.id == "tailscale_dmz" && savedUrl == "http://ANDER-SGB5PRO.local:5050/api/v1")

        if (gordetakoUrl.isNullOrBlank() || !isValidBaseUrl(gordetakoUrl) || daZaharkitua) {
            baseUrl = recommendedProfile.baseUrl
            prefs.edit().putString(KEY_BASE_URL, baseUrl).apply()
        } else {
            baseUrl = garbituUrl(gordetakoUrl)
        }
    }

    fun saveBaseUrl(context: android.content.Context, url: String): Boolean {
        val garbia = garbituUrl(url)
        if (!isValidBaseUrl(garbia)) {
            return false
        }
        baseUrl = garbia
        cachedUrl = null
        cachedService = null
        val prefs = context.getSharedPreferences(PREFS_NAME, android.content.Context.MODE_PRIVATE)
        prefs.edit().putString(KEY_BASE_URL, baseUrl).apply()
        return true
    }

    private fun garbituUrl(url: String): String {
        var garbia = url.trim()
        if (!garbia.endsWith("/")) {
            garbia = "$garbia/"
        }
        return garbia
    }

    private val logging = HttpLoggingInterceptor().apply {
        level = HttpLoggingInterceptor.Level.NONE
    }

    private val okHttpClient = OkHttpClient.Builder()
        .addInterceptor { chain ->
            val deviceModel = android.os.Build.MODEL?.replace(Regex("[^A-Za-z0-9_-]"), "") ?: "Android"
            val user = currentUserName?.trim()
            val builder = chain.request().newBuilder()
                .header("X-App-Id", "android_komandera")
                .header("X-App-Name", "Android Zerbitzaria (Komandera)")
                .header("X-Client-Host", "Android-$deviceModel")
                .header("X-Client-User", if (!user.isNullOrBlank()) user else "Android")
                .header("User-Agent", "1T-Jatetxea-Android-Komandera/1.0 (Android; Jetpack Compose)")
            if (!user.isNullOrBlank()) {
                builder.header("X-User", user)
            }
            val token = authToken
            if (!token.isNullOrBlank()) {
                builder.header("Authorization", "Bearer $token")
            }
            chain.proceed(builder.build())
        }
        .addInterceptor(logging)
        .connectTimeout(5, TimeUnit.SECONDS)
        .readTimeout(10, TimeUnit.SECONDS)
        .build()

    private val sseClient = OkHttpClient.Builder()
        .connectTimeout(6, TimeUnit.SECONDS)
        .readTimeout(0, TimeUnit.SECONDS)
        .build()

    /**
     * SSE gertaeren korrontea entzuten du (/api/v1/events/stream); aldaketa dagoenean soilik deitzen du onEvent().
     */
    suspend fun observeEvents(onEvent: suspend (String) -> Unit) {
        while (kotlinx.coroutines.currentCoroutineContext().isActive) {
            try {
                val sseUrl = "${garbituUrl(baseUrl)}events/stream"
                val deviceModel = android.os.Build.MODEL?.replace(Regex("[^A-Za-z0-9_-]"), "") ?: "Android"
                val user = currentUserName?.trim()
                val reqBuilder = okhttp3.Request.Builder()
                    .url(sseUrl)
                    .header("Accept", "text/event-stream")
                    .header("X-App-Id", "android_komandera")
                    .header("X-Client-Host", "Android-$deviceModel")
                    .header("X-Client-User", if (!user.isNullOrBlank()) user else "Android")
                if (!user.isNullOrBlank()) reqBuilder.header("X-User", user)
                authToken?.takeIf { it.isNotBlank() }?.let { reqBuilder.header("Authorization", "Bearer $it") }

                kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.IO) {
                    sseClient.newCall(reqBuilder.build()).execute().use { resp ->
                        if (!resp.isSuccessful) return@use
                        val source = resp.body?.charStream()?.buffered() ?: return@use
                        while (kotlinx.coroutines.currentCoroutineContext().isActive) {
                            val line = source.readLine() ?: break
                            if (line.startsWith("data:")) {
                                val payload = line.removePrefix("data:").trim()
                                if (payload.isNotEmpty()) {
                                    onEvent(payload)
                                }
                            }
                        }
                    }
                }
            } catch (e: kotlinx.coroutines.CancellationException) {
                throw e
            } catch (_: Exception) {
                // Birkonexio isila 4 segundoren buruan
            }
            kotlinx.coroutines.delay(4000)
        }
    }

    @Volatile
    private var cachedUrl: String? = null

    @Volatile
    private var cachedService: JatetxeaApiService? = null

    val service: JatetxeaApiService
        get() {
            val currentUrl = baseUrl
            val existing = cachedService
            if (existing != null && cachedUrl == currentUrl) {
                return existing
            }
            // Bezeroa berrerabiltzen da; oinarrizko URL-a aldatzen denean bakarrik sortzen da berriz.
            return synchronized(this) {
                if (cachedService != null && cachedUrl == currentUrl) {
                    cachedService!!
                } else {
                    createService(currentUrl).also {
                        cachedUrl = currentUrl
                        cachedService = it
                    }
                }
            }
        }

    fun createService(url: String = baseUrl): JatetxeaApiService {
        val cleanUrl = if (url.endsWith("/")) url else "$url/"
        return Retrofit.Builder()
            .baseUrl(cleanUrl)
            .client(okHttpClient)
            .addConverterFactory(GsonConverterFactory.create())
            .build()
            .create(JatetxeaApiService::class.java)
    }
}

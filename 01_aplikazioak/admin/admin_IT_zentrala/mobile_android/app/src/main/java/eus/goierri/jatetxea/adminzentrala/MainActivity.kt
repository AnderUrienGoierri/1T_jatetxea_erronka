package eus.goierri.jatetxea.adminzentrala

import android.annotation.SuppressLint
import android.content.Context
import android.content.SharedPreferences
import android.content.pm.ActivityInfo
import android.graphics.Bitmap
import android.os.Bundle
import android.view.View
import android.webkit.*
import android.widget.*
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import androidx.swiperefreshlayout.widget.SwipeRefreshLayout
import java.net.HttpURLConnection
import java.net.URL
import java.util.concurrent.Executors

class MainActivity : AppCompatActivity() {

    private lateinit var webView: WebView
    private lateinit var swipeRefresh: SwipeRefreshLayout
    private lateinit var progressBar: ProgressBar
    private lateinit var layoutError: View
    private lateinit var tvCurrentHost: TextView
    private lateinit var dotStatus: View
    private lateinit var tvStatus: TextView
    private lateinit var btnSettings: ImageButton
    private lateinit var btnRefresh: ImageButton
    private lateinit var btnConnectUsb: Button
    private lateinit var btnConnectTailscale: Button
    private lateinit var btnConnectWifi: Button
    private lateinit var btnConnectCustom: Button
    private lateinit var btnRetry: Button

    private lateinit var prefs: SharedPreferences
    private val probeExecutor = Executors.newSingleThreadExecutor()

    companion object {
        private const val PREFS_NAME = "admin_it_prefs_v2"
        private const val KEY_SERVER_URL = "server_url"
        private const val KEY_AUTO_MODE = "auto_mode"

        private const val DEFAULT_USB_URL = "http://127.0.0.1:5001"
        private const val DEFAULT_TAILSCALE_URL = "https://ander-sgb5pro.taila8fb4c.ts.net/it"
        private const val DEFAULT_TAILSCALE_DIRECT_URL = "http://100.75.27.73:5001"
        private const val DEFAULT_WIFI_URL = "http://192.168.1.128:5001"
        private const val FALLBACK_DOTNET_URL = "http://127.0.0.1:5000"
    }

    private var currentUrl: String = DEFAULT_USB_URL
    private var hasPageError: Boolean = false

    @SuppressLint("SetJavaScriptEnabled")
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_main)

        prefs = getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
        currentUrl = prefs.getString(KEY_SERVER_URL, DEFAULT_USB_URL) ?: DEFAULT_USB_URL

        initViews()
        setupWebView()
        setupListeners()

        val autoMode = prefs.getBoolean(KEY_AUTO_MODE, true)
        if (autoMode) {
            autoDiscoverAndConnect()
        } else {
            loadUrl(currentUrl, saveAsManual = false)
        }
    }

    private fun initViews() {
        webView = findViewById(R.id.webView)
        swipeRefresh = findViewById(R.id.swipeRefresh)
        progressBar = findViewById(R.id.progressBar)
        layoutError = findViewById(R.id.layoutError)
        tvCurrentHost = findViewById(R.id.tvCurrentHost)
        dotStatus = findViewById(R.id.dotStatus)
        tvStatus = findViewById(R.id.tvStatus)
        btnSettings = findViewById(R.id.btnSettings)
        btnRefresh = findViewById(R.id.btnRefresh)
        btnConnectUsb = findViewById(R.id.btnConnectUsb)
        btnConnectTailscale = findViewById(R.id.btnConnectTailscale)
        btnConnectWifi = findViewById(R.id.btnConnectWifi)
        btnConnectCustom = findViewById(R.id.btnConnectCustom)
        btnRetry = findViewById(R.id.btnRetry)

        tvCurrentHost.text = currentUrl
        swipeRefresh.setColorSchemeResources(R.color.accent, R.color.primary)
        // Ez berritu orria erabiltzailea beherantz scroll eginda dagoenean
        swipeRefresh.setOnChildScrollUpCallback { _, _ -> webView.scrollY > 0 }
    }

    @SuppressLint("SetJavaScriptEnabled")
    private fun setupWebView() {
        val s = webView.settings
        s.javaScriptEnabled = true
        s.domStorageEnabled = true
        s.databaseEnabled = true
        s.useWideViewPort = true
        s.loadWithOverviewMode = true
        s.setSupportZoom(false)
        s.builtInZoomControls = false
        s.displayZoomControls = false
        s.mixedContentMode = WebSettings.MIXED_CONTENT_ALWAYS_ALLOW
        s.cacheMode = WebSettings.LOAD_NO_CACHE

        webView.setBackgroundColor(getColor(R.color.bg_dark))
        webView.addJavascriptInterface(object {
            @JavascriptInterface
            fun setLandscape(landscape: Boolean) {
                runOnUiThread {
                    requestedOrientation = if (landscape) {
                        ActivityInfo.SCREEN_ORIENTATION_SENSOR_LANDSCAPE
                    } else {
                        ActivityInfo.SCREEN_ORIENTATION_UNSPECIFIED
                    }
                }
            }
        }, "AndroidBridge")

        webView.webViewClient = object : WebViewClient() {
            override fun onPageStarted(view: WebView?, url: String?, favicon: Bitmap?) {
                super.onPageStarted(view, url, favicon)
                hasPageError = false
                progressBar.visibility = View.VISIBLE
                setStatus(getColor(R.color.accent), "KARGATZEN")
            }

            override fun onPageFinished(view: WebView?, url: String?) {
                super.onPageFinished(view, url)
                progressBar.visibility = View.GONE
                swipeRefresh.isRefreshing = false
                if (!hasPageError) {
                    layoutError.visibility = View.GONE
                    webView.visibility = View.VISIBLE
                    val label = when {
                        currentUrl.contains("127.0.0.1") || currentUrl.contains("localhost") -> "USB · LINEAN"
                        currentUrl.contains("ts.net") -> "TAILSCALE HTTPS"
                        currentUrl.contains("100.") -> "TAILSCALE"
                        else -> "WIFI · LINEAN"
                    }
                    setStatus(getColor(R.color.status_green), label)
                }
            }

            override fun onReceivedError(
                view: WebView?,
                request: WebResourceRequest?,
                error: WebResourceError?
            ) {
                super.onReceivedError(view, request, error)
                if (request?.isForMainFrame == true) {
                    hasPageError = true
                    progressBar.visibility = View.GONE
                    swipeRefresh.isRefreshing = false
                    webView.visibility = View.GONE
                    layoutError.visibility = View.VISIBLE
                    setStatus(getColor(R.color.status_red), "OFFLINE")
                }
            }
        }

        webView.webChromeClient = object : WebChromeClient() {
            override fun onProgressChanged(view: WebView?, newProgress: Int) {
                super.onProgressChanged(view, newProgress)
                progressBar.progress = newProgress
                if (newProgress >= 100) {
                    progressBar.visibility = View.GONE
                }
            }

            override fun onJsAlert(
                view: WebView?,
                url: String?,
                message: String?,
                result: JsResult?
            ): Boolean {
                if (isFinishing || isDestroyed) {
                    result?.cancel()
                    return true
                }
                AlertDialog.Builder(this@MainActivity)
                    .setTitle("1T IT Kontrol Zentrala")
                    .setMessage(message ?: "")
                    .setPositiveButton("Ados") { _, _ -> result?.confirm() }
                    .setCancelable(false)
                    .show()
                return true
            }

            override fun onJsConfirm(
                view: WebView?,
                url: String?,
                message: String?,
                result: JsResult?
            ): Boolean {
                if (isFinishing || isDestroyed) {
                    result?.cancel()
                    return true
                }
                AlertDialog.Builder(this@MainActivity)
                    .setTitle("Berrespena")
                    .setMessage(message ?: "")
                    .setPositiveButton("Bai") { _, _ -> result?.confirm() }
                    .setNegativeButton("Ez") { _, _ -> result?.cancel() }
                    .setCancelable(false)
                    .show()
                return true
            }
        }
    }

    private fun setupListeners() {
        swipeRefresh.setOnRefreshListener {
            if (layoutError.visibility == View.VISIBLE) {
                autoDiscoverAndConnect()
            } else {
                webView.reload()
            }
        }

        btnRefresh.setOnClickListener {
            progressBar.visibility = View.VISIBLE
            if (layoutError.visibility == View.VISIBLE) {
                autoDiscoverAndConnect()
            } else {
                webView.reload()
            }
        }

        btnSettings.setOnClickListener { showServerDialog() }
        btnConnectUsb.setOnClickListener { switchServer(DEFAULT_USB_URL, manual = true) }
        btnConnectTailscale.setOnClickListener { switchServer(DEFAULT_TAILSCALE_URL, manual = true) }
        btnConnectWifi.setOnClickListener { switchServer(DEFAULT_WIFI_URL, manual = true) }
        btnConnectCustom.setOnClickListener { showCustomIpDialog() }
        btnRetry.setOnClickListener { autoDiscoverAndConnect() }
    }

    private fun setStatus(color: Int, text: String) {
        dotStatus.setBackgroundColor(color)
        tvStatus.setTextColor(color)
        tvStatus.text = text
    }

    private fun probeUrl(baseUrl: String, timeoutMs: Int = 1400): Boolean {
        return try {
            val conn = URL("$baseUrl/health").openConnection() as HttpURLConnection
            conn.connectTimeout = timeoutMs
            conn.readTimeout = timeoutMs
            conn.requestMethod = "GET"
            val code = conn.responseCode
            conn.disconnect()
            code in 200..299
        } catch (_: Exception) {
            false
        }
    }

    private fun autoDiscoverAndConnect() {
        setStatus(getColor(R.color.accent), "BILATZEN")
        tvCurrentHost.text = "USB / Tailscale / Wi-Fi egiaztatzen..."
        progressBar.visibility = View.VISIBLE
        layoutError.visibility = View.GONE

        val savedCustom = prefs.getString(KEY_SERVER_URL, null)
        val candidates = linkedSetOf<String>()
        // 1. USB ADB reverse (azkarrena konektatuta badago)
        candidates.add(DEFAULT_USB_URL)
        // 2. Tailscale HTTPS Serve (edonondik 4G/5G/Wi-Fi bidez, firewall arazorik gabe)
        candidates.add(DEFAULT_TAILSCALE_URL)
        // 3. Tailscale zuzena
        candidates.add(DEFAULT_TAILSCALE_DIRECT_URL)
        // 4. Tokiko Wi-Fi sarea
        candidates.add(DEFAULT_WIFI_URL)
        // 4. Aurretik gordetako IP pertsonalizatua
        if (!savedCustom.isNullOrBlank()) candidates.add(savedCustom)
        // 5. Fallback .NET (5000)
        candidates.add(FALLBACK_DOTNET_URL)

        probeExecutor.execute {
            var found: String? = null
            for (candidate in candidates) {
                if (probeUrl(candidate)) {
                    found = candidate
                    break
                }
            }
            runOnUiThread {
                if (isFinishing || isDestroyed) return@runOnUiThread
                swipeRefresh.isRefreshing = false
                if (found != null) {
                    prefs.edit().putBoolean(KEY_AUTO_MODE, true).apply()
                    loadUrl(found, saveAsManual = false)
                } else {
                    progressBar.visibility = View.GONE
                    webView.visibility = View.GONE
                    layoutError.visibility = View.VISIBLE
                    tvCurrentHost.text = "Ez da zerbitzaririk aurkitu (:5001)"
                    setStatus(getColor(R.color.status_red), "OFFLINE")
                }
            }
        }
    }

    private fun loadUrl(url: String, saveAsManual: Boolean) {
        currentUrl = url.trimEnd('/')
        hasPageError = false
        tvCurrentHost.text = currentUrl
        prefs.edit()
            .putString(KEY_SERVER_URL, currentUrl)
            .putBoolean(KEY_AUTO_MODE, !saveAsManual)
            .apply()
        layoutError.visibility = View.GONE
        webView.visibility = View.VISIBLE
        progressBar.visibility = View.VISIBLE
        webView.loadUrl(currentUrl)
    }

    private fun switchServer(url: String, manual: Boolean) {
        Toast.makeText(this, "Konektatzen: $url", Toast.LENGTH_SHORT).show()
        loadUrl(url, saveAsManual = manual)
    }

    private fun showServerDialog() {
        if (isFinishing || isDestroyed) return
        val options = arrayOf(
            "Auto-detektatu (USB → Tailscale HTTPS → Wi-Fi)",
            "USB Kablea / ADB (127.0.0.1:5001)",
            "Tailscale HTTPS (ander-sgb5pro.ts.net/it)",
            "Wi-Fi Sarea (192.168.1.128:5001)",
            "Beste IP edo ataka pertsonalizatua..."
        )

        AlertDialog.Builder(this)
            .setTitle("Rust IT Kontrol Zerbitzaria")
            .setItems(options) { _, which ->
                when (which) {
                    0 -> autoDiscoverAndConnect()
                    1 -> switchServer(DEFAULT_USB_URL, manual = true)
                    2 -> switchServer(DEFAULT_TAILSCALE_URL, manual = true)
                    3 -> switchServer(DEFAULT_WIFI_URL, manual = true)
                    4 -> showCustomIpDialog()
                }
            }
            .setNegativeButton("Utzi", null)
            .show()
    }

    private fun showCustomIpDialog() {
        if (isFinishing || isDestroyed) return
        val input = EditText(this)
        input.hint = "http://100.75.27.73:5001"
        input.setText(currentUrl)
        input.setPadding(48, 32, 48, 32)

        AlertDialog.Builder(this)
            .setTitle("Sartu Zerbitzariaren Helbidea")
            .setView(input)
            .setPositiveButton("Konektatu") { _, _ ->
                val text = input.text.toString().trim()
                if (text.isNotEmpty()) {
                    val fullUrl = if (!text.startsWith("http://") && !text.startsWith("https://")) {
                        "http://$text"
                    } else text
                    switchServer(fullUrl, manual = true)
                }
            }
            .setNegativeButton("Utzi", null)
            .show()
    }

    override fun onDestroy() {
        super.onDestroy()
        probeExecutor.shutdownNow()
    }

    @Deprecated("Deprecated in Java")
    override fun onBackPressed() {
        if (webView.canGoBack()) {
            webView.goBack()
        } else {
            super.onBackPressed()
        }
    }
}

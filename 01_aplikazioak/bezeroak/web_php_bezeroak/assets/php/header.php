<?php
/**
 * JATETXEA - Web Goiburua (header.php)
 *
 * @var string $api_base_url
 * @var bool $api_online
 */

if (!headers_sent()) {
    header('X-Content-Type-Options: nosniff');
    header('X-Frame-Options: SAMEORIGIN');
    header('Referrer-Policy: strict-origin-when-cross-origin');
}

// Nabigatzailearentzako (bezeroaren JavaScript-a) REST API helbidea kalkulatu:
// REST APIaren ostalari-ataka 5050 da (5000 ataka IT Zentralarentzat da).
// Horrez gain, bezeroak webgunera sartzeko erabilitako ostalari bera (localhost edo tokiko IP) ezartzen dugu.
$client_api_env = getenv('CLIENT_API_BASE_URL');
if (!empty($client_api_env)) {
    $client_api_url = $client_api_env;
} else {
    $raw_host = trim((string)($_SERVER['HTTP_HOST'] ?? 'localhost'));
    $client_host = 'localhost';
    $client_port = '';
    if (preg_match('/\A(\[[0-9a-fA-F:]+\])(?::(\d{1,5}))?\z/', $raw_host, $m)) {
        $client_host = $m[1];
        $client_port = $m[2] ?? '';
    } elseif (preg_match('/\A((?:\d{1,3}\.){3}\d{1,3}|[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(?:\.[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*)(?::(\d{1,5}))?\z/', $raw_host, $m)) {
        $candidate = $m[1];
        if (filter_var($candidate, FILTER_VALIDATE_IP, FILTER_FLAG_IPV4)) {
            $client_host = ($candidate === '0.0.0.0') ? 'localhost' : $candidate;
        } else {
            $client_host = ($candidate === '_') ? 'localhost' : $candidate;
        }
        $client_port = $m[2] ?? '';
    } elseif (filter_var($raw_host, FILTER_VALIDATE_IP, FILTER_FLAG_IPV6)) {
        $client_host = '[' . $raw_host . ']';
    }
    // VirtualBox NAT bidez 8088 portutik sartzen bada, APIa 5051 portuan dago; bestela 5050.
    $api_port = ($client_port === '8088') ? '5051' : '5050';
    $client_api_url = "http://{$client_host}:{$api_port}/api/v1";
}
?>
<!DOCTYPE html>
<html lang="eu">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <meta name="color-scheme" content="dark light">
    <meta name="supported-color-schemes" content="dark light">
    <title>T1 Jatetxea · Osteria eta Parrilla | Italiar-Euskaldun Gastronomia</title>
    <link rel="icon" type="image/svg+xml" href="assets/img/t1_logo_platera.svg?v=2">
    
    <!-- Google Fonts: Cinzel, Plus Jakarta Sans eta JetBrains Mono (T1 v2.0) -->
    <link rel="preconnect" href="https://fonts.googleapis.com">
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
    <link href="https://fonts.googleapis.com/css2?family=Cinzel:wght@600;700;800;900&family=JetBrains+Mono:wght@500;700&family=Plus+Jakarta+Sans:wght@400;500;600;700;800&display=swap" rel="stylesheet">
    
    <link rel="stylesheet" href="assets/css/style.css?v=<?php echo filemtime(__DIR__ . '/../css/style.css'); ?>">
    <link rel="stylesheet" href="assets/css/nav.css?v=<?php echo filemtime(__DIR__ . '/../css/nav.css'); ?>">
    <script>
        // Bezeroaren JavaScript logikari API helbidea pasa (nabigatzailetik erabilgarria)
        window.API_BASE_URL = <?php echo json_encode($client_api_url, JSON_HEX_TAG | JSON_HEX_AMP | JSON_HEX_APOS | JSON_HEX_QUOT | JSON_UNESCAPED_SLASHES); ?>;
        (function() {
            var prefersDark = window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches;
            var savedTheme = localStorage.getItem('t1_web_theme') || (prefersDark ? 'dark' : 'light');
            document.documentElement.setAttribute('data-theme', savedTheme);
        })();
        function toggleWebTheme() {
            var cur = document.documentElement.getAttribute('data-theme') || 'light';
            var next = cur === 'dark' ? 'light' : 'dark';
            document.documentElement.setAttribute('data-theme', next);
            localStorage.setItem('t1_web_theme', next);
            var btn = document.getElementById('webThemeBtn');
            if (btn) {
                if (window.T1_I18N) {
                    btn.textContent = next === 'dark' ? window.T1_I18N.t('theme.light') : window.T1_I18N.t('theme.dark');
                } else {
                    btn.textContent = next === 'dark' ? 'Modu Argia' : 'Modu Iluna';
                }
            }
        }
        document.addEventListener('DOMContentLoaded', function() {
            var cur = document.documentElement.getAttribute('data-theme') || 'light';
            var btn = document.getElementById('webThemeBtn');
            if (btn && !window.T1_I18N) btn.textContent = cur === 'dark' ? 'Modu Argia' : 'Modu Iluna';
        });
    </script>
</head>
<body>

    <!-- GOIBURUA -->
    <header>
        <div class="header-container">
            <!-- Ezkerrean: Jatetxearen Izena eta Nortasuna -->
            <div class="logo-area">
                <a href="index.php" class="header-brand-wrap" title="T1 Jatetxea - Hasierara Itzuli">
                    <img src="assets/img/t1_logo_platera.png?v=2" alt="T1 Jatetxea" class="header-logo-icon" width="62" height="62">
                    <div class="brand-text-block">
                        <h1>T1 JATETXEA</h1>
                        <span class="brand-subtitle" data-i18n="brand.subtitle">OSTERIA ETA PARRILLA · ITALO-EUSKALDUNA</span>
                    </div>
                </a>
            </div>

            <!-- Erdian: Nabigazio-menua -->
            <nav>
                <ul>
                    <li><a href="#karta" data-i18n="nav.menu">Karta</a></li>
                    <li><a href="#erreserba" data-i18n="nav.reserve">Erreserba</a></li>
                    <li><a href="#iritziak" data-i18n="nav.reviews">Iritziak</a></li>
                    <li><a href="#kontaktua" data-i18n="nav.contact">Kontaktua</a></li>
                </ul>
            </nav>

            <!-- Eskuinaldean: Hizkuntza + Gaia/Ezarpenak + API egoera -->
            <div class="header-right">
                <details class="lang-menu">
                    <summary class="lang-toggle" data-i18n-aria="lang.aria" aria-label="Hizkuntza aukeratu" title="Hizkuntza aukeratu">
                        <img id="currentLangFlag" src="assets/img/flags/eu.svg" alt="" class="lang-flag-icon" width="20" height="15" aria-hidden="true">
                        <span id="currentLangCode" class="lang-code">EU</span>
                        <svg class="lang-chevron" viewBox="0 0 20 20" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                            <path d="M6 8l4 4 4-4"></path>
                        </svg>
                    </summary>
                    <div class="lang-panel" role="menu" aria-label="Hizkuntzak">
                        <button type="button" class="lang-option active" role="menuitemradio" aria-checked="true" data-lang="eu" onclick="setWebLanguage('eu')">
                            <img src="assets/img/flags/eu.svg" alt="" class="lang-flag-icon" width="20" height="15" aria-hidden="true">
                            <span class="lang-opt-code">EU</span>
                            <span class="lang-opt-name">Euskara</span>
                        </button>
                        <button type="button" class="lang-option" role="menuitemradio" aria-checked="false" data-lang="es" onclick="setWebLanguage('es')">
                            <img src="assets/img/flags/es.svg" alt="" class="lang-flag-icon" width="20" height="15" aria-hidden="true">
                            <span class="lang-opt-code">ES</span>
                            <span class="lang-opt-name">Español</span>
                        </button>
                        <button type="button" class="lang-option" role="menuitemradio" aria-checked="false" data-lang="en" onclick="setWebLanguage('en')">
                            <img src="assets/img/flags/en.svg" alt="" class="lang-flag-icon" width="20" height="15" aria-hidden="true">
                            <span class="lang-opt-code">EN</span>
                            <span class="lang-opt-name">English</span>
                        </button>
                        <button type="button" class="lang-option" role="menuitemradio" aria-checked="false" data-lang="it" onclick="setWebLanguage('it')">
                            <img src="assets/img/flags/it.svg" alt="" class="lang-flag-icon" width="20" height="15" aria-hidden="true">
                            <span class="lang-opt-code">IT</span>
                            <span class="lang-opt-name">Italiano</span>
                        </button>
                        <button type="button" class="lang-option" role="menuitemradio" aria-checked="false" data-lang="zh" onclick="setWebLanguage('zh')">
                            <img src="assets/img/flags/zh.svg" alt="" class="lang-flag-icon" width="20" height="15" aria-hidden="true">
                            <span class="lang-opt-code">中文</span>
                            <span class="lang-opt-name">中文 (简体)</span>
                        </button>
                    </div>
                </details>
                <details class="settings-menu">
                    <summary class="settings-toggle" data-i18n-aria="settings.aria" aria-label="Ezarpenak" title="Ezarpenak">
                        <svg viewBox="0 1 24 24" width="24" height="24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                            <path d="M10 2.5h4l.5 2.2c.6.2 1.2.4 1.8.8l1.9-1.2L21 7l-1.2 2c.3.5.6 1.1.7 1.7l2.2.5v3.6l-2.2.5c-.1.6-.4 1.2-.7 1.7l1.2 2-2.8 2.7-1.9-1.2c-.6.4-1.2.6-1.8.8l-.5 2.2h-4l-.5-2.2c-.6-.2-1.2-.4-1.8-.8l-1.9 1.2L3 19l1.2-2c-.3-.5-.6-1.1-.7-1.7l-2.2-.5v-3.6l2.2-.5c.1-.6.4-1.2.7-1.7L3 7l2.8-2.7 1.9 1.2c.6-.4 1.2-.6 1.8-.8Z"></path>
                            <circle cx="12" cy="13" r="3.1"></circle>
                        </svg>
                    </summary>
                    <div class="settings-panel">
                        <button type="button" id="webThemeBtn" class="theme-toggle-btn" onclick="toggleWebTheme()">
                            Modu Iluna
                        </button>
                    </div>
                </details>
                <?php
                    if (!empty($api_online) && !empty($db_online)) {
                        $statusClass = 'online';
                        $statusText = 'API eta datu-basea konektatuta';
                    } elseif (!empty($api_online)) {
                        $statusClass = 'warning';
                        $statusText = 'APIak erantzuten du, baina datu-basearen konexioak edo egoera-egiaztapenak huts egin du';
                    } else {
                        $statusClass = 'offline';
                        $statusText = 'APIa ez dago eskuragarri; datu-basearen egoera ezezaguna da';
                    }
                ?>
                <span id="api-status" class="api-status-badge <?php echo $statusClass; ?>" role="status" tabindex="0" aria-label="<?php echo $statusText; ?>" title="<?php echo $statusText; ?>"></span>
            </div>
        </div>
    </header>

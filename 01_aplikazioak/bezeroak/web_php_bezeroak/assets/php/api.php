<?php
/**
 * JATETXEA - REST API Bezeroaren Funtzioak (api.php)
 * C# ASP.NET Core APIarekin komunikatzeko ardura du.
 */

// 1. APIaren Oinarrizko Helbidea
$api_base_url = getenv('API_BASE_URL');
if (!$api_base_url) {
    // Docker barruan bagaude 'jatetxea-api:5000' erabili, bestela ostalariaren 5050 ataka
    $api_base_url = (file_exists('/.dockerenv') || getenv('DOCKER_CONTAINER'))
        ? 'http://jatetxea-api:5000/api/v1'
        : 'http://localhost:5050/api/v1';
}

/**
 * C# REST APIari HTTP eskaera egiteko helper funtzio orokorra.
 *
 * @param string $method GET, POST, PUT, DELETE
 * @param string $url Eskaeraren helbide osoa
 * @param array<string, mixed>|null $payload Bidali beharreko datuak (POST/PUT denean)
 * @return array<string, mixed> Erantzunaren kodea, datuak eta erroreak
 */
function call_api(string $method, string $url, ?array $payload = null): array {
    $res = execute_http_request($method, $url, $payload);

    // Docker sareko jatetxea-api:5050 edo jatetxea-api:5000 erantzunik gabe badago, probatu alternatibak
    if (($res['status'] === 0 || $res['status'] >= 500) && preg_match('~jatetxea-api:(5000|5050)~', $url, $m)) {
        $origHostPort = $m[0];
        $fallbackHosts = ($m[1] === '5050')
            ? ['jatetxea-api:5000', 'host.docker.internal:5050', '127.0.0.1:5050']
            : ['jatetxea-api:5050', 'host.docker.internal:5050', '127.0.0.1:5050'];
        if (!empty($_SERVER['SERVER_ADDR']) && filter_var($_SERVER['SERVER_ADDR'], FILTER_VALIDATE_IP)) {
            $fallbackHosts[] = $_SERVER['SERVER_ADDR'] . ':5050';
        }
        foreach ($fallbackHosts as $hostPort) {
            $fallbackUrl = str_replace($origHostPort, $hostPort, $url);
            $resFallback = execute_http_request($method, $fallbackUrl, $payload);
            if ($resFallback['status'] > 0 && $resFallback['status'] < 500) {
                return $resFallback;
            }
        }
    }

    return $res;
}

/**
 * HTTP eskaera exekutatzen du cURL erabiliz (edo stream context bidez cURL ez badago).
 *
 * @param string $method HTTP metodoa (GET, POST, PUT, DELETE)
 * @param string $url Eskaeraren helbide osoa
 * @param array<string, mixed>|null $payload Bidali beharreko datuak
 * @return array<string, mixed> Erantzunaren datuak, egoera kodea eta erroreak
 */
function execute_http_request(string $method, string $url, ?array $payload = null): array {
    if (function_exists('curl_init')) {
        $ch = curl_init();
        curl_setopt($ch, CURLOPT_URL, $url);
        curl_setopt($ch, CURLOPT_RETURNTRANSFER, true);
        curl_setopt($ch, CURLOPT_CONNECTTIMEOUT_MS, 1500);
        curl_setopt($ch, CURLOPT_TIMEOUT_MS, 4000);
        curl_setopt($ch, CURLOPT_CUSTOMREQUEST, $method);

        $headers = [
            'Accept: application/json',
            'X-App-Id: web_php',
            'X-App-Name: Web PHP Frontend Publikoa'
        ];
        curl_setopt($ch, CURLOPT_USERAGENT, 'Jatetxea-Web-PHP/1.0 (Apache PHP 8.4)');

        if ($payload !== null) {
            $jsonData = json_encode($payload);
            curl_setopt($ch, CURLOPT_POSTFIELDS, $jsonData);
            $headers[] = 'Content-Type: application/json';
            $headers[] = 'Content-Length: ' . strlen($jsonData);
        }

        curl_setopt($ch, CURLOPT_HTTPHEADER, $headers);

        $result = curl_exec($ch);
        $http_code = curl_getinfo($ch, CURLINFO_HTTP_CODE);
        $err = curl_error($ch);
        unset($ch);

        return [
            'status' => $http_code,
            'data' => $result ? json_decode($result, true) : null,
            'raw' => $result,
            'error' => $err
        ];
    } else {
        // Fallback: file_get_contents stream context bidez
        $opts = [
            'http' => [
                'method' => $method,
                'timeout' => 2,
                'ignore_errors' => true,
                'header' => "Accept: application/json\r\n"
            ]
        ];

        if ($payload !== null) {
            $jsonData = json_encode($payload);
            $opts['http']['header'] .= "Content-Type: application/json\r\nContent-Length: " . strlen($jsonData) . "\r\n";
            $opts['http']['content'] = $jsonData;
        }

        $context = stream_context_create($opts);
        $result = @file_get_contents($url, false, $context);
        $http_code = 0;
        if (isset($http_response_header) && count($http_response_header) > 0) {
            if (preg_match('/HTTP\/\d\.\d\s+(\d+)/', $http_response_header[0], $matches)) {
                $http_code = (int)$matches[1];
            }
        }

        return [
            'status' => $http_code,
            'data' => $result ? json_decode($result, true) : null,
            'raw' => $result,
            'error' => $result === false ? 'HTTP eskaerak huts egin du' : ''
        ];
    }
}


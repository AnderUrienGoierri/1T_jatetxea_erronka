<?php
require_once __DIR__ . '/api.php';

header('Content-Type: application/json; charset=utf-8');
header('Cache-Control: no-store');

$health_url = str_replace('/api/v1', '/health', $api_base_url);
$res = call_api('GET', $health_url);

if ($res['status'] === 200 && is_array($res['data'])) {
    echo json_encode($res['data']);
    exit;
}

http_response_code($res['status'] >= 400 ? $res['status'] : 503);
echo json_encode([
    'status' => 'Unhealthy',
    'database' => 'Disconnected',
]);

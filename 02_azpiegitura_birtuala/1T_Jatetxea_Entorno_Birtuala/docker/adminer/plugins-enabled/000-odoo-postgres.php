<?php
// Adminer laguntzailea: zerbitzari/gidari lehenetsia aukeratzen du soilik.
// Segurtasunagatik EZ du pasahitz automatikorik injektatzen eta EZ du login() saltatzen.

if (empty($_GET) && empty($_POST)) {
    header('Location: ./?pgsql=db-odoo&username=odoo&db=jatetxea_odoo');
    exit;
}

if (isset($_GET['server']) && $_GET['server'] === 'db-odoo') {
    $params = $_GET;
    unset($params['server']);
    $params['pgsql'] = 'db-odoo';
    if (empty($params['username'])) {
        $params['username'] = 'odoo';
    }
    if (empty($params['db'])) {
        $params['db'] = 'jatetxea_odoo';
    }
    header('Location: ./?' . http_build_query($params));
    exit;
}

if (
    !empty($_POST['auth']['server']) &&
    $_POST['auth']['server'] === 'db-odoo' &&
    (!isset($_POST['auth']['driver']) || $_POST['auth']['driver'] === 'server')
) {
    $_POST['auth']['driver'] = 'pgsql';
}

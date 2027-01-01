<?php
/**
 * JATETXEA - Karta eta Plateren Atala (karta.php)
 *
 * @var array $platerak
 * @var array $ahalmenaMap
 */
$platerak = array_values(array_filter(
    $platerak ?? [],
    static fn($p) => !(isset($p['aktibo']) && !$p['aktibo'])
));
$ahalmenaMap = $ahalmenaMap ?? [];

$katFallbackMap = [
    'Sarrerakoa'    => 'sarrerakoa.jpg',
    'Lehena'        => 'lehena.jpg',
    'Pastak'        => 'lehena.jpg',
    'Bigarrena'     => 'bigarrena.jpg',
    'Postrea'       => 'postrea.jpg',
    'Edaria'        => 'ardoak.jpg',
    'Urak'          => 'urak.jpg',
    'Freskagarriak' => 'freskagarriak.jpg',
    'Garagardoak'   => 'garagardoak.jpg',
    'Sagardoak'     => 'sagardoak.jpg',
    'Ardoak'        => 'ardoak.jpg',
    'Kafeak'        => 'kafeak.jpg',
    'Infusioak'     => 'infusioak.jpg',
    'Likoreak'      => 'likoreak.jpg',
    'Konbinatuak'   => 'konbinatuak.jpg',
    'Koktailak'     => 'koktailak.jpg',
];

$edariKategoriak = [
    'Urak', 'Freskagarriak', 'Garagardoak', 'Sagardoak', 'Ardoak',
    'Kafeak', 'Infusioak', 'Likoreak', 'Konbinatuak', 'Koktailak'
];
$daudenEdariKat = [];
foreach ($platerak as $pl) {
    $k = (string)($pl['kategoria'] ?? '');
    if (in_array($k, $edariKategoriak, true)) {
        $daudenEdariKat[$k] = true;
    }
}
?>
        <!-- 1. KARTA ATALA (PHP ZERBITZARI-MAILAKO ERRENDERIZAZIOA) -->
        <section id="karta">
            <div class="section-header">
                <h2 data-i18n="menu.title">Gure Karta</h2>
                <p><span data-i18n="menu.subtitle">Bi munduetako lehengai gorenekin prestatua: euskal parrillako haragi eta arrainak, italiar pasta freskoak eta ardo hautatuak</span> (<?php echo count($platerak); ?> <span data-i18n="menu.totalSuffix">aukera</span>)</p>
            </div>

            <!-- Kategoria-iragazkiak -->
            <div class="kategoria-filters">
                <button type="button" class="filter-btn active" data-kategoria="Guztiak" data-i18n="cat.Guztiak">Guztiak</button>
                <button type="button" class="filter-btn" data-kategoria="Sarrerakoa" data-i18n="cat.Sarrerakoa">Sarrerakoak</button>
                <button type="button" class="filter-btn" data-kategoria="Lehena" data-i18n="cat.Lehena">Lehen Platerak</button>
                <button type="button" class="filter-btn" data-kategoria="Pastak" data-i18n="cat.Pastak">Pastak</button>
                <button type="button" class="filter-btn" data-kategoria="Bigarrena" data-i18n="cat.Bigarrena">Bigarren Platerak</button>
                <button type="button" class="filter-btn" data-kategoria="Postrea" data-i18n="cat.Postrea">Postreak</button>
                <button type="button" class="filter-btn" data-kategoria="Edaria" data-i18n="cat.Edaria">Edariak</button>
            </div>

            <!-- Edarien Azpikategoria-iragazkiak (Edariak hautatzean ikusgai) -->
            <div id="edari-azpikategoriak" class="kategoria-subfilters" style="display: none;">
                <button type="button" class="subfilter-btn active" data-edari-kat="Guztiak" data-i18n="cat.EdariGuztiak">Edari Guztiak</button>
                <?php foreach ($edariKategoriak as $ek): ?>
                    <?php if (empty($daudenEdariKat) || isset($daudenEdariKat[$ek])): ?>
                        <button type="button" class="subfilter-btn" data-edari-kat="<?php echo htmlspecialchars($ek, ENT_QUOTES, 'UTF-8'); ?>" data-i18n="cat.<?php echo htmlspecialchars($ek, ENT_QUOTES, 'UTF-8'); ?>"><?php echo htmlspecialchars($ek, ENT_QUOTES, 'UTF-8'); ?></button>
                    <?php endif; ?>
                <?php endforeach; ?>
            </div>

            <!-- Plateren Grid-a (PHP bidez zerbitzarian sortua) -->
            <div id="platerak-zerrenda" class="platerak-grid">
                <?php if (empty($platerak)): ?>
                    <p class="oharra-testua" data-i18n="menu.empty">Ez dago platerik erabilgarri edo REST APIa ez dago martxan.</p>
                <?php else: ?>
                    <?php foreach ($platerak as $p): ?>
                        <?php
                            $plateraId = (int)$p['id'];
                            $kategoriaRaw = (string)($p['kategoria'] ?? '');
                            $kategoria = htmlspecialchars($kategoriaRaw, ENT_QUOTES, 'UTF-8');
                            $izena = htmlspecialchars($p['izena'], ENT_QUOTES, 'UTF-8');
                            $deskribapena = htmlspecialchars($p['deskribapena'] ?? '', ENT_QUOTES, 'UTF-8');
                            $alergenoak = htmlspecialchars($p['alergenoak'] ?? '', ENT_QUOTES, 'UTF-8');
                            $prezioZenb = (float)($p['prezioa'] ?? $p['salmentaPrezioa'] ?? 0);
                            $prezioa = number_format($prezioZenb, 2, ',', '.') . ' €';
                            $denbora = (int)($p['prestatzeDenboraMin'] ?? 15);

                            $stockAhalmena = isset($ahalmenaMap[$plateraId]) ? $ahalmenaMap[$plateraId] : null;
                            $agortuta = ($stockAhalmena !== null && $stockAhalmena === 0);

                            $localImgAbs = __DIR__ . "/../img/platerak/platera_{$plateraId}.jpg";
                            $imgVer = file_exists($localImgAbs) ? (string)filemtime($localImgAbs) : '20270101';
                            $localFallbackRel = file_exists($localImgAbs)
                                ? "assets/img/platerak/platera_{$plateraId}.jpg?v={$imgVer}"
                                : "assets/img/kategoriak/" . ($katFallbackMap[$kategoriaRaw] ?? 'bigarrena.jpg');

                            $imageKey = $p['irudiErreferentzia'] ?? null;
                            if (is_string($imageKey) && preg_match('~\Aplaterak/[a-zA-Z0-9_-]+\.(?:jpg|jpeg|png|webp)\z~', $imageKey)) {
                                $platerImgRel = 'assets/php/irudia.php?key=' . rawurlencode($imageKey) . '&v=' . $imgVer;
                            } elseif (!empty($imageKey)) {
                                error_log("Plateraren irudi-erreferentzia baliogabea: {$plateraId}");
                                $platerImgRel = 'assets/img/t1_isotipoa.svg';
                            } else {
                                $platerImgRel = $localFallbackRel;
                            }
                        ?>
                        <div class="plater-card <?php echo $agortuta ? 'agortuta' : ''; ?>" data-kategoria="<?php echo $kategoria; ?>" data-platera-id="<?php echo $plateraId; ?>">
                            <div class="plater-img-wrap">
                                <img src="<?php echo htmlspecialchars($platerImgRel, ENT_QUOTES, 'UTF-8'); ?>"
                                     alt="<?php echo $izena; ?>"
                                     class="plater-img"
                                     loading="lazy"
                                     decoding="async"
                                     onerror="this.onerror=null;this.src='<?php echo htmlspecialchars($localFallbackRel, ENT_QUOTES, 'UTF-8'); ?>';">
                                <?php if ($agortuta): ?>
                                    <span class="plater-agortuta-overlay" data-i18n="menu.soldOut">Agortuta</span>
                                <?php endif; ?>
                            </div>
                            <div class="plater-body">
                                <div class="plater-header">
                                    <h3 class="plater-izena" data-orig-name="<?php echo $izena; ?>"><?php echo $izena; ?></h3>
                                    <span class="plater-prezioa"><?php echo $prezioa; ?></span>
                                </div>
                                <p class="plater-deskribapena" data-orig-desc="<?php echo $deskribapena; ?>"><?php echo $deskribapena; ?></p>

                                <?php if (!empty($alergenoak)): ?>
                                    <p class="plater-alergenoak" data-alergenoak="<?php echo $alergenoak; ?>">
                                        <strong>Alergenoak:</strong> <?php echo $alergenoak; ?>
                                    </p>
                                <?php endif; ?>

                                <?php if (!empty($p['osagaiak']) && is_array($p['osagaiak'])): ?>
                                    <div class="plater-osagaiak">
                                        <strong data-i18n="menu.ingredientsLabel">Osagaiak:</strong>
                                        <ul>
                                            <?php foreach ($p['osagaiak'] as $osagaia): ?>
                                                <li><?php echo htmlspecialchars($osagaia['lehengaiaIzena'], ENT_QUOTES, 'UTF-8'); ?></li>
                                            <?php endforeach; ?>
                                        </ul>
                                    </div>
                                <?php endif; ?>

                                <div class="plater-meta">
                                    <span class="kategoria-tag" data-kat-raw="<?php echo $kategoria; ?>"><?php echo $kategoria; ?></span>
                                    <?php if ($agortuta): ?>
                                        <span class="stock-tag agortuta" data-i18n="menu.soldOut">Agortuta</span>
                                    <?php endif; ?>
                                </div>
                            </div>
                        </div>
                    <?php endforeach; ?>
                <?php endif; ?>
            </div>
        </section>

<?php
/**
 * JATETXEA - Bezeroen Iritzien Atala (iritziak.php)
 *
 * @var array $iritziak
 * @var array $estatistikak
 * @var string|null $flash_iritzi_success
 * @var string|null $flash_iritzi_error
 */
$iritziak = $iritziak ?? [];
$estatistikak = $estatistikak ?? [];
$flash_iritzi_success = $flash_iritzi_success ?? null;
$flash_iritzi_error = $flash_iritzi_error ?? null;
?>
        <!-- 3. BEZEROEN IRITZIAK ATALA (PHP ZERBITZARI-MAILAKO ERRENDERIZAZIOA) -->
        <section id="iritziak">
            <div class="section-header">
                <h2 data-i18n="rev.title">Bezeroen Balorazioak</h2>
                <p data-i18n="rev.subtitle">Gure bezeroek partekatutako esperientziak eta iritziak</p>
            </div>

            <div class="iritziak-grid">
                <!-- Ezkerra: Estatistika orokorrak -->
                <div id="balorazio-estatistikak" class="estatistikak-kaxa">
                    <?php
                        $media = number_format((float)($estatistikak['batazBestekoBalorazioa'] ?? 0), 1);
                        $guztira = (int)($estatistikak['guztiraIritziak'] ?? 0);
                    ?>
                    <div class="estatistika-puntuazioa"><?php echo $media; ?></div>
                    <div class="estatistika-izarrak">
                        <?php
                            $borobildua = (int)round((float)$media);
                            for ($i = 1; $i <= 5; $i++) {
                                echo ($i <= $borobildua) ? '★' : '☆';
                            }
                        ?>
                    </div>
                    <div class="estatistika-guztira"><?php echo $guztira; ?> <span data-i18n="rev.countSuffix">bezeroren balorazioak</span></div>

                    <div class="izar-distribuzioa">
                        <?php
                            $mailak = [
                                5 => $estatistikak['bostIzarrak'] ?? 0,
                                4 => $estatistikak['lauIzarrak'] ?? 0,
                                3 => $estatistikak['hiruIzarrak'] ?? 0,
                                2 => $estatistikak['biIzarrak'] ?? 0,
                                1 => $estatistikak['izarBat'] ?? 0,
                                0 => $estatistikak['zeroIzar'] ?? 0
                            ];
                            foreach ($mailak as $izar => $kopurua):
                                $portzentaia = $guztira > 0 ? round(($kopurua / $guztira) * 100) : 0;
                        ?>
                            <div class="distribuzio-lerroa">
                                <span class="distribuzio-izarrak"><?php echo $izar; ?> ★</span>
                                <div class="barra-hutsik">
                                    <div class="barra-beteta" style="width: <?php echo $portzentaia; ?>%;"></div>
                                </div>
                                <span class="lerro-kopurua"><?php echo $kopurua; ?></span>
                            </div>
                        <?php endforeach; ?>
                    </div>
                </div>

                <!-- Eskuina: Iritzi zerrenda eta iritzi berria idazteko inprimakia -->
                <div>
                    <div class="iritziak-zerrenda-kaxa">
                        <h3 class="azken-iritziak-titulua"><span data-i18n="rev.latestTitle">Azken Iritziak</span> (<?php echo count($iritziak); ?>)</h3>
                        <div id="iritziak-zerrenda">
                            <?php if (empty($iritziak)): ?>
                                <p class="oharra-testua" data-i18n="rev.empty">Oraindik ez dago iritzirik. Izan zaitez lehena zure esperientzia partekatzen!</p>
                            <?php else: ?>
                                <?php foreach ($iritziak as $i): ?>
                                    <?php
                                        $bezeroa = htmlspecialchars($i['bezeroIzena'] ?? 'Bezeroa', ENT_QUOTES, 'UTF-8');
                                        $dataIritzi = htmlspecialchars(substr($i['sortzeData'] ?? '', 0, 10), ENT_QUOTES, 'UTF-8');
                                        $puntuak = (int)($i['balorazioa'] ?? 5);
                                        $testua = htmlspecialchars($i['testua'] ?? '', ENT_QUOTES, 'UTF-8');
                                    ?>
                                    <div class="iritzi-txartela">
                                        <div class="iritzi-goiburua">
                                            <strong class="iritzi-egilea">
                                                <?php echo $bezeroa; ?>
                                                <?php if (!empty($i['tiketZenbakia']) || !empty($i['egiaztatua'])): ?>
                                                    <span style="font-size:0.75em;color:#2D9D5B;margin-left:6px;">✓ <span data-i18n="rev.verified">Egiaztatua</span></span>
                                                <?php endif; ?>
                                            </strong>
                                            <span class="iritzi-data"><?php echo $dataIritzi; ?></span>
                                        </div>
                                        <div class="iritzi-izarrak">
                                            <?php
                                                for ($x = 1; $x <= 5; $x++) {
                                                    echo ($x <= $puntuak) ? '★' : '☆';
                                                }
                                            ?>
                                        </div>
                                        <?php if (!empty($testua)): ?>
                                            <p class="iritzi-testua"><?php echo $testua; ?></p>
                                        <?php endif; ?>
                                    </div>
                                <?php endforeach; ?>
                            <?php endif; ?>
                        </div>
                    </div>

                    <!-- Iritzia uzteko inprimakia -->
                    <div class="iritzi-form-kaxa">
                        <h4 class="iritzi-form-titulua" data-i18n="rev.formTitle">Utzi Zure Balorazioa</h4>
                        
                        <?php if (!empty($flash_iritzi_success)): ?>
                            <div class="alert-kaxa alert-arrakasta alert-ikusgai">
                                <?php echo htmlspecialchars($flash_iritzi_success, ENT_QUOTES, 'UTF-8'); ?>
                            </div>
                        <?php endif; ?>

                        <?php if (!empty($flash_iritzi_error)): ?>
                            <div class="alert-kaxa alert-errorea alert-ikusgai">
                                <?php echo htmlspecialchars($flash_iritzi_error, ENT_QUOTES, 'UTF-8'); ?>
                            </div>
                        <?php endif; ?>

                        <div id="iritzi-alerta" class="alert-kaxa"></div>

                        <form id="iritzi-form" method="POST" action="index.php#iritziak">
                            <input type="hidden" name="action" value="iritzia">
                            <input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($_SESSION['csrf_token'] ?? '', ENT_QUOTES, 'UTF-8'); ?>">

                            <div class="form-group">
                                <label for="iritzi-tiketa" data-i18n="rev.ticket">Tiket-kodea (*):</label>
                                <input type="text" name="iritzi_tiketa" id="iritzi-tiketa" class="form-control" data-i18n-placeholder="rev.ticketPh" placeholder="Adib. TK-20261214-0001 (ordainagirian agertzen dena)" required>
                            </div>
                            <div class="form-row">
                                <div class="form-group">
                                    <label for="iritzi-emaila" data-i18n="rev.email">E-posta helbidea (*):</label>
                                    <input type="email" name="iritzi_emaila" id="iritzi-emaila" class="form-control" data-i18n-placeholder="rev.emailPh" placeholder="zure.emaila@adibidea.eus" required>
                                </div>
                                <div class="form-group">
                                    <label for="iritzi-izena" data-i18n="rev.name">Izena:</label>
                                    <input type="text" name="iritzi_izena" id="iritzi-izena" class="form-control" data-i18n-placeholder="rev.namePh" placeholder="Zure izena">
                                </div>
                            </div>
                            <div class="form-group">
                                <label for="iritzi-balorazioa" data-i18n="rev.rating">Puntuazioa (*):</label>
                                <select name="iritzi_balorazioa" id="iritzi-balorazioa" class="form-control balorazio-select" required>
                                    <option value="5" data-i18n="rev.r5">★★★★★ - Bikaina (5/5)</option>
                                    <option value="4" data-i18n="rev.r4">★★★★☆ - Oso ona (4/5)</option>
                                    <option value="3" data-i18n="rev.r3">★★★☆☆ - Ona (3/5)</option>
                                    <option value="2" data-i18n="rev.r2">★★☆☆☆ - Hobetzekoa (2/5)</option>
                                    <option value="1" data-i18n="rev.r1">★☆☆☆☆ - Eskasa (1/5)</option>
                                    <option value="0" data-i18n="rev.r0">☆☆☆☆☆ - Oso txarra (0/5)</option>
                                </select>
                            </div>
                            <div class="form-group">
                                <label for="iritzi-testua" data-i18n="rev.comment">Iruzkina:</label>
                                <textarea name="iritzi_testua" id="iritzi-testua" class="form-control" rows="2" data-i18n-placeholder="rev.commentPh" placeholder="Nola joan da zure esperientzia?"></textarea>
                            </div>
                            <button type="submit" class="btn btn-secondary btn-block" data-i18n="rev.submit">Iritzia Bidali</button>
                        </form>
                    </div>
                </div>
            </div>
        </section>

<?php
/**
 * JATETXEA - Mahai Erreserben Atala (erreserbak.php)
 *
 * @var array $mahaiak
 * @var string|null $flash_success
 * @var string|null $flash_conflict
 * @var string|null $flash_error
 */
$mahaiak = array_values(array_filter(
    $mahaiak ?? [],
    static fn($m) => (int)($m['zenbakia'] ?? 0) !== 99
));
$flash_success = $flash_success ?? null;
$flash_conflict = $flash_conflict ?? null;
$flash_error = $flash_error ?? null;
?>
        <!-- 2. MAHAI ERRESERBA ATALA -->
        <section id="erreserba">
            <div class="section-header">
                <h2 data-i18n="res.title">Mahai Erreserba</h2>
                <p data-i18n="res.subtitle">Aukeratu zure data, txanda eta mahaia unean bertako baieztapenarekin</p>
            </div>

            <div class="erreserba-wrapper">
                <!-- Erreserba inprimakia -->
                <div class="erreserba-form-area">
                    <h3 data-i18n="res.formTitle">Erreserbaren Datuak</h3>
                    
                    <!-- PHP bidezko Alertak -->
                    <?php if (!empty($flash_success)): ?>
                        <div class="alert-kaxa alert-arrakasta alert-ikusgai">
                            <strong>Baieztatuta:</strong> <?php echo htmlspecialchars($flash_success, ENT_QUOTES, 'UTF-8'); ?>
                        </div>
                    <?php endif; ?>

                    <?php if (!empty($flash_conflict)): ?>
                        <div class="alert-kaxa alert-gatazka">
                            <strong>Gatazka (409):</strong> <?php echo htmlspecialchars($flash_conflict, ENT_QUOTES, 'UTF-8'); ?>
                        </div>
                    <?php endif; ?>

                    <?php if (!empty($flash_error)): ?>
                        <div class="alert-kaxa alert-errorea alert-ikusgai">
                            <?php echo htmlspecialchars($flash_error, ENT_QUOTES, 'UTF-8'); ?>
                        </div>
                    <?php endif; ?>

                    <div id="erreserba-alerta" class="alert-kaxa"></div>

                    <form id="erreserba-form" method="POST" action="index.php#erreserba">
                        <input type="hidden" name="action" value="erreserbatu">
                        <input type="hidden" name="csrf_token" value="<?php echo htmlspecialchars($_SESSION['csrf_token'] ?? '', ENT_QUOTES, 'UTF-8'); ?>">

                        <div class="form-row">
                            <div class="form-group">
                                <label for="erreserba-data" data-i18n="res.date">Data (*):</label>
                                <input type="date" name="data" id="erreserba-data" class="form-control" value="<?php echo date('Y-m-d'); ?>" required>
                            </div>
                            <div class="form-group">
                                <label for="erreserba-txanda" data-i18n="res.shift">Txanda (*):</label>
                                <select name="txanda" id="erreserba-txanda" class="form-control" required>
                                    <option value="Bazkaria_1" data-i18n="res.shift.b1">Bazkaria 1 (13:00 - 14:30)</option>
                                    <option value="Bazkaria_2" data-i18n="res.shift.b2">Bazkaria 2 (14:45 - 16:30)</option>
                                    <option value="Afaria_1" data-i18n="res.shift.a1">Afaria 1 (20:30 - 22:00)</option>
                                    <option value="Afaria_2" data-i18n="res.shift.a2">Afaria 2 (22:15 - 00:00)</option>
                                </select>
                            </div>
                        </div>

                        <div class="form-row">
                            <div class="form-group">
                                <label for="erreserba-pertsonak" data-i18n="res.guests">Mahaikide Kopurua (*):</label>
                                <input type="number" name="pertsona_kopurua" id="erreserba-pertsonak" class="form-control" min="1" max="20" value="2" required>
                            </div>
                            <div class="form-group">
                                <label for="erreserba-mahaia" data-i18n="res.table">Mahaia (*):</label>
                                <select name="mahaia_id" id="erreserba-mahaia" class="form-control" required>
                                    <?php if (empty($mahaiak)): ?>
                                        <option value="" data-i18n="res.tablePlaceholder">-- Hautatu mahaia --</option>
                                    <?php else: ?>
                                        <option value="" data-i18n="res.tablePlaceholder">-- Hautatu mahaia --</option>
                                        <?php foreach ($mahaiak as $m): ?>
                                            <?php $kok = htmlspecialchars($m['kokapena'] ?? 'Jantokia', ENT_QUOTES, 'UTF-8'); ?>
                                            <option value="<?php echo (int)$m['id']; ?>" data-zenb="<?php echo (int)$m['zenbakia']; ?>" data-edukiera="<?php echo (int)$m['edukiera']; ?>" data-kokapena="<?php echo $kok; ?>">
                                                M<?php echo (int)$m['zenbakia']; ?> (<?php echo (int)$m['edukiera']; ?> p. · <?php echo $kok; ?>)
                                            </option>
                                        <?php endforeach; ?>
                                    <?php endif; ?>
                                </select>
                            </div>
                        </div>

                        <div class="form-row">
                            <div class="form-group">
                                <label for="bezero-izena" data-i18n="res.firstName">Izena (*):</label>
                                <input type="text" name="bezero_izena" id="bezero-izena" class="form-control" data-i18n-placeholder="res.firstNamePh" placeholder="Adib. Ane" required>
                            </div>
                            <div class="form-group">
                                <label for="bezero-abizena" data-i18n="res.lastName">Abizena:</label>
                                <input type="text" name="bezero_abizena" id="bezero-abizena" class="form-control" data-i18n-placeholder="res.lastNamePh" placeholder="Adib. Iparragirre">
                            </div>
                        </div>

                        <div class="form-row">
                            <div class="form-group">
                                <label for="bezero-emaila" data-i18n="res.email">E-posta helbidea (*):</label>
                                <input type="email" name="bezero_emaila" id="bezero-emaila" class="form-control" data-i18n-placeholder="res.emailPh" placeholder="ane@adibidea.eus" required>
                            </div>
                            <div class="form-group">
                                <label for="bezero-telefonoa" data-i18n="res.phone">Telefonoa:</label>
                                <input type="tel" name="bezero_telefonoa" id="bezero-telefonoa" class="form-control" placeholder="600112233">
                            </div>
                        </div>

                        <div class="form-group">
                            <label for="erreserba-oharrak" data-i18n="res.notes">Oharrak edo Alergiak:</label>
                            <textarea name="erreserba_oharrak" id="erreserba-oharrak" class="form-control" rows="2" data-i18n-placeholder="res.notesPh" placeholder="Aulki gehigarria, ospakizuna, gluten intolerantea..."></textarea>
                        </div>

                        <button type="submit" id="btn-erreserbatu" class="btn btn-primary btn-block" data-i18n="res.submit">Erreserba Baieztatu</button>
                    </form>
                </div>

                <!-- Informazio osagarria eta arauak -->
                <div class="erreserba-info-area">
                    <div>
                        <h3 data-i18n="res.rulesTitle">Jantokiko Arauak eta Ordutegiak</h3>
                        <p class="arauak-azpititulua" data-i18n="res.rulesIntro">
                            Gure zerbitzua ahalik eta ondoen antolatzeko eta elikagaien alferrik galtzea saihesteko, mahai bakoitza txandaka kudeatzen da:
                        </p>
                        <ul class="txanden-ordutegiak">
                            <li><span data-i18n="res.shiftLabel.b1">Bazkaria 1:</span> <strong>13:00 - 14:30</strong></li>
                            <li><span data-i18n="res.shiftLabel.b2">Bazkaria 2:</span> <strong>14:45 - 16:30</strong></li>
                            <li><span data-i18n="res.shiftLabel.a1">Afaria 1:</span> <strong>20:30 - 22:00</strong></li>
                            <li><span data-i18n="res.shiftLabel.a2">Afaria 2:</span> <strong>22:15 - 00:00</strong></li>
                        </ul>
                    </div>

                    <div class="oharra-kaxa">
                        <strong data-i18n="res.importantPrefix">Garrantzitsua:</strong> <span data-i18n="res.importantBody">Mahai bererako eta txanda bererako eskaera bat baino gehiago jasotzen bada aldi berean, sistemak lehentasuna lehenengoari emango dio (409 Conflict kudeaketa transakzionala).</span>
                    </div>
                </div>
            </div>
        </section>

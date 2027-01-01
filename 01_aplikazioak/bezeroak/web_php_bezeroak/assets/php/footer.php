    <!-- OINA -->
    <footer>
        <div class="footer-container">
            <div class="footer-brand">
                <a href="index.php" class="footer-brand-link" aria-label="T1 Jatetxea">
                    <img src="assets/img/t1_logo_platera.png?v=2" alt="T1 Jatetxea" class="footer-logo-icon" width="56" height="56">
                </a>
                <span class="footer-title" data-i18n="footer.brandTitle">T1 Jatetxea · Osteria eta Parrilla</span>
                <p class="footer-slogan" data-i18n="footer.slogan">Bi tradizio, artisautza bakarra &mdash; Euskal Herria eta Italia sukalde berean.</p>
            </div>
            <p class="footer-copy">&copy; <?php echo date('Y'); ?> T1 Jatetxea · <span data-i18n="footer.rights">Eskubide guztiak erreserbatuta.</span></p>
        </div>
    </footer>

    <!-- MODULARIZATUTAKO JAVASCRIPT FITXATEGIAK (Interaktibitate arina eta iragazkiak) -->
    <script src="assets/js/config.js?v=<?php echo filemtime(__DIR__ . '/../js/config.js'); ?>"></script>
    <script src="assets/js/menu_translations.js?v=<?php echo filemtime(__DIR__ . '/../js/menu_translations.js'); ?>"></script>
    <script src="assets/js/i18n.js?v=<?php echo filemtime(__DIR__ . '/../js/i18n.js'); ?>"></script>
    <script src="assets/js/karta.js?v=<?php echo filemtime(__DIR__ . '/../js/karta.js'); ?>"></script>
    <script src="assets/js/iritziak.js?v=<?php echo filemtime(__DIR__ . '/../js/iritziak.js'); ?>"></script>
    <script src="assets/js/erreserbak.js"></script>
    <script src="assets/js/app.js?v=<?php echo filemtime(__DIR__ . '/../js/app.js'); ?>"></script>
</body>
</html>

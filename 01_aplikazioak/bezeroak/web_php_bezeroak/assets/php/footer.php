    <!-- OINA -->
    <footer>
        <div class="footer-container">
            <div class="footer-brand">
                <span class="footer-title">T1 Jatetxea · Osteria &amp; Parrilla</span>
                <p class="footer-slogan">Bi tradizio, artisautza bakarra &mdash; Euskal Herria eta Italia sukalde berean.</p>
            </div>
            <p class="footer-copy">&copy; <?php echo date('Y'); ?> T1 Jatetxea · Goierri Eskola. 3-Mailako Arkitektura (Web PHP, Desktop C# TPV, JavaFX KDS/BDS/Stock, C# REST API, MySQL 8.0).</p>
            <p class="footer-copy"><a href="assets/php/irudia.php?key=kredituak.html">Edarien irudien egileak eta lizentziak</a></p>
        </div>
    </footer>

    <!-- MODULARIZATUTAKO JAVASCRIPT FITXATEGIAK (Interaktibitate arina eta iragazkiak) -->
    <script src="assets/js/config.js?v=<?php echo filemtime(__DIR__ . '/../js/config.js'); ?>"></script>
    <script src="assets/js/karta.js?v=<?php echo filemtime(__DIR__ . '/../js/karta.js'); ?>"></script>
    <script src="assets/js/iritziak.js?v=<?php echo filemtime(__DIR__ . '/../js/iritziak.js'); ?>"></script>
    <script src="assets/js/erreserbak.js"></script>
    <script src="assets/js/app.js?v=<?php echo filemtime(__DIR__ . '/../js/app.js'); ?>"></script>
</body>
</html>

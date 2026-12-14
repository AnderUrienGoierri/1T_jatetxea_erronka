
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace _2MG3_1Erronka_TxatZerbitzaria.Klaseak
{
    public class BezeroKudeaketa
    {
        private readonly Bezeroa bezeroa;
        private readonly BezeroKudeatzailea kudeatzailea;

        public BezeroKudeaketa(
            Bezeroa bezeroa,
            BezeroKudeatzailea kudeatzailea)
        {
            this.bezeroa = bezeroa;
            this.kudeatzailea = kudeatzailea;
        }

        public void Exekutatu()
        {
            try
            {
                while (true)
                {
                    Mezua? mezua = bezeroa.Jaso();

                    if (mezua == null)
                        break;

                    KudeatuMezua(mezua);
                }
            }
            catch (IOException e)
            {
                Console.WriteLine(
                    "Konexioa amaitu da ("
                    + (bezeroa.ErabiltzaileIzena.Length > 0
                        ? bezeroa.ErabiltzaileIzena
                        : "saioa gabe")
                    + ").");
            }
            catch (SocketException e)
            {
                Console.WriteLine(
                    "Konexioa amaitu da ("
                    + (bezeroa.ErabiltzaileIzena.Length > 0
                        ? bezeroa.ErabiltzaileIzena
                        : "saioa gabe")
                    + ": " + e.Message + ").");
            }
            finally
            {
                bezeroa.Itxi();
                kudeatzailea.Kendu(bezeroa);

                if (bezeroa.SaioaMartxan)
                    kudeatzailea.ZerrendaBidali();
            }
        }

        private void KudeatuMezua(Mezua mezua)
        {
            var balioak = Protokoloa.EdukiaBurualdea(mezua);

            string mota = balioak.TryGetValue("mota", out string motaBalioa)
                ? motaBalioa.ToUpperInvariant()
                : "";

            if (mezua.Mota == Protokoloa.CONTROL)
            {
                KudeatuKontrola(mota, balioak);
                return;
            }

            if (mezua.Mota == Protokoloa.TEXT
                    || mezua.Mota == Protokoloa.EMOJI
                    || mezua.Mota == Protokoloa.AUDIO
                    || mezua.Mota == Protokoloa.IMAGE)
            {
                BideratuMezua(mezua, mota, balioak);
            }
        }

        private void KudeatuKontrola(
            string mota, Dictionary<string, string> balioak)
        {
            switch (mota)
            {
                case "SAIOA":
                    KudeatuSaioa(balioak);
                    break;

                case "TXAT_ESKAERA":
                    KudeatuTxatEskaera(balioak);
                    break;

                case "HISTORIA_ESK":
                    KudeatuHistoriaEskaera(balioak);
                    break;

                case "TESTUA":
                case "EMOJI":
                    BideratuMezua(
                        new Mezua(Protokoloa.CONTROL, Array.Empty<byte>()),
                        mota,
                        balioak);
                    break;
            }
        }

        private void KudeatuSaioa(Dictionary<string, string> balioak)
        {
            string izena = balioak.TryGetValue(
                "erabiltzailea", out string eskatutakoa)
                ? eskatutakoa.Trim()
                : "";

            var edukia = new Dictionary<string, string>
            {
                { "mota", "SAIOA_ERANTZUNA" }
            };

            bool ondoZabaldu = false;

            if (izena.Length == 0)
            {
                edukia["ondo"] = "ez";
                edukia["arrazoia"] = "Erabiltzailea falta da.";
            }
            else if (!kudeatzailea.IzenaLibre(izena))
            {
                edukia["ondo"] = "ez";
                edukia["arrazoia"] =
                    "Erabiltzailea dagoeneko martxan dago.";
            }
            else
            {
                bezeroa.ErabiltzaileIzena = izena;

                bezeroa.Rola = balioak.TryGetValue(
                    "rola", out string rolaEskatua)
                    ? rolaEskatua.Trim()
                    : "";

                Console.WriteLine(
                    "Txat apliakzioan saioa hasita: " + izena
                    + (bezeroa.Rola.Length > 0
                        ? " (rola: " + bezeroa.Rola + ")"
                        : ""));

                edukia["ondo"] = "bai";
                edukia["erabiltzailea"] = izena;

                ondoZabaldu = true;
            }

            byte[] datuak = Encoding.UTF8.GetBytes(
                Protokoloa.KodetuBalioak(edukia));

            bezeroa.Bidali(new Mezua(Protokoloa.CONTROL, datuak));

            if (ondoZabaldu)
            {
                // Bezeroari bere txatpribatuen zerrenda bidaltzen (jarduera
                // berritik zaharrera), bezeroak azken saiotako txatak
                // bere berriro ireki ditzan.
                var txatZerrenda = kudeatzailea.TxatPribatuakAzkenean(izena);

                if (txatZerrenda.Count > 0)
                {
                    var zerrendaBalioak = new Dictionary<string, string>
                    {
                        { "mota", "TXAT_ZERRENDA" },
                        { "zerrenda", string.Join(";", txatZerrenda) }
                    };

                    byte[] zerrendaDatuak = Encoding.UTF8.GetBytes(
                        Protokoloa.KodetuBalioak(zerrendaBalioak));

                    bezeroa.Bidali(new Mezua(Protokoloa.CONTROL, zerrendaDatuak));
                }

                kudeatzailea.ZerrendaBidali();
            }
        }

        private void KudeatuTxatEskaera(Dictionary<string, string> balioak)
        {
            if (!bezeroa.SaioaMartxan)
                return;

            string txatId = balioak.TryGetValue(
                "txatId", out string eskatutakoa)
                ? eskatutakoa
                : "";

            if (txatId.Length == 0)
                return;

            var helburuak = kudeatzailea.PzHelburuak(txatId);

            if (!helburuak.Contains(bezeroa.ErabiltzaileIzena))
                return;

            string beste = kudeatzailea.BesteIzena(txatId, bezeroa.ErabiltzaileIzena);

            if (beste.Length == 0)
                return;

            var erantzuna = new Dictionary<string, string>
            {
                { "mota", "TXAT_BERRIA" },
                { "igorlea", bezeroa.ErabiltzaileIzena },
                { "txatId", txatId }
            };

            byte[] datuak = Encoding.UTF8.GetBytes(
                Protokoloa.KodetuBalioak(erantzuna));

            kudeatzailea.BidaliHautatuei(
                new Mezua(Protokoloa.CONTROL, datuak),
                bezeroa,
                kudeatzailea.PzHelburuak(txatId));
        }

        private void KudeatuHistoriaEskaera(
            Dictionary<string, string> balioak)
        {
            if (!bezeroa.SaioaMartxan)
                return;

            string txatId = balioak.TryGetValue(
                "txatId", out string eskatutakoa)
                ? eskatutakoa
                : "";

            if (txatId.Length == 0)
                return;

            if (txatId.StartsWith(BezeroKudeatzailea.PZ))
            {
                var helburuak = kudeatzailea.PzHelburuak(txatId);

                if (!helburuak.Contains(bezeroa.ErabiltzaileIzena))
                    return;
            }

            Mezua? erantzuna = kudeatzailea.HistoriaErantzuna(txatId);

            if (erantzuna != null)
                bezeroa.Bidali(erantzuna);
        }

        private void BideratuMezua(
            Mezua mezua,
            string mota,
            Dictionary<string, string> balioak)
        {
            if (!bezeroa.SaioaMartxan)
                return;

            string txatId = balioak.TryGetValue(
                "txatId", out string eskatutakoa)
                ? eskatutakoa
                : "";

            if (txatId.Length == 0)
                return;

            string igorlea = bezeroa.ErabiltzaileIzena;
            string data = DateTime.Now.ToString("HH:mm");

            Mezua bidaltzeko = mezua;

            if (mezua.Mota == Protokoloa.TEXT
                    || mezua.Mota == Protokoloa.EMOJI
                    || mezua.Mota == Protokoloa.CONTROL)
            {
                var eguneratua = new Dictionary<string, string>();

                foreach (var pare in balioak)
                {
                    if (pare.Key.Equals("igorlea",
                            StringComparison.OrdinalIgnoreCase))
                        continue;

                    eguneratua[pare.Key] = pare.Value;
                }

                eguneratua["igorlea"] = igorlea;
                eguneratua["data"] = data;

                byte[] datuak = Encoding.UTF8.GetBytes(
                    Protokoloa.KodetuBalioak(eguneratua));

                bidaltzeko = new Mezua(Protokoloa.CONTROL, datuak);

                string testua = balioak.TryGetValue("testua", out string t)
                    ? t : "";
                string kodea = balioak.TryGetValue("kodea", out string k)
                    ? k : "";

                Console.WriteLine(
                    igorlea + " -> " + txatId + ": " + testua + kodea);

                kudeatzailea.HistoriaGorde(
                    txatId, mota.Length == 0 ? "TESTUA" : mota,
                    igorlea, testua, kodea, "");
            }
            else
            {
                string formatua = balioak.TryGetValue(
                    "formatua", out string f) ? f : "";
                string iraupena = balioak.TryGetValue(
                    "iraupena", out string i) ? i : "";
                string izena = balioak.TryGetValue(
                    "izena", out string iz) ? iz : "";

                Console.WriteLine(
                    igorlea + " -> " + txatId + ": " + mota
                    + " (" + mezua.Edukia.Length + " bytes)");

                // Historia-lerroan fitxategiaren izena gorde (testu eremuan)
                kudeatzailea.HistoriaGorde(
                    txatId, mota, igorlea, izena, "", iraupena);
            }

            if (BezeroKudeatzailea.TALDEA.Equals(
                    txatId, StringComparison.OrdinalIgnoreCase)
                    || txatId.StartsWith("GRUPO_",
                        StringComparison.OrdinalIgnoreCase))
            {
                // TALDEA eta GRUPO_<ROL>: taldeko mezuak, denek ikusi
                // ditzaten (baimen-murrizketarik gabe).
                kudeatzailea.BidaliDenei(bidaltzeko, bezeroa);
            }
            else if (txatId.StartsWith(BezeroKudeatzailea.PZ))
            {
                var helburuak = kudeatzailea.PzHelburuak(txatId);

                if (!helburuak.Contains(igorlea))
                {
                    Console.WriteLine(
                        "Baimenik gabe: " + igorlea + " ez da "
                        + txatId + " txatekoa.");
                    return;
                }

                kudeatzailea.BidaliHautatuei(
                    bidaltzeko,
                    bezeroa,
                    helburuak);
            }
        }
    }
}

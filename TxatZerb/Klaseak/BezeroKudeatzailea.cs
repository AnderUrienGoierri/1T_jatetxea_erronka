
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;

namespace _2MG3_1Erronka_TxatZerbitzaria.Klaseak
{
    public class BezeroKudeatzailea
    {
        public const string TALDEA = "TALDEA";
        public const string PZ = "PZ:";

        private const int HISTORIA_MAX = 50;

        private readonly List<Bezeroa> bezeroak = new List<Bezeroa>();

        private readonly Dictionary<string, List<string>> historia =
            new Dictionary<string, List<string>>(
                StringComparer.OrdinalIgnoreCase);

        public void Gehitu(Bezeroa bezeroa)
        {
            lock (bezeroak)
            {
                bezeroak.Add(bezeroa);
            }
        }

        public void Kendu(Bezeroa bezeroa)
        {
            lock (bezeroak)
            {
                bezeroak.Remove(bezeroa);
            }
        }

        public bool IzenaLibre(string izena)
        {
            lock (bezeroak)
            {
                foreach (var bezeroa in bezeroak)
                {
                    if (bezeroa.SaioaMartxan
                            && bezeroa.ErabiltzaileIzena.Equals(
                                izena,
                                StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public string ZerrendaTestua()
        {
            var izenak = new List<string>();

            lock (bezeroak)
            {
                foreach (var bezeroa in bezeroak)
                {
                    if (bezeroa.SaioaMartxan)
                        izenak.Add(bezeroa.ErabiltzaileIzena);
                }
            }

            return string.Join(";", izenak);
        }

        public void BidaliDenei(Mezua mezua, Bezeroa? igorlea = null)
        {
            BidaliHautatuei(mezua, igorlea, null);
        }

        /// <summary>
        /// Langile jakinak parte hartzen duen txatpribatuen zerrenda,
        /// jarduera hobearen arabera ordenatuta (berriena lehenengo).
        /// Historia sarrera-ordenean gordetzen denez, azken sarreraren
        /// indizeak erabiltzen luzatze-data bezala.
        /// </summary>
        public List<string> TxatPribatuakAzkenean(string izena)
        {
            var zerrenda = new List<(string txatId, int indizea)>();

            lock (historia)
            {
                foreach (var pare in historia)
                {
                    if (pare.Key.StartsWith(PZ,
                            StringComparison.OrdinalIgnoreCase)
                            && PzHelburuak(pare.Key).Contains(izena))
                    {
                        zerrenda.Add((pare.Key, pare.Value.Count));
                    }
                }
            }

            return zerrenda
                .OrderByDescending(x => x.indizea)
                .Select(x => x.txatId)
                .ToList();
        }

        public void ZerrendaBidali()
        {
            var balioak = new Dictionary<string, string>
            {
                { "mota", "ERABILTZAILEAK" },
                { "zerrenda", ZerrendaTestua() }
            };

            byte[] datuak = Encoding.UTF8.GetBytes(
                Protokoloa.KodetuBalioak(balioak));

            lock (bezeroak)
            {
                foreach (var bezeroa in bezeroak)
                {
                    try
                    {
                        bezeroa.Bidali(new Mezua(Protokoloa.CONTROL, datuak));
                    }
                    catch
                    {
                        bezeroa.Itxi();
                    }
                }
            }
        }

        public void BidaliHautatuei(
            Mezua mezua, Bezeroa? igorlea, HashSet<string>? helburuak)
        {
            List<Bezeroa> kopia;

            lock (bezeroak)
            {
                kopia = new List<Bezeroa>(bezeroak);
            }

            foreach (var bezeroa in kopia)
            {
                if (bezeroa == igorlea)
                    continue;

                if (helburuak != null
                        && !bezeroa.SaioaMartxan)
                {
                    continue;
                }

                if (helburuak != null
                        && !helburuak.Contains(
                            bezeroa.ErabiltzaileIzena))
                {
                    continue;
                }

                try
                {
                    bezeroa.Bidali(mezua);
                }
                catch
                {
                    bezeroa.Itxi();
                    Kendu(bezeroa);
                }
            }
        }

        public HashSet<string> PzHelburuak(string txatId)
        {
            var helburuak = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

            string izenak = txatId.StartsWith(PZ,
                    StringComparison.OrdinalIgnoreCase)
                ? txatId.Substring(PZ.Length)
                : "";

            foreach (var izena in izenak.Split('|'))
            {
                if (!izena.Trim().IsEmpty())
                    helburuak.Add(izena.Trim());
            }

            return helburuak;
        }

        public string BesteIzena(string txatId, string nor)
        {
            foreach (var izena in PzHelburuak(txatId))
            {
                if (!izena.Equals(nor, StringComparison.OrdinalIgnoreCase))
                    return izena;
            }

            return "";
        }

        public void HistoriaGorde(
            string txatId,
            string mota,
            string igorlea,
            string testua,
            string kodea,
            string iraupena)
        {
            lock (historia)
            {
                if (!historia.TryGetValue(
                        txatId,
                        out List<string> zerrenda))
                {
                    zerrenda = new List<string>();
                    historia[txatId] = zerrenda;
                }

                zerrenda.Add(BuildLerroa(
                    mota, igorlea, testua, kodea, iraupena));

                while (zerrenda.Count > HISTORIA_MAX)
                    zerrenda.RemoveAt(0);
            }
        }

        public Mezua? HistoriaErantzuna(string txatId)
        {
            List<string> zerrenda;

            lock (historia)
            {
                if (!historia.TryGetValue(txatId, out zerrenda))
                    zerrenda = new List<string>();
            }

            var balioak = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("mota", "HISTORIA"),
                new KeyValuePair<string, string>("txatId", txatId),
                new KeyValuePair<string, string>(
                    "zenbat", zerrenda.Count.ToString())
            };

            int i = 1;

            foreach (var lerroa in zerrenda)
            {
                balioak.Add(
                    new KeyValuePair<string, string>("m" + i, lerroa));
                i++;
            }

            var mapa = new Dictionary<string, string>();

            foreach (var pare in balioak)
                mapa[pare.Key] = pare.Value;

            byte[] datuak = Encoding.UTF8.GetBytes(
                Protokoloa.KodetuBalioak(mapa));

            return new Mezua(Protokoloa.CONTROL, datuak);
        }

        private string BuildLerroa(
            string mota,
            string igorlea,
            string testua,
            string kodea,
            string iraupena)
        {
            string data = DateTime.Now.ToString("HH:mm");

            return string.Join("|",
                mota,
                Uri.EscapeDataString(igorlea),
                Uri.EscapeDataString(testua),
                Uri.EscapeDataString(kodea),
                Uri.EscapeDataString(iraupena),
                data);
        }
    }

    public static class StringLaguntzailea
    {
        public static bool IsEmpty(this string testua)
        {
            return testua == null || testua.Length == 0;
        }
    }
}

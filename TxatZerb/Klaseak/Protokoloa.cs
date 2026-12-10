using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace _2MG3_1Erronka_TxatZerbitzaria.Klaseak
{
    public static class Protokoloa
    {
        public const byte TEXT = 1;
        public const byte EMOJI = 2;
        public const byte AUDIO = 3;
        public const byte IMAGE = 4;
        public const byte CONTROL = 5;

        private const int MAX_TAMAINA = 50 * 1024 * 1024;

        public static void Bidali(NetworkStream stream, Mezua mezua)
        {
            if (mezua.Edukia.Length > MAX_TAMAINA)
                throw new IOException("Mezua handiegia da.");

            if (mezua.Mota < TEXT || mezua.Mota > CONTROL)
                throw new IOException("Mezu mota ezezaguna.");

            byte[] cabecera = new byte[5];

            cabecera[0] = mezua.Mota;

            BinaryPrimitives.WriteInt32LittleEndian(
                cabecera.AsSpan(1),
                mezua.Edukia.Length
            );

            stream.Write(cabecera, 0, cabecera.Length);

            if (mezua.Edukia.Length > 0)
            {
                stream.Write(mezua.Edukia, 0, mezua.Edukia.Length);
            }
        }

        public static Mezua? Jaso(NetworkStream stream)
        {
            byte[] cabecera = new byte[5];

            if (!IrakurriKopurua(stream, cabecera, 0, 5))
                return null;

            byte mota = cabecera[0];

            int tamaina = BinaryPrimitives.ReadInt32LittleEndian(
                cabecera.AsSpan(1)
            );

            if (mota < TEXT || mota > CONTROL)
                throw new IOException("Mezu mota ezezaguna.");

            if (tamaina < 0 || tamaina > MAX_TAMAINA)
                throw new IOException("Mezuaren tamaina ez da baliozkoa.");

            byte[] edukia = new byte[tamaina];

            if (tamaina > 0)
            {
                if (!IrakurriKopurua(stream, edukia, 0, tamaina))
                    throw new IOException("Mezua osatu gabe dago.");
            }

            return new Mezua(mota, edukia);
        }

        private static bool IrakurriKopurua(
            NetworkStream stream,
            byte[] buffer,
            int hasiera,
            int kopurua)
        {
            int guztira = 0;

            while (guztira < kopurua)
            {
                int irakurrita = stream.Read(
                    buffer,
                    hasiera + guztira,
                    kopurua - guztira
                );

                if (irakurrita == 0)
                {
                    if (guztira == 0)
                        return false;

                    throw new IOException("Konexioa eten da.");
                }

                guztira += irakurrita;
            }

            return true;
        }

        public static string KodetuBalioak(IDictionary<string, string> balioak)
        {
            var sb = new StringBuilder();
            bool lehena = true;

            foreach (var pare in balioak)
            {
                if (!lehena)
                    sb.Append('\n');

                sb.Append(pare.Key);
                sb.Append('=');
                sb.Append(Uri.EscapeDataString(pare.Value ?? ""));

                lehena = false;
            }

            return sb.ToString();
        }

        public static Dictionary<string, string> DeskodetuBalioak(string testua)
        {
            var balioak = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrEmpty(testua))
                return balioak;

            foreach (var lerroa in testua.Split('\n'))
            {
                int pos = lerroa.IndexOf('=');

                if (pos <= 0)
                    continue;

                string gakoa = lerroa.Substring(0, pos);
                string balioa = lerroa.Substring(pos + 1);

                balioak[gakoa] = Desiesarazi(balioa);
            }

            return balioak;
        }

        public static string Desiesarazi(string balioa)
        {
            if (balioa == null)
                return "";

            try
            {
                return Uri.UnescapeDataString(balioa.Replace("+", "%20"));
            }
            catch
            {
                return balioa;
            }
        }

        public static Dictionary<string, string> EdukiaBurualdea(
            Mezua mezua)
        {
            if (mezua.Mota == AUDIO || mezua.Mota == IMAGE)
            {
                if (mezua.Edukia.Length < 4)
                    return new Dictionary<string, string>();

                int luzera = BinaryPrimitives.ReadInt32LittleEndian(
                    mezua.Edukia.AsSpan(0));

                if (luzera < 0 || 4 + luzera > mezua.Edukia.Length)
                    return new Dictionary<string, string>();

                string burualdeTestua = Encoding.UTF8.GetString(
                    mezua.Edukia, 4, luzera);

                return DeskodetuBalioak(burualdeTestua);
            }

            return DeskodetuBalioak(
                Encoding.UTF8.GetString(mezua.Edukia));
        }

        public static string BurualdeaTestuara(Dictionary<string, string> balioak)
        {
            return KodetuBalioak(balioak);
        }
    }
}

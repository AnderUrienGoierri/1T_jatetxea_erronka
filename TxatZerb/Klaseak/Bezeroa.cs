
using System;
using System.Net.Sockets;
using System.Text;

namespace _2MG3_1Erronka_TxatZerbitzaria.Klaseak
{
    public class Bezeroa
    {
        public TcpClient TcpClient { get; }
        public NetworkStream Stream { get; }

        public volatile string ErabiltzaileIzena = "";
        public volatile string Rola = "";     // SAIOA mezuan bidaltzen du bezeroak (API-ko Rola zutabea)

        private readonly object blokeoa = new object();

        public Bezeroa(TcpClient client)
        {
            TcpClient = client;
            Stream = client.GetStream();
        }

        public bool SaioaMartxan
        {
            get { return ErabiltzaileIzena.Length > 0; }
        }

        public Mezua? Jaso()
        {
            return Protokoloa.Jaso(Stream);
        }

        public void Bidali(Mezua mezua)
        {
            lock (blokeoa)
            {
                Protokoloa.Bidali(Stream, mezua);
            }
        }

        public void Itxi()
        {
            try { Stream.Close(); } catch { }
            try { TcpClient.Close(); } catch { }
        }
    }
}

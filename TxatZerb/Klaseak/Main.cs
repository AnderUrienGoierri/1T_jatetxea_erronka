using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Threading;

namespace _2MG3_1Erronka_TxatZerbitzaria.Klaseak
{
    public class Programa
    {
        public static void Main(string[] args)
        {
            var zerbitzaria = new Zerbitzaria(5555);
            var kudeatzailea = new BezeroKudeatzailea();

            zerbitzaria.Hasi();

            while (true)
            {
                try
                {
                    var tcpClient = zerbitzaria.OnartuBezeroa();

                    Console.WriteLine("Bezeroa onartuta.");

                    var bezeroa = new Bezeroa(tcpClient);

                    kudeatzailea.Gehitu(bezeroa);

                    var kudeaketa = new BezeroKudeaketa(
                        bezeroa,
                        kudeatzailea
                    );

                    new Thread(
                        new ThreadStart(kudeaketa.Exekutatu)
                    ).Start();
                }
                catch (SocketException ex)
                {
                    Console.WriteLine("Zerbitzariaren errorea: " + ex.Message);
                    break;
                }
            }
        }
    }
}


using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace _2MG3_1Erronka_TxatZerbitzaria.Klaseak
{
    public class Zerbitzaria
    {
        private readonly TcpListener entzulea;
        private readonly int portua;

        public Zerbitzaria(int portua)
        {
            this.portua = portua;
            entzulea = new TcpListener(IPAddress.Any, portua);
        }

        public void Hasi()
        {
            entzulea.Start();

            System.Console.WriteLine(
                $"Zerbitzaria martxan portuan: {portua}"
            );
        }

        public TcpClient OnartuBezeroa()
        {
            return entzulea.AcceptTcpClient();
        }

        public void Gelditu()
        {
            entzulea.Stop();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace _2MG3_1Erronka_TxatZerbitzaria.Klaseak
{
    public class Mezua
    {
        public byte Mota { get; set; }
        public byte[] Edukia { get; set; }

        public Mezua(byte mota, byte[] edukia)
        {
            Mota = mota;
            Edukia = edukia;
        }
    }
}



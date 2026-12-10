using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MySqlConnector;

/** namespace _2MG3_1Erronka_TxatZerbitzaria.Klaseak
{
    public static class DatuBaseKonexioa
    {
        private static readonly string konexioKatea =
            "Server=localhost;" +
            "Port=3306;" +
            "Database=IZENA_DB;" +
            "Uid=ERABILTZAILEA;" +
            "Pwd=PASAHITZA;" +
            "SslMode=None;";

        public static MySqlConnection KonexioaSortu()
        {
            return new MySqlConnection(konexioKatea);
        }

        public static bool KonexioaProbatu()
        {
            try
            {
                using (MySqlConnection konexioa = KonexioaSortu())
                {
                    konexioa.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    "Datu-basearen konexio errorea: " + ex.Message
                );

                return false;
            }
        }
    }
}
**/


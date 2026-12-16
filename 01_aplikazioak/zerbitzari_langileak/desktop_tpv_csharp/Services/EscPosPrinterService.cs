using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Text;

namespace Jatetxea.Desktop.Services;

/// <summary>
/// Windows-en instalatutako 80mm-ko ESC/POS inprimagailu termikora
/// zuzeneko (RAW) datuak bidaltzeko zerbitzua.
/// </summary>
public static class EscPosPrinterService
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DOCINFOW
    {
        [MarshalAs(UnmanagedType.LPWStr)]
        public string pDocName;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? pOutputFile;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string pDataType;
    }

    [DllImport("winspool.Drv", EntryPoint = "OpenPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool OpenPrinter(string szPrinter, out IntPtr hPrinter, IntPtr pd);

    [DllImport("winspool.Drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr hPrinter);

    [DllImport("winspool.Drv", EntryPoint = "StartDocPrinterW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool StartDocPrinter(IntPtr hPrinter, int level, [In] ref DOCINFOW di);

    [DllImport("winspool.Drv", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr hPrinter);

    [DllImport("winspool.Drv", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr hPrinter);

    [DllImport("winspool.Drv", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr hPrinter);

    [DllImport("winspool.Drv", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr hPrinter, IntPtr pBytes, int dwCount, out int dwWritten);

    /// <summary>
    /// Windows-en instalatutako inprimagailu termikoa bilatzen du.
    /// </summary>
    public static string? BilatuInprimagailuTermikoa()
    {
        string[] hobetsiak = ["POS-80C", "POS-80", "POS80", "IGGUAL", "THERMAL"];
        var instalatuak = PrinterSettings.InstalledPrinters.Cast<string>().ToList();

        foreach (var gakoa in hobetsiak)
        {
            var aurkitua = instalatuak.FirstOrDefault(p =>
                p.Contains(gakoa, StringComparison.OrdinalIgnoreCase));
            if (aurkitua is not null)
                return aurkitua;
        }

        var lehenetsia = new PrinterSettings().PrinterName;
        if (!string.IsNullOrWhiteSpace(lehenetsia) &&
            !lehenetsia.Contains("PDF", StringComparison.OrdinalIgnoreCase) &&
            !lehenetsia.Contains("XPS", StringComparison.OrdinalIgnoreCase))
        {
            return lehenetsia;
        }

        return null;
    }

    /// <summary>
    /// Tiketaren testua ESC/POS formatuan bidaltzen du inprimagailura eta papera mozten du.
    /// </summary>
    public static string InprimatuTiketa(string tiketTestua, string? inprimagailuIzena = null)
    {
        string? printerName = string.IsNullOrWhiteSpace(inprimagailuIzena)
            ? BilatuInprimagailuTermikoa()
            : inprimagailuIzena;

        if (string.IsNullOrWhiteSpace(printerName))
            throw new InvalidOperationException("Ez da ESC/POS inprimagailu termikorik aurkitu Windows-en.");

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Encoding enc;
        byte codePageCmd;
        try
        {
            enc = Encoding.GetEncoding(858); // CP858: Euro ikurra (€) barne
            codePageCmd = 19; // ESC t 19 -> PC858
        }
        catch
        {
            enc = Encoding.UTF8;
            codePageCmd = 0;
        }

        using var ms = new MemoryStream();
        // ESC @ (Hasieratu inprimagailua)
        ms.Write([0x1B, 0x40]);
        if (codePageCmd != 0)
        {
            // ESC t n (Karaktere-taula hautatu)
            ms.Write([0x1B, 0x74, codePageCmd]);
        }

        byte[] testuByteak = enc.GetBytes(tiketTestua.Replace("\r\n", "\n"));
        ms.Write(testuByteak);

        // Papera aurrera eraman moztu aurretik
        ms.Write(enc.GetBytes("\n\n\n\n\n"));

        // GS V 66 0 (Papera moztu)
        ms.Write([0x1D, 0x56, 0x42, 0x00]);

        BidaliRawByteak(printerName, ms.ToArray());
        return printerName;
    }

    private static void BidaliRawByteak(string printerName, byte[] bytes)
    {
        if (!OpenPrinter(printerName, out IntPtr hPrinter, IntPtr.Zero))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), $"Ezin izan da '{printerName}' inprimagailua ireki.");

        try
        {
            var di = new DOCINFOW
            {
                pDocName = "Jatetxea TPV Tiketa",
                pDataType = "RAW"
            };

            if (!StartDocPrinter(hPrinter, 1, ref di))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "StartDocPrinter errorea.");

            try
            {
                if (!StartPagePrinter(hPrinter))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "StartPagePrinter errorea.");

                try
                {
                    IntPtr pUnmanagedBytes = Marshal.AllocCoTaskMem(bytes.Length);
                    try
                    {
                        Marshal.Copy(bytes, 0, pUnmanagedBytes, bytes.Length);
                        if (!WritePrinter(hPrinter, pUnmanagedBytes, bytes.Length, out _))
                            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "WritePrinter errorea.");
                    }
                    finally
                    {
                        Marshal.FreeCoTaskMem(pUnmanagedBytes);
                    }
                }
                finally
                {
                    EndPagePrinter(hPrinter);
                }
            }
            finally
            {
                EndDocPrinter(hPrinter);
            }
        }
        finally
        {
            ClosePrinter(hPrinter);
        }
    }
}

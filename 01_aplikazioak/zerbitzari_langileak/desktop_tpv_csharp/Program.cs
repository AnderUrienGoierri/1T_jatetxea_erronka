namespace Jatetxea.Desktop;

static class Program
{
    [STAThread]
    static void Main()
    {
        try
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        }
        catch { }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Services.TpvLogger.Info("APP_HASI", "1T Jatetxea TPV aplikazioa abiarazi da.");
        Application.ApplicationExit += (_, _) => Services.TpvLogger.Info("APP_ITXI", "TPV aplikazioa itxi da.");
        Application.Run(new Forms.LoginForm());
    }
}

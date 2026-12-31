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

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            Services.TpvLogger.Errorea("UI_EXCEPTION", e.Exception.ToString());
            MessageBox.Show(
                $"Ustekabeko errorea gertatu da:\n{e.Exception.Message}",
                "T1 Jatetxea TPV - Errorea",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            string details = e.ExceptionObject?.ToString() ?? "Errore ezezaguna";
            Services.TpvLogger.Errorea("FATAL_EXCEPTION", details);
        };

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Services.TpvLogger.Info("APP_HASI", "1T Jatetxea TPV aplikazioa abiarazi da.");
        Application.ApplicationExit += (_, _) => Services.TpvLogger.Info("APP_ITXI", "TPV aplikazioa itxi da.");
        Application.Run(new Forms.LoginForm());
    }
}

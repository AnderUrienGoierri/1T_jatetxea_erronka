using Jatetxea.Desktop.Services;
using Jatetxea.Desktop.UI;

namespace Jatetxea.Desktop.Controls;

/// <summary>
/// TPV leihoetan berrerabiltzen den beheko egoera-barra (UserControl):
/// uneko langilea, API helbidea, egoera oharra eta eguneko .log fitxategia erakusten ditu.
/// </summary>
public class TpvEgoeraBarraControl : UserControl
{
    private readonly Label _lblLangilea;
    private readonly Label _lblApi;
    private readonly Label _lblLog;

    public TpvEgoeraBarraControl()
    {
        Height = 32;
        Dock = DockStyle.Bottom;
        BackColor = Theme.MarbleWhite;
        Padding = new Padding(12, 0, 12, 0);

        _lblLangilea = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Left,
            Width = 260,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = Theme.BodyFont(9f, bold: true),
            ForeColor = Theme.EspressoInk,
            Text = "Langilea: -"
        };

        _lblLog = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Right,
            Width = 240,
            TextAlign = ContentAlignment.MiddleRight,
            Font = Theme.MonoFont(8.5f, bold: false),
            ForeColor = Color.FromArgb(21, 128, 61),
            Text = $"Log: {TpvLogger.UnekoFitxategiIzena}"
        };

        _lblApi = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = Theme.BodyFont(8.8f, bold: false),
            ForeColor = Theme.WarmSlate,
            Text = "API: -"
        };

        Controls.Add(_lblApi);
        Controls.Add(_lblLangilea);
        Controls.Add(_lblLog);

        Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.StoneMist, 1f);
            e.Graphics.DrawLine(pen, 0, 0, Width, 0);
        };
    }

    public void EguneratuEgoera(string langilea, string rola, string apiUrl, string? egoeraOharra = null)
    {
        _lblLangilea.Text = string.IsNullOrWhiteSpace(rola)
            ? langilea
            : $"{langilea} ({rola})";

        _lblApi.Text = string.IsNullOrWhiteSpace(egoeraOharra)
            ? $"API: {apiUrl}"
            : $"API: {apiUrl} · {egoeraOharra}";

        _lblLog.Text = $"Log: {TpvLogger.UnekoFitxategiIzena}";
    }
}

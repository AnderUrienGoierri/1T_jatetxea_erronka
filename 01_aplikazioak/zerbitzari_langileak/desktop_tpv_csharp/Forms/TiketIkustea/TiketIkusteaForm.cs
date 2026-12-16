using System.Drawing.Drawing2D;
using Jatetxea.Desktop.Models;
using Jatetxea.Desktop.UI;

namespace Jatetxea.Desktop.Forms;

public partial class TiketIkusteaForm : BaseTpvForm
{
    private readonly OrdainketaErantzunaDto _ordainketa;

    /// <summary>
    /// Parameterless constructor for Visual Studio Form Designer.
    /// </summary>
    public TiketIkusteaForm() : this(new OrdainketaErantzunaDto())
    {
    }

    public TiketIkusteaForm(OrdainketaErantzunaDto ordainketa)
    {
        _ordainketa = ordainketa;

        InitializeComponent();

        // T1 Warm Hospitality v2.0 paleta + DoubleBuffering
        Theme.ApplyWarmHospitalityTheme(this);
        BackColor = Theme.WarmLinen;
        pnlKutxa.BackColor = Theme.WarmLinen;
        pnlBehea.BackColor = Theme.MarbleWhite;
        _txtTiket.Font = Theme.MonoFont(10f, bold: false);
        Theme.StyleButton(btnGorde, Theme.StoneMist, Theme.EspressoInk, Theme.WarmTaupe, radius: 10, fontSize: 10f);
        Theme.StyleButton(btnInprimatu, Theme.ChiantiPrimary, Theme.MarbleWhite, null, radius: 10, fontSize: 10f);
        Theme.StyleButton(btnItxi, Theme.EspressoInk, Theme.MarbleWhite, null, radius: 10, fontSize: 10f);

        if (!string.IsNullOrWhiteSpace(_ordainketa.TiketZenbakia))
        {
            Text = $"T1 Jatetxea - Tiket Fiskala ({_ordainketa.TiketZenbakia})";
            lblSub.Text = $"Tiket Zenbakia: {_ordainketa.TiketZenbakia} · {_ordainketa.Zenbatekoa:F2} € ({_ordainketa.Mota})";
        }

        // Tiketaren lerro-jauziak Windows CRLF formatura normalizatu (ez daitezen lerroak elkartu!)
        _txtTiket.WordWrap = false;
        _txtTiket.ScrollBars = ScrollBars.Both;
        _txtTiket.Text = (_ordainketa.TiketTestua ?? string.Empty)
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Replace("\n", Environment.NewLine);

        pnlBehea.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(226, 232, 240), 1.5f);
            e.Graphics.DrawLine(pen, 0, 0, pnlBehea.Width, 0);
        };

        btnGorde.Click += GordeTiketaFitxategian;
        btnInprimatu.Click += InprimatuSimulazioa;
        btnItxi.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };

        lblTit.Font = Theme.DisplayFont(13.5f);
        lblTit.ForeColor = Theme.MarbleWhite;
        lblSub.ForeColor = Theme.SuccessBg;

        Theme.AttachModalDpiAdaptation(this, 680, 700, 560, 520, () => { });
    }

    private void GordeTiketaFitxategian(object? sender, EventArgs e)
    {
        try
        {
            using var sfd = new SaveFileDialog
            {
                Title = "Gorde Jatetxeko Tiket Fiskala",
                Filter = "Testu Fitxategia (*.txt)|*.txt|Dokumentu Guztiak (*.*)|*.*",
                FileName = $"Tiket_{_ordainketa.TiketZenbakia}.txt"
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                File.WriteAllText(sfd.FileName, _ordainketa.TiketTestua);
                Services.TpvLogger.Info("TIKET_GORDE", $"Tiketa={_ordainketa.TiketZenbakia} Fitxategia={sfd.FileName}");
                MessageBox.Show(
                    $"Tiket fiskala arrakastaz gorde da:\n{sfd.FileName}",
                    "Tiketa Gordeta",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Errorea tiketa gordetzean: {ex.Message}", "Errorea", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void InprimatuSimulazioa(object? sender, EventArgs e)
    {
        try
        {
            string inprimagailua = Services.EscPosPrinterService.InprimatuTiketa(_ordainketa.TiketTestua);
            Services.TpvLogger.Info("TIKET_INPRIMATU", $"Tiketa={_ordainketa.TiketZenbakia} Kodea={_ordainketa.OperazioKodea} Zenbatekoa={_ordainketa.Zenbatekoa:F2} Inprimagailua={inprimagailua}");
            MessageBox.Show(
                $"Tiketa arrakastaz bidali da '{inprimagailua}' inprimagailura:\n\n" +
                $"Tiket zenbakia: {_ordainketa.TiketZenbakia}\n" +
                $"Operazio kodea: {_ordainketa.OperazioKodea}\n" +
                $"Totala: {_ordainketa.Zenbatekoa:F2} €",
                "Inprimagailu Termikoa",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Services.TpvLogger.Info("TIKET_INPRIMATU_ERR", ex.Message);
            MessageBox.Show(
                $"Errorea tiketa inprimatzean:\n{ex.Message}",
                "Inprimaketa Errorea",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}

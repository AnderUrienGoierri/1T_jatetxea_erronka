using Jatetxea.Desktop.Models;
using Jatetxea.Desktop.Services;
using Jatetxea.Desktop.UI;

namespace Jatetxea.Desktop.Forms;

/// <summary>
/// Aplikazioaren leiho nagusi bakarra (Shell).
/// Pantaila osoak behin eta berriz sortu eta itxi beharrean, bistak pnlEdukia panelaren barruan
/// trukatzen ditu (MahaiakForm eta ErreserbakForm cacheatuta), nabigazio azkarra eta fluidoa lortzeko.
/// </summary>
public partial class FormNagusia : BaseTpvForm
{
    private readonly LangileaDto _langilea;
    private readonly ApiService _api;
    private readonly TxatPresentziaZerbitzua _txatPresentzia;

    private MahaiakForm? _mahaiakView;
    private ErreserbakForm? _erreserbakView;
    private TiketakForm? _tiketakView;
    private Form? _unekoBista;

    public FormNagusia() : this(new LangileaDto { Id = 1, Izena = "Ane G.", Rola = "Zerbitzaria" }, new ApiService())
    {
    }

    public FormNagusia(LangileaDto langilea, ApiService api)
    {
        _langilea = langilea;
        _api = api;
        _txatPresentzia = new TxatPresentziaZerbitzua(_langilea, _api);
        _txatPresentzia.UnreadCountChanged += OnTxatUnreadChanged;

        InitializeComponent();

        Theme.ApplyWarmHospitalityTheme(this);
        BackColor = Theme.WarmLinen;
        menuStrip.BackColor = Theme.MarbleWhite;
        menuStrip.ForeColor = Theme.EspressoInk;
        menuStrip.Font = Theme.BodyFont(9.5f, bold: false);
        statusStrip.BackColor = Theme.MarbleWhite;
        statusStrip.ForeColor = Theme.WarmSlate;
        pnlEdukia.BackColor = Theme.WarmLinen;
        pnlEdukia.BringToFront();

        Text = $"T1 Jatetxea · TPV ({_langilea.Izena})";
        lblStatusLangilea.Text = $"{_langilea.Izena} ({_langilea.Rola})";
        lblStatusApi.Text = $"API: {_api.BaseUrl}";

        LotuMenua();

        Load += (_, _) =>
        {
            _txatPresentzia.Start();
            ErakutsiMahaiak();
        };
        FormClosed += (_, _) =>
        {
            _txatPresentzia.UnreadCountChanged -= OnTxatUnreadChanged;
            _txatPresentzia.Dispose();
            _mahaiakView?.Dispose();
            _erreserbakView?.Dispose();
            _tiketakView?.Dispose();
        };
    }

    private void LotuMenua()
    {
        mnuFreskatu.Click += (_, _) =>
        {
            if (_unekoBista == _mahaiakView)
                _mahaiakView?.FreskatuOrain();
            else if (_unekoBista == _erreserbakView)
                _erreserbakView?.FreskatuOrain();
            else if (_unekoBista == _tiketakView)
                _tiketakView?.FreskatuOrain();
        };
        mnuSaioaItxi.Click += (_, _) => Close();
        mnuIrten.Click += (_, _) => Application.Exit();

        mnuPantailaOsoa.Click += (_, _) =>
        {
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
        };
        mnuLeihoNormala.Click += (_, _) =>
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            WindowState = FormWindowState.Maximized;
        };

        mnuJangela.Click += (_, _) => { ErakutsiMahaiak(); _mahaiakView?.HautatuEremua("Jangela Nagusia"); };
        mnuTerraza.Click += (_, _) => { ErakutsiMahaiak(); _mahaiakView?.HautatuEremua("Terraza"); };
        mnuBarra.Click += (_, _) => { ErakutsiMahaiak(); _mahaiakView?.HautatuEremua("Barra"); };
        mnuVip.Click += (_, _) => { ErakutsiMahaiak(); _mahaiakView?.HautatuEremua("VIP"); };
        mnuGuztiak.Click += (_, _) => { ErakutsiMahaiak(); _mahaiakView?.HautatuEremua("Guztiak"); };

        mnuErreserbakIkusi.Click += (_, _) => ErakutsiErreserbak();
        mnuTiketakIkusi.Click += (_, _) => ErakutsiTiketak();
        mnuTxataIreki.Click += (_, _) => IrekiTxata();
        mnuHoniBuruz.Click += (_, _) =>
        {
            MessageBox.Show(
                $"1T Jatetxea · TPV\nErabiltzailea: {_langilea.Izena} ({_langilea.Rola})\nAPI: {_api.BaseUrl}",
                "1T Jatetxea TPV",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        };
    }

    private void TxertatuBista(Form bista, string izenburua)
    {
        if (IsDisposed) return;

        pnlEdukia.SuspendLayout();
        if (_unekoBista != null && _unekoBista != bista)
        {
            _unekoBista.Hide();
            if (_unekoBista != _mahaiakView && _unekoBista != _erreserbakView && _unekoBista != _tiketakView)
            {
                pnlEdukia.Controls.Remove(_unekoBista);
                _unekoBista.Dispose();
            }
        }

        if (!pnlEdukia.Controls.Contains(bista))
        {
            bista.TopLevel = false;
            bista.FormBorderStyle = FormBorderStyle.None;
            bista.WindowState = FormWindowState.Normal;
            bista.Dock = DockStyle.Fill;
            pnlEdukia.Controls.Add(bista);
        }

        _unekoBista = bista;
        bista.Show();
        bista.BringToFront();
        pnlEdukia.ResumeLayout(true);

        lblStatusBista.Text = izenburua;
        Text = $"T1 Jatetxea · {izenburua} ({_langilea.Izena})";
    }

    public void ErakutsiMahaiak()
    {
        if (_mahaiakView == null || _mahaiakView.IsDisposed)
        {
            _mahaiakView = new MahaiakForm(_langilea, _api, _txatPresentzia)
            {
                NabigatuEskaerara = (mahaia, pax) => ErakutsiEskaera(mahaia, pax),
                NabigatuXehetasunetara = mahaia => ErakutsiXehetasunak(mahaia),
                NabigatuErreserbetara = () => ErakutsiErreserbak(),
                NabigatuTiketetara = () => ErakutsiTiketak(),
                SaioaItxiEkintza = () => Close(),
                ErakutsiGoikoMenua = false
            };
        }
        else
        {
            _mahaiakView.FreskatuOrain();
        }

        TxertatuBista(_mahaiakView, "Mahaiak");
    }

    public void ErakutsiErreserbak()
    {
        var mahaiak = _mahaiakView?.UnekoMahaiak ?? new List<MahaiaDto>();
        if (_erreserbakView == null || _erreserbakView.IsDisposed)
        {
            _erreserbakView = new ErreserbakForm(_langilea, _api, mahaiak)
            {
                ItzuliMahaietara = () => ErakutsiMahaiak()
            };
        }
        else
        {
            _erreserbakView.FreskatuOrain();
        }

        TxertatuBista(_erreserbakView, "Erreserbak");
    }

    public void ErakutsiTiketak()
    {
        if (_tiketakView == null || _tiketakView.IsDisposed)
        {
            _tiketakView = new TiketakForm(_langilea, _api)
            {
                ItzuliMahaietara = () => ErakutsiMahaiak()
            };
        }
        else
        {
            _tiketakView.FreskatuOrain();
        }

        TxertatuBista(_tiketakView, "Tiketak");
    }

    public void ErakutsiEskaera(MahaiaDto mahaia, int pertsonaKopurua)
    {
        var formEskaera = new EskaeraForm(mahaia, _langilea, _api, pertsonaKopurua);
        formEskaera.FormClosed += (_, _) =>
        {
            if (IsDisposed) return;
            if (formEskaera.EskaeraSortuta)
            {
                _mahaiakView?.FreskatuOrain();
                ErakutsiXehetasunak(mahaia);
            }
            else
            {
                ErakutsiMahaiak();
            }
        };
        TxertatuBista(formEskaera, $"Mahaia {mahaia.Zenbakia} · Eskaera Berria");
    }

    public void ErakutsiXehetasunak(MahaiaDto mahaia)
    {
        var formXehetasunak = new MahaiaXehetasunakForm(mahaia, _langilea, _api);
        formXehetasunak.FormClosed += (_, _) =>
        {
            if (IsDisposed) return;
            ErakutsiMahaiak();
        };
        TxertatuBista(formXehetasunak, $"Mahaia {mahaia.Zenbakia} · Xehetasunak");
    }

    private void OnTxatUnreadChanged(int count)
    {
        if (IsDisposed) return;
        BeginInvoke(() =>
        {
            if (IsDisposed) return;
            mnuTxataIreki.Text = count > 0 ? $"Barne Txata (TCP) ({count})" : "Barne Txata (TCP)";
            mnuTxata.Text = count > 0 ? $"&Txata ({count})" : "&Txata";
        });
    }

    private void IrekiTxata()
    {
        using var txataForm = new TxataForm(_langilea, _api, _txatPresentzia);
        txataForm.ShowDialog(this);
    }
}

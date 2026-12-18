using System.Text;
using Jatetxea.Desktop.Models;
using Jatetxea.Desktop.Services;
using Jatetxea.Desktop.UI;

namespace Jatetxea.Desktop.Forms;

/// <summary>
/// Kobratutako eskaera eta tiket fiskal guztiak kontsultatzeko, iragazteko,
/// gordetzeko eta berriz inprimatzeko bista nagusia (TPV).
/// </summary>
public class TiketakForm : BaseTpvForm
{
    private readonly LangileaDto _langilea;
    private readonly ApiService _api;

    private List<EskaeraDto> _eskaeraGuztiak = new();
    private List<EskaeraDto> _eskaeraIragaziak = new();
    private readonly Dictionary<int, OrdainketaErantzunaDto?> _ordainketaCache = new();
    private OrdainketaErantzunaDto? _unekoOrdainketa;
    private EskaeraDto? _unekoEskaera;
    private bool _kargatzen;

    private Panel _pnlHeader = null!;
    private Label _lblTit = null!;
    private Label _lblSub = null!;
    private Button _btnAtzera = null!;
    private Button _btnFreskatu = null!;

    private Panel _pnlToolbar = null!;
    private TextBox _txtBilatu = null!;
    private CheckBox _chkDataGuztiak = null!;
    private DateTimePicker _dtpData = null!;
    private Label _lblLaburpena = null!;

    private SplitContainer _splitMain = null!;
    private DataGridView _dgvTiketak = null!;

    private Panel _pnlTiketInfo = null!;
    private Label _lblTiketZenbakia = null!;
    private Label _lblTiketMeta = null!;
    private TextBox _txtTiketTestua = null!;
    private Panel _pnlEkintzak = null!;
    private Button _btnGorde = null!;
    private Button _btnInprimatu = null!;
    private Button _btnIrekiModal = null!;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Action? ItzuliMahaietara { get; set; }

    public TiketakForm() : this(new LangileaDto(), new ApiService())
    {
    }

    public TiketakForm(LangileaDto langilea, ApiService api)
    {
        _langilea = langilea;
        _api = api;

        EraikiInterfazea();
        Theme.ApplyWarmHospitalityTheme(this);
        AplikatuEstiloa();

        Load += async (_, _) => await KargatuTiketakAsync(behartu: true);
    }

    public void FreskatuOrain() => _ = KargatuTiketakAsync(behartu: true);

    private void EraikiInterfazea()
    {
        Text = "T1 Jatetxea · Tiketak";
        BackColor = Theme.WarmLinen;

        // ── Goiko goiburua (ErreserbakForm-en estilo bera) ─────────────────────
        _pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            BackColor = Theme.ChiantiPrimary,
            Padding = new Padding(24, 12, 24, 12),
            MinimumSize = new Size(0, 88),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };

        var tblHeader = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            AutoSize = true
        };
        tblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var tblTitles = new TableLayoutPanel
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        tblTitles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblTitles.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblTitles.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblTit = new Label
        {
            Text = "Tiketak eta Ordainketak (TPV)",
            AutoSize = true,
            Font = Theme.DisplayFont(14f),
            ForeColor = Theme.MarbleWhite,
            Margin = new Padding(0, 0, 0, 2)
        };

        string langileTestua = string.IsNullOrWhiteSpace(_langilea.Izena)
            ? "Kobratutako eskaera eta tiket fiskal guztiak"
            : $"Kudeatzailea: {_langilea.Izena} ({_langilea.Rola}) · Kobratutako eskaera eta tiket fiskal guztiak";

        _lblSub = new Label
        {
            Text = langileTestua,
            AutoSize = true,
            Font = Theme.BodyFont(9.5f),
            ForeColor = Color.FromArgb(254, 205, 211),
            Margin = new Padding(0)
        };

        tblTitles.Controls.Add(_lblTit, 0, 0);
        tblTitles.Controls.Add(_lblSub, 0, 1);

        var pnlButtons = new FlowLayoutPanel
        {
            Anchor = AnchorStyles.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(12, 0, 0, 0)
        };

        _btnAtzera = new Button
        {
            Text = "← Mahaiak",
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(110, 40),
            Padding = new Padding(14, 6, 14, 6),
            Margin = new Padding(0, 0, 10, 0)
        };
        _btnAtzera.Click += (_, _) =>
        {
            if (ItzuliMahaietara != null)
                ItzuliMahaietara();
            else
                Close();
        };

        _btnFreskatu = new Button
        {
            Text = "Freskatu",
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(110, 40),
            Padding = new Padding(14, 6, 14, 6),
            Margin = new Padding(0)
        };
        _btnFreskatu.Click += async (_, _) => await KargatuTiketakAsync(behartu: true);

        pnlButtons.Controls.Add(_btnAtzera);
        pnlButtons.Controls.Add(_btnFreskatu);

        tblHeader.Controls.Add(tblTitles, 0, 0);
        tblHeader.Controls.Add(pnlButtons, 1, 0);
        _pnlHeader.Controls.Add(tblHeader);

        // ── Iragazki eta laburpen barra ──────────────────────────────────────
        _pnlToolbar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            BackColor = Theme.MarbleWhite,
            Padding = new Padding(24, 10, 24, 10)
        };
        _pnlToolbar.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.WarmTaupe, 1.2f);
            e.Graphics.DrawLine(pen, 0, _pnlToolbar.Height - 1, _pnlToolbar.Width, _pnlToolbar.Height - 1);
        };

        var flowToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        var lblBilatu = new Label
        {
            Text = "Bilatu:",
            AutoSize = true,
            Font = Theme.BodyFont(9.5f, bold: true),
            ForeColor = Theme.EspressoInk,
            Margin = new Padding(0, 9, 8, 0)
        };

        _txtBilatu = new TextBox
        {
            Width = 240,
            Font = Theme.BodyFont(10f),
            PlaceholderText = "Eskaera #, mahaia, zerbitzaria...",
            Margin = new Padding(0, 4, 20, 0)
        };
        _txtBilatu.TextChanged += (_, _) => AplikatuIragazkiak();

        _chkDataGuztiak = new CheckBox
        {
            Text = "Egun guztiak",
            Checked = true,
            AutoSize = true,
            Font = Theme.BodyFont(9.5f, bold: true),
            ForeColor = Theme.EspressoInk,
            Margin = new Padding(0, 8, 12, 0)
        };
        _chkDataGuztiak.CheckedChanged += (_, _) =>
        {
            _dtpData.Enabled = !_chkDataGuztiak.Checked;
            AplikatuIragazkiak();
        };

        _dtpData = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Width = 130,
            Enabled = false,
            Font = Theme.BodyFont(9.5f),
            Margin = new Padding(0, 5, 16, 0)
        };
        _dtpData.ValueChanged += (_, _) => AplikatuIragazkiak();

        _lblLaburpena = new Label
        {
            Dock = DockStyle.Right,
            AutoSize = false,
            Width = 340,
            TextAlign = ContentAlignment.MiddleRight,
            Font = Theme.BodyFont(9.5f, bold: true),
            ForeColor = Theme.ChiantiPrimary,
            Text = "Kargatzen..."
        };

        flowToolbar.Controls.Add(lblBilatu);
        flowToolbar.Controls.Add(_txtBilatu);
        flowToolbar.Controls.Add(_chkDataGuztiak);
        flowToolbar.Controls.Add(_dtpData);

        _pnlToolbar.Controls.Add(_lblLaburpena);
        _pnlToolbar.Controls.Add(flowToolbar);

        // ── Eduki nagusia: Ezkerrean zerrenda, Eskuinean tiketa ───────────────
        _splitMain = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 560,
            BackColor = Theme.WarmTaupe,
            SplitterWidth = 2
        };

        // Ezkerreko panela (DataGridView)
        var pnlLeft = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.WarmLinen,
            Padding = new Padding(20, 16, 12, 20)
        };

        _dgvTiketak = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Theme.MarbleWhite,
            BorderStyle = BorderStyle.FixedSingle,
            GridColor = Theme.WarmTaupe,
            EnableHeadersVisualStyles = false,
            RowTemplate = { Height = 42 }
        };
        _dgvTiketak.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colEskaera",
            HeaderText = "Eskaera",
            FillWeight = 16
        });
        _dgvTiketak.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colMahaia",
            HeaderText = "Mahaia",
            FillWeight = 18
        });
        _dgvTiketak.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colZerbitzaria",
            HeaderText = "Zerbitzaria",
            FillWeight = 24
        });
        _dgvTiketak.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colData",
            HeaderText = "Data",
            FillWeight = 24
        });
        _dgvTiketak.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colTotala",
            HeaderText = "Totala",
            FillWeight = 18,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvTiketak.SelectionChanged += async (_, _) => await ErakutsiHautatutakoTiketaAsync();

        pnlLeft.Controls.Add(_dgvTiketak);
        _splitMain.Panel1.Controls.Add(pnlLeft);

        // Eskuineko panela (Tiket xehetasuna + 80mm aurrebista + botoiak)
        var pnlRight = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.WarmLinen,
            Padding = new Padding(12, 16, 20, 20)
        };

        _pnlTiketInfo = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = Theme.MarbleWhite,
            Padding = new Padding(16, 12, 16, 12)
        };
        _pnlTiketInfo.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.WarmTaupe, 1.2f);
            e.Graphics.DrawRectangle(pen, 0, 0, _pnlTiketInfo.Width - 1, _pnlTiketInfo.Height - 1);
        };

        _lblTiketZenbakia = new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Font = Theme.DisplayFont(12f),
            ForeColor = Theme.EspressoInk,
            Text = "Hautatu tiket bat zerrendatik"
        };

        _lblTiketMeta = new Label
        {
            Dock = DockStyle.Fill,
            Font = Theme.BodyFont(9f),
            ForeColor = Theme.WarmSlate,
            Text = "Eskaeraren ordainketa-datuak eta 80mm-ko tiket fiskala hemen agertuko dira."
        };

        _pnlTiketInfo.Controls.Add(_lblTiketMeta);
        _pnlTiketInfo.Controls.Add(_lblTiketZenbakia);

        _pnlEkintzak = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 62,
            BackColor = Theme.MarbleWhite,
            Padding = new Padding(14, 10, 14, 10)
        };
        _pnlEkintzak.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.WarmTaupe, 1.2f);
            e.Graphics.DrawRectangle(pen, 0, 0, _pnlEkintzak.Width - 1, _pnlEkintzak.Height - 1);
        };

        var flowEkintzak = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };

        _btnIrekiModal = new Button
        {
            Text = "Leihoan Ireki",
            AutoSize = true,
            MinimumSize = new Size(126, 40),
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 0, 10, 0),
            Enabled = false
        };
        _btnIrekiModal.Click += (_, _) =>
        {
            if (_unekoOrdainketa == null) return;
            using var modal = new TiketIkusteaForm(_unekoOrdainketa);
            modal.ShowDialog(this);
        };

        _btnGorde = new Button
        {
            Text = "Gorde .TXT",
            AutoSize = true,
            MinimumSize = new Size(120, 40),
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 0, 10, 0),
            Enabled = false
        };
        _btnGorde.Click += GordeTiketaFitxategian;

        _btnInprimatu = new Button
        {
            Text = "Inprimatu (80mm)",
            AutoSize = true,
            MinimumSize = new Size(146, 40),
            Padding = new Padding(14, 6, 14, 6),
            Margin = new Padding(0),
            Enabled = false
        };
        _btnInprimatu.Click += InprimatuSimulazioa;

        flowEkintzak.Controls.Add(_btnIrekiModal);
        flowEkintzak.Controls.Add(_btnGorde);
        flowEkintzak.Controls.Add(_btnInprimatu);
        _pnlEkintzak.Controls.Add(flowEkintzak);

        var pnlTiketBox = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.MarbleWhite,
            Padding = new Padding(16, 12, 16, 12)
        };
        pnlTiketBox.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.WarmTaupe, 1.2f);
            e.Graphics.DrawRectangle(pen, 0, 0, pnlTiketBox.Width - 1, pnlTiketBox.Height - 1);
        };

        _txtTiketTestua = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.MarbleWhite,
            ForeColor = Theme.EspressoInk,
            Font = Theme.MonoFont(9.5f),
            WordWrap = false,
            ScrollBars = ScrollBars.Both
        };
        pnlTiketBox.Controls.Add(_txtTiketTestua);

        var spacerTop = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Theme.WarmLinen };
        var spacerBottom = new Panel { Dock = DockStyle.Bottom, Height = 10, BackColor = Theme.WarmLinen };

        pnlRight.Controls.Add(pnlTiketBox);
        pnlRight.Controls.Add(spacerTop);
        pnlRight.Controls.Add(spacerBottom);
        pnlRight.Controls.Add(_pnlTiketInfo);
        pnlRight.Controls.Add(_pnlEkintzak);

        _splitMain.Panel2.Controls.Add(pnlRight);

        Controls.Add(_splitMain);
        Controls.Add(_pnlToolbar);
        Controls.Add(_pnlHeader);
    }

    private void AplikatuEstiloa()
    {
        Theme.StyleButton(_btnAtzera, Theme.StoneMist, Theme.EspressoInk, Theme.WarmTaupe, radius: 10, fontSize: 9.5f);
        Theme.StyleButton(_btnFreskatu, Theme.StoneMist, Theme.EspressoInk, Theme.WarmTaupe, radius: 10, fontSize: 9.5f);
        Theme.StyleButton(_btnIrekiModal, Theme.StoneMist, Theme.EspressoInk, Theme.WarmTaupe, radius: 10, fontSize: 9.5f);
        Theme.StyleButton(_btnGorde, Theme.StoneMist, Theme.EspressoInk, Theme.WarmTaupe, radius: 10, fontSize: 9.5f);
        Theme.StyleButton(_btnInprimatu, Theme.ChiantiPrimary, Theme.MarbleWhite, null, radius: 10, fontSize: 9.5f);

        _dgvTiketak.ColumnHeadersDefaultCellStyle.BackColor = Theme.StoneMist;
        _dgvTiketak.ColumnHeadersDefaultCellStyle.ForeColor = Theme.EspressoInk;
        _dgvTiketak.ColumnHeadersDefaultCellStyle.Font = Theme.BodyFont(9.5f, bold: true);
        _dgvTiketak.ColumnHeadersHeight = 40;

        _dgvTiketak.DefaultCellStyle.BackColor = Theme.MarbleWhite;
        _dgvTiketak.DefaultCellStyle.ForeColor = Theme.EspressoInk;
        _dgvTiketak.DefaultCellStyle.Font = Theme.BodyFont(9.5f);
        _dgvTiketak.DefaultCellStyle.SelectionBackColor = Theme.ChiantiTint;
        _dgvTiketak.DefaultCellStyle.SelectionForeColor = Theme.EspressoInk;
        _dgvTiketak.AlternatingRowsDefaultCellStyle.BackColor = Theme.WarmLinen;
    }

    private async Task KargatuTiketakAsync(bool behartu)
    {
        if (_kargatzen) return;
        _kargatzen = true;
        _btnFreskatu.Enabled = false;
        _lblLaburpena.Text = "Tiketak kargatzen...";

        try
        {
            if (behartu)
                _ordainketaCache.Clear();

            var kobratuak = await _api.GetKobratutakoEskaerakAsync();
            _eskaeraGuztiak = kobratuak
                .OrderByDescending(e => e.SortzeData)
                .ThenByDescending(e => e.Id)
                .ToList();

            AplikatuIragazkiak();
        }
        finally
        {
            _kargatzen = false;
            _btnFreskatu.Enabled = true;
        }
    }

    private void AplikatuIragazkiak()
    {
        string bilaketa = (_txtBilatu.Text ?? string.Empty).Trim().ToLowerInvariant();
        string dataFiltro = _dtpData.Value.ToString("yyyy-MM-dd");

        _eskaeraIragaziak = _eskaeraGuztiak.Where(e =>
        {
            if (!_chkDataGuztiak.Checked && !e.SortzeData.StartsWith(dataFiltro, StringComparison.Ordinal))
                return false;

            if (string.IsNullOrEmpty(bilaketa))
                return true;

            return $"#{e.Id}".Contains(bilaketa, StringComparison.OrdinalIgnoreCase)
                || e.Id.ToString().Contains(bilaketa, StringComparison.OrdinalIgnoreCase)
                || $"mahaia {e.MahaiZenbakia}".Contains(bilaketa, StringComparison.OrdinalIgnoreCase)
                || e.MahaiZenbakia.ToString().Contains(bilaketa, StringComparison.OrdinalIgnoreCase)
                || (e.LangileIzena ?? string.Empty).Contains(bilaketa, StringComparison.OrdinalIgnoreCase)
                || (e.SortzeData ?? string.Empty).Contains(bilaketa, StringComparison.OrdinalIgnoreCase);
        }).ToList();

        _dgvTiketak.Rows.Clear();
        foreach (var e in _eskaeraIragaziak)
        {
            int idx = _dgvTiketak.Rows.Add(
                $"#{e.Id}",
                $"Mahaia {e.MahaiZenbakia}",
                e.LangileIzena,
                e.SortzeData,
                $"{e.Guztira:F2} €");
            _dgvTiketak.Rows[idx].Tag = e;
        }

        decimal totala = _eskaeraIragaziak.Sum(e => e.Guztira);
        _lblLaburpena.Text = $"{_eskaeraIragaziak.Count} tiket · Guztira: {totala:F2} €";

        if (_dgvTiketak.Rows.Count > 0)
        {
            _dgvTiketak.Rows[0].Selected = true;
        }
        else
        {
            GarbituAurrebista();
        }
    }

    private void GarbituAurrebista()
    {
        _unekoEskaera = null;
        _unekoOrdainketa = null;
        _lblTiketZenbakia.Text = "Ez dago tiketik iragazki honekin";
        _lblTiketMeta.Text = "Aldatu bilaketa edo freskatu zerrenda.";
        _txtTiketTestua.Text = string.Empty;
        _btnIrekiModal.Enabled = false;
        _btnGorde.Enabled = false;
        _btnInprimatu.Enabled = false;
    }

    private async Task ErakutsiHautatutakoTiketaAsync()
    {
        if (_dgvTiketak.SelectedRows.Count == 0)
            return;

        if (_dgvTiketak.SelectedRows[0].Tag is not EskaeraDto eskaera)
            return;

        _unekoEskaera = eskaera;
        _lblTiketZenbakia.Text = $"Eskaera #{eskaera.Id} · Mahaia {eskaera.MahaiZenbakia}";
        _lblTiketMeta.Text = "Tiket fiskala kargatzen...";
        _txtTiketTestua.Text = "Kargatzen...";
        _btnIrekiModal.Enabled = false;
        _btnGorde.Enabled = false;
        _btnInprimatu.Enabled = false;

        if (!_ordainketaCache.TryGetValue(eskaera.Id, out var ordainketa))
        {
            ordainketa = await _api.GetEskaerarenOrdainketaAsync(eskaera.Id);
            _ordainketaCache[eskaera.Id] = ordainketa;
        }

        // Erabiltzaileak beste errenkada bat hautatu badu bitartean, ez gainidatzi
        if (_unekoEskaera?.Id != eskaera.Id)
            return;

        if (ordainketa != null)
        {
            _unekoOrdainketa = ordainketa;
            _lblTiketZenbakia.Text = $"{ordainketa.TiketZenbakia} · {ordainketa.Zenbatekoa:F2} € ({ordainketa.Mota})";
            _lblTiketMeta.Text = $"Mahaia {eskaera.MahaiZenbakia} · {eskaera.LangileIzena} · {ordainketa.Data} · Kodea: {ordainketa.OperazioKodea}";
            _txtTiketTestua.Text = NormalizatuLerroJauziak(ordainketa.TiketTestua);
        }
        else
        {
            // Ordainketa-erregistrorik gabeko eskaera kobratua bada, laburpen-tiket bat eraiki
            _unekoOrdainketa = EraikiFallbackOrdainketa(eskaera);
            _lblTiketZenbakia.Text = $"{_unekoOrdainketa.TiketZenbakia} · {eskaera.Guztira:F2} €";
            _lblTiketMeta.Text = $"Mahaia {eskaera.MahaiZenbakia} · {eskaera.LangileIzena} · {eskaera.SortzeData} (Eskaeratik sortutako laburpena)";
            _txtTiketTestua.Text = NormalizatuLerroJauziak(_unekoOrdainketa.TiketTestua);
        }

        _btnIrekiModal.Enabled = true;
        _btnGorde.Enabled = true;
        _btnInprimatu.Enabled = true;
    }

    private static string NormalizatuLerroJauziak(string? testua)
    {
        return (testua ?? string.Empty)
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Replace("\n", Environment.NewLine);
    }

    private static OrdainketaErantzunaDto EraikiFallbackOrdainketa(EskaeraDto eskaera)
    {
        decimal subtotal = Math.Round(eskaera.Guztira / 1.10m, 2);
        decimal bez = eskaera.Guztira - subtotal;
        var sb = new StringBuilder();
        sb.AppendLine("==============================================");
        sb.AppendLine("                 T1 JATETXEA                  ");
        sb.AppendLine("==============================================");
        sb.AppendLine($"ESKAERA:        #{eskaera.Id}");
        sb.AppendLine($"MAHAIA:         {eskaera.MahaiZenbakia}");
        sb.AppendLine($"ZERBITZARIA:    {eskaera.LangileIzena}");
        sb.AppendLine($"DATA:           {eskaera.SortzeData}");
        sb.AppendLine("----------------------------------------------");
        foreach (var l in eskaera.Lerroak)
        {
            string izena = l.PlaterIzena.Length > 21 ? l.PlaterIzena[..20] + "." : l.PlaterIzena.PadRight(21);
            sb.AppendLine($"{l.Kantitatea,2}x  {izena} {l.UnitatePrezioa,6:F2}  {l.Azpitotala,7:F2} EUR");
        }
        sb.AppendLine("----------------------------------------------");
        sb.AppendLine($"AZPITOTALA:     {subtotal:F2} EUR");
        sb.AppendLine($"BEZ (%10):      {bez:F2} EUR");
        sb.AppendLine($"TOTALA:         {eskaera.Guztira:F2} EUR");
        sb.AppendLine("==============================================");

        return new OrdainketaErantzunaDto
        {
            EskaeraId = eskaera.Id,
            TiketZenbakia = $"TK-ESK-{eskaera.Id:D4}",
            Mota = "Kobratua",
            Zenbatekoa = eskaera.Guztira,
            Azpitotala = subtotal,
            Bez = bez,
            Data = eskaera.SortzeData,
            OperazioKodea = $"ESK-{eskaera.Id}",
            TiketTestua = sb.ToString()
        };
    }

    private void GordeTiketaFitxategian(object? sender, EventArgs e)
    {
        if (_unekoOrdainketa == null) return;

        try
        {
            using var sfd = new SaveFileDialog
            {
                Title = "Gorde Jatetxeko Tiket Fiskala",
                Filter = "Testu Fitxategia (*.txt)|*.txt|Dokumentu Guztiak (*.*)|*.*",
                FileName = $"Tiket_{_unekoOrdainketa.TiketZenbakia}.txt"
            };

            if (sfd.ShowDialog(this) == DialogResult.OK)
            {
                File.WriteAllText(sfd.FileName, _unekoOrdainketa.TiketTestua);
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
        if (_unekoOrdainketa == null) return;

        MessageBox.Show(
            $"Tiketa arrakastaz bidali da 80mm-ko ESC/POS inprimagailura (Portua: USB-PRN01):\n\n" +
            $"Tiket zenbakia: {_unekoOrdainketa.TiketZenbakia}\n" +
            $"Operazio kodea: {_unekoOrdainketa.OperazioKodea}\n" +
            $"Totala: {_unekoOrdainketa.Zenbatekoa:F2} €\n\n" +
            "Inprimaketa amaituta. Moztu papera.",
            "Inprimagailu Termikoa",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }
}

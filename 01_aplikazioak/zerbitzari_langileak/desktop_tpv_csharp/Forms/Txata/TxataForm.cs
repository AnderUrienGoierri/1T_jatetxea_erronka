using System.Drawing.Drawing2D;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Jatetxea.Desktop.Controls;
using Jatetxea.Desktop.Models;
using Jatetxea.Desktop.Services;
using Jatetxea.Desktop.UI;

namespace Jatetxea.Desktop.Forms;

/// <summary>
/// TPV Barne-Txat leihoa — TCP Socket (:5555) eta NDJSON protokoloarekin denbora errealean konektatuta.
/// 1T Jatetxeko aplikazio guztiekin (JavaFX, KDS, BDS, Biltegia, Admin, Android) zuzenean komunikatzen da.
/// </summary>
public sealed class TxataForm : BaseTpvForm
{
    private readonly LangileaDto _langilea;
    private readonly ApiService _api;

    private readonly Panel _pnlTop;
    private readonly Label _lblTitle;
    private readonly Label _lblStatusBadge;
    private readonly ComboBox _cmbGela;

    private readonly Panel _pnlCenter;
    private readonly RichTextBox _rtbMessages;
    private readonly Panel _pnlBottom;
    private readonly TextBox _txtMessage;
    private readonly Button _btnBidali;
    private readonly Label _lblInfo;

    private readonly TxatPresentziaZerbitzua _presentzia;
    private readonly bool _ownsPresentzia;
    private readonly TpvEgoeraBarraControl _egoeraBarra;

    private bool _txataBaimenduta;
    private string _unekoGela = "OROKORRA";
    private string? _unekoPeerUserId;
    private readonly List<UserEntry> _langileZerrenda = new();
    private readonly Dictionary<string, List<(string SenderId, string SenderName, string Role, string Time, string Content, bool System)>> _roomMessages = new();

    private static readonly (string Code, string Label)[] DefaultRooms =
    {
        ("OROKORRA", "# Talde Orokorra"),
        ("ADMIN_KUDEATZAILEAK", "# Admin / Kudeatzaileak"),
        ("ZERBITZARIAK", "# Zerbitzariak (Barra + Jantokia)"),
        ("SUKALDARIAK", "# Sukaldariak"),
        ("BILTEGIKOAK", "# Biltegikoak")
    };

    public TxataForm(LangileaDto langilea, IApiService api, TxatPresentziaZerbitzua? presentzia = null)
    {
        _langilea = langilea;
        _api = (api as ApiService) ?? new ApiService();
        _ownsPresentzia = presentzia == null;
        _presentzia = presentzia ?? new TxatPresentziaZerbitzua(_langilea, _api);

        Text = $"T1 Jatetxea · Barne Txata TCP ({_langilea.Izena})";
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(640, 480);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.WarmLinen;

        _pnlTop = new Panel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(0, 72), Padding = new Padding(18, 12, 18, 12), BackColor = Theme.MarbleWhite };
        _pnlTop.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.WarmTaupe, 1.2f);
            e.Graphics.DrawLine(pen, 0, _pnlTop.Height - 1, _pnlTop.Width, _pnlTop.Height - 1);
        };

        _lblTitle = new Label
        {
            Text = "BARNE TXATA (TCP)",
            Font = Theme.DisplayFont(14f),
            ForeColor = Theme.ChiantiPrimary,
            Anchor = AnchorStyles.Left,
            AutoSize = true,
            Margin = new Padding(0, 0, 12, 0)
        };

        _lblStatusBadge = new Label
        {
            Text = "Konektatzen...",
            Font = Theme.BodyFont(9f, bold: true),
            ForeColor = Theme.Warning,
            BackColor = Theme.WarningBg,
            TextAlign = ContentAlignment.MiddleCenter,
            Anchor = AnchorStyles.Left,
            Padding = new Padding(10, 5, 10, 5),
            AutoSize = true
        };

        _cmbGela = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Theme.BodyFont(9.5f, bold: true),
            Anchor = AnchorStyles.Right,
            Width = 260,
            Margin = new Padding(12, 0, 0, 0)
        };
        BerreraikiGelaKonboa();
        _cmbGela.SelectedIndexChanged += async (_, _) =>
        {
            if (_cmbGela.SelectedItem is RoomItem item)
            {
                _unekoGela = item.Code;
                _unekoPeerUserId = item.PeerUserId;
                MarraztuUnekoGela();
                await EskatuHistorialaAsync(_unekoGela);
            }
        };

        var tblTop = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 1
        };
        tblTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblTop.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblTop.Controls.Add(_lblTitle, 0, 0);
        tblTop.Controls.Add(_lblStatusBadge, 1, 0);
        tblTop.Controls.Add(_cmbGela, 2, 0);
        _pnlTop.Controls.Add(tblTop);

        _pnlCenter = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 14, 18, 14), BackColor = Theme.WarmLinen };
        _rtbMessages = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Theme.MarbleWhite,
            ForeColor = Theme.EspressoInk,
            Font = Theme.BodyFont(10.5f, bold: false),
            DetectUrls = false
        };
        _pnlCenter.Controls.Add(_rtbMessages);

        _pnlBottom = new Panel { Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(0, 96), Padding = new Padding(18, 12, 18, 10), BackColor = Theme.MarbleWhite };
        _pnlBottom.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.WarmTaupe, 1.2f);
            e.Graphics.DrawLine(pen, 0, 0, _pnlBottom.Width, 0);
        };

        _txtMessage = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = Theme.BodyFont(10.5f, bold: false),
            Margin = new Padding(0, 4, 12, 4),
            PlaceholderText = "Idatzi mezua eta sakatu Enter edo Bidali..."
        };
        _txtMessage.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await BidaliMezuaAsync();
            }
        };

        _btnBidali = new Button
        {
            Text = string.Empty,
            Size = new Size(46, 38),
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0),
            TextImageRelation = TextImageRelation.Overlay,
            ImageAlign = ContentAlignment.MiddleCenter,
            AccessibleName = "Bidali mezua"
        };
        Theme.StyleButton(_btnBidali, Theme.ChiantiPrimary, Theme.MarbleWhite, null, radius: 10, fontSize: 9.5f);
        _btnBidali.AutoSize = false;
        _btnBidali.Size = new Size(46, 38);
        _btnBidali.Padding = new Padding(0);
        _btnBidali.Click += async (_, _) => await BidaliMezuaAsync();
        new ToolTip().SetToolTip(_btnBidali, "Bidali mezua");

        _lblInfo = new Label
        {
            Text = "TCP Socket zerbitzarira konektatzen...",
            Font = Theme.BodyFont(8.5f, bold: false),
            ForeColor = Theme.WarmSlate,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 0),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var tblBottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 2
        };
        tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblBottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblBottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblBottom.Controls.Add(_txtMessage, 0, 0);
        tblBottom.Controls.Add(_btnBidali, 1, 0);
        tblBottom.SetColumnSpan(_lblInfo, 2);
        tblBottom.Controls.Add(_lblInfo, 0, 1);
        _pnlBottom.Controls.Add(tblBottom);

        _egoeraBarra = new TpvEgoeraBarraControl();
        _egoeraBarra.EguneratuEgoera(_langilea.Izena, _langilea.Rola, _api.BaseUrl, "TCP :5555");

        Controls.Add(_pnlCenter);
        Controls.Add(_pnlBottom);
        Controls.Add(_egoeraBarra);
        Controls.Add(_pnlTop);

        AplikatuGaiKomuna();
        ClientSize = new Size(960, 660);
        AktibatuDpiEgokitzapena(640, 480);

        Load += async (_, _) =>
        {
            EguneratuBotoiIkonoak();
            _presentzia.PacketReceived += OnPresentziaPacketReceived;
            _presentzia.ConnectionStateChanged += OnPresentziaConnectionChanged;
            _presentzia.SetChatWindowOpen(true);

            if (_presentzia.IsAuthenticated)
            {
                _txataBaimenduta = true;
                EguneratuTxatEgoeraUi(true, _presentzia.LastStatusInfo);
                if (_presentzia.LatestUserListPacket is JsonElement userListEl)
                {
                    ProzesatuPaketeaUi("USER_LIST", userListEl);
                }
                else
                {
                    _ = KargatuLangileakFallbackAsync();
                }
                await EskatuHistorialaAsync(_unekoGela);
            }
            else
            {
                EguneratuTxatEgoeraUi(false, _presentzia.LastStatusInfo);
                _presentzia.Start();
            }
        };

        FormClosed += (_, _) =>
        {
            _presentzia.PacketReceived -= OnPresentziaPacketReceived;
            _presentzia.ConnectionStateChanged -= OnPresentziaConnectionChanged;
            _presentzia.SetChatWindowOpen(false);
            if (_ownsPresentzia)
            {
                _presentzia.Dispose();
            }
        };
    }

    public override void EgokituDpiAldaketan() => EguneratuBotoiIkonoak();

    private void OnPresentziaConnectionChanged(bool connected, string info)
    {
        if (IsDisposed) return;
        BeginInvoke(() =>
        {
            if (IsDisposed) return;
            _txataBaimenduta = connected;
            EguneratuTxatEgoeraUi(connected, info);
        });
    }

    private void OnPresentziaPacketReceived(string type, JsonElement root)
    {
        if (IsDisposed) return;
        BeginInvoke(() =>
        {
            if (IsDisposed) return;
            ProzesatuPaketeaUi(type, root);
        });
    }

    private void ProzesatuPaketeaUi(string type, JsonElement root)
    {
        switch (type)
        {
            case "AUTH_OK":
                _txataBaimenduta = true;
                BerreraikiGelaKonboa();
                EguneratuTxatEgoeraUi(true, $"Konektatuta TCP :5555 zerbitzarira ({_langilea.Izena})");
                _ = EskatuHistorialaAsync(_unekoGela);
                _ = KargatuLangileakFallbackAsync();
                break;

            case "USER_LIST":
                if (root.TryGetProperty("users", out var usersEl) && usersEl.ValueKind == JsonValueKind.Array)
                {
                    _langileZerrenda.Clear();
                    foreach (var u in usersEl.EnumerateArray())
                    {
                        string uid = u.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "";
                        if (string.IsNullOrWhiteSpace(uid)) continue;
                        if (uid.Equals(_langilea.Erabiltzailea, StringComparison.OrdinalIgnoreCase)) continue;
                        string name = u.TryGetProperty("displayName", out var dnEl) ? dnEl.GetString() ?? uid : uid;
                        string role = u.TryGetProperty("role", out var rEl) ? rEl.GetString() ?? "" : "";
                        bool online = u.TryGetProperty("online", out var onEl) && onEl.ValueKind == JsonValueKind.True;
                        _langileZerrenda.Add(new UserEntry(uid, name, role, online));
                    }
                    BerreraikiGelaKonboa();
                }
                break;

            case "AUTH_ERROR":
                string err = root.TryGetProperty("errorMessage", out var eEl) ? eEl.GetString() ?? "Errorea" : "Autentifikazio errorea";
                _txataBaimenduta = false;
                EguneratuTxatEgoeraUi(false, err);
                break;

            case "HISTORY_RES":
                string hRoom = root.TryGetProperty("roomId", out var hrEl) ? hrEl.GetString() ?? _unekoGela : _unekoGela;
                var list = new List<(string, string, string, string, string, bool)>();
                if (root.TryGetProperty("history", out var hEl) && hEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var m in hEl.EnumerateArray())
                    {
                        list.Add(ParseMessage(m, false));
                    }
                }
                _roomMessages[hRoom] = list;
                if (hRoom == _unekoGela) MarraztuUnekoGela();
                break;

            case "MSG_GROUP":
            case "MSG_PRIVATE":
                string gRoom = root.TryGetProperty("roomId", out var grEl) ? grEl.GetString() ?? _unekoGela : _unekoGela;
                if (!_roomMessages.TryGetValue(gRoom, out var gList))
                {
                    gList = new List<(string, string, string, string, string, bool)>();
                    _roomMessages[gRoom] = gList;
                }
                gList.Add(ParseMessage(root, false));
                if (gRoom == _unekoGela) MarraztuUnekoGela();
                break;

            case "SYSTEM_NOTICE":
                string sRoom = root.TryGetProperty("roomId", out var srEl) ? srEl.GetString() ?? _unekoGela : _unekoGela;
                if (!_roomMessages.TryGetValue(sRoom, out var sList))
                {
                    sList = new List<(string, string, string, string, string, bool)>();
                    _roomMessages[sRoom] = sList;
                }
                sList.Add(ParseMessage(root, true));
                if (sRoom == _unekoGela) MarraztuUnekoGela();
                break;
        }
    }

    private static (string, string, string, string, string, bool) ParseMessage(JsonElement el, bool isSystem)
    {
        string senderId = el.TryGetProperty("senderId", out var s1) ? s1.GetString() ?? "" : "";
        string senderName = el.TryGetProperty("senderName", out var s2) ? s2.GetString() ?? senderId : senderId;
        string role = el.TryGetProperty("senderRole", out var s3) ? s3.GetString() ?? "" : "";
        string ts = el.TryGetProperty("timestamp", out var s4) ? s4.GetString() ?? "" : "";
        string content = el.TryGetProperty("content", out var s5) ? s5.GetString() ?? "" : "";
        string shortTime = ts.Length >= 16 ? ts.Substring(11, 5) : ts;
        return (senderId, senderName, role, shortTime, content, isSystem);
    }

    private void EguneratuTxatEgoeraUi(bool baimenduta, string info)
    {
        _txtMessage.Enabled = baimenduta;
        _btnBidali.Enabled = baimenduta;

        if (baimenduta)
        {
            _lblStatusBadge.Text = "● TCP Konektatuta";
            _lblStatusBadge.ForeColor = Theme.Success;
            _lblStatusBadge.BackColor = Theme.SuccessBg;
            _lblInfo.ForeColor = Theme.WarmSlate;
        }
        else
        {
            _lblStatusBadge.Text = "✕ Deskonektatuta";
            _lblStatusBadge.ForeColor = Theme.Danger;
            _lblStatusBadge.BackColor = Theme.DangerBg;
            _lblInfo.ForeColor = Theme.Danger;
        }
        _lblInfo.Text = info;
    }

    private void MarraztuUnekoGela()
    {
        _rtbMessages.Clear();
        if (!_roomMessages.TryGetValue(_unekoGela, out var mezuak) || mezuak.Count == 0)
        {
            _rtbMessages.SelectionColor = Theme.StoneMuted;
            _rtbMessages.SelectionFont = Theme.BodyFont(10f, bold: false);
            _rtbMessages.AppendText("Oraindik ez dago mezurik gela honetan. Idatzi lehen mezua!\n");
            return;
        }

        foreach (var m in mezuak)
        {
            if (m.System)
            {
                _rtbMessages.SelectionColor = Theme.StoneMuted;
                _rtbMessages.SelectionFont = Theme.BodyFont(9.5f, bold: false);
                _rtbMessages.AppendText($"  • {m.Content}\n");
                continue;
            }

            bool nirea = m.SenderId.Equals(_langilea.Erabiltzailea, StringComparison.OrdinalIgnoreCase);

            _rtbMessages.SelectionColor = Theme.StoneMuted;
            _rtbMessages.SelectionFont = Theme.MonoFont(9f, bold: false);
            _rtbMessages.AppendText($"[{m.Time}] ");

            _rtbMessages.SelectionColor = nirea ? Theme.ChiantiPrimary : Theme.Info;
            _rtbMessages.SelectionFont = Theme.BodyFont(10f, bold: true);
            _rtbMessages.AppendText($"{m.SenderName} ({m.Role}): ");

            _rtbMessages.SelectionColor = Theme.EspressoInk;
            _rtbMessages.SelectionFont = Theme.BodyFont(10f, bold: false);
            _rtbMessages.AppendText(m.Content + "\n");
        }

        _rtbMessages.SelectionStart = _rtbMessages.TextLength;
        _rtbMessages.ScrollToCaret();
    }

    private async Task EskatuHistorialaAsync(string roomId)
    {
        if (!_txataBaimenduta) return;
        await BidaliPaketeaAsync(new { type = "HISTORY_REQ", mode = "JATETXEA_1T", roomId });
    }

    private async Task BidaliMezuaAsync()
    {
        if (!_txataBaimenduta) return;
        string testua = _txtMessage.Text.Trim();
        if (string.IsNullOrWhiteSpace(testua)) return;

        bool daPribatua = _unekoGela.StartsWith("DM:", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(_unekoPeerUserId);
        await BidaliPaketeaAsync(new
        {
            type = daPribatua ? "MSG_PRIVATE" : "MSG_GROUP",
            mode = "JATETXEA_1T",
            roomId = _unekoGela,
            targetId = daPribatua ? _unekoPeerUserId! : _unekoGela,
            content = testua
        });
        _txtMessage.Clear();
        _txtMessage.Focus();
    }

    private Task BidaliPaketeaAsync(object packet) => _presentzia.SendPacketAsync(packet);

    private void BerreraikiGelaKonboa()
    {
        string prev = _unekoGela;
        _cmbGela.Items.Clear();
        foreach (var r in DefaultRooms)
        {
            _cmbGela.Items.Add(new RoomItem(r.Code, r.Label, false, null));
        }

        foreach (var u in _langileZerrenda.OrderByDescending(x => x.Online).ThenBy(x => x.DisplayName))
        {
            string dmRoom = BuildPrivateRoomId(_langilea.Erabiltzailea, u.Id);
            string egoera = u.Online ? "●" : "○";
            string rola = string.IsNullOrWhiteSpace(u.Role) ? "" : $" ({u.Role})";
            _cmbGela.Items.Add(new RoomItem(dmRoom, $"{egoera} {u.DisplayName}{rola}", true, u.Id));
        }

        int idx = 0;
        for (int i = 0; i < _cmbGela.Items.Count; i++)
        {
            if (_cmbGela.Items[i] is RoomItem ri && ri.Code.Equals(prev, StringComparison.OrdinalIgnoreCase))
            {
                idx = i;
                break;
            }
        }
        if (_cmbGela.Items.Count > 0)
        {
            int maxDropW = _cmbGela.Width;
            foreach (var obj in _cmbGela.Items)
            {
                string txt = obj?.ToString() ?? "";
                int w = TextRenderer.MeasureText(txt, _cmbGela.Font).Width + SystemInformation.VerticalScrollBarWidth + 24;
                if (w > maxDropW) maxDropW = w;
            }
            _cmbGela.DropDownWidth = maxDropW;

            _cmbGela.SelectedIndex = idx;
            if (_cmbGela.SelectedItem is RoomItem sel)
            {
                _unekoGela = sel.Code;
                _unekoPeerUserId = sel.PeerUserId;
            }
        }
    }

    private async Task KargatuLangileakFallbackAsync()
    {
        if (_langileZerrenda.Count > 0) return;
        try
        {
            var langileak = await _api.GetLangileakAsync();
            if (_langileZerrenda.Count > 0 || IsDisposed) return;
            foreach (var l in langileak.Where(x => x.Aktibo))
            {
                if (l.Erabiltzailea.Equals(_langilea.Erabiltzailea, StringComparison.OrdinalIgnoreCase)) continue;
                string fullName = l.Izena;
                _langileZerrenda.Add(new UserEntry(l.Erabiltzailea, fullName, l.Rola, false));
            }
            if (_langileZerrenda.Count > 0 && !IsDisposed)
            {
                BeginInvoke(BerreraikiGelaKonboa);
            }
        }
        catch { }
    }

    private static string BuildPrivateRoomId(string userA, string userB)
    {
        string a = (userA ?? "").Trim().ToLowerInvariant();
        string b = (userB ?? "").Trim().ToLowerInvariant();
        return string.CompareOrdinal(a, b) <= 0 ? $"DM:{a}:{b}" : $"DM:{b}:{a}";
    }

    private void EguneratuBotoiIkonoak()
    {
        int iconSize = Theme.S(this, 20);
        _btnBidali.Size = new Size(Theme.S(this, 46), Theme.S(this, 38));
        _btnBidali.Image?.Dispose();
        _btnBidali.Image = SortuBidaliSvgIkonoa(iconSize, Theme.MarbleWhite);
    }

    // Eskuinera begira dagoen bidaltzeko gezi-ikonoa (viewBox 0 0 24 24)
    private static Bitmap SortuBidaliSvgIkonoa(int size, Color color)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        float k = size / 24f;
        using var path = new GraphicsPath();
        path.AddPolygon(new[]
        {
            new PointF(4.5f * k, 4.5f * k),
            new PointF(19.5f * k, 12f * k),
            new PointF(4.5f * k, 19.5f * k),
            new PointF(7.5f * k, 12f * k)
        });
        using var pen = new Pen(color, Math.Max(2.0f, 2.3f * k))
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        g.DrawPath(pen, path);
        g.DrawLine(pen, 7.5f * k, 12f * k, 12.5f * k, 12f * k);
        return bmp;
    }

    private sealed record UserEntry(string Id, string DisplayName, string Role, bool Online);

    private sealed record RoomItem(string Code, string Label, bool IsPrivate, string? PeerUserId)
    {
        public override string ToString() => Label;
    }
}

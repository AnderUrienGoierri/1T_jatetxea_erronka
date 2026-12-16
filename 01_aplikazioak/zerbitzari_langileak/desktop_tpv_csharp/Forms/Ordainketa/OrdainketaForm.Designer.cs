namespace Jatetxea.Desktop.Forms;

partial class OrdainketaForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        pnlHeader = new Panel();
        tblHeader = new TableLayoutPanel();
        lblTit = new Label();
        lblSub = new Label();
        lblTotala = new Label();
        lblBezInfo = new Label();
        pnlTabs = new Panel();
        tblTabs = new TableLayoutPanel();
        _btnEskudiruaTab = new Button();
        _btnTxartelaTab = new Button();
        _btnBizumTab = new Button();
        pnlBody = new Panel();
        _pnlBizum = new Panel();
        tblBizum = new TableLayoutPanel();
        lblBizumTit = new Label();
        flowBizumPhone = new FlowLayoutPanel();
        _txtBizumTelefonoa = new TextBox();
        _lblBizumValid = new Label();
        btnPresetBizum = new Button();
        lblBizumInfo = new Label();
        _pnlTxartela = new Panel();
        tblTxartela = new TableLayoutPanel();
        lblTxartelTit = new Label();
        flowTxartelNum = new FlowLayoutPanel();
        _txtTxartelZenbakia = new TextBox();
        _lblTxartelMarka = new Label();
        tblTxartelMeta = new TableLayoutPanel();
        lblIraungTit = new Label();
        lblCvvTit = new Label();
        lblTitularTit = new Label();
        _txtIraungitzea = new TextBox();
        _txtCvv = new TextBox();
        _txtTitularra = new TextBox();
        flowTxartelPresets = new FlowLayoutPanel();
        btnPresetVisa = new Button();
        btnPresetMastercard = new Button();
        lblSegurtasuna = new Label();
        _pnlEskudirua = new Panel();
        tblEskudirua = new TableLayoutPanel();
        lblJasotakoaTit = new Label();
        flowJasotakoa = new FlowLayoutPanel();
        _txtJasotakoa = new TextBox();
        lblEuro = new Label();
        pnlAzkarrak = new FlowLayoutPanel();
        pnlKanbioaKutxa = new Panel();
        tblKanbioa = new TableLayoutPanel();
        lblKanbioTit = new Label();
        _lblKanbioa = new Label();
        pnlBottom = new Panel();
        tblBottom = new TableLayoutPanel();
        btnUtzi = new Button();
        _btnKobratu = new Button();
        _btnProforma = new Button();
        pnlHeader.SuspendLayout();
        tblHeader.SuspendLayout();
        pnlTabs.SuspendLayout();
        tblTabs.SuspendLayout();
        pnlBody.SuspendLayout();
        _pnlBizum.SuspendLayout();
        tblBizum.SuspendLayout();
        flowBizumPhone.SuspendLayout();
        _pnlTxartela.SuspendLayout();
        tblTxartela.SuspendLayout();
        flowTxartelNum.SuspendLayout();
        tblTxartelMeta.SuspendLayout();
        flowTxartelPresets.SuspendLayout();
        _pnlEskudirua.SuspendLayout();
        tblEskudirua.SuspendLayout();
        flowJasotakoa.SuspendLayout();
        pnlKanbioaKutxa.SuspendLayout();
        tblKanbioa.SuspendLayout();
        pnlBottom.SuspendLayout();
        tblBottom.SuspendLayout();
        SuspendLayout();
        // 
        // pnlHeader
        // 
        pnlHeader.BackColor = Color.FromArgb(136, 19, 55);
        pnlHeader.Controls.Add(tblHeader);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Padding = new Padding(24, 14, 24, 14);
        pnlHeader.Size = new Size(840, 104);
        pnlHeader.TabIndex = 0;
        // 
        // tblHeader
        // 
        tblHeader.ColumnCount = 2;
        tblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblHeader.Controls.Add(lblTit, 0, 0);
        tblHeader.Controls.Add(lblTotala, 1, 0);
        tblHeader.Controls.Add(lblSub, 0, 1);
        tblHeader.Controls.Add(lblBezInfo, 1, 1);
        tblHeader.Dock = DockStyle.Fill;
        tblHeader.Name = "tblHeader";
        tblHeader.RowCount = 2;
        tblHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
        tblHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));
        tblHeader.TabIndex = 0;
        // 
        // lblTit
        // 
        lblTit.Dock = DockStyle.Fill;
        lblTit.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblTit.ForeColor = Color.FromArgb(254, 205, 211);
        lblTit.Name = "lblTit";
        lblTit.TabIndex = 0;
        lblTit.Text = "KONTUA KOBRATU · MAHAIA";
        lblTit.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // lblSub
        // 
        lblSub.Dock = DockStyle.Fill;
        lblSub.Font = new Font("Segoe UI", 9.5F);
        lblSub.ForeColor = Color.FromArgb(254, 226, 226);
        lblSub.Name = "lblSub";
        lblSub.TabIndex = 1;
        lblSub.Text = "Eskaera #0 · 0 plater · Zerbitzaria: ...";
        lblSub.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // lblTotala
        // 
        lblTotala.AutoSize = true;
        lblTotala.Dock = DockStyle.Fill;
        lblTotala.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
        lblTotala.ForeColor = Color.White;
        lblTotala.Name = "lblTotala";
        lblTotala.TabIndex = 2;
        lblTotala.Text = "0,00 €";
        lblTotala.TextAlign = ContentAlignment.MiddleRight;
        // 
        // lblBezInfo
        // 
        lblBezInfo.AutoSize = true;
        lblBezInfo.Dock = DockStyle.Fill;
        lblBezInfo.Font = new Font("Segoe UI", 9F);
        lblBezInfo.ForeColor = Color.FromArgb(254, 226, 226);
        lblBezInfo.Name = "lblBezInfo";
        lblBezInfo.TabIndex = 3;
        lblBezInfo.Text = "Azpitotala: 0,00 € · BEZ (%10): 0,00 €";
        lblBezInfo.TextAlign = ContentAlignment.MiddleRight;
        // 
        // pnlTabs
        // 
        pnlTabs.BackColor = Color.White;
        pnlTabs.Controls.Add(tblTabs);
        pnlTabs.Dock = DockStyle.Top;
        pnlTabs.Name = "pnlTabs";
        pnlTabs.Padding = new Padding(24, 10, 24, 10);
        pnlTabs.Size = new Size(840, 62);
        pnlTabs.TabIndex = 1;
        // 
        // tblTabs
        // 
        tblTabs.ColumnCount = 3;
        tblTabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        tblTabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        tblTabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
        tblTabs.Controls.Add(_btnEskudiruaTab, 0, 0);
        tblTabs.Controls.Add(_btnTxartelaTab, 1, 0);
        tblTabs.Controls.Add(_btnBizumTab, 2, 0);
        tblTabs.Dock = DockStyle.Fill;
        tblTabs.Name = "tblTabs";
        tblTabs.RowCount = 1;
        tblTabs.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblTabs.TabIndex = 0;
        // 
        // _btnEskudiruaTab
        // 
        _btnEskudiruaTab.Cursor = Cursors.Hand;
        _btnEskudiruaTab.Dock = DockStyle.Fill;
        _btnEskudiruaTab.FlatStyle = FlatStyle.Flat;
        _btnEskudiruaTab.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _btnEskudiruaTab.Margin = new Padding(0, 0, 10, 0);
        _btnEskudiruaTab.Name = "_btnEskudiruaTab";
        _btnEskudiruaTab.TabIndex = 0;
        _btnEskudiruaTab.Text = "ESKUDIRUA (CASH)";
        _btnEskudiruaTab.UseVisualStyleBackColor = true;
        // 
        // _btnTxartelaTab
        // 
        _btnTxartelaTab.Cursor = Cursors.Hand;
        _btnTxartelaTab.Dock = DockStyle.Fill;
        _btnTxartelaTab.FlatStyle = FlatStyle.Flat;
        _btnTxartelaTab.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _btnTxartelaTab.Margin = new Padding(0, 0, 10, 0);
        _btnTxartelaTab.Name = "_btnTxartelaTab";
        _btnTxartelaTab.TabIndex = 1;
        _btnTxartelaTab.Text = "TXARTELA (EMV)";
        _btnTxartelaTab.UseVisualStyleBackColor = true;
        // 
        // _btnBizumTab
        // 
        _btnBizumTab.Cursor = Cursors.Hand;
        _btnBizumTab.Dock = DockStyle.Fill;
        _btnBizumTab.FlatStyle = FlatStyle.Flat;
        _btnBizumTab.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _btnBizumTab.Margin = new Padding(0);
        _btnBizumTab.Name = "_btnBizumTab";
        _btnBizumTab.TabIndex = 2;
        _btnBizumTab.Text = "BIZUM";
        _btnBizumTab.UseVisualStyleBackColor = true;
        // 
        // pnlBody
        // 
        pnlBody.AutoScroll = true;
        pnlBody.BackColor = Color.FromArgb(248, 250, 252);
        pnlBody.Controls.Add(_pnlEskudirua);
        pnlBody.Controls.Add(_pnlTxartela);
        pnlBody.Controls.Add(_pnlBizum);
        pnlBody.Dock = DockStyle.Fill;
        pnlBody.Name = "pnlBody";
        pnlBody.Padding = new Padding(24, 18, 24, 18);
        pnlBody.TabIndex = 2;
        // 
        // _pnlBizum
        // 
        _pnlBizum.BackColor = Color.Transparent;
        _pnlBizum.Controls.Add(tblBizum);
        _pnlBizum.Dock = DockStyle.Fill;
        _pnlBizum.Name = "_pnlBizum";
        _pnlBizum.TabIndex = 2;
        _pnlBizum.Visible = false;
        // 
        // tblBizum
        // 
        tblBizum.AutoSize = true;
        tblBizum.ColumnCount = 1;
        tblBizum.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblBizum.Controls.Add(lblBizumTit, 0, 0);
        tblBizum.Controls.Add(flowBizumPhone, 0, 1);
        tblBizum.Controls.Add(btnPresetBizum, 0, 2);
        tblBizum.Controls.Add(lblBizumInfo, 0, 3);
        tblBizum.Dock = DockStyle.Top;
        tblBizum.Name = "tblBizum";
        tblBizum.RowCount = 4;
        tblBizum.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblBizum.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblBizum.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblBizum.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // 
        // lblBizumTit
        // 
        lblBizumTit.AutoSize = true;
        lblBizumTit.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        lblBizumTit.ForeColor = Color.FromArgb(30, 41, 59);
        lblBizumTit.Margin = new Padding(0, 0, 0, 8);
        lblBizumTit.Name = "lblBizumTit";
        lblBizumTit.TabIndex = 0;
        lblBizumTit.Text = "Bezeroaren Bizum Telefono Zenbakia:";
        // 
        // flowBizumPhone
        // 
        flowBizumPhone.AutoSize = true;
        flowBizumPhone.Controls.Add(_txtBizumTelefonoa);
        flowBizumPhone.Controls.Add(_lblBizumValid);
        flowBizumPhone.FlowDirection = FlowDirection.LeftToRight;
        flowBizumPhone.Margin = new Padding(0, 0, 0, 14);
        flowBizumPhone.Name = "flowBizumPhone";
        flowBizumPhone.WrapContents = true;
        // 
        // _txtBizumTelefonoa
        // 
        _txtBizumTelefonoa.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        _txtBizumTelefonoa.Margin = new Padding(0, 0, 14, 0);
        _txtBizumTelefonoa.Name = "_txtBizumTelefonoa";
        _txtBizumTelefonoa.Size = new Size(260, 36);
        _txtBizumTelefonoa.TabIndex = 1;
        _txtBizumTelefonoa.Text = "644 12 34 56";
        // 
        // _lblBizumValid
        // 
        _lblBizumValid.Anchor = AnchorStyles.Left;
        _lblBizumValid.AutoSize = true;
        _lblBizumValid.Font = new Font("Segoe UI", 9.5F);
        _lblBizumValid.ForeColor = Color.FromArgb(22, 101, 52);
        _lblBizumValid.Margin = new Padding(0, 8, 0, 0);
        _lblBizumValid.Name = "_lblBizumValid";
        _lblBizumValid.TabIndex = 2;
        _lblBizumValid.Text = "Telefono baliozkoa (Berehalako Bizum push-a bidaliko da)";
        // 
        // btnPresetBizum
        // 
        btnPresetBizum.BackColor = Color.FromArgb(236, 253, 245);
        btnPresetBizum.Cursor = Cursors.Hand;
        btnPresetBizum.FlatAppearance.BorderColor = Color.FromArgb(167, 243, 208);
        btnPresetBizum.FlatStyle = FlatStyle.Flat;
        btnPresetBizum.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnPresetBizum.ForeColor = Color.FromArgb(4, 120, 87);
        btnPresetBizum.Margin = new Padding(0, 0, 0, 16);
        btnPresetBizum.Name = "btnPresetBizum";
        btnPresetBizum.Size = new Size(230, 38);
        btnPresetBizum.TabIndex = 3;
        btnPresetBizum.Text = "Probako Bezero Telefonoa";
        btnPresetBizum.UseVisualStyleBackColor = false;
        // 
        // lblBizumInfo
        // 
        lblBizumInfo.AutoSize = true;
        lblBizumInfo.Font = new Font("Segoe UI", 8.5F, FontStyle.Italic);
        lblBizumInfo.ForeColor = Color.FromArgb(100, 116, 139);
        lblBizumInfo.MaximumSize = new Size(760, 0);
        lblBizumInfo.Name = "lblBizumInfo";
        lblBizumInfo.TabIndex = 4;
        lblBizumInfo.Text = "Bezeroak bere mugikorrean jakinarazpen bat jasoko du ordainketa onartzeko. Baieztapena berehalakoa da.";
        // 
        // _pnlTxartela
        // 
        _pnlTxartela.BackColor = Color.Transparent;
        _pnlTxartela.Controls.Add(tblTxartela);
        _pnlTxartela.Dock = DockStyle.Fill;
        _pnlTxartela.Name = "_pnlTxartela";
        _pnlTxartela.TabIndex = 1;
        _pnlTxartela.Visible = false;
        // 
        // tblTxartela
        // 
        tblTxartela.AutoSize = true;
        tblTxartela.ColumnCount = 1;
        tblTxartela.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblTxartela.Controls.Add(lblTxartelTit, 0, 0);
        tblTxartela.Controls.Add(flowTxartelNum, 0, 1);
        tblTxartela.Controls.Add(tblTxartelMeta, 0, 2);
        tblTxartela.Controls.Add(flowTxartelPresets, 0, 3);
        tblTxartela.Controls.Add(lblSegurtasuna, 0, 4);
        tblTxartela.Dock = DockStyle.Top;
        tblTxartela.Name = "tblTxartela";
        tblTxartela.RowCount = 5;
        tblTxartela.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblTxartela.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblTxartela.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblTxartela.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblTxartela.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // 
        // lblTxartelTit
        // 
        lblTxartelTit.AutoSize = true;
        lblTxartelTit.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        lblTxartelTit.ForeColor = Color.FromArgb(30, 41, 59);
        lblTxartelTit.Margin = new Padding(0, 0, 0, 8);
        lblTxartelTit.Name = "lblTxartelTit";
        lblTxartelTit.TabIndex = 0;
        lblTxartelTit.Text = "Kreditu / Zordunketa Txartelaren Datuak (EMV / Contactless):";
        // 
        // flowTxartelNum
        // 
        flowTxartelNum.AutoSize = true;
        flowTxartelNum.Controls.Add(_txtTxartelZenbakia);
        flowTxartelNum.Controls.Add(_lblTxartelMarka);
        flowTxartelNum.FlowDirection = FlowDirection.LeftToRight;
        flowTxartelNum.Margin = new Padding(0, 0, 0, 12);
        flowTxartelNum.Name = "flowTxartelNum";
        flowTxartelNum.WrapContents = true;
        // 
        // _txtTxartelZenbakia
        // 
        _txtTxartelZenbakia.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        _txtTxartelZenbakia.Margin = new Padding(0, 0, 12, 0);
        _txtTxartelZenbakia.Name = "_txtTxartelZenbakia";
        _txtTxartelZenbakia.Size = new Size(340, 31);
        _txtTxartelZenbakia.TabIndex = 1;
        _txtTxartelZenbakia.Text = "4532 8921 7842 4821";
        // 
        // _lblTxartelMarka
        // 
        _lblTxartelMarka.Anchor = AnchorStyles.Left;
        _lblTxartelMarka.AutoSize = true;
        _lblTxartelMarka.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        _lblTxartelMarka.ForeColor = Color.FromArgb(29, 78, 216);
        _lblTxartelMarka.Margin = new Padding(0, 6, 0, 0);
        _lblTxartelMarka.Name = "_lblTxartelMarka";
        _lblTxartelMarka.TabIndex = 2;
        _lblTxartelMarka.Text = "VISA (Baimendua)";
        // 
        // tblTxartelMeta
        // 
        tblTxartelMeta.AutoSize = true;
        tblTxartelMeta.ColumnCount = 3;
        tblTxartelMeta.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160F));
        tblTxartelMeta.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        tblTxartelMeta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblTxartelMeta.Controls.Add(lblIraungTit, 0, 0);
        tblTxartelMeta.Controls.Add(lblCvvTit, 1, 0);
        tblTxartelMeta.Controls.Add(lblTitularTit, 2, 0);
        tblTxartelMeta.Controls.Add(_txtIraungitzea, 0, 1);
        tblTxartelMeta.Controls.Add(_txtCvv, 1, 1);
        tblTxartelMeta.Controls.Add(_txtTitularra, 2, 1);
        tblTxartelMeta.Dock = DockStyle.Top;
        tblTxartelMeta.Margin = new Padding(0, 0, 0, 14);
        tblTxartelMeta.Name = "tblTxartelMeta";
        tblTxartelMeta.RowCount = 2;
        tblTxartelMeta.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblTxartelMeta.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // 
        // lblIraungTit
        // 
        lblIraungTit.AutoSize = true;
        lblIraungTit.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblIraungTit.Margin = new Padding(0, 0, 12, 4);
        lblIraungTit.Name = "lblIraungTit";
        lblIraungTit.TabIndex = 3;
        lblIraungTit.Text = "Iraungitzea (MM/UU):";
        // 
        // lblCvvTit
        // 
        lblCvvTit.AutoSize = true;
        lblCvvTit.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblCvvTit.Margin = new Padding(0, 0, 12, 4);
        lblCvvTit.Name = "lblCvvTit";
        lblCvvTit.TabIndex = 5;
        lblCvvTit.Text = "CVV (3 digitu):";
        // 
        // lblTitularTit
        // 
        lblTitularTit.AutoSize = true;
        lblTitularTit.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblTitularTit.Margin = new Padding(0, 0, 0, 4);
        lblTitularTit.Name = "lblTitularTit";
        lblTitularTit.TabIndex = 7;
        lblTitularTit.Text = "Titularra:";
        // 
        // _txtIraungitzea
        // 
        _txtIraungitzea.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _txtIraungitzea.Font = new Font("Segoe UI", 11F);
        _txtIraungitzea.Margin = new Padding(0, 0, 12, 0);
        _txtIraungitzea.Name = "_txtIraungitzea";
        _txtIraungitzea.TabIndex = 4;
        _txtIraungitzea.Text = "12/28";
        // 
        // _txtCvv
        // 
        _txtCvv.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _txtCvv.Font = new Font("Segoe UI", 11F);
        _txtCvv.Margin = new Padding(0, 0, 12, 0);
        _txtCvv.Name = "_txtCvv";
        _txtCvv.TabIndex = 6;
        _txtCvv.Text = "842";
        _txtCvv.UseSystemPasswordChar = true;
        // 
        // _txtTitularra
        // 
        _txtTitularra.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _txtTitularra.Font = new Font("Segoe UI", 11F);
        _txtTitularra.Margin = new Padding(0);
        _txtTitularra.Name = "_txtTitularra";
        _txtTitularra.TabIndex = 8;
        _txtTitularra.Text = "Aitor Martinez Goikoetxea";
        // 
        // flowTxartelPresets
        // 
        flowTxartelPresets.AutoSize = true;
        flowTxartelPresets.Controls.Add(btnPresetVisa);
        flowTxartelPresets.Controls.Add(btnPresetMastercard);
        flowTxartelPresets.FlowDirection = FlowDirection.LeftToRight;
        flowTxartelPresets.Margin = new Padding(0, 0, 0, 14);
        flowTxartelPresets.Name = "flowTxartelPresets";
        flowTxartelPresets.WrapContents = true;
        // 
        // btnPresetVisa
        // 
        btnPresetVisa.BackColor = Color.FromArgb(238, 242, 255);
        btnPresetVisa.Cursor = Cursors.Hand;
        btnPresetVisa.FlatAppearance.BorderColor = Color.FromArgb(199, 210, 254);
        btnPresetVisa.FlatStyle = FlatStyle.Flat;
        btnPresetVisa.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnPresetVisa.ForeColor = Color.FromArgb(49, 46, 129);
        btnPresetVisa.Margin = new Padding(0, 0, 12, 0);
        btnPresetVisa.Name = "btnPresetVisa";
        btnPresetVisa.Size = new Size(180, 36);
        btnPresetVisa.TabIndex = 9;
        btnPresetVisa.Text = "VISA Baimendua";
        btnPresetVisa.UseVisualStyleBackColor = false;
        // 
        // btnPresetMastercard
        // 
        btnPresetMastercard.BackColor = Color.FromArgb(254, 242, 242);
        btnPresetMastercard.Cursor = Cursors.Hand;
        btnPresetMastercard.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202);
        btnPresetMastercard.FlatStyle = FlatStyle.Flat;
        btnPresetMastercard.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnPresetMastercard.ForeColor = Color.FromArgb(153, 27, 27);
        btnPresetMastercard.Margin = new Padding(0);
        btnPresetMastercard.Name = "btnPresetMastercard";
        btnPresetMastercard.Size = new Size(200, 36);
        btnPresetMastercard.TabIndex = 10;
        btnPresetMastercard.Text = "Mastercard Baimendua";
        btnPresetMastercard.UseVisualStyleBackColor = false;
        // 
        // lblSegurtasuna
        // 
        lblSegurtasuna.AutoSize = true;
        lblSegurtasuna.Font = new Font("Segoe UI", 8.5F, FontStyle.Italic);
        lblSegurtasuna.ForeColor = Color.FromArgb(100, 116, 139);
        lblSegurtasuna.MaximumSize = new Size(760, 0);
        lblSegurtasuna.Name = "lblSegurtasuna";
        lblSegurtasuna.TabIndex = 11;
        lblSegurtasuna.Text = "Zibersegurtasuna: EMV txip bidezko tokenizazioa. Txartelaren datu gordinak ez dira datu-basean gordetzen (PCI-DSS araudia).";
        // 
        // _pnlEskudirua
        // 
        _pnlEskudirua.BackColor = Color.Transparent;
        _pnlEskudirua.Controls.Add(tblEskudirua);
        _pnlEskudirua.Dock = DockStyle.Fill;
        _pnlEskudirua.Name = "_pnlEskudirua";
        _pnlEskudirua.TabIndex = 0;
        // 
        // tblEskudirua
        // 
        tblEskudirua.AutoSize = true;
        tblEskudirua.ColumnCount = 1;
        tblEskudirua.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblEskudirua.Controls.Add(lblJasotakoaTit, 0, 0);
        tblEskudirua.Controls.Add(flowJasotakoa, 0, 1);
        tblEskudirua.Controls.Add(pnlAzkarrak, 0, 2);
        tblEskudirua.Controls.Add(pnlKanbioaKutxa, 0, 3);
        tblEskudirua.Dock = DockStyle.Top;
        tblEskudirua.Name = "tblEskudirua";
        tblEskudirua.RowCount = 4;
        tblEskudirua.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblEskudirua.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblEskudirua.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblEskudirua.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // 
        // lblJasotakoaTit
        // 
        lblJasotakoaTit.AutoSize = true;
        lblJasotakoaTit.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        lblJasotakoaTit.ForeColor = Color.FromArgb(30, 41, 59);
        lblJasotakoaTit.Margin = new Padding(0, 0, 0, 8);
        lblJasotakoaTit.Name = "lblJasotakoaTit";
        lblJasotakoaTit.TabIndex = 0;
        lblJasotakoaTit.Text = "Bezeroak emandako dirua (Jasotakoa):";
        // 
        // flowJasotakoa
        // 
        flowJasotakoa.AutoSize = true;
        flowJasotakoa.Controls.Add(_txtJasotakoa);
        flowJasotakoa.Controls.Add(lblEuro);
        flowJasotakoa.FlowDirection = FlowDirection.LeftToRight;
        flowJasotakoa.Margin = new Padding(0, 0, 0, 12);
        flowJasotakoa.Name = "flowJasotakoa";
        flowJasotakoa.WrapContents = false;
        // 
        // _txtJasotakoa
        // 
        _txtJasotakoa.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        _txtJasotakoa.Margin = new Padding(0, 0, 10, 0);
        _txtJasotakoa.Name = "_txtJasotakoa";
        _txtJasotakoa.Size = new Size(240, 39);
        _txtJasotakoa.TabIndex = 1;
        _txtJasotakoa.TextAlign = HorizontalAlignment.Right;
        // 
        // lblEuro
        // 
        lblEuro.Anchor = AnchorStyles.Left;
        lblEuro.AutoSize = true;
        lblEuro.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        lblEuro.ForeColor = Color.FromArgb(100, 116, 139);
        lblEuro.Margin = new Padding(0, 4, 0, 0);
        lblEuro.Name = "lblEuro";
        lblEuro.TabIndex = 2;
        lblEuro.Text = "€";
        // 
        // pnlAzkarrak
        // 
        pnlAzkarrak.AutoSize = true;
        pnlAzkarrak.BackColor = Color.Transparent;
        pnlAzkarrak.Dock = DockStyle.Top;
        pnlAzkarrak.Margin = new Padding(0, 0, 0, 14);
        pnlAzkarrak.Name = "pnlAzkarrak";
        pnlAzkarrak.TabIndex = 3;
        // 
        // pnlKanbioaKutxa
        // 
        pnlKanbioaKutxa.BackColor = Color.White;
        pnlKanbioaKutxa.Controls.Add(tblKanbioa);
        pnlKanbioaKutxa.Dock = DockStyle.Top;
        pnlKanbioaKutxa.Name = "pnlKanbioaKutxa";
        pnlKanbioaKutxa.Padding = new Padding(18, 14, 18, 14);
        pnlKanbioaKutxa.Size = new Size(570, 104);
        pnlKanbioaKutxa.TabIndex = 4;
        // 
        // tblKanbioa
        // 
        tblKanbioa.ColumnCount = 1;
        tblKanbioa.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblKanbioa.Controls.Add(lblKanbioTit, 0, 0);
        tblKanbioa.Controls.Add(_lblKanbioa, 0, 1);
        tblKanbioa.Dock = DockStyle.Fill;
        tblKanbioa.Name = "tblKanbioa";
        tblKanbioa.RowCount = 2;
        tblKanbioa.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblKanbioa.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        // 
        // lblKanbioTit
        // 
        lblKanbioTit.AutoSize = true;
        lblKanbioTit.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        lblKanbioTit.ForeColor = Color.FromArgb(71, 85, 105);
        lblKanbioTit.Margin = new Padding(0, 0, 0, 4);
        lblKanbioTit.Name = "lblKanbioTit";
        lblKanbioTit.TabIndex = 0;
        lblKanbioTit.Text = "BEZEROARI ITZULI BEHARREKO KANBIOA / BUELTA:";
        // 
        // _lblKanbioa
        // 
        _lblKanbioa.Dock = DockStyle.Fill;
        _lblKanbioa.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
        _lblKanbioa.ForeColor = Color.FromArgb(22, 101, 52);
        _lblKanbioa.Name = "_lblKanbioa";
        _lblKanbioa.TabIndex = 1;
        _lblKanbioa.Text = "0,00 €";
        _lblKanbioa.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // pnlBottom
        // 
        pnlBottom.BackColor = Color.White;
        pnlBottom.Controls.Add(tblBottom);
        pnlBottom.Dock = DockStyle.Bottom;
        pnlBottom.Name = "pnlBottom";
        pnlBottom.Padding = new Padding(24, 14, 24, 14);
        pnlBottom.Size = new Size(840, 74);
        pnlBottom.TabIndex = 3;
        // 
        // tblBottom
        // 
        tblBottom.ColumnCount = 3;
        tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        tblBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblBottom.Controls.Add(btnUtzi, 0, 0);
        tblBottom.Controls.Add(_btnProforma, 1, 0);
        tblBottom.Controls.Add(_btnKobratu, 2, 0);
        tblBottom.Dock = DockStyle.Fill;
        tblBottom.Name = "tblBottom";
        tblBottom.RowCount = 1;
        tblBottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        // 
        // btnUtzi
        // 
        btnUtzi.BackColor = Color.FromArgb(241, 245, 249);
        btnUtzi.Cursor = Cursors.Hand;
        btnUtzi.Dock = DockStyle.Fill;
        btnUtzi.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnUtzi.FlatStyle = FlatStyle.Flat;
        btnUtzi.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        btnUtzi.ForeColor = Color.FromArgb(71, 85, 105);
        btnUtzi.Margin = new Padding(0, 0, 12, 0);
        btnUtzi.Name = "btnUtzi";
        btnUtzi.TabIndex = 0;
        btnUtzi.Text = "Utzi";
        btnUtzi.UseVisualStyleBackColor = false;
        // 
        // _btnProforma
        // 
        _btnProforma.BackColor = Color.FromArgb(51, 65, 85);
        _btnProforma.Cursor = Cursors.Hand;
        _btnProforma.Dock = DockStyle.Fill;
        _btnProforma.FlatAppearance.BorderSize = 0;
        _btnProforma.FlatStyle = FlatStyle.Flat;
        _btnProforma.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        _btnProforma.ForeColor = Color.White;
        _btnProforma.Margin = new Padding(0, 0, 12, 0);
        _btnProforma.Name = "_btnProforma";
        _btnProforma.TabIndex = 1;
        _btnProforma.Text = "AURRETIKO TIKETA (PROFORMA)";
        _btnProforma.UseVisualStyleBackColor = false;
        _btnProforma.Click += BtnProforma_Click;
        // 
        // _btnKobratu
        // 
        _btnKobratu.BackColor = Color.FromArgb(136, 19, 55);
        _btnKobratu.Cursor = Cursors.Hand;
        _btnKobratu.Dock = DockStyle.Fill;
        _btnKobratu.FlatAppearance.BorderSize = 0;
        _btnKobratu.FlatStyle = FlatStyle.Flat;
        _btnKobratu.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        _btnKobratu.ForeColor = Color.White;
        _btnKobratu.Margin = new Padding(0);
        _btnKobratu.Name = "_btnKobratu";
        _btnKobratu.TabIndex = 1;
        _btnKobratu.Text = "KOBRATU ETA TIKETA SORTU";
        _btnKobratu.UseVisualStyleBackColor = false;
        // 
        // OrdainketaForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(248, 250, 252);
        CancelButton = btnUtzi;
        ClientSize = new Size(840, 640);
        Controls.Add(pnlBody);
        Controls.Add(pnlBottom);
        Controls.Add(pnlTabs);
        Controls.Add(pnlHeader);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(740, 560);
        Name = "OrdainketaForm";
        StartPosition = FormStartPosition.CenterParent;
        Text = "T1 Jatetxea - Kontua Kobratu (POS)";
        WindowState = FormWindowState.Normal;
        pnlHeader.ResumeLayout(false);
        tblHeader.ResumeLayout(false);
        tblHeader.PerformLayout();
        pnlTabs.ResumeLayout(false);
        tblTabs.ResumeLayout(false);
        pnlBody.ResumeLayout(false);
        _pnlBizum.ResumeLayout(false);
        _pnlBizum.PerformLayout();
        tblBizum.ResumeLayout(false);
        tblBizum.PerformLayout();
        flowBizumPhone.ResumeLayout(false);
        flowBizumPhone.PerformLayout();
        _pnlTxartela.ResumeLayout(false);
        _pnlTxartela.PerformLayout();
        tblTxartela.ResumeLayout(false);
        tblTxartela.PerformLayout();
        flowTxartelNum.ResumeLayout(false);
        flowTxartelNum.PerformLayout();
        tblTxartelMeta.ResumeLayout(false);
        tblTxartelMeta.PerformLayout();
        flowTxartelPresets.ResumeLayout(false);
        _pnlEskudirua.ResumeLayout(false);
        _pnlEskudirua.PerformLayout();
        tblEskudirua.ResumeLayout(false);
        tblEskudirua.PerformLayout();
        flowJasotakoa.ResumeLayout(false);
        flowJasotakoa.PerformLayout();
        pnlKanbioaKutxa.ResumeLayout(false);
        tblKanbioa.ResumeLayout(false);
        tblKanbioa.PerformLayout();
        pnlBottom.ResumeLayout(false);
        tblBottom.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel pnlHeader;
    private TableLayoutPanel tblHeader;
    private Label lblTit;
    private Label lblSub;
    private Label lblTotala;
    private Label lblBezInfo;
    private Panel pnlTabs;
    private TableLayoutPanel tblTabs;
    private Button _btnEskudiruaTab;
    private Button _btnTxartelaTab;
    private Button _btnBizumTab;
    private Panel pnlBody;
    private Panel _pnlEskudirua;
    private TableLayoutPanel tblEskudirua;
    private Label lblJasotakoaTit;
    private FlowLayoutPanel flowJasotakoa;
    private TextBox _txtJasotakoa;
    private Label lblEuro;
    private FlowLayoutPanel pnlAzkarrak;
    private Panel pnlKanbioaKutxa;
    private TableLayoutPanel tblKanbioa;
    private Label lblKanbioTit;
    private Label _lblKanbioa;
    private Panel _pnlTxartela;
    private TableLayoutPanel tblTxartela;
    private Label lblTxartelTit;
    private FlowLayoutPanel flowTxartelNum;
    private TextBox _txtTxartelZenbakia;
    private Label _lblTxartelMarka;
    private TableLayoutPanel tblTxartelMeta;
    private Label lblIraungTit;
    private TextBox _txtIraungitzea;
    private Label lblCvvTit;
    private TextBox _txtCvv;
    private Label lblTitularTit;
    private TextBox _txtTitularra;
    private FlowLayoutPanel flowTxartelPresets;
    private Button btnPresetVisa;
    private Button btnPresetMastercard;
    private Label lblSegurtasuna;
    private Panel _pnlBizum;
    private TableLayoutPanel tblBizum;
    private Label lblBizumTit;
    private FlowLayoutPanel flowBizumPhone;
    private TextBox _txtBizumTelefonoa;
    private Label _lblBizumValid;
    private Button btnPresetBizum;
    private Label lblBizumInfo;
    private Panel pnlBottom;
    private TableLayoutPanel tblBottom;
    private Button btnUtzi;
    private Button _btnKobratu;
    private Button _btnProforma;
}

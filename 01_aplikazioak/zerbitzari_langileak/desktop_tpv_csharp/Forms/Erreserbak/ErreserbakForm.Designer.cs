namespace Jatetxea.Desktop.Forms;

partial class ErreserbakForm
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
        btnAtzera = new Button();
        tblHeaderTitles = new TableLayoutPanel();
        lblTit = new Label();
        lblSub = new Label();
        pnlHeaderButtons = new FlowLayoutPanel();
        btnFreskatu = new Button();
        btnBerriaTop = new Button();
        splitMain = new SplitContainer();
        pnlLeftCalendar = new Panel();
        _lblCalendarFooter = new Label();
        _pnlDayGrid = new TableLayoutPanel();
        pnlDayHeaders = new TableLayoutPanel();
        _pnlMonthPills = new FlowLayoutPanel();
        pnlMonthNav = new Panel();
        tblMonthNav = new TableLayoutPanel();
        btnPrevMonth = new Button();
        _lblMonthTitle = new Label();
        btnNextMonth = new Button();
        _pnlRightDetails = new Panel();
        _pnlTurnosContainer = new FlowLayoutPanel();
        pnlSelectedDayHeader = new Panel();
        tblSelectedDayHeader = new TableLayoutPanel();
        tblSelectedDayTitles = new TableLayoutPanel();
        _lblSelectedDayTitle = new Label();
        _lblSelectedDayStats = new Label();
        btnEgunekoErreserba = new Button();
        pnlHeader.SuspendLayout();
        tblHeader.SuspendLayout();
        tblHeaderTitles.SuspendLayout();
        pnlHeaderButtons.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)splitMain).BeginInit();
        splitMain.Panel1.SuspendLayout();
        splitMain.Panel2.SuspendLayout();
        splitMain.SuspendLayout();
        pnlLeftCalendar.SuspendLayout();
        pnlMonthNav.SuspendLayout();
        tblMonthNav.SuspendLayout();
        _pnlRightDetails.SuspendLayout();
        pnlSelectedDayHeader.SuspendLayout();
        tblSelectedDayHeader.SuspendLayout();
        tblSelectedDayTitles.SuspendLayout();
        SuspendLayout();
        // 
        // pnlHeader
        // 
        pnlHeader.BackColor = Color.FromArgb(136, 19, 55);
        pnlHeader.Controls.Add(tblHeader);
        pnlHeader.Dock = DockStyle.Top;
        pnlHeader.Location = new Point(0, 0);
        pnlHeader.Name = "pnlHeader";
        pnlHeader.Padding = new Padding(24, 12, 24, 12);
        pnlHeader.Size = new Size(1234, 82);
        pnlHeader.TabIndex = 0;
        // 
        // tblHeader
        // 
        tblHeader.ColumnCount = 3;
        tblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblHeader.Controls.Add(btnAtzera, 0, 0);
        tblHeader.Controls.Add(tblHeaderTitles, 1, 0);
        tblHeader.Controls.Add(pnlHeaderButtons, 2, 0);
        tblHeader.Dock = DockStyle.Fill;
        tblHeader.Name = "tblHeader";
        tblHeader.RowCount = 1;
        tblHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblHeader.TabIndex = 0;
        // 
        // btnAtzera
        // 
        btnAtzera.Anchor = AnchorStyles.Left;
        btnAtzera.BackColor = Color.FromArgb(241, 245, 249);
        btnAtzera.Cursor = Cursors.Hand;
        btnAtzera.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnAtzera.FlatStyle = FlatStyle.Flat;
        btnAtzera.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnAtzera.ForeColor = Color.FromArgb(51, 65, 85);
        btnAtzera.Margin = new Padding(0, 4, 16, 4);
        btnAtzera.Name = "btnAtzera";
        btnAtzera.Size = new Size(124, 40);
        btnAtzera.TabIndex = 0;
        btnAtzera.Text = "< Mahaiak";
        btnAtzera.UseVisualStyleBackColor = false;
        // 
        // tblHeaderTitles
        // 
        tblHeaderTitles.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        tblHeaderTitles.AutoSize = true;
        tblHeaderTitles.ColumnCount = 1;
        tblHeaderTitles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblHeaderTitles.Controls.Add(lblTit, 0, 0);
        tblHeaderTitles.Controls.Add(lblSub, 0, 1);
        tblHeaderTitles.Margin = new Padding(0);
        tblHeaderTitles.Name = "tblHeaderTitles";
        tblHeaderTitles.RowCount = 2;
        tblHeaderTitles.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblHeaderTitles.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // 
        // lblTit
        // 
        lblTit.AutoSize = true;
        lblTit.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        lblTit.ForeColor = Color.White;
        lblTit.Margin = new Padding(0, 0, 0, 2);
        lblTit.Name = "lblTit";
        lblTit.TabIndex = 0;
        lblTit.Text = "Erreserben Kudeaketa Zentrala (TPV)";
        // 
        // lblSub
        // 
        lblSub.AutoSize = true;
        lblSub.Font = new Font("Segoe UI", 9.5F);
        lblSub.ForeColor = Color.FromArgb(254, 205, 211);
        lblSub.Margin = new Padding(0);
        lblSub.Name = "lblSub";
        lblSub.TabIndex = 1;
        lblSub.Text = "Telefonoz eta Pertsonan jasotako erreserbak";
        // 
        // pnlHeaderButtons
        // 
        pnlHeaderButtons.Anchor = AnchorStyles.Right;
        pnlHeaderButtons.AutoSize = true;
        pnlHeaderButtons.Controls.Add(btnFreskatu);
        pnlHeaderButtons.Controls.Add(btnBerriaTop);
        pnlHeaderButtons.FlowDirection = FlowDirection.LeftToRight;
        pnlHeaderButtons.Margin = new Padding(12, 0, 0, 0);
        pnlHeaderButtons.Name = "pnlHeaderButtons";
        pnlHeaderButtons.WrapContents = false;
        // 
        // btnFreskatu
        // 
        btnFreskatu.BackColor = Color.FromArgb(159, 18, 57);
        btnFreskatu.Cursor = Cursors.Hand;
        btnFreskatu.FlatAppearance.BorderColor = Color.FromArgb(225, 29, 72);
        btnFreskatu.FlatStyle = FlatStyle.Flat;
        btnFreskatu.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        btnFreskatu.ForeColor = Color.White;
        btnFreskatu.Margin = new Padding(0, 4, 10, 4);
        btnFreskatu.Name = "btnFreskatu";
        btnFreskatu.Size = new Size(108, 40);
        btnFreskatu.TabIndex = 2;
        btnFreskatu.Text = "Freskatu";
        btnFreskatu.UseVisualStyleBackColor = false;
        // 
        // btnBerriaTop
        // 
        btnBerriaTop.BackColor = Color.FromArgb(22, 163, 74);
        btnBerriaTop.Cursor = Cursors.Hand;
        btnBerriaTop.FlatAppearance.BorderSize = 0;
        btnBerriaTop.FlatStyle = FlatStyle.Flat;
        btnBerriaTop.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        btnBerriaTop.ForeColor = Color.White;
        btnBerriaTop.Margin = new Padding(0, 4, 0, 4);
        btnBerriaTop.Name = "btnBerriaTop";
        btnBerriaTop.Size = new Size(186, 40);
        btnBerriaTop.TabIndex = 3;
        btnBerriaTop.Text = "+ Erreserba Berria";
        btnBerriaTop.UseVisualStyleBackColor = false;
        // 
        // splitMain (SplitContainer: egutegia ezkerrean, xehetasunak eskuinean)
        // 
        splitMain.Dock = DockStyle.Fill;
        splitMain.FixedPanel = FixedPanel.Panel1;
        splitMain.Name = "splitMain";
        splitMain.SplitterWidth = 6;
        splitMain.TabIndex = 1;
        splitMain.Panel1.Controls.Add(pnlLeftCalendar);
        splitMain.Panel2.Controls.Add(_pnlRightDetails);
        // 
        // pnlLeftCalendar
        // 
        pnlLeftCalendar.AutoScroll = true;
        pnlLeftCalendar.BackColor = Color.White;
        pnlLeftCalendar.Controls.Add(_lblCalendarFooter);
        pnlLeftCalendar.Controls.Add(_pnlDayGrid);
        pnlLeftCalendar.Controls.Add(pnlDayHeaders);
        pnlLeftCalendar.Controls.Add(_pnlMonthPills);
        pnlLeftCalendar.Controls.Add(pnlMonthNav);
        pnlLeftCalendar.Dock = DockStyle.Fill;
        pnlLeftCalendar.Name = "pnlLeftCalendar";
        pnlLeftCalendar.Padding = new Padding(16, 14, 16, 14);
        pnlLeftCalendar.TabIndex = 0;
        // 
        // _lblCalendarFooter
        // 
        _lblCalendarFooter.Dock = DockStyle.Bottom;
        _lblCalendarFooter.Font = new Font("Segoe UI", 8.5F);
        _lblCalendarFooter.ForeColor = Color.FromArgb(100, 116, 139);
        _lblCalendarFooter.Name = "_lblCalendarFooter";
        _lblCalendarFooter.Size = new Size(428, 52);
        _lblCalendarFooter.TabIndex = 4;
        _lblCalendarFooter.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // _pnlDayGrid
        // 
        _pnlDayGrid.BackColor = Color.White;
        _pnlDayGrid.ColumnCount = 7;
        _pnlDayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        _pnlDayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        _pnlDayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        _pnlDayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        _pnlDayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        _pnlDayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        _pnlDayGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        _pnlDayGrid.Dock = DockStyle.Top;
        _pnlDayGrid.Margin = new Padding(0);
        _pnlDayGrid.Name = "_pnlDayGrid";
        _pnlDayGrid.RowCount = 6;
        _pnlDayGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66667F));
        _pnlDayGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66667F));
        _pnlDayGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66667F));
        _pnlDayGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66667F));
        _pnlDayGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66667F));
        _pnlDayGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.66667F));
        _pnlDayGrid.Size = new Size(428, 320);
        _pnlDayGrid.TabIndex = 3;
        // 
        // pnlDayHeaders
        // 
        pnlDayHeaders.BackColor = Color.FromArgb(241, 245, 249);
        pnlDayHeaders.ColumnCount = 7;
        pnlDayHeaders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        pnlDayHeaders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        pnlDayHeaders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        pnlDayHeaders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        pnlDayHeaders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        pnlDayHeaders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        pnlDayHeaders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.28571F));
        pnlDayHeaders.Dock = DockStyle.Top;
        pnlDayHeaders.Margin = new Padding(0, 8, 0, 0);
        pnlDayHeaders.Name = "pnlDayHeaders";
        pnlDayHeaders.RowCount = 1;
        pnlDayHeaders.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        pnlDayHeaders.Size = new Size(428, 30);
        pnlDayHeaders.TabIndex = 2;
        // 
        // _pnlMonthPills
        // 
        _pnlMonthPills.AutoScroll = false;
        _pnlMonthPills.AutoSize = true;
        _pnlMonthPills.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _pnlMonthPills.BackColor = Color.FromArgb(248, 250, 252);
        _pnlMonthPills.Dock = DockStyle.Top;
        _pnlMonthPills.MinimumSize = new Size(0, 48);
        _pnlMonthPills.Name = "_pnlMonthPills";
        _pnlMonthPills.Padding = new Padding(2, 4, 2, 4);
        _pnlMonthPills.TabIndex = 1;
        _pnlMonthPills.WrapContents = true;
        // 
        // pnlMonthNav
        // 
        pnlMonthNav.BackColor = Color.White;
        pnlMonthNav.Controls.Add(tblMonthNav);
        pnlMonthNav.Dock = DockStyle.Top;
        pnlMonthNav.Name = "pnlMonthNav";
        pnlMonthNav.Size = new Size(428, 44);
        pnlMonthNav.TabIndex = 0;
        // 
        // tblMonthNav
        // 
        tblMonthNav.ColumnCount = 3;
        tblMonthNav.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));
        tblMonthNav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblMonthNav.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40F));
        tblMonthNav.Controls.Add(btnPrevMonth, 0, 0);
        tblMonthNav.Controls.Add(_lblMonthTitle, 1, 0);
        tblMonthNav.Controls.Add(btnNextMonth, 2, 0);
        tblMonthNav.Dock = DockStyle.Fill;
        tblMonthNav.Name = "tblMonthNav";
        tblMonthNav.RowCount = 1;
        tblMonthNav.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblMonthNav.TabIndex = 0;
        // 
        // btnPrevMonth
        // 
        btnPrevMonth.Anchor = AnchorStyles.None;
        btnPrevMonth.BackColor = Color.FromArgb(241, 245, 249);
        btnPrevMonth.Cursor = Cursors.Hand;
        btnPrevMonth.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnPrevMonth.FlatStyle = FlatStyle.Flat;
        btnPrevMonth.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnPrevMonth.ForeColor = Color.FromArgb(71, 85, 105);
        btnPrevMonth.Name = "btnPrevMonth";
        btnPrevMonth.Size = new Size(36, 36);
        btnPrevMonth.TabIndex = 0;
        btnPrevMonth.Text = "◀";
        btnPrevMonth.UseVisualStyleBackColor = false;
        // 
        // _lblMonthTitle
        // 
        _lblMonthTitle.Dock = DockStyle.Fill;
        _lblMonthTitle.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
        _lblMonthTitle.ForeColor = Color.FromArgb(15, 23, 42);
        _lblMonthTitle.Name = "_lblMonthTitle";
        _lblMonthTitle.TabIndex = 1;
        _lblMonthTitle.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // btnNextMonth
        // 
        btnNextMonth.Anchor = AnchorStyles.None;
        btnNextMonth.BackColor = Color.FromArgb(241, 245, 249);
        btnNextMonth.Cursor = Cursors.Hand;
        btnNextMonth.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnNextMonth.FlatStyle = FlatStyle.Flat;
        btnNextMonth.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnNextMonth.ForeColor = Color.FromArgb(71, 85, 105);
        btnNextMonth.Name = "btnNextMonth";
        btnNextMonth.Size = new Size(36, 36);
        btnNextMonth.TabIndex = 2;
        btnNextMonth.Text = "▶";
        btnNextMonth.UseVisualStyleBackColor = false;
        // 
        // _pnlRightDetails
        // 
        _pnlRightDetails.BackColor = Color.FromArgb(248, 250, 252);
        _pnlRightDetails.Controls.Add(_pnlTurnosContainer);
        _pnlRightDetails.Controls.Add(pnlSelectedDayHeader);
        _pnlRightDetails.Dock = DockStyle.Fill;
        _pnlRightDetails.Name = "_pnlRightDetails";
        _pnlRightDetails.Padding = new Padding(20, 16, 20, 20);
        _pnlRightDetails.TabIndex = 0;
        // 
        // _pnlTurnosContainer
        // 
        _pnlTurnosContainer.AutoScroll = true;
        _pnlTurnosContainer.BackColor = Color.FromArgb(248, 250, 252);
        _pnlTurnosContainer.Dock = DockStyle.Fill;
        _pnlTurnosContainer.FlowDirection = FlowDirection.TopDown;
        _pnlTurnosContainer.Name = "_pnlTurnosContainer";
        _pnlTurnosContainer.Padding = new Padding(0, 14, 0, 0);
        _pnlTurnosContainer.TabIndex = 1;
        _pnlTurnosContainer.WrapContents = false;
        // 
        // pnlSelectedDayHeader
        // 
        pnlSelectedDayHeader.BackColor = Color.White;
        pnlSelectedDayHeader.Controls.Add(tblSelectedDayHeader);
        pnlSelectedDayHeader.Dock = DockStyle.Top;
        pnlSelectedDayHeader.Name = "pnlSelectedDayHeader";
        pnlSelectedDayHeader.Padding = new Padding(20, 12, 20, 12);
        pnlSelectedDayHeader.Size = new Size(720, 82);
        pnlSelectedDayHeader.TabIndex = 0;
        // 
        // tblSelectedDayHeader
        // 
        tblSelectedDayHeader.ColumnCount = 2;
        tblSelectedDayHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblSelectedDayHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblSelectedDayHeader.Controls.Add(tblSelectedDayTitles, 0, 0);
        tblSelectedDayHeader.Controls.Add(btnEgunekoErreserba, 1, 0);
        tblSelectedDayHeader.Dock = DockStyle.Fill;
        tblSelectedDayHeader.Name = "tblSelectedDayHeader";
        tblSelectedDayHeader.RowCount = 1;
        tblSelectedDayHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblSelectedDayHeader.TabIndex = 0;
        // 
        // tblSelectedDayTitles
        // 
        tblSelectedDayTitles.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        tblSelectedDayTitles.AutoSize = true;
        tblSelectedDayTitles.ColumnCount = 1;
        tblSelectedDayTitles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblSelectedDayTitles.Controls.Add(_lblSelectedDayTitle, 0, 0);
        tblSelectedDayTitles.Controls.Add(_lblSelectedDayStats, 0, 1);
        tblSelectedDayTitles.Margin = new Padding(0);
        tblSelectedDayTitles.Name = "tblSelectedDayTitles";
        tblSelectedDayTitles.RowCount = 2;
        tblSelectedDayTitles.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblSelectedDayTitles.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        // 
        // _lblSelectedDayTitle
        // 
        _lblSelectedDayTitle.AutoSize = true;
        _lblSelectedDayTitle.Font = new Font("Segoe UI", 13.5F, FontStyle.Bold);
        _lblSelectedDayTitle.ForeColor = Color.FromArgb(15, 23, 42);
        _lblSelectedDayTitle.Margin = new Padding(0, 0, 0, 2);
        _lblSelectedDayTitle.Name = "_lblSelectedDayTitle";
        _lblSelectedDayTitle.TabIndex = 0;
        _lblSelectedDayTitle.Text = "📅 Egun hautatua";
        // 
        // _lblSelectedDayStats
        // 
        _lblSelectedDayStats.AutoSize = true;
        _lblSelectedDayStats.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _lblSelectedDayStats.ForeColor = Color.FromArgb(136, 19, 55);
        _lblSelectedDayStats.Margin = new Padding(0);
        _lblSelectedDayStats.Name = "_lblSelectedDayStats";
        _lblSelectedDayStats.TabIndex = 1;
        _lblSelectedDayStats.Text = "Guztira: 0 erreserba";
        // 
        // btnEgunekoErreserba
        // 
        btnEgunekoErreserba.Anchor = AnchorStyles.Right;
        btnEgunekoErreserba.AutoSize = true;
        btnEgunekoErreserba.BackColor = Color.FromArgb(136, 19, 55);
        btnEgunekoErreserba.Cursor = Cursors.Hand;
        btnEgunekoErreserba.FlatAppearance.BorderSize = 0;
        btnEgunekoErreserba.FlatStyle = FlatStyle.Flat;
        btnEgunekoErreserba.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        btnEgunekoErreserba.ForeColor = Color.White;
        btnEgunekoErreserba.Margin = new Padding(12, 0, 0, 0);
        btnEgunekoErreserba.MinimumSize = new Size(160, 40);
        btnEgunekoErreserba.Name = "btnEgunekoErreserba";
        btnEgunekoErreserba.Padding = new Padding(14, 0, 14, 0);
        btnEgunekoErreserba.TabIndex = 2;
        btnEgunekoErreserba.Text = "+ Egun honetan erreserbatu";
        btnEgunekoErreserba.UseVisualStyleBackColor = false;
        // 
        // ErreserbakForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.FromArgb(248, 250, 252);
        ClientSize = new Size(1234, 761);
        Controls.Add(splitMain);
        Controls.Add(pnlHeader);
        Font = new Font("Segoe UI", 9.5F);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        MinimumSize = new Size(920, 600);
        Name = "ErreserbakForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "T1 Jatetxea - Erreserben Kudeaketa Zentrala (TPV)";
        WindowState = FormWindowState.Maximized;
        pnlHeader.ResumeLayout(false);
        tblHeader.ResumeLayout(false);
        tblHeader.PerformLayout();
        tblHeaderTitles.ResumeLayout(false);
        tblHeaderTitles.PerformLayout();
        pnlHeaderButtons.ResumeLayout(false);
        pnlHeaderButtons.PerformLayout();
        splitMain.Panel1.ResumeLayout(false);
        splitMain.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)splitMain).EndInit();
        splitMain.ResumeLayout(false);
        pnlLeftCalendar.ResumeLayout(false);
        pnlMonthNav.ResumeLayout(false);
        tblMonthNav.ResumeLayout(false);
        _pnlRightDetails.ResumeLayout(false);
        pnlSelectedDayHeader.ResumeLayout(false);
        tblSelectedDayHeader.ResumeLayout(false);
        tblSelectedDayHeader.PerformLayout();
        tblSelectedDayTitles.ResumeLayout(false);
        tblSelectedDayTitles.PerformLayout();
        ResumeLayout(false);
    }

    private Panel pnlHeader;
    private TableLayoutPanel tblHeader;
    private Button btnAtzera;
    private TableLayoutPanel tblHeaderTitles;
    private Label lblTit;
    private Label lblSub;
    private FlowLayoutPanel pnlHeaderButtons;
    private Button btnFreskatu;
    private Button btnBerriaTop;
    private SplitContainer splitMain;
    private Panel pnlLeftCalendar;
    private Panel pnlMonthNav;
    private TableLayoutPanel tblMonthNav;
    private Button btnPrevMonth;
    private Label _lblMonthTitle;
    private Button btnNextMonth;
    private FlowLayoutPanel _pnlMonthPills;
    private TableLayoutPanel pnlDayHeaders;
    private TableLayoutPanel _pnlDayGrid;
    private Label _lblCalendarFooter;
    private Panel _pnlRightDetails;
    private Panel pnlSelectedDayHeader;
    private TableLayoutPanel tblSelectedDayHeader;
    private TableLayoutPanel tblSelectedDayTitles;
    private Label _lblSelectedDayTitle;
    private Label _lblSelectedDayStats;
    private Button btnEgunekoErreserba;
    private FlowLayoutPanel _pnlTurnosContainer;
}

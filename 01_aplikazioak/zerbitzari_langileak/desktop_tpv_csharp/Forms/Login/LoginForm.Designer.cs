namespace Jatetxea.Desktop.Forms;

partial class LoginForm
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
        pnlTopBar = new Panel();
        tblTopBar = new TableLayoutPanel();
        pnlBrandGroup = new FlowLayoutPanel();
        lblLogo = new Label();
        lblBrand = new Label();
        lblZerbitzariak = new Label();
        tblCenterGrid = new TableLayoutPanel();
        pnlCard = new Panel();
        tblCard = new TableLayoutPanel();
        pnlAvatarHost = new Panel();
        pnlAvatars = new Panel();
        pnlDivider = new Panel();
        lblPinTitle = new Label();
        pnlPinDots = new Panel();
        lblDot1 = new Label();
        lblDot2 = new Label();
        lblDot3 = new Label();
        lblDot4 = new Label();
        pnlKeypad = new TableLayoutPanel();
        btnKey1 = new Button();
        btnKey2 = new Button();
        btnKey3 = new Button();
        btnKey4 = new Button();
        btnKey5 = new Button();
        btnKey6 = new Button();
        btnKey7 = new Button();
        btnKey8 = new Button();
        btnKey9 = new Button();
        btnKeyClear = new Button();
        btnKey0 = new Button();
        btnKeyBack = new Button();
        lblStatus = new Label();
        btnLogin = new Button();
        pnlTopBar.SuspendLayout();
        tblTopBar.SuspendLayout();
        pnlBrandGroup.SuspendLayout();
        tblCenterGrid.SuspendLayout();
        pnlCard.SuspendLayout();
        tblCard.SuspendLayout();
        pnlAvatarHost.SuspendLayout();
        pnlPinDots.SuspendLayout();
        pnlKeypad.SuspendLayout();
        SuspendLayout();
        // 
        // pnlTopBar
        // 
        pnlTopBar.BackColor = Color.White;
        pnlTopBar.Controls.Add(tblTopBar);
        pnlTopBar.Dock = DockStyle.Top;
        pnlTopBar.Location = new Point(0, 0);
        pnlTopBar.Name = "pnlTopBar";
        pnlTopBar.Padding = new Padding(20, 10, 20, 10);
        pnlTopBar.Size = new Size(1280, 92);
        pnlTopBar.TabIndex = 0;
        // 
        // tblTopBar
        // 
        tblTopBar.ColumnCount = 3;
        tblTopBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tblTopBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblTopBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tblTopBar.Controls.Add(pnlBrandGroup, 0, 0);
        tblTopBar.Controls.Add(lblZerbitzariak, 1, 0);
        tblTopBar.Dock = DockStyle.Fill;
        tblTopBar.Name = "tblTopBar";
        tblTopBar.RowCount = 1;
        tblTopBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblTopBar.TabIndex = 0;
        // 
        // pnlBrandGroup
        // 
        pnlBrandGroup.AutoSize = true;
        pnlBrandGroup.Anchor = AnchorStyles.Left;
        pnlBrandGroup.Controls.Add(lblLogo);
        pnlBrandGroup.Controls.Add(lblBrand);
        pnlBrandGroup.FlowDirection = FlowDirection.LeftToRight;
        pnlBrandGroup.Margin = new Padding(0);
        pnlBrandGroup.Name = "pnlBrandGroup";
        pnlBrandGroup.WrapContents = false;
        // 
        // lblLogo
        // 
        lblLogo.BackColor = Color.FromArgb(136, 19, 55);
        lblLogo.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        lblLogo.ForeColor = Color.White;
        lblLogo.Margin = new Padding(0, 2, 12, 2);
        lblLogo.Name = "lblLogo";
        lblLogo.Size = new Size(50, 50);
        lblLogo.TabIndex = 0;
        lblLogo.Text = "T1";
        lblLogo.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // lblBrand
        // 
        lblBrand.Anchor = AnchorStyles.Left;
        lblBrand.AutoSize = true;
        lblBrand.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        lblBrand.ForeColor = Color.FromArgb(136, 19, 55);
        lblBrand.Margin = new Padding(0, 12, 8, 0);
        lblBrand.Name = "lblBrand";
        lblBrand.TabIndex = 1;
        lblBrand.Text = "T1 Jatetxea";
        lblBrand.TextAlign = ContentAlignment.MiddleLeft;
        lblBrand.UseCompatibleTextRendering = false;
        // 
        // lblZerbitzariak
        // 
        lblZerbitzariak.Anchor = AnchorStyles.None;
        lblZerbitzariak.AutoSize = true;
        lblZerbitzariak.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        lblZerbitzariak.ForeColor = Color.FromArgb(51, 65, 85);
        lblZerbitzariak.Margin = new Padding(12, 0, 12, 0);
        lblZerbitzariak.Name = "lblZerbitzariak";
        lblZerbitzariak.TabIndex = 2;
        lblZerbitzariak.Text = "Zerbitzariak";
        lblZerbitzariak.TextAlign = ContentAlignment.MiddleCenter;
        lblZerbitzariak.UseCompatibleTextRendering = false;
        // 
        // tblCenterGrid (3x3 zentratze sareta: Percent 50 | AutoSize | Percent 50)
        // 
        tblCenterGrid.ColumnCount = 3;
        tblCenterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tblCenterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tblCenterGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        tblCenterGrid.Controls.Add(pnlCard, 1, 1);
        tblCenterGrid.Dock = DockStyle.Fill;
        tblCenterGrid.Name = "tblCenterGrid";
        tblCenterGrid.Padding = new Padding(16);
        tblCenterGrid.RowCount = 3;
        tblCenterGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        tblCenterGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tblCenterGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        tblCenterGrid.TabIndex = 1;
        // 
        // pnlCard
        // 
        pnlCard.Anchor = AnchorStyles.None;
        pnlCard.BackColor = Color.White;
        pnlCard.Controls.Add(tblCard);
        pnlCard.Margin = new Padding(0);
        pnlCard.Name = "pnlCard";
        pnlCard.Padding = new Padding(24, 16, 24, 16);
        pnlCard.Size = new Size(540, 620);
        pnlCard.TabIndex = 0;
        // 
        // tblCard
        // 
        tblCard.ColumnCount = 1;
        tblCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tblCard.Controls.Add(pnlAvatarHost, 0, 0);
        tblCard.Controls.Add(pnlDivider, 0, 1);
        tblCard.Controls.Add(lblPinTitle, 0, 2);
        tblCard.Controls.Add(pnlPinDots, 0, 3);
        tblCard.Controls.Add(pnlKeypad, 0, 4);
        tblCard.Controls.Add(lblStatus, 0, 5);
        tblCard.Controls.Add(btnLogin, 0, 6);
        tblCard.Dock = DockStyle.Fill;
        tblCard.Name = "tblCard";
        tblCard.RowCount = 7;
        tblCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 118F));
        tblCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 12F));
        tblCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        tblCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        tblCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tblCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        tblCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        tblCard.TabIndex = 0;
        // 
        // pnlAvatarHost
        // 
        pnlAvatarHost.Controls.Add(pnlAvatars);
        pnlAvatarHost.Dock = DockStyle.Fill;
        pnlAvatarHost.Margin = new Padding(0);
        pnlAvatarHost.Name = "pnlAvatarHost";
        pnlAvatarHost.TabIndex = 0;
        // 
        // pnlAvatars
        // 
        pnlAvatars.AutoScroll = true;
        pnlAvatars.Dock = DockStyle.Fill;
        pnlAvatars.Name = "pnlAvatars";
        pnlAvatars.TabIndex = 0;
        // 
        // pnlDivider
        // 
        pnlDivider.BackColor = Color.FromArgb(226, 232, 240);
        pnlDivider.Dock = DockStyle.Top;
        pnlDivider.Height = 1;
        pnlDivider.Margin = new Padding(0, 6, 0, 5);
        pnlDivider.Name = "pnlDivider";
        pnlDivider.TabIndex = 1;
        // 
        // lblPinTitle
        // 
        lblPinTitle.Dock = DockStyle.Fill;
        lblPinTitle.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        lblPinTitle.ForeColor = Color.FromArgb(220, 38, 38);
        lblPinTitle.Margin = new Padding(0);
        lblPinTitle.Name = "lblPinTitle";
        lblPinTitle.TabIndex = 2;
        lblPinTitle.Text = "API KONEXIOA BEHARREZKOA DA";
        lblPinTitle.TextAlign = ContentAlignment.MiddleCenter;
        lblPinTitle.UseCompatibleTextRendering = false;
        // 
        // pnlPinDots
        // 
        pnlPinDots.Anchor = AnchorStyles.None;
        pnlPinDots.Controls.Add(lblDot1);
        pnlPinDots.Controls.Add(lblDot2);
        pnlPinDots.Controls.Add(lblDot3);
        pnlPinDots.Controls.Add(lblDot4);
        pnlPinDots.Margin = new Padding(0);
        pnlPinDots.Name = "pnlPinDots";
        pnlPinDots.Size = new Size(180, 30);
        pnlPinDots.TabIndex = 3;
        // 
        // lblDot1
        // 
        lblDot1.Location = new Point(15, 4);
        lblDot1.Name = "lblDot1";
        lblDot1.Size = new Size(22, 22);
        lblDot1.TabIndex = 0;
        // 
        // lblDot2
        // 
        lblDot2.Location = new Point(57, 4);
        lblDot2.Name = "lblDot2";
        lblDot2.Size = new Size(22, 22);
        lblDot2.TabIndex = 1;
        // 
        // lblDot3
        // 
        lblDot3.Location = new Point(99, 4);
        lblDot3.Name = "lblDot3";
        lblDot3.Size = new Size(22, 22);
        lblDot3.TabIndex = 2;
        // 
        // lblDot4
        // 
        lblDot4.Location = new Point(141, 4);
        lblDot4.Name = "lblDot4";
        lblDot4.Size = new Size(22, 22);
        lblDot4.TabIndex = 3;
        // 
        // pnlKeypad
        // 
        pnlKeypad.ColumnCount = 3;
        pnlKeypad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        pnlKeypad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        pnlKeypad.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
        pnlKeypad.Controls.Add(btnKey1, 0, 0);
        pnlKeypad.Controls.Add(btnKey2, 1, 0);
        pnlKeypad.Controls.Add(btnKey3, 2, 0);
        pnlKeypad.Controls.Add(btnKey4, 0, 1);
        pnlKeypad.Controls.Add(btnKey5, 1, 1);
        pnlKeypad.Controls.Add(btnKey6, 2, 1);
        pnlKeypad.Controls.Add(btnKey7, 0, 2);
        pnlKeypad.Controls.Add(btnKey8, 1, 2);
        pnlKeypad.Controls.Add(btnKey9, 2, 2);
        pnlKeypad.Controls.Add(btnKeyClear, 0, 3);
        pnlKeypad.Controls.Add(btnKey0, 1, 3);
        pnlKeypad.Controls.Add(btnKeyBack, 2, 3);
        pnlKeypad.Dock = DockStyle.Fill;
        pnlKeypad.Margin = new Padding(12, 6, 12, 6);
        pnlKeypad.Name = "pnlKeypad";
        pnlKeypad.RowCount = 4;
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        pnlKeypad.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        pnlKeypad.TabIndex = 4;
        // 
        // btnKey1
        // 
        btnKey1.BackColor = Color.White;
        btnKey1.Cursor = Cursors.Hand;
        btnKey1.Dock = DockStyle.Fill;
        btnKey1.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey1.FlatStyle = FlatStyle.Flat;
        btnKey1.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey1.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey1.Margin = new Padding(4);
        btnKey1.Name = "btnKey1";
        btnKey1.TabIndex = 0;
        btnKey1.Text = "1";
        btnKey1.UseVisualStyleBackColor = false;
        // 
        // btnKey2
        // 
        btnKey2.BackColor = Color.White;
        btnKey2.Cursor = Cursors.Hand;
        btnKey2.Dock = DockStyle.Fill;
        btnKey2.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey2.FlatStyle = FlatStyle.Flat;
        btnKey2.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey2.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey2.Margin = new Padding(4);
        btnKey2.Name = "btnKey2";
        btnKey2.TabIndex = 1;
        btnKey2.Text = "2";
        btnKey2.UseVisualStyleBackColor = false;
        // 
        // btnKey3
        // 
        btnKey3.BackColor = Color.White;
        btnKey3.Cursor = Cursors.Hand;
        btnKey3.Dock = DockStyle.Fill;
        btnKey3.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey3.FlatStyle = FlatStyle.Flat;
        btnKey3.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey3.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey3.Margin = new Padding(4);
        btnKey3.Name = "btnKey3";
        btnKey3.TabIndex = 2;
        btnKey3.Text = "3";
        btnKey3.UseVisualStyleBackColor = false;
        // 
        // btnKey4
        // 
        btnKey4.BackColor = Color.White;
        btnKey4.Cursor = Cursors.Hand;
        btnKey4.Dock = DockStyle.Fill;
        btnKey4.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey4.FlatStyle = FlatStyle.Flat;
        btnKey4.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey4.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey4.Margin = new Padding(4);
        btnKey4.Name = "btnKey4";
        btnKey4.TabIndex = 3;
        btnKey4.Text = "4";
        btnKey4.UseVisualStyleBackColor = false;
        // 
        // btnKey5
        // 
        btnKey5.BackColor = Color.White;
        btnKey5.Cursor = Cursors.Hand;
        btnKey5.Dock = DockStyle.Fill;
        btnKey5.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey5.FlatStyle = FlatStyle.Flat;
        btnKey5.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey5.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey5.Margin = new Padding(4);
        btnKey5.Name = "btnKey5";
        btnKey5.TabIndex = 4;
        btnKey5.Text = "5";
        btnKey5.UseVisualStyleBackColor = false;
        // 
        // btnKey6
        // 
        btnKey6.BackColor = Color.White;
        btnKey6.Cursor = Cursors.Hand;
        btnKey6.Dock = DockStyle.Fill;
        btnKey6.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey6.FlatStyle = FlatStyle.Flat;
        btnKey6.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey6.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey6.Margin = new Padding(4);
        btnKey6.Name = "btnKey6";
        btnKey6.TabIndex = 5;
        btnKey6.Text = "6";
        btnKey6.UseVisualStyleBackColor = false;
        // 
        // btnKey7
        // 
        btnKey7.BackColor = Color.White;
        btnKey7.Cursor = Cursors.Hand;
        btnKey7.Dock = DockStyle.Fill;
        btnKey7.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey7.FlatStyle = FlatStyle.Flat;
        btnKey7.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey7.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey7.Margin = new Padding(4);
        btnKey7.Name = "btnKey7";
        btnKey7.TabIndex = 6;
        btnKey7.Text = "7";
        btnKey7.UseVisualStyleBackColor = false;
        // 
        // btnKey8
        // 
        btnKey8.BackColor = Color.White;
        btnKey8.Cursor = Cursors.Hand;
        btnKey8.Dock = DockStyle.Fill;
        btnKey8.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey8.FlatStyle = FlatStyle.Flat;
        btnKey8.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey8.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey8.Margin = new Padding(4);
        btnKey8.Name = "btnKey8";
        btnKey8.TabIndex = 7;
        btnKey8.Text = "8";
        btnKey8.UseVisualStyleBackColor = false;
        // 
        // btnKey9
        // 
        btnKey9.BackColor = Color.White;
        btnKey9.Cursor = Cursors.Hand;
        btnKey9.Dock = DockStyle.Fill;
        btnKey9.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey9.FlatStyle = FlatStyle.Flat;
        btnKey9.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey9.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey9.Margin = new Padding(4);
        btnKey9.Name = "btnKey9";
        btnKey9.TabIndex = 8;
        btnKey9.Text = "9";
        btnKey9.UseVisualStyleBackColor = false;
        // 
        // btnKeyClear
        // 
        btnKeyClear.BackColor = Color.FromArgb(254, 242, 242);
        btnKeyClear.Cursor = Cursors.Hand;
        btnKeyClear.Dock = DockStyle.Fill;
        btnKeyClear.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202);
        btnKeyClear.FlatStyle = FlatStyle.Flat;
        btnKeyClear.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        btnKeyClear.ForeColor = Color.FromArgb(220, 38, 38);
        btnKeyClear.Margin = new Padding(4);
        btnKeyClear.Name = "btnKeyClear";
        btnKeyClear.TabIndex = 9;
        btnKeyClear.Text = "X Clear";
        btnKeyClear.UseVisualStyleBackColor = false;
        // 
        // btnKey0
        // 
        btnKey0.BackColor = Color.White;
        btnKey0.Cursor = Cursors.Hand;
        btnKey0.Dock = DockStyle.Fill;
        btnKey0.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKey0.FlatStyle = FlatStyle.Flat;
        btnKey0.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        btnKey0.ForeColor = Color.FromArgb(30, 41, 59);
        btnKey0.Margin = new Padding(4);
        btnKey0.Name = "btnKey0";
        btnKey0.TabIndex = 10;
        btnKey0.Text = "0";
        btnKey0.UseVisualStyleBackColor = false;
        // 
        // btnKeyBack
        // 
        btnKeyBack.BackColor = Color.FromArgb(248, 250, 252);
        btnKeyBack.Cursor = Cursors.Hand;
        btnKeyBack.Dock = DockStyle.Fill;
        btnKeyBack.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
        btnKeyBack.FlatStyle = FlatStyle.Flat;
        btnKeyBack.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        btnKeyBack.ForeColor = Color.FromArgb(30, 41, 59);
        btnKeyBack.Margin = new Padding(4);
        btnKeyBack.Name = "btnKeyBack";
        btnKeyBack.TabIndex = 11;
        btnKeyBack.Text = "<-";
        btnKeyBack.UseVisualStyleBackColor = false;
        // 
        // lblStatus
        // 
        lblStatus.Dock = DockStyle.Fill;
        lblStatus.Font = new Font("Segoe UI", 9.5F);
        lblStatus.ForeColor = Color.FromArgb(220, 38, 38);
        lblStatus.Margin = new Padding(0);
        lblStatus.Name = "lblStatus";
        lblStatus.TabIndex = 5;
        lblStatus.Text = "API zerbitzaria deskonektatuta dago!\nEgiaztatu martxan dagoela (http://localhost:5050)";
        lblStatus.TextAlign = ContentAlignment.MiddleCenter;
        // 
        // btnLogin
        // 
        btnLogin.BackColor = Color.FromArgb(148, 163, 184);
        btnLogin.Cursor = Cursors.Hand;
        btnLogin.Dock = DockStyle.Fill;
        btnLogin.Enabled = false;
        btnLogin.FlatAppearance.BorderSize = 0;
        btnLogin.FlatStyle = FlatStyle.Flat;
        btnLogin.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
        btnLogin.ForeColor = Color.White;
        btnLogin.Margin = new Padding(12, 4, 12, 0);
        btnLogin.Name = "btnLogin";
        btnLogin.TabIndex = 6;
        btnLogin.Text = "API-A DESKONEKTATUTA";
        btnLogin.UseVisualStyleBackColor = false;
        // 
        // LoginForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScroll = true;
        BackColor = Color.FromArgb(241, 245, 249);
        ClientSize = new Size(1280, 800);
        Controls.Add(tblCenterGrid);
        Controls.Add(pnlTopBar);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = true;
        MinimizeBox = true;
        MinimumSize = new Size(800, 740);
        Name = "LoginForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "T1 Jatetxea - Saioa Hasi (TPV Tablet)";
        WindowState = FormWindowState.Maximized;
        pnlTopBar.ResumeLayout(false);
        tblTopBar.ResumeLayout(false);
        tblTopBar.PerformLayout();
        pnlBrandGroup.ResumeLayout(false);
        pnlBrandGroup.PerformLayout();
        tblCenterGrid.ResumeLayout(false);
        tblCenterGrid.PerformLayout();
        pnlCard.ResumeLayout(false);
        tblCard.ResumeLayout(false);
        pnlAvatarHost.ResumeLayout(false);
        pnlPinDots.ResumeLayout(false);
        pnlKeypad.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel pnlTopBar;
    private TableLayoutPanel tblTopBar;
    private FlowLayoutPanel pnlBrandGroup;
    private Label lblLogo;
    private Label lblBrand;
    private Label lblZerbitzariak;
    private TableLayoutPanel tblCenterGrid;
    private Panel pnlCard;
    private TableLayoutPanel tblCard;
    private Panel pnlAvatarHost;
    private Panel pnlAvatars;
    private Panel pnlDivider;
    private Label lblPinTitle;
    private Panel pnlPinDots;
    private Label lblDot1;
    private Label lblDot2;
    private Label lblDot3;
    private Label lblDot4;
    private TableLayoutPanel pnlKeypad;
    private Button btnKey1;
    private Button btnKey2;
    private Button btnKey3;
    private Button btnKey4;
    private Button btnKey5;
    private Button btnKey6;
    private Button btnKey7;
    private Button btnKey8;
    private Button btnKey9;
    private Button btnKeyClear;
    private Button btnKey0;
    private Button btnKeyBack;
    private Label lblStatus;
    private Button btnLogin;
}

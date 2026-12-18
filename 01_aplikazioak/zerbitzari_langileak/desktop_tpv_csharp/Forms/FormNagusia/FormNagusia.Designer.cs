namespace Jatetxea.Desktop.Forms;

partial class FormNagusia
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
        menuStrip = new MenuStrip();
        mnuFitxategia = new ToolStripMenuItem();
        mnuFreskatu = new ToolStripMenuItem();
        mnuSaioaItxi = new ToolStripMenuItem();
        mnuIrten = new ToolStripMenuItem();
        mnuIkusi = new ToolStripMenuItem();
        mnuPantailaOsoa = new ToolStripMenuItem();
        mnuLeihoNormala = new ToolStripMenuItem();
        mnuMahaiak = new ToolStripMenuItem();
        mnuJangela = new ToolStripMenuItem();
        mnuTerraza = new ToolStripMenuItem();
        mnuBarra = new ToolStripMenuItem();
        mnuVip = new ToolStripMenuItem();
        mnuGuztiak = new ToolStripMenuItem();
        mnuErreserbak = new ToolStripMenuItem();
        mnuErreserbakIkusi = new ToolStripMenuItem();
        mnuTiketak = new ToolStripMenuItem();
        mnuTiketakIkusi = new ToolStripMenuItem();
        mnuTxata = new ToolStripMenuItem();
        mnuTxataIreki = new ToolStripMenuItem();
        mnuLaguntza = new ToolStripMenuItem();
        mnuHoniBuruz = new ToolStripMenuItem();
        statusStrip = new StatusStrip();
        lblStatusBista = new ToolStripStatusLabel();
        lblStatusLangilea = new ToolStripStatusLabel();
        lblStatusApi = new ToolStripStatusLabel();
        pnlEdukia = new Panel();
        menuStrip.SuspendLayout();
        statusStrip.SuspendLayout();
        SuspendLayout();
        //
        // menuStrip
        //
        menuStrip.Dock = DockStyle.Top;
        menuStrip.Items.AddRange(new ToolStripItem[]
        {
            mnuFitxategia,
            mnuIkusi,
            mnuMahaiak,
            mnuErreserbak,
            mnuTiketak,
            mnuTxata,
            mnuLaguntza
        });
        menuStrip.Location = new Point(0, 0);
        menuStrip.Name = "menuStrip";
        menuStrip.Padding = new Padding(12, 3, 12, 3);
        menuStrip.Size = new Size(1280, 28);
        menuStrip.TabIndex = 0;
        //
        // mnuFitxategia
        //
        mnuFitxategia.DropDownItems.AddRange(new ToolStripItem[]
        {
            mnuFreskatu,
            new ToolStripSeparator(),
            mnuSaioaItxi,
            mnuIrten
        });
        mnuFitxategia.Name = "mnuFitxategia";
        mnuFitxategia.Text = "&Fitxategia";
        //
        // mnuFreskatu
        //
        mnuFreskatu.Name = "mnuFreskatu";
        mnuFreskatu.ShortcutKeys = Keys.F5;
        mnuFreskatu.Text = "Freskatu";
        //
        // mnuSaioaItxi
        //
        mnuSaioaItxi.Name = "mnuSaioaItxi";
        mnuSaioaItxi.Text = "Saioa Itxi";
        //
        // mnuIrten
        //
        mnuIrten.Name = "mnuIrten";
        mnuIrten.Text = "Irten";
        //
        // mnuIkusi
        //
        mnuIkusi.DropDownItems.AddRange(new ToolStripItem[]
        {
            mnuPantailaOsoa,
            mnuLeihoNormala
        });
        mnuIkusi.Name = "mnuIkusi";
        mnuIkusi.Text = "&Ikusi";
        //
        // mnuPantailaOsoa
        //
        mnuPantailaOsoa.Name = "mnuPantailaOsoa";
        mnuPantailaOsoa.ShortcutKeys = Keys.F11;
        mnuPantailaOsoa.Text = "Pantaila osoa";
        //
        // mnuLeihoNormala
        //
        mnuLeihoNormala.Name = "mnuLeihoNormala";
        mnuLeihoNormala.Text = "Leiho normala";
        //
        // mnuMahaiak
        //
        mnuMahaiak.DropDownItems.AddRange(new ToolStripItem[]
        {
            mnuJangela,
            mnuTerraza,
            mnuBarra,
            mnuVip,
            new ToolStripSeparator(),
            mnuGuztiak
        });
        mnuMahaiak.Name = "mnuMahaiak";
        mnuMahaiak.Text = "&Mahaiak";
        //
        // mnuJangela
        //
        mnuJangela.Name = "mnuJangela";
        mnuJangela.ShortcutKeys = Keys.Control | Keys.D1;
        mnuJangela.Text = "Jangela Nagusia";
        //
        // mnuTerraza
        //
        mnuTerraza.Name = "mnuTerraza";
        mnuTerraza.Text = "Terraza";
        //
        // mnuBarra
        //
        mnuBarra.Name = "mnuBarra";
        mnuBarra.Text = "Barra";
        //
        // mnuVip
        //
        mnuVip.Name = "mnuVip";
        mnuVip.Text = "VIP";
        //
        // mnuGuztiak
        //
        mnuGuztiak.Name = "mnuGuztiak";
        mnuGuztiak.Text = "Guztiak";
        //
        // mnuErreserbak
        //
        mnuErreserbak.DropDownItems.AddRange(new ToolStripItem[] { mnuErreserbakIkusi });
        mnuErreserbak.Name = "mnuErreserbak";
        mnuErreserbak.Text = "&Erreserbak";
        //
        // mnuErreserbakIkusi
        //
        mnuErreserbakIkusi.Name = "mnuErreserbakIkusi";
        mnuErreserbakIkusi.ShortcutKeys = Keys.Control | Keys.D2;
        mnuErreserbakIkusi.Text = "Erreserben Kudeaketa";
        //
        // mnuTiketak
        //
        mnuTiketak.DropDownItems.AddRange(new ToolStripItem[] { mnuTiketakIkusi });
        mnuTiketak.Name = "mnuTiketak";
        mnuTiketak.Text = "&Tiketak";
        //
        // mnuTiketakIkusi
        //
        mnuTiketakIkusi.Name = "mnuTiketakIkusi";
        mnuTiketakIkusi.ShortcutKeys = Keys.Control | Keys.D4;
        mnuTiketakIkusi.Text = "Tiketak Ikusi";
        //
        // mnuTxata
        //
        mnuTxata.DropDownItems.AddRange(new ToolStripItem[] { mnuTxataIreki });
        mnuTxata.Name = "mnuTxata";
        mnuTxata.Text = "&Txata";
        //
        // mnuTxataIreki
        //
        mnuTxataIreki.Name = "mnuTxataIreki";
        mnuTxataIreki.ShortcutKeys = Keys.Control | Keys.D3;
        mnuTxataIreki.Text = "Barne Txata (TCP)";
        //
        // mnuLaguntza
        //
        mnuLaguntza.DropDownItems.AddRange(new ToolStripItem[] { mnuHoniBuruz });
        mnuLaguntza.Name = "mnuLaguntza";
        mnuLaguntza.Text = "&Laguntza";
        //
        // mnuHoniBuruz
        //
        mnuHoniBuruz.Name = "mnuHoniBuruz";
        mnuHoniBuruz.Text = "1T Jatetxea TPVri buruz";
        //
        // statusStrip
        //
        statusStrip.Dock = DockStyle.Bottom;
        statusStrip.Items.AddRange(new ToolStripItem[]
        {
            lblStatusBista,
            lblStatusLangilea,
            lblStatusApi
        });
        statusStrip.Location = new Point(0, 774);
        statusStrip.Name = "statusStrip";
        statusStrip.Size = new Size(1280, 26);
        statusStrip.TabIndex = 1;
        //
        // lblStatusBista
        //
        lblStatusBista.Name = "lblStatusBista";
        lblStatusBista.Spring = true;
        lblStatusBista.Text = "Mahaiak";
        lblStatusBista.TextAlign = ContentAlignment.MiddleLeft;
        //
        // lblStatusLangilea
        //
        lblStatusLangilea.Name = "lblStatusLangilea";
        lblStatusLangilea.Text = "Zerbitzaria";
        //
        // lblStatusApi
        //
        lblStatusApi.Name = "lblStatusApi";
        lblStatusApi.Text = "API: Online";
        //
        // pnlEdukia
        //
        pnlEdukia.Dock = DockStyle.Fill;
        pnlEdukia.Location = new Point(0, 28);
        pnlEdukia.Name = "pnlEdukia";
        pnlEdukia.Size = new Size(1280, 746);
        pnlEdukia.TabIndex = 2;
        //
        // FormNagusia
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1280, 800);
        Controls.Add(pnlEdukia);
        Controls.Add(statusStrip);
        Controls.Add(menuStrip);
        MainMenuStrip = menuStrip;
        MinimumSize = new Size(900, 600);
        Name = "FormNagusia";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "T1 Jatetxea · TPV (FormNagusia)";
        WindowState = FormWindowState.Maximized;
        menuStrip.ResumeLayout(false);
        menuStrip.PerformLayout();
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
        ResumeLayout(false);
        PerformLayout();
    }

    private MenuStrip menuStrip;
    private ToolStripMenuItem mnuFitxategia;
    private ToolStripMenuItem mnuFreskatu;
    private ToolStripMenuItem mnuSaioaItxi;
    private ToolStripMenuItem mnuIrten;
    private ToolStripMenuItem mnuIkusi;
    private ToolStripMenuItem mnuPantailaOsoa;
    private ToolStripMenuItem mnuLeihoNormala;
    private ToolStripMenuItem mnuMahaiak;
    private ToolStripMenuItem mnuJangela;
    private ToolStripMenuItem mnuTerraza;
    private ToolStripMenuItem mnuBarra;
    private ToolStripMenuItem mnuVip;
    private ToolStripMenuItem mnuGuztiak;
    private ToolStripMenuItem mnuErreserbak;
    private ToolStripMenuItem mnuErreserbakIkusi;
    private ToolStripMenuItem mnuTiketak;
    private ToolStripMenuItem mnuTiketakIkusi;
    private ToolStripMenuItem mnuTxata;
    private ToolStripMenuItem mnuTxataIreki;
    private ToolStripMenuItem mnuLaguntza;
    private ToolStripMenuItem mnuHoniBuruz;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel lblStatusBista;
    private ToolStripStatusLabel lblStatusLangilea;
    private ToolStripStatusLabel lblStatusApi;
    private Panel pnlEdukia;
}

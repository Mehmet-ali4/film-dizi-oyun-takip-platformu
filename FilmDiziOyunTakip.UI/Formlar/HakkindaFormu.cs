using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Hakkında penceresi: marka adı, kısa açıklama ve zorunlu TMDB/RAWG kaynak bildirimleri.
/// </summary>
public sealed class HakkindaFormu : XtraForm
{
    public const string TmdbAtifMetni =
        "This product uses the TMDB API but is not endorsed or certified by TMDB.";

    private PanelControl _icerik = null!;
    private TableLayoutPanel _icerikTablo = null!;
    private Panel _altPanel = null!;
    private Panel _altAyirici = null!;
    private FlowLayoutPanel _butonAkis = null!;
    private LabelControl _lblAd = null!;
    private LabelControl _lblAltBaslik = null!;
    private LabelControl _lblAciklama = null!;
    private LabelControl _lblKaynak = null!;
    private LabelControl _lblTmdb = null!;

    public HakkindaFormu()
    {
        ArayuzuOlustur();
        TemaUygula(TemaYoneticisi.AktifPalet);
        TemaYoneticisi.TemaDegisti += TemaUygula;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            TemaYoneticisi.TemaDegisti -= TemaUygula;

        base.Dispose(disposing);
    }

    private void TemaUygula(TemaRenkleri palet)
    {
        BackColor = palet.ArkaPlan;
        _icerik.Appearance.BackColor = palet.KartYuzeyi;
        _icerik.Appearance.Options.UseBackColor = true;
        DiyalogYerlesimYardimcisi.AltPanelTemaUygula(_altPanel, _altAyirici, palet);
        _lblAd.Appearance.ForeColor = palet.AnaYazi;
        _lblAltBaslik.Appearance.ForeColor = palet.Vurgu;
        _lblAciklama.Appearance.ForeColor = palet.AnaYazi;
        _lblKaynak.Appearance.ForeColor = palet.IkincilYazi;
        _lblTmdb.Appearance.ForeColor = palet.IkincilYazi;
    }

    private void ArayuzuOlustur()
    {
        Text = "Hakkında — CinePlay Track";
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        Padding = Padding.Empty;

        var uygulamaIkonu = GorunumYardimcisi.UygulamaIkonuGetir();
        if (uygulamaIkonu is not null)
            Icon = uygulamaIkonu;

        _icerik = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(22, 20, 22, 12)
        };

        _icerikTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _icerikTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Logo + başlık
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Alt başlık
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Açıklama
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Kaynak
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // TMDB zorunlu cümle
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Yer tutucu boşluk

        var ustSatir = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 4),
            Padding = Padding.Empty
        };

        var logo = GorunumYardimcisi.LogoResmiGetir(36);
        if (logo is not null)
        {
            var picLogo = new PictureBox
            {
                Image = logo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(36, 36),
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 10, 0)
            };
            ustSatir.Controls.Add(picLogo);
        }

        _lblAd = new LabelControl
        {
            Text = "CinePlay Track",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 6, 0, 0)
        };
        _lblAd.Appearance.Font = new Font(_lblAd.Appearance.Font.FontFamily, 16f, FontStyle.Bold);
        ustSatir.Controls.Add(_lblAd);

        _lblAltBaslik = new LabelControl
        {
            Text = "Film, Dizi ve Oyun Takip ve Keşif Platformu",
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, 12)
        };
        _lblAltBaslik.Appearance.Font = new Font(_lblAltBaslik.Appearance.Font, FontStyle.Bold);

        _lblAciklama = new LabelControl
        {
            Text = "Film, dizi ve oyunlarınızı tek yerde takip etmenizi, puan ve inceleme yazmanızı, özel listeler ve istatistikler oluşturmanızı ve yapay zeka ile öneri almanızı sağlar.",
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, 14)
        };

        _lblKaynak = new LabelControl
        {
            Text = "Veriler TMDB (JustWatch) ve RAWG'den alınır.",
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, 6)
        };

        _lblTmdb = new LabelControl
        {
            Text = TmdbAtifMetni,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, 4)
        };
        _lblTmdb.Appearance.Font = new Font(_lblTmdb.Appearance.Font, FontStyle.Italic);

        _icerikTablo.Controls.Add(ustSatir, 0, 0);
        _icerikTablo.Controls.Add(_lblAltBaslik, 0, 1);
        _icerikTablo.Controls.Add(_lblAciklama, 0, 2);
        _icerikTablo.Controls.Add(_lblKaynak, 0, 3);
        _icerikTablo.Controls.Add(_lblTmdb, 0, 4);
        _icerik.Controls.Add(_icerikTablo);

        var btnKapat = new SimpleButton
        {
            Text = "Kapat",
            DialogResult = DialogResult.OK,
            AutoSize = true,
            MinimumSize = new Size(100, 34),
            Padding = new Padding(12, 0, 12, 0),
            Margin = Padding.Empty
        };

        (_altPanel, _altAyirici, _butonAkis) = DiyalogYerlesimYardimcisi.AltButonPaneliOlustur(
            new Padding(22, 12, 22, 14),
            btnKapat);

        AcceptButton = btnKapat;
        CancelButton = btnKapat;

        // Dock Z-sırası: önce Fill, sonra Bottom.
        Controls.Add(_icerik);
        Controls.Add(_altPanel);
        BoyutlariHesaplaVeUygula();
    }

    private void BoyutlariHesaplaVeUygula()
    {
        DiyalogYerlesimYardimcisi.BoyutlariUygula(
            this,
            _icerikTablo,
            _icerik,
            _altPanel,
            _butonAkis,
            minIcerikGenislik: 460);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        BoyutlariHesaplaVeUygula();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        BoyutlariHesaplaVeUygula();
    }
}

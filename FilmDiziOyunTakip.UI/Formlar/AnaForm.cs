using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraBars;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using FilmDiziOyunTakip.Business;
using FilmDiziOyunTakip.UI.Gorunumler;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Uygulamanın ana penceresi (CinePlay Track).
/// Ribbon yerine üstte sade bir navigasyon barı (logo, 4 sekme, tema anahtarı, hakkında),
/// ortada aktif ekran paneli, altta durum çubuğu bulunur.
/// UI katmanı yalnızca servis arayüzlerini kullanır; veritabanı bağlantısı bilmez.
/// </summary>
public sealed class AnaForm : XtraForm
{
    private enum Sekme
    {
        Kutuphane,
        Kesfet,
        Istatistik,
        YapayZeka
    }

    private readonly UygulamaServisleri _servisler;
    private Sekme _aktifSekme = Sekme.Kutuphane;

    // Üst bar kontrolleri
    private PanelControl _ustBar = null!;
    private bool _ustBarYenilemeBekliyor;
    private Panel _ustBarAltCizgi = null!;
    private LabelControl _lblMarka = null!;
    private readonly Dictionary<Sekme, SekmeButonu> _sekmeButonlari = [];
    private DropDownButton _btnTema = null!;
    private SimpleButton _btnHakkinda = null!;
    private readonly Dictionary<TemaSecimi, BarCheckItem> _temaMenuOgeleri = [];
    private BarManager _barManager = null!;
    private PopupMenu _temaMenu = null!;

    // Ana içerik ve görünümler (bir kez oluşturulur, geçişte sadece Visible değişir)
    private PanelControl _icerikPaneli = null!;
    private KutuphaneGorunumu _kutuphaneGorunumu = null!;
    private KesfetGorunumu _kesfetGorunumu = null!;
    private IstatistikGorunumu _istatistikGorunumu = null!;
    private YapayZekaGorunumu _yapayZekaGorunumu = null!;

    // Alt durum çubuğu
    private PanelControl _durumCubugu = null!;
    private Panel _durumUstCizgi = null!;
    private LabelControl _lblToplam = null!;
    private LabelControl _lblKaynak = null!;

    public AnaForm(UygulamaServisleri servisler)
    {
        _servisler = servisler ?? throw new ArgumentNullException(nameof(servisler));

        ArayuzuOlustur();
        TemaUygula(TemaYoneticisi.AktifPalet);
        TemaYoneticisi.TemaDegisti += TemaUygula;
        Shown += AnaForm_Shown;

        // Alt+Tab ile dönüşte boyut değişmez. Görev çubuğundan dönüşte ise
        // pencere etkinleştiğinde hâlâ simge durumunda olabilir.
        Activated += (_, _) => UstBariYenile();
        bool simgeDurumundaydi = false;
        Resize += (_, _) =>
        {
            bool simgeDurumunda = WindowState == FormWindowState.Minimized;
            if (simgeDurumundaydi && !simgeDurumunda)
                UstBariYenile();
            simgeDurumundaydi = simgeDurumunda;
        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            TemaYoneticisi.TemaDegisti -= TemaUygula;

        base.Dispose(disposing);
    }

    private void ArayuzuOlustur()
    {
        Text = "CinePlay Track — Film, Dizi ve Oyun Takip ve Keşif Platformu";
        Size = new Size(1240, 740);
        MinimumSize = new Size(980, 600);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        var uygulamaIkonu = GorunumYardimcisi.UygulamaIkonuGetir();
        if (uygulamaIkonu is not null)
            Icon = uygulamaIkonu;

        // Tema açılır menüsü için BarManager
        _barManager = new BarManager { Form = this };
        _temaMenu = new PopupMenu(_barManager);
        TemaMenuOgesiEkle(TemaSecimi.Koyu, GorunumYardimcisi.IkonKoyuTema);
        TemaMenuOgesiEkle(TemaSecimi.Acik, GorunumYardimcisi.IkonAcikTema);
        TemaMenuOgesiEkle(TemaSecimi.Orijinal, GorunumYardimcisi.IkonOrijinalTema);

        UstBarOlustur();
        DurumCubuguOlustur();

        // Orta ana alan
        _icerikPaneli = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder
        };

        _kutuphaneGorunumu = new KutuphaneGorunumu(
            _servisler.IcerikServisi,
            _servisler.IncelemeServisi,
            _servisler.DisKaynakServisi,
            _servisler.ListeServisi)
        {
            Dock = DockStyle.Fill
        };
        _kutuphaneGorunumu.ListeSayisiDegisti += Kutuphane_ListeSayisiDegisti;

        _kesfetGorunumu = new KesfetGorunumu(_servisler.DisKaynakServisi, _servisler.IcerikServisi)
        {
            Dock = DockStyle.Fill,
            Visible = false
        };
        _kesfetGorunumu.IslemTamamlandi += UstBariYenile;
        // Observer: Keşfet ekranı Kütüphane ekranını tanımaz; olay üzerinden yenileme tetiklenir.
        _kesfetGorunumu.IcerikKutuphaneyeEklendi += async id => await _kutuphaneGorunumu.ListeyiYenileAsync(id);

        _istatistikGorunumu = new IstatistikGorunumu(_servisler.IstatistikServisi)
        {
            Dock = DockStyle.Fill,
            Visible = false
        };

        _yapayZekaGorunumu = new YapayZekaGorunumu(_servisler.YapayZekaServisi)
        {
            Dock = DockStyle.Fill,
            Visible = false
        };
        _yapayZekaGorunumu.IslemTamamlandi += UstBariYenile;
        // Observer: Yapay Zeka ekranı Keşfet ekranını tanımaz; olay üzerinden arama aktarılır.
        _yapayZekaGorunumu.KesfetteAraIstendi += async (baslik, tip) =>
        {
            await SekmeSecAsync(Sekme.Kesfet);
            await _kesfetGorunumu.AramaKutusunaYazVeAraAsync(baslik, tip);
        };

        _icerikPaneli.Controls.Add(_kutuphaneGorunumu);
        _icerikPaneli.Controls.Add(_kesfetGorunumu);
        _icerikPaneli.Controls.Add(_istatistikGorunumu);
        _icerikPaneli.Controls.Add(_yapayZekaGorunumu);

        // Dock ekleme sırası: önce Fill, sonra Bottom ve Top.
        Controls.Add(_icerikPaneli);
        Controls.Add(_durumCubugu);
        Controls.Add(_ustBar);

        AktifSekmeGorunumuGuncelle();
    }

    private void UstBarOlustur()
    {
        _ustBar = new PanelControl
        {
            Dock = DockStyle.Top,
            BorderStyle = BorderStyles.NoBorder
        };

        _ustBarAltCizgi = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 1
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(14, 0, 14, 0)
        };
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Logo + marka
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));  // Sekmeler
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); // Tema + hakkında

        // Sol: Logo (varsa) + "CinePlay Track"
        var solPanel = new FlowLayoutPanel
        {
            Anchor = AnchorStyles.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, 16, 0)
        };

        var logoResim = GorunumYardimcisi.LogoResmiGetir(34);
        if (logoResim is not null)
        {
            solPanel.Controls.Add(new PictureBox
            {
                Image = logoResim,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(34, 34),
                BackColor = Color.Transparent,
                Margin = new Padding(0, 1, 10, 0)
            });
        }

        _lblMarka = new LabelControl
        {
            Text = "CinePlay Track",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 5, 0, 0)
        };
        _lblMarka.Appearance.Font = new Font(_lblMarka.Appearance.Font.FontFamily, 13.5f, FontStyle.Bold);
        solPanel.Controls.Add(_lblMarka);

        // Dar pencerede sığmayan sekme, metni kesilmeden alt satıra iner.
        var sekmeAkis = new FlowLayoutPanel
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Margin = Padding.Empty
        };
        sekmeAkis.Controls.Add(SekmeButonuOlustur(Sekme.Kutuphane, "Kütüphane", GorunumYardimcisi.IkonKutuphane));
        sekmeAkis.Controls.Add(SekmeButonuOlustur(Sekme.Kesfet, "Keşfet", GorunumYardimcisi.IkonKesfet));
        sekmeAkis.Controls.Add(SekmeButonuOlustur(Sekme.Istatistik, "İstatistik", GorunumYardimcisi.IkonIstatistik));
        sekmeAkis.Controls.Add(SekmeButonuOlustur(Sekme.YapayZeka, "Yapay Zeka", GorunumYardimcisi.IkonYapayZeka));

        // Sağ: Tema seçici + Ayarlar / Hakkında butonu
        var sagPanel = new FlowLayoutPanel
        {
            Anchor = AnchorStyles.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(10, 0, 0, 0)
        };

        _btnHakkinda = new SimpleButton
        {
            Size = new Size(34, 32),
            ToolTip = "Hakkında",
            Margin = new Padding(6, 0, 0, 0),
            AllowFocus = false
        };
        _btnHakkinda.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonAyarlar);
        _btnHakkinda.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnHakkinda.Click += (_, _) =>
        {
            using var hakkinda = new HakkindaFormu();
            hakkinda.ShowDialog(this);
        };

        _btnTema = new DropDownButton
        {
            Text = "Tema",
            AutoSize = true,
            MinimumSize = new Size(96, 32),
            Padding = new Padding(6, 0, 6, 0),
            DropDownControl = _temaMenu,
            ToolTip = "Arayüz temasını değiştir (Koyu / Açık / Orijinal)",
            Margin = new Padding(0),
            AllowFocus = false
        };
        _btnTema.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(TemaIkonu(TemaYoneticisi.AktifTema));
        _btnTema.ImageOptions.SvgImageSize = new Size(15, 15);
        _btnTema.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _btnTema.ImageOptions.ImageToTextIndent = 5;
        _btnTema.Click += (_, _) => _btnTema.ShowDropDown();

        sagPanel.Controls.Add(_btnHakkinda);
        sagPanel.Controls.Add(_btnTema);

        tablo.Controls.Add(solPanel, 0, 0);
        tablo.Controls.Add(sekmeAkis, 1, 0);
        tablo.Controls.Add(sagPanel, 2, 0);

        _ustBar.Controls.Add(tablo);
        _ustBar.Controls.Add(_ustBarAltCizgi);

        void YuksekligiGuncelle()
        {
            if (WindowState == FormWindowState.Minimized)
                return;

            int yanYukseklik = Math.Max(solPanel.PreferredSize.Height, sagPanel.PreferredSize.Height);
            int sekmeYuksekligi = sekmeAkis.GetPreferredSize(new Size(Math.Max(1, sekmeAkis.Width), 0)).Height;
            _ustBar.Height = Math.Max(yanYukseklik, sekmeYuksekligi)
                + _ustBar.LogicalToDeviceUnits(12) + _ustBarAltCizgi.Height;
        }

        sekmeAkis.SizeChanged += (_, _) => YuksekligiGuncelle();
        _ustBar.DpiChangedAfterParent += (_, _) => YuksekligiGuncelle();
        YuksekligiGuncelle();
    }

    private SekmeButonu SekmeButonuOlustur(Sekme sekme, string metin, string ikonAnahtari)
    {
        var buton = new SekmeButonu(metin, ikonAnahtari);
        buton.Click += async (_, _) => await SekmeSecAsync(sekme);
        _sekmeButonlari[sekme] = buton;
        return buton;
    }

    private sealed class SekmeButonu : SimpleButton
    {
        private const TextFormatFlags MetinBicimi = TextFormatFlags.SingleLine
            | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter;
        private readonly Font _normal;
        private readonly Font _kalin;
        private Image? _ikon;
        private TemaRenkleri _palet = TemaYoneticisi.AktifPalet;
        private bool _aktif;
        private bool _uzerinde;
        private bool _duzGorunum;

        public SekmeButonu(string metin, string ikonAnahtari)
        {
            Text = metin;
            ButtonStyle = BorderStyles.NoBorder;
            AllowFocus = false;
            ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
            ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
            _normal = new Font(Appearance.Font.FontFamily, 9.5f);
            _kalin = new Font(_normal, FontStyle.Bold);
            MouseEnter += (_, _) => { _uzerinde = true; Invalidate(); };
            MouseLeave += (_, _) => { _uzerinde = false; Invalidate(); };
            HandleCreated += (_, _) => Boyutlandir();
            DpiChangedAfterParent += (_, _) => Boyutlandir();
            Boyutlandir();
        }

        private void Boyutlandir()
        {
            // En geniş yazıyı baştan ayır. Seçim değişince komşu sekmeler kaymasın.
            using var grafik = IsHandleCreated ? CreateGraphics() : null;
            Size metin = grafik is null
                ? TextRenderer.MeasureText(Text, _kalin, Size.Empty, MetinBicimi)
                : TextRenderer.MeasureText(grafik, Text, _kalin, Size.Empty, MetinBicimi);
            int ikon = LogicalToDeviceUnits(16);
            ImageOptions.SvgImageSize = new Size(ikon, ikon);
            ImageOptions.ImageToTextIndent = LogicalToDeviceUnits(7);
            int ek = ImageOptions.SvgImage is null ? 0 : ikon + ImageOptions.ImageToTextIndent;
            Size = new Size(metin.Width + ek + LogicalToDeviceUnits(28),
                Math.Max(metin.Height, ikon) + LogicalToDeviceUnits(16));
            Margin = new Padding(0, LogicalToDeviceUnits(2), LogicalToDeviceUnits(6), LogicalToDeviceUnits(2));
        }

        public void StilUygula(TemaRenkleri palet, bool aktif)
        {
            _palet = palet;
            _aktif = aktif;
            // Standart DevExpress çizimi için önceki düz stil hazır tutulur.
            Appearance.BackColor = aktif ? palet.SeciliSatirArkaPlan : Color.Transparent;
            Appearance.ForeColor = aktif ? palet.AnaYazi : palet.IkincilYazi;
            Appearance.Font = aktif ? _kalin : _normal;
            Appearance.Options.UseBackColor = true;
            Appearance.Options.UseForeColor = true;
            Appearance.Options.UseFont = true;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (!_duzGorunum && Width > Height && Height > 1)
            {
                try
                {
                    var durum = e.Graphics.Save();
                    try
                    {
                        e.Graphics.SetClip(ClientRectangle, CombineMode.Intersect);
                        SekmeyiCiz(e.Graphics);
                    }
                    finally
                    {
                        e.Graphics.Restore(durum);
                    }
                    return;
                }
                catch (Exception ex)
                {
                    _duzGorunum = true;
                    System.Diagnostics.Debug.WriteLine($"Sekme düz çizime geçti: {ex.GetType().Name}");
                }
            }

            base.OnPaint(e);
            if (_aktif)
            {
                int kalinlik = LogicalToDeviceUnits(3);
                using var firca = new SolidBrush(_palet.Vurgu);
                e.Graphics.FillRectangle(firca, 0, Height - kalinlik, Width, kalinlik);
            }
        }

        private void SekmeyiCiz(Graphics grafik)
        {
            using var arkaPlan = new SolidBrush(_palet.UstBarArkaPlan);
            grafik.FillRectangle(arkaPlan, ClientRectangle);
            if (_aktif || _uzerinde)
            {
                using var yol = new GraphicsPath();
                float cap = Height - 1;
                yol.AddArc(0, 0, cap, cap, 90, 180);
                yol.AddArc(Width - 1 - cap, 0, cap, cap, -90, 180);
                yol.CloseFigure();
                using var dolgu = new SolidBrush(_aktif ? _palet.Vurgu : Color.FromArgb(13, _palet.Vurgu));
                grafik.SmoothingMode = SmoothingMode.AntiAlias;
                grafik.FillPath(dolgu, yol);
            }

            Color renk = _aktif ? _palet.VurguUzeriYazi : _palet.IkincilYazi;
            Font yazi = _aktif ? _kalin : _normal;
            int metin = TextRenderer.MeasureText(grafik, Text, yazi, Size.Empty, MetinBicimi).Width;
            int ikon = ImageOptions.SvgImageSize.Width;
            int ek = ImageOptions.SvgImage is null ? 0 : ikon + ImageOptions.ImageToTextIndent;
            int x = (Width - metin - ek) / 2;
            if (ImageOptions.SvgImage is { } svg)
            {
                // Mevcut SVG'nin alfa kanalını koru ve simgeye yazıyla aynı kontrastı ver.
                if (_ikon?.Size != ImageOptions.SvgImageSize)
                {
                    _ikon?.Dispose();
                    _ikon = new SvgBitmap(svg).Render(ImageOptions.SvgImageSize, null,
                        DefaultBoolean.False, DefaultBoolean.False);
                }
                using var ayar = new ImageAttributes();
                ayar.SetColorMatrix(new ColorMatrix
                {
                    Matrix00 = 0, Matrix11 = 0, Matrix22 = 0,
                    Matrix40 = renk.R / 255f, Matrix41 = renk.G / 255f, Matrix42 = renk.B / 255f
                });
                grafik.DrawImage(_ikon, new Rectangle(x, (Height - ikon) / 2, ikon, ikon),
                    0, 0, _ikon.Width, _ikon.Height, GraphicsUnit.Pixel, ayar);
            }
            TextRenderer.DrawText(grafik, Text, yazi, new Rectangle(x + ek, 0, metin, Height), renk, MetinBicimi);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _ikon?.Dispose();
                _normal.Dispose();
                _kalin.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    private void DurumCubuguOlustur()
    {
        _durumCubugu = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BorderStyle = BorderStyles.NoBorder
        };

        _durumUstCizgi = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(14, 0, 14, 0)
        };
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _lblToplam = new LabelControl
        {
            Text = "Toplam içerik: 0",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _lblToplam.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _lblKaynak = new LabelControl
        {
            Text = "Veriler TMDB (JustWatch) ve RAWG'den alınır.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _lblKaynak.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
        _lblKaynak.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        tablo.Controls.Add(_lblToplam, 0, 0);
        tablo.Controls.Add(_lblKaynak, 1, 0);

        _durumCubugu.Controls.Add(tablo);
        _durumCubugu.Controls.Add(_durumUstCizgi);
    }

    private void TemaMenuOgesiEkle(TemaSecimi tema, string ikonAnahtari)
    {
        var item = new BarCheckItem(_barManager)
        {
            Caption = TemaYoneticisi.TemaAdi(tema),
            Checked = TemaYoneticisi.AktifTema == tema
        };
        item.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
        item.ImageOptions.SvgImageSize = new Size(16, 16);
        item.ItemClick += (_, _) => TemaYoneticisi.Uygula(tema, kaydet: true);
        _temaMenuOgeleri[tema] = item;
        _temaMenu.AddItem(item);
    }

    private static string TemaIkonu(TemaSecimi tema) => tema switch
    {
        TemaSecimi.Koyu => GorunumYardimcisi.IkonKoyuTema,
        TemaSecimi.Acik => GorunumYardimcisi.IkonAcikTema,
        _ => GorunumYardimcisi.IkonOrijinalTema
    };

    private async Task SekmeSecAsync(Sekme sekme)
    {
        _aktifSekme = sekme;
        AktifSekmeGorunumuGuncelle();

        if (sekme == Sekme.Istatistik)
            await _istatistikGorunumu.YenileAsync();
        else if (sekme == Sekme.Kesfet)
            await _kesfetGorunumu.IlkYuklemeyiYapAsync();
    }

    private void AktifSekmeGorunumuGuncelle()
    {
        _kutuphaneGorunumu.Visible = _aktifSekme == Sekme.Kutuphane;
        _kesfetGorunumu.Visible = _aktifSekme == Sekme.Kesfet;
        _istatistikGorunumu.Visible = _aktifSekme == Sekme.Istatistik;
        _yapayZekaGorunumu.Visible = _aktifSekme == Sekme.YapayZeka;

        SekmeStilleriniGuncelle(TemaYoneticisi.AktifPalet);
        UstBariYenile();
    }

    private void UstBariYenile()
    {
        if (IsDisposed || Disposing || !IsHandleCreated || _ustBarYenilemeBekliyor)
            return;

        // Etkinleşme ve geri yükleme isteklerini yerleşim sonrasında tek çizimde birleştir.
        _ustBarYenilemeBekliyor = true;
        BeginInvoke(() =>
        {
            _ustBarYenilemeBekliyor = false;
            if (IsDisposed || Disposing || WindowState == FormWindowState.Minimized ||
                _ustBar.IsDisposed || !_ustBar.IsHandleCreated)
                return;

            _ustBar.Visible = true;
            _ustBar.PerformLayout();
            _ustBar.Refresh();
        });
    }

    private void TemaUygula(TemaRenkleri palet)
    {
        BackColor = palet.ArkaPlan;

        _ustBar.Appearance.BackColor = palet.UstBarArkaPlan;
        _ustBar.Appearance.Options.UseBackColor = true;
        _ustBarAltCizgi.BackColor = palet.KenarRengi;
        _lblMarka.Appearance.ForeColor = palet.AnaYazi;

        _icerikPaneli.Appearance.BackColor = palet.ArkaPlan;
        _icerikPaneli.Appearance.Options.UseBackColor = true;

        _durumCubugu.Appearance.BackColor = palet.UstBarArkaPlan;
        _durumCubugu.Appearance.Options.UseBackColor = true;
        _durumUstCizgi.BackColor = palet.KenarRengi;
        _lblToplam.Appearance.ForeColor = palet.IkincilYazi;
        _lblKaynak.Appearance.ForeColor = palet.IkincilYazi;

        bool ozelButon = palet.Tema != TemaSecimi.Orijinal;
        _btnTema.Text = "Tema";
        _btnTema.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(TemaIkonu(palet.Tema));
        _btnTema.Appearance.ForeColor = palet.AnaYazi;
        _btnTema.Appearance.BackColor = palet.KartYuzeyi;
        _btnTema.Appearance.Options.UseForeColor = true;
        _btnTema.Appearance.Options.UseBackColor = ozelButon;
        _btnTema.ButtonStyle = ozelButon ? BorderStyles.Simple : BorderStyles.Default;

        _btnHakkinda.Appearance.ForeColor = palet.AnaYazi;
        _btnHakkinda.Appearance.BackColor = palet.KartYuzeyi;
        _btnHakkinda.Appearance.Options.UseForeColor = true;
        _btnHakkinda.Appearance.Options.UseBackColor = ozelButon;
        _btnHakkinda.ButtonStyle = ozelButon ? BorderStyles.Simple : BorderStyles.Default;

        foreach (var (t, menuOgesi) in _temaMenuOgeleri)
            menuOgesi.Checked = t == palet.Tema;

        SekmeStilleriniGuncelle(palet);
        Invalidate(true);
    }

    private void SekmeStilleriniGuncelle(TemaRenkleri palet)
    {
        foreach (var (sekme, buton) in _sekmeButonlari)
            buton.StilUygula(palet, sekme == _aktifSekme);
    }

    private async void AnaForm_Shown(object? sender, EventArgs e)
    {
        await _kutuphaneGorunumu.BaslatAsync();
    }

    private void Kutuphane_ListeSayisiDegisti(int gosterilen, int toplam)
    {
        _lblToplam.Text = gosterilen == toplam
            ? $"Toplam içerik: {toplam}"
            : $"Gösterilen: {gosterilen} / Toplam: {toplam}";
        UstBariYenile();
    }

    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (_aktifSekme != Sekme.Kutuphane)
            return;

        // Kütüphane ekranındaki tüm eski Ribbon kısayollarını koru.
        if (e.Control && e.KeyCode == Keys.N)
        {
            e.Handled = true;
            await _kutuphaneGorunumu.YeniIcerikEkleAsync();
        }
        else if (e.KeyCode == Keys.F2 && e.Modifiers == Keys.None)
        {
            e.Handled = true;
            await _kutuphaneGorunumu.SeciliIcerigiDuzenleAsync();
        }
        else if (e.Control && e.KeyCode == Keys.U)
        {
            e.Handled = true;
            await _kutuphaneGorunumu.SeciliIlerlemeyiGuncelleAsync();
        }
        else if (e.Control && e.KeyCode == Keys.I)
        {
            e.Handled = true;
            await _kutuphaneGorunumu.SeciliIncelemeleriAcAsync();
        }
        else if (e.KeyCode == Keys.F5 && e.Modifiers == Keys.None)
        {
            e.Handled = true;
            await _kutuphaneGorunumu.ListeyiYenileAsync();
        }
        else if (e.KeyCode == Keys.Delete && e.Modifiers == Keys.None)
        {
            if (GorunumYardimcisi.MetinGirisiOdakliMi(ActiveControl))
                return;

            e.Handled = true;
            await _kutuphaneGorunumu.SeciliIcerigiSilAsync();
        }
    }
}

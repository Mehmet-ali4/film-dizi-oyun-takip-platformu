using DevExpress.Utils;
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
    private Panel _ustBarAltCizgi = null!;
    private LabelControl _lblMarka = null!;
    private readonly Dictionary<Sekme, SimpleButton> _sekmeButonlari = [];
    private readonly Dictionary<Sekme, Panel> _sekmeCizgileri = [];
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
            Height = 58,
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
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235)); // Logo + marka
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));  // Sekmeler
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165)); // Tema + hakkında

        // Sol: Logo (varsa) + "CinePlay Track"
        var solPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 11, 0, 0)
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

        // Orta: 4 sekme butonu + aktif sekme alt vurgu çizgisi
        var sekmeAkis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(8, 8, 0, 0)
        };
        sekmeAkis.Controls.Add(SekmeButonuOlustur(Sekme.Kutuphane, "Kütüphane", GorunumYardimcisi.IkonKutuphane, 134));
        sekmeAkis.Controls.Add(SekmeButonuOlustur(Sekme.Kesfet, "Keşfet", GorunumYardimcisi.IkonKesfet, 108));
        sekmeAkis.Controls.Add(SekmeButonuOlustur(Sekme.Istatistik, "İstatistik", GorunumYardimcisi.IkonIstatistik, 118));
        sekmeAkis.Controls.Add(SekmeButonuOlustur(Sekme.YapayZeka, "Yapay Zeka", GorunumYardimcisi.IkonYapayZeka, 136));

        // Sağ: Tema seçici + Ayarlar / Hakkında butonu
        var sagPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 12, 0, 0)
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
    }

    private Panel SekmeButonuOlustur(Sekme sekme, string metin, string ikonAnahtari, int genislik)
    {
        var kapsayici = new Panel
        {
            Size = new Size(genislik, 46),
            Margin = new Padding(0, 0, 6, 0),
            BackColor = Color.Transparent
        };

        var buton = new SimpleButton
        {
            Text = metin,
            Dock = DockStyle.Fill,
            ButtonStyle = BorderStyles.NoBorder,
            AllowFocus = false
        };
        buton.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
        buton.ImageOptions.SvgImageSize = new Size(16, 16);
        buton.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        buton.ImageOptions.ImageToTextIndent = 7;
        buton.Appearance.Font = new Font(buton.Appearance.Font.FontFamily, 9.5f, FontStyle.Regular);
        buton.Click += async (_, _) => await SekmeSecAsync(sekme);

        var altCizgi = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 3,
            Visible = false
        };

        kapsayici.Controls.Add(buton);
        kapsayici.Controls.Add(altCizgi);

        _sekmeButonlari[sekme] = buton;
        _sekmeCizgileri[sekme] = altCizgi;
        return kapsayici;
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
        {
            bool aktif = sekme == _aktifSekme;
            buton.Appearance.BackColor = aktif ? palet.SeciliSatirArkaPlan : Color.Transparent;
            buton.Appearance.ForeColor = aktif ? palet.AnaYazi : palet.IkincilYazi;
            buton.Appearance.Font = new Font(
                buton.Appearance.Font.FontFamily,
                9.5f,
                aktif ? FontStyle.Bold : FontStyle.Regular);
            buton.Appearance.Options.UseBackColor = true;
            buton.Appearance.Options.UseForeColor = true;
            buton.Appearance.Options.UseFont = true;

            var cizgi = _sekmeCizgileri[sekme];
            cizgi.BackColor = palet.Vurgu;
            cizgi.Visible = aktif;
        }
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

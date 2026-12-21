using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using FilmDiziOyunTakip.Business;
using FilmDiziOyunTakip.UI.Gorunumler;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Uygulamanın ana penceresi (DevExpress RibbonForm).
/// Üstte Ribbon sekmeleri, ortada aktif ekran paneli, altta durum çubuğu bulunur.
/// UI katmanı yalnızca servis arayüzlerini kullanır; veritabanı bağlantısı bilmez.
/// </summary>
public sealed class AnaForm : RibbonForm
{
    private readonly UygulamaServisleri _servisler;

    private RibbonControl _ribbon = null!;
    private RibbonPage _pageKutuphane = null!;
    private RibbonPage _pageKesfet = null!;
    private RibbonPage _pageIstatistik = null!;
    private RibbonPage _pageYapayZeka = null!;

    private PanelControl _icerikPaneli = null!;
    private KutuphaneGorunumu _kutuphaneGorunumu = null!;
    private KesfetGorunumu _kesfetGorunumu = null!;
    private IstatistikGorunumu _istatistikGorunumu = null!;
    private YapayZekaGorunumu _yapayZekaGorunumu = null!;

    private BarStaticItem _lblToplam = null!;
    private BarStaticItem _lblKaynak = null!;

    public AnaForm(UygulamaServisleri servisler)
    {
        _servisler = servisler ?? throw new ArgumentNullException(nameof(servisler));

        ArayuzuOlustur();
        Shown += AnaForm_Shown;
    }

    private void ArayuzuOlustur()
    {
        Text = "Film, Dizi ve Oyun Takip ve Keşif Platformu";
        Size = new Size(1200, 700);
        MinimumSize = new Size(960, 560);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        _ribbon = new RibbonControl
        {
            Dock = DockStyle.Top,
            ShowApplicationButton = DefaultBoolean.False,
            ShowToolbarCustomizeItem = false
        };
        ((System.ComponentModel.ISupportInitialize)_ribbon).BeginInit();

        // 4 ana Ribbon sekmesi
        _pageKutuphane = new RibbonPage("Kütüphane");
        _pageKesfet = new RibbonPage("Keşfet");
        _pageIstatistik = new RibbonPage("İstatistik");
        _pageYapayZeka = new RibbonPage("Yapay Zeka");

        // Kütüphane sekmesi buton grupları
        var grpIcerik = new RibbonPageGroup("İçerik İşlemleri");
        var grpListe = new RibbonPageGroup("Liste");
        var grpPlatform = new RibbonPageGroup("Platform");
        var grpListeler = new RibbonPageGroup("Listeler");

        var btnEkle = ButonOlustur("Ekle", GorunumYardimcisi.IkonEkle, new BarShortcut(Keys.Control | Keys.N), "Yeni içerik ekler (Ctrl+N)");
        btnEkle.ItemClick += async (_, _) => await _kutuphaneGorunumu.YeniIcerikEkleAsync();

        var btnDuzenle = ButonOlustur("Düzenle", GorunumYardimcisi.IkonDuzenle, new BarShortcut(Keys.F2), "Seçili içeriği düzenler (F2)");
        btnDuzenle.ItemClick += async (_, _) => await _kutuphaneGorunumu.SeciliIcerigiDuzenleAsync();

        // Del tuşu metin kutularıyla çakışmasın diye BarShortcut yerine grid/KeyDown içinde ele alınır.
        var btnSil = ButonOlustur("Sil", GorunumYardimcisi.IkonSil, null, "Seçili içeriği siler (Del)");
        btnSil.ItemClick += async (_, _) => await _kutuphaneGorunumu.SeciliIcerigiSilAsync();

        var btnIlerleme = ButonOlustur("İlerlemeyi Güncelle", GorunumYardimcisi.IkonOnay, new BarShortcut(Keys.Control | Keys.U), "Seçili içeriğin ilerlemesini günceller (Ctrl+U)");
        btnIlerleme.ItemClick += async (_, _) => await _kutuphaneGorunumu.SeciliIlerlemeyiGuncelleAsync();

        var btnIncelemeler = ButonOlustur("İncelemeler", GorunumYardimcisi.IkonDuzenle, new BarShortcut(Keys.Control | Keys.I), "Seçili içeriğin puan ve incelemelerini açar (Ctrl+I)");
        btnIncelemeler.ItemClick += async (_, _) => await _kutuphaneGorunumu.SeciliIncelemeleriAcAsync();

        var btnYenile = ButonOlustur("Yenile", GorunumYardimcisi.IkonYenile, new BarShortcut(Keys.F5), "İçerik listesini yeniler (F5)");
        btnYenile.ItemClick += async (_, _) => await _kutuphaneGorunumu.ListeyiYenileAsync();

        var btnPlatformYenile = ButonOlustur("Platformları Yenile", GorunumYardimcisi.IkonYenile, null, "7 günden eskiyse seçili içeriğin platform bilgisini günceller");
        btnPlatformYenile.ItemClick += async (_, _) => await _kutuphaneGorunumu.SeciliPlatformlariYenileAsync(zorla: false);

        var btnPlatformZorla = ButonOlustur("Zorla Yenile", GorunumYardimcisi.IkonYenile, null, "Önbellek süresine bakmadan seçili içeriğin platform bilgisini günceller");
        btnPlatformZorla.ItemClick += async (_, _) => await _kutuphaneGorunumu.SeciliPlatformlariYenileAsync(zorla: true);

        var btnListeyeEkle = ButonOlustur("Listeye Ekle", GorunumYardimcisi.IkonEkle, null, "Seçili içeriği özel bir listeye ekler");
        btnListeyeEkle.ItemClick += (_, _) => _kutuphaneGorunumu.SeciliIcerigiListeyeEkle();

        var btnListeleriYonet = ButonOlustur("Listeleri Yönet", GorunumYardimcisi.IkonDuzenle, null, "Özel listeleri ve içeriklerini yönetir");
        btnListeleriYonet.ItemClick += (_, _) => _kutuphaneGorunumu.ListeleriYonetAc();

        grpIcerik.ItemLinks.Add(btnEkle);
        grpIcerik.ItemLinks.Add(btnDuzenle);
        grpIcerik.ItemLinks.Add(btnSil);
        grpIcerik.ItemLinks.Add(btnIlerleme);
        grpIcerik.ItemLinks.Add(btnIncelemeler);
        grpListe.ItemLinks.Add(btnYenile);
        grpPlatform.ItemLinks.Add(btnPlatformYenile);
        grpPlatform.ItemLinks.Add(btnPlatformZorla);
        grpListeler.ItemLinks.Add(btnListeyeEkle);
        grpListeler.ItemLinks.Add(btnListeleriYonet);

        _pageKutuphane.Groups.Add(grpIcerik);
        _pageKutuphane.Groups.Add(grpListe);
        _pageKutuphane.Groups.Add(grpPlatform);
        _pageKutuphane.Groups.Add(grpListeler);

        _ribbon.Pages.AddRange([_pageKutuphane, _pageKesfet, _pageIstatistik, _pageYapayZeka]);
        _ribbon.SelectedPage = _pageKutuphane;
        _ribbon.SelectedPageChanged += Ribbon_SelectedPageChanged;

        // Alt durum çubuğu
        var statusBar = new RibbonStatusBar { Dock = DockStyle.Bottom, Ribbon = _ribbon };
        _lblToplam = new BarStaticItem { Caption = "Toplam içerik: 0" };
        _lblKaynak = new BarStaticItem
        {
            Caption = "Veriler TMDB (JustWatch) ve RAWG'den alınır",
            Alignment = BarItemLinkAlignment.Right
        };
        _ribbon.Items.AddRange([_lblToplam, _lblKaynak]);
        statusBar.ItemLinks.Add(_lblToplam);
        statusBar.ItemLinks.Add(_lblKaynak);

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

        // Ekranlar bir kez oluşturulur; sekme değişiminde yalnızca görünürlük değiştirilir.
        _kesfetGorunumu = new KesfetGorunumu(_servisler.DisKaynakServisi)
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
            _ribbon.SelectedPage = _pageKesfet;
            await _kesfetGorunumu.AramaKutusunaYazVeAraAsync(baslik, tip);
        };

        _icerikPaneli.Controls.Add(_kutuphaneGorunumu);
        _icerikPaneli.Controls.Add(_kesfetGorunumu);
        _icerikPaneli.Controls.Add(_istatistikGorunumu);
        _icerikPaneli.Controls.Add(_yapayZekaGorunumu);

        // Dock ekleme sırası: önce Fill, sonra Top ve Bottom.
        Controls.Add(_icerikPaneli);
        Controls.Add(statusBar);
        Controls.Add(_ribbon);

        Ribbon = _ribbon;
        StatusBar = statusBar;
        ((System.ComponentModel.ISupportInitialize)_ribbon).EndInit();

        AktifGorunumuGuncelle();
    }

    private BarButtonItem ButonOlustur(string metin, string ikonAnahtari, BarShortcut? kisayol, string ipucu)
    {
        var item = new BarButtonItem(_ribbon.Manager, metin)
        {
            RibbonStyle = RibbonItemStyles.Large,
            Hint = ipucu
        };
        item.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
        item.ImageOptions.SvgImageSize = new Size(28, 28);
        if (kisayol is not null)
            item.ItemShortcut = kisayol;
        return item;
    }

    private async void AnaForm_Shown(object? sender, EventArgs e)
    {
        await _kutuphaneGorunumu.BaslatAsync();
    }

    private async void Ribbon_SelectedPageChanged(object? sender, EventArgs e)
    {
        AktifGorunumuGuncelle();

        // İstatistik sekmesine her geçişte veriler tazelenir.
        if (_ribbon.SelectedPage == _pageIstatistik)
            await _istatistikGorunumu.YenileAsync();
    }

    private void AktifGorunumuGuncelle()
    {
        _kutuphaneGorunumu.Visible = _ribbon.SelectedPage == _pageKutuphane;
        _kesfetGorunumu.Visible = _ribbon.SelectedPage == _pageKesfet;
        _istatistikGorunumu.Visible = _ribbon.SelectedPage == _pageIstatistik;
        _yapayZekaGorunumu.Visible = _ribbon.SelectedPage == _pageYapayZeka;
    }

    private void Kutuphane_ListeSayisiDegisti(int gosterilen, int toplam)
    {
        _lblToplam.Caption = gosterilen == toplam
            ? $"Toplam içerik: {toplam}"
            : $"Gösterilen: {gosterilen} / Toplam: {toplam}";
    }

    protected override async void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Arama kutusu gibi bir metin alanı odaklıyken Del tuşu normal karakter silme işlevini yapar.
        if (e.KeyCode == Keys.Delete && e.Modifiers == Keys.None && _ribbon.SelectedPage == _pageKutuphane)
        {
            if (ActiveControl is TextBoxBase or TextEdit)
                return;

            e.Handled = true;
            await _kutuphaneGorunumu.SeciliIcerigiSilAsync();
        }
    }
}

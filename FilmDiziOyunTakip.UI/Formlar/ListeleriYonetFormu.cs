using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.UI.Modeller;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Özel liste yönetimi penceresi.
/// Solda listeler (ad, içerik sayısı), sağda seçili listenin içerikleri yer alır.
/// Liste silindiğinde içindeki içerikler kütüphanede korunur.
/// </summary>
public sealed class ListeleriYonetFormu : XtraForm
{
    private readonly IListeServisi _listeServisi;

    private GridControl _gridListeler = null!;
    private GridView _viewListeler = null!;
    private GridControl _gridIcerikler = null!;
    private GridView _viewIcerikler = null!;
    private PanelControl _altPanel = null!;
    private FlowLayoutPanel _solButonlar = null!;
    private SimpleButton _btnKapat = null!;

    public ListeleriYonetFormu(IListeServisi listeServisi)
    {
        _listeServisi = listeServisi ?? throw new ArgumentNullException(nameof(listeServisi));
        ArayuzuOlustur();
        Shown += async (_, _) => await ListeleriYenileAsync();
    }

    private ListeSatiri? SeciliListe =>
        _viewListeler.GetFocusedRow() is ListeSatiri satir ? satir : null;

    private IcerikListeSatiri? SeciliIcerik =>
        _viewIcerikler.GetFocusedRow() is IcerikListeSatiri satir ? satir : null;

    private void ArayuzuOlustur()
    {
        Text = "Özel Listeleri Yönet";
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(960, 560);
        MinimumSize = new Size(760, 420);
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(12);

        var ikon = GorunumYardimcisi.UygulamaIkonuGetir();
        if (ikon is not null)
            Icon = ikon;

        var anaTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        anaTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        anaTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        anaTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Sol: Listeler
        var solGrup = new GroupControl
        {
            Text = "Listeler",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 6, 0),
            Padding = new Padding(6)
        };
        _gridListeler = new GridControl { Dock = DockStyle.Fill };
        _viewListeler = GridAyarla(_gridListeler);
        SutunEkle(_viewListeler, nameof(ListeSatiri.Ad), "Liste Adı", 200, HorzAlignment.Near);
        SutunEkle(_viewListeler, nameof(ListeSatiri.IcerikSayisi), "İçerik Sayısı", 95, HorzAlignment.Center);
        _viewListeler.FocusedRowChanged += async (_, _) => await SeciliListeIcerikleriniYenileAsync();
        _viewListeler.CustomDrawEmptyForeground += (_, e) =>
            BosListeCiz(_viewListeler, e, "Henüz liste oluşturulmadı");
        solGrup.Controls.Add(_gridListeler);

        // Sağ: Seçili listenin içerikleri
        var sagGrup = new GroupControl
        {
            Text = "Seçili Listedeki İçerikler",
            Dock = DockStyle.Fill,
            Margin = new Padding(6, 0, 0, 0),
            Padding = new Padding(6)
        };
        _gridIcerikler = new GridControl { Dock = DockStyle.Fill };
        _viewIcerikler = GridAyarla(_gridIcerikler);
        SutunEkle(_viewIcerikler, nameof(IcerikListeSatiri.Baslik), "Başlık", 200, HorzAlignment.Near);
        SutunEkle(_viewIcerikler, nameof(IcerikListeSatiri.TipMetni), "Tip", 65, HorzAlignment.Center);
        SutunEkle(_viewIcerikler, nameof(IcerikListeSatiri.YilMetni), "Yıl", 55, HorzAlignment.Center);
        SutunEkle(_viewIcerikler, nameof(IcerikListeSatiri.DurumMetni), "Durum", 105, HorzAlignment.Center);
        SutunEkle(_viewIcerikler, nameof(IcerikListeSatiri.OrtalamaPuanMetni), "Ortalama Puan", 90, HorzAlignment.Center);
        _viewIcerikler.CustomDrawEmptyForeground += (_, e) =>
            BosListeCiz(_viewIcerikler, e, "Bu listede içerik yok");
        sagGrup.Controls.Add(_gridIcerikler);

        anaTablo.Controls.Add(solGrup, 0, 0);
        anaTablo.Controls.Add(sagGrup, 1, 0);

        // Alt buton satırı (yüksekliği DPI ve buton boyutuna göre dinamik hesaplanır)
        _altPanel = new PanelControl
        {
            Dock = DockStyle.Bottom,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 10, 0, 0)
        };

        var btnYeni = ButonOlustur("Yeni Liste", GorunumYardimcisi.IkonEkle, 122);
        btnYeni.Click += async (_, _) => await YeniListeAsync();

        var btnSil = ButonOlustur("Listeyi Sil", GorunumYardimcisi.IkonSil, 122);
        btnSil.Click += async (_, _) => await SeciliListeyiSilAsync();

        var btnCikar = ButonOlustur("Listeden Çıkar", GorunumYardimcisi.IkonSil, 142);
        btnCikar.Click += async (_, _) => await SeciliIcerigiCikarAsync();

        _btnKapat = new SimpleButton
        {
            Text = "Kapat",
            Dock = DockStyle.Right,
            AutoSize = true,
            MinimumSize = new Size(96, 34),
            Padding = new Padding(10, 0, 10, 0),
            DialogResult = DialogResult.OK
        };

        _solButonlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _solButonlar.Controls.AddRange([btnYeni, btnSil, btnCikar]);

        _altPanel.Controls.Add(_btnKapat);
        _altPanel.Controls.Add(_solButonlar);

        // Dock sırası: Fill, Bottom.
        Controls.Add(anaTablo);
        Controls.Add(_altPanel);
        CancelButton = _btnKapat;
        BoyutlariHesaplaVeUygula();
    }

    private void BoyutlariHesaplaVeUygula()
    {
        float olcek = Math.Max(1f, DeviceDpi / 96f);
        Size solTercih = DiyalogYerlesimYardimcisi.AkisTercihOlc(_solButonlar);
        Size kapatTercih = _btnKapat.GetPreferredSize(Size.Empty);
        int kapatW = Math.Max(_btnKapat.MinimumSize.Width, kapatTercih.Width);
        int kapatH = Math.Max(_btnKapat.MinimumSize.Height, kapatTercih.Height);
        int altH = Math.Max((int)Math.Ceiling(48 * olcek), Math.Max(solTercih.Height, kapatH) + _altPanel.Padding.Vertical + 4);
        _altPanel.Height = altH;

        int minGenislik = Math.Max((int)Math.Ceiling(720 * olcek), solTercih.Width + kapatW + (int)Math.Ceiling(64 * olcek));
        int minYukseklik = (int)Math.Ceiling(400 * olcek);
        Rectangle alan = Screen.FromPoint(Cursor.Position).WorkingArea;
        MinimumSize = new Size(Math.Min(minGenislik, alan.Width - 24), Math.Min(minYukseklik, alan.Height - 24));
        DiyalogYerlesimYardimcisi.EkranIcindeOrtala(this, alan);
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

    private async Task ListeleriYenileAsync(int? secilecekListeId = null)
    {
        try
        {
            int? hedefId = secilecekListeId ?? SeciliListe?.Id;
            var listeler = await _listeServisi.ListeleAsync();

            var satirlar = new List<ListeSatiri>(listeler.Count);
            foreach (var liste in listeler)
            {
                var icerikler = await _listeServisi.IcerikleriGetirAsync(liste.Id);
                satirlar.Add(new ListeSatiri
                {
                    Id = liste.Id,
                    Ad = liste.Ad,
                    IcerikSayisi = icerikler.Count
                });
            }

            _gridListeler.DataSource = satirlar;
            if (hedefId is int id)
                ListeSatiriniSec(id);

            await SeciliListeIcerikleriniYenileAsync();
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    private async Task SeciliListeIcerikleriniYenileAsync()
    {
        if (SeciliListe is not { } liste)
        {
            _gridIcerikler.DataSource = null;
            return;
        }

        try
        {
            var icerikler = await _listeServisi.IcerikleriGetirAsync(liste.Id);
            _gridIcerikler.DataSource = icerikler.Select(IcerikListeSatiri.Olustur).ToList();
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    private async Task YeniListeAsync()
    {
        string? ad = XtraInputBox.Show(
            "Yeni liste adını girin:",
            "Yeni Özel Liste",
            string.Empty);

        if (ad is null)
            return; // İptal edildi.

        try
        {
            var liste = await _listeServisi.OlusturAsync(ad);
            await ListeleriYenileAsync(liste.Id);
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        catch (DogrulamaHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    private async Task SeciliListeyiSilAsync()
    {
        if (SeciliListe is not { } liste)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen silmek için bir liste seçin.");
            return;
        }

        if (!GorunumYardimcisi.OnaySor(
                this,
                $"\"{liste.Ad}\" listesini silmek istediğinize emin misiniz?\n(Listedeki içerikler kütüphanenizde kalmaya devam eder.)"))
        {
            return;
        }

        try
        {
            await _listeServisi.SilAsync(liste.Id);
            await ListeleriYenileAsync();
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    private async Task SeciliIcerigiCikarAsync()
    {
        if (SeciliListe is not { } liste)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen önce bir liste seçin.");
            return;
        }

        if (SeciliIcerik is not { } icerik)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen listeden çıkarmak için bir içerik seçin.");
            return;
        }

        try
        {
            await _listeServisi.IcerikCikarAsync(liste.Id, icerik.Id);
            await ListeleriYenileAsync(liste.Id);
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    private void ListeSatiriniSec(int listeId)
    {
        for (int i = 0; i < _viewListeler.RowCount; i++)
        {
            if (_viewListeler.GetRow(i) is ListeSatiri satir && satir.Id == listeId)
            {
                _viewListeler.FocusedRowHandle = i;
                return;
            }
        }
    }

    private static GridView GridAyarla(GridControl grid)
    {
        var view = new GridView(grid);
        grid.MainView = view;
        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.ReadOnly = true;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.RowHeight = 28;
        return view;
    }

    private static void SutunEkle(GridView view, string alanAdi, string baslik, int genislik, HorzAlignment hiza)
    {
        var col = view.Columns.AddVisible(alanAdi, baslik);
        col.Width = genislik;
        col.AppearanceHeader.TextOptions.HAlignment = hiza;
        col.AppearanceCell.TextOptions.HAlignment = hiza;
    }

    private static SimpleButton ButonOlustur(string metin, string ikonAnahtari, int minGenislik)
    {
        var btn = new SimpleButton
        {
            Text = metin,
            AutoSize = true,
            MinimumSize = new Size(minGenislik, 34),
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 0, 8, 0)
        };
        btn.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
        btn.ImageOptions.SvgImageSize = new Size(16, 16);
        return btn;
    }

    private static void BosListeCiz(GridView view, CustomDrawEventArgs e, string mesaj)
    {
        if (view.RowCount > 0)
            return;

        using var font = new Font(view.Appearance.Row.Font.FontFamily, 10.5f, FontStyle.Regular);
        var boyut = e.Cache.CalcTextSize(mesaj, font);
        var konum = new PointF(
            e.Bounds.X + (e.Bounds.Width - boyut.Width) / 2f,
            e.Bounds.Y + (e.Bounds.Height - boyut.Height) / 2f);

        using var firca = new SolidBrush(TemaYoneticisi.AktifPalet.IkincilYazi);
        e.Cache.DrawString(mesaj, font, firca, konum);
    }
}

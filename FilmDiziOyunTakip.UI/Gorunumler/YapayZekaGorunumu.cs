using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.YapayZeka;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.UI.Modeller;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Gorunumler;

/// <summary>
/// Yapay Zeka ekranı: solda Kişisel Öneri, sağda Doğal Dille Arama paneli.
/// Platform bilgisi AI'dan istenmez; arama sonuçları kendi veritabanımızdan gelir.
/// </summary>
public sealed class YapayZekaGorunumu : XtraUserControl
{
    public const string OneriUyariMetni =
        "Bu öneriler yapay zeka tarafından üretilmiştir, doğrulayınız.";

    private readonly IYapayZekaServisi _yapayZekaServisi;
    private bool _islemSuruyor;

    // Kişisel Öneri kontrolleri
    private SimpleButton _btnOneriAl = null!;
    private SimpleButton _btnKesfetteAra = null!;
    private LabelControl _lblOneriDurum = null!;
    private GridControl _gridOneri = null!;
    private GridView _viewOneri = null!;

    // Doğal Dille Arama kontrolleri
    private TextEdit _txtDogalArama = null!;
    private SimpleButton _btnDogalAra = null!;
    private LabelControl _lblAramaDurum = null!;
    private LabelControl _lblAnlasilanFiltre = null!;
    private GridControl _gridArama = null!;
    private GridView _viewArama = null!;

    public YapayZekaGorunumu(IYapayZekaServisi yapayZekaServisi)
    {
        _yapayZekaServisi = yapayZekaServisi ?? throw new ArgumentNullException(nameof(yapayZekaServisi));
        ArayuzuOlustur();
    }

    /// <summary>
    /// Kullanıcı bir AI önerisi için "Keşfet'te Ara" butonuna bastığında tetiklenir (Observer).
    /// AnaForm bu olayı dinleyerek Keşfet sekmesine geçip arama kutusunu doldurur.
    /// </summary>
    public event Action<string, IcerikTipi>? KesfetteAraIstendi;

    public OneriSatiri? SeciliOneri =>
        _viewOneri.GetFocusedRow() is OneriSatiri satir ? satir : null;

    /// <summary>
    /// AramaFiltresi nesnesini kullanıcıya gösterilecek tek satırlık Türkçe özete çevirir.
    /// Örn: "Anlaşılan filtre: Dizi, Komedi, Netflix, en fazla 12 bölüm"
    /// </summary>
    public static string FiltreOzetiMetniOlustur(AramaFiltresi filtre)
    {
        var parcalar = new List<string>();

        if (filtre.Tip is IcerikTipi tip)
            parcalar.Add(GorunumYardimcisi.TipMetni(tip));

        if (filtre.Durum is IzlemeDurumu durum)
            parcalar.Add(GorunumYardimcisi.DurumMetni(durum));

        if (!string.IsNullOrWhiteSpace(filtre.TurAdi))
            parcalar.Add(filtre.TurAdi);

        if (!string.IsNullOrWhiteSpace(filtre.PlatformAdi))
            parcalar.Add(filtre.PlatformAdi);

        if (filtre.MinPuan is double puan)
            parcalar.Add($"en az {puan:0.#} puan");

        if (filtre.BaslangicYili is int bas && filtre.BitisYili is int bit)
            parcalar.Add($"{bas}-{bit}");
        else if (filtre.BaslangicYili is int b1)
            parcalar.Add($"{b1} ve sonrası");
        else if (filtre.BitisYili is int b2)
            parcalar.Add($"{b2} ve öncesi");

        if (filtre.MaksSureDakika is int sure)
            parcalar.Add($"en fazla {sure} dk");

        if (filtre.MaksBolumSayisi is int bolum)
            parcalar.Add($"en fazla {bolum} bölüm");

        if (!string.IsNullOrWhiteSpace(filtre.AnahtarKelime))
            parcalar.Add($"\"{filtre.AnahtarKelime}\"");

        return parcalar.Count == 0
            ? "Anlaşılan filtre: Genel (tüm içerikler)"
            : $"Anlaşılan filtre: {string.Join(", ", parcalar)}";
    }

    private void ArayuzuOlustur()
    {
        Padding = new Padding(8);

        var anaTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        anaTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        anaTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        anaTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var oneriPaneli = OneriPaneliOlustur();
        oneriPaneli.Margin = new Padding(0, 0, 6, 0);

        var aramaPaneli = DogalAramaPaneliOlustur();
        aramaPaneli.Margin = new Padding(6, 0, 0, 0);

        anaTablo.Controls.Add(oneriPaneli, 0, 0);
        anaTablo.Controls.Add(aramaPaneli, 1, 0);
        Controls.Add(anaTablo);
    }

    private GroupControl OneriPaneliOlustur()
    {
        var grup = new GroupControl
        {
            Text = "Kişisel Öneri",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        var ustPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 46,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 6)
        };

        var ustTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        ustTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ustTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        ustTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        ustTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _btnOneriAl = new SimpleButton
        {
            Text = "Öneri Al",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 8, 4)
        };
        _btnOneriAl.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonYenile);
        _btnOneriAl.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnOneriAl.Click += async (_, _) => await OneriAlAsync();

        _btnKesfetteAra = new SimpleButton
        {
            Text = "Keşfet'te Ara",
            Dock = DockStyle.Fill,
            Enabled = false,
            Margin = new Padding(0, 4, 8, 4)
        };
        _btnKesfetteAra.Click += (_, _) => KesfetteAraTetikle();

        _lblOneriDurum = new LabelControl
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Margin = new Padding(4, 10, 0, 0)
        };

        ustTablo.Controls.Add(_btnOneriAl, 0, 0);
        ustTablo.Controls.Add(_btnKesfetteAra, 1, 0);
        ustTablo.Controls.Add(_lblOneriDurum, 2, 0);
        ustPanel.Controls.Add(ustTablo);

        var altUyariPanel = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 6, 0, 0)
        };
        var lblUyari = new LabelControl
        {
            Text = OneriUyariMetni,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        altUyariPanel.Controls.Add(lblUyari);

        // Öneri grid'i: Başlık, Tip, Gerekçe (platform sütunu YOK)
        _gridOneri = new GridControl { Dock = DockStyle.Fill };
        _viewOneri = GridAyarla(_gridOneri);
        SutunEkle(_viewOneri, nameof(OneriSatiri.Baslik), "Başlık", 150, HorzAlignment.Near);
        SutunEkle(_viewOneri, nameof(OneriSatiri.TipMetni), "Tip", 65, HorzAlignment.Center);
        SutunEkle(_viewOneri, nameof(OneriSatiri.Gerekce), "Gerekçe", 260, HorzAlignment.Near);

        _viewOneri.FocusedRowChanged += (_, _) =>
            _btnKesfetteAra.Enabled = !_islemSuruyor && SeciliOneri is not null;
        _viewOneri.CustomDrawEmptyForeground += (_, e) =>
            BosListeCiz(_viewOneri, e, "Henüz öneri yok");

        // Dock sırası: Fill, Bottom, Top.
        grup.Controls.Add(_gridOneri);
        grup.Controls.Add(altUyariPanel);
        grup.Controls.Add(ustPanel);
        return grup;
    }

    private GroupControl DogalAramaPaneliOlustur()
    {
        var grup = new GroupControl
        {
            Text = "Doğal Dille Arama (Kütüphanemde)",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        var ustPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 72,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 6)
        };

        var aramaTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        aramaTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        aramaTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        aramaTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        aramaTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));

        _txtDogalArama = new TextEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 5, 8, 5)
        };
        _txtDogalArama.Properties.NullValuePrompt = "Örn: Netflix'te olan kısa komik bir dizi";
        _txtDogalArama.Properties.NullValuePromptShowForEmptyValue = true;
        _txtDogalArama.KeyDown += TxtDogalArama_KeyDown;

        _btnDogalAra = new SimpleButton
        {
            Text = "Ara",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 8, 4)
        };
        _btnDogalAra.Click += async (_, _) => await DogalDilAraAsync();

        _lblAramaDurum = new LabelControl
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Margin = new Padding(4, 10, 0, 0)
        };

        aramaTablo.Controls.Add(_txtDogalArama, 0, 0);
        aramaTablo.Controls.Add(_btnDogalAra, 1, 0);
        aramaTablo.Controls.Add(_lblAramaDurum, 2, 0);

        _lblAnlasilanFiltre = new LabelControl
        {
            Text = "Anlaşılan filtre: -",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Padding = new Padding(2, 4, 0, 0)
        };

        ustPanel.Controls.Add(_lblAnlasilanFiltre);
        ustPanel.Controls.Add(aramaTablo);

        // Doğal dil arama sonuç grid'i: Başlık, Tip, Yıl, Durum, Ortalama Puan
        _gridArama = new GridControl { Dock = DockStyle.Fill };
        _viewArama = GridAyarla(_gridArama);
        SutunEkle(_viewArama, nameof(IcerikListeSatiri.Baslik), "Başlık", 180, HorzAlignment.Near);
        SutunEkle(_viewArama, nameof(IcerikListeSatiri.TipMetni), "Tip", 65, HorzAlignment.Center);
        SutunEkle(_viewArama, nameof(IcerikListeSatiri.YilMetni), "Yıl", 55, HorzAlignment.Center);
        SutunEkle(_viewArama, nameof(IcerikListeSatiri.DurumMetni), "Durum", 105, HorzAlignment.Center);
        SutunEkle(_viewArama, nameof(IcerikListeSatiri.OrtalamaPuanMetni), "Ortalama Puan", 90, HorzAlignment.Center);

        _viewArama.CustomDrawEmptyForeground += (_, e) =>
            BosListeCiz(_viewArama, e, "Eşleşen içerik bulunamadı");

        grup.Controls.Add(_gridArama);
        grup.Controls.Add(ustPanel);
        return grup;
    }

    public async Task OneriAlAsync()
    {
        if (_islemSuruyor)
            return;

        IslemDurumuAyarla(true, oneriMesaji: "Düşünüyor...", aramaMesaji: null);
        try
        {
            var oneriler = await _yapayZekaServisi.OneriAlAsync(5);
            var satirlar = oneriler.Select(OneriSatiri.Olustur).ToList();
            _gridOneri.DataSource = satirlar;

            if (satirlar.Count > 0)
            {
                _viewOneri.FocusedRowHandle = 0;
                _lblOneriDurum.Text = $"{satirlar.Count} öneri geldi.";
            }
            else
            {
                _lblOneriDurum.Text = "Öneri bulunamadı.";
            }
        }
        catch (ServisHatasi ex)
        {
            _gridOneri.DataSource = null;
            _lblOneriDurum.Text = "Hata oluştu.";
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        finally
        {
            IslemDurumuAyarla(false, oneriMesaji: _lblOneriDurum.Text, aramaMesaji: null);
        }
    }

    public async Task DogalDilAraAsync()
    {
        if (_islemSuruyor)
            return;

        string sorgu = _txtDogalArama.Text.Trim();
        if (string.IsNullOrEmpty(sorgu))
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen arama cümlesi yazın.");
            return;
        }

        IslemDurumuAyarla(true, oneriMesaji: null, aramaMesaji: "Düşünüyor...");
        try
        {
            var sonuc = await _yapayZekaServisi.DogalDilIleDetayliAraAsync(sorgu);
            _lblAnlasilanFiltre.Text = FiltreOzetiMetniOlustur(sonuc.Filtre);

            var satirlar = sonuc.Sonuclar.Select(IcerikListeSatiri.Olustur).ToList();
            _gridArama.DataSource = satirlar;

            _lblAramaDurum.Text = satirlar.Count == 0
                ? "Sonuç yok."
                : $"{satirlar.Count} içerik.";
        }
        catch (ServisHatasi ex)
        {
            _gridArama.DataSource = null;
            _lblAnlasilanFiltre.Text = "Anlaşılan filtre: -";
            _lblAramaDurum.Text = "Hata oluştu.";
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        finally
        {
            IslemDurumuAyarla(false, oneriMesaji: null, aramaMesaji: _lblAramaDurum.Text);
        }
    }

    private void KesfetteAraTetikle()
    {
        if (SeciliOneri is not { } secili)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen önce bir öneri seçin.");
            return;
        }

        KesfetteAraIstendi?.Invoke(secili.Baslik, secili.TipDegeri);
    }

    private void IslemDurumuAyarla(bool calisiyor, string? oneriMesaji, string? aramaMesaji)
    {
        _islemSuruyor = calisiyor;
        _btnOneriAl.Enabled = !calisiyor;
        _btnDogalAra.Enabled = !calisiyor;
        _btnKesfetteAra.Enabled = !calisiyor && SeciliOneri is not null;

        if (oneriMesaji is not null)
            _lblOneriDurum.Text = oneriMesaji;
        if (aramaMesaji is not null)
            _lblAramaDurum.Text = aramaMesaji;
    }

    private async void TxtDogalArama_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            await DogalDilAraAsync();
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
        view.FocusRectStyle = DrawFocusRectStyle.RowFocus;
        return view;
    }

    private static void SutunEkle(
        GridView view,
        string alanAdi,
        string baslik,
        int genislik,
        HorzAlignment hiza)
    {
        var col = view.Columns.AddVisible(alanAdi, baslik);
        col.Width = genislik;
        col.AppearanceHeader.TextOptions.HAlignment = hiza;
        col.AppearanceCell.TextOptions.HAlignment = hiza;
    }

    private static void BosListeCiz(GridView view, CustomDrawEventArgs e, string mesaj)
    {
        if (view.RowCount > 0)
            return;

        using var font = new Font(view.Appearance.Row.Font.FontFamily, 11f, FontStyle.Regular);
        var boyut = e.Cache.CalcTextSize(mesaj, font);
        var konum = new PointF(
            e.Bounds.X + (e.Bounds.Width - boyut.Width) / 2f,
            e.Bounds.Y + (e.Bounds.Height - boyut.Height) / 2f);

        using var firca = new SolidBrush(Color.Gray);
        e.Cache.DrawString(mesaj, font, firca, konum);
    }
}

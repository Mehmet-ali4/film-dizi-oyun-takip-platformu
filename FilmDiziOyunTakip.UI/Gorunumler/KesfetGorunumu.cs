using System.Text;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using FilmDiziOyunTakip.Business.DisKaynaklar;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.UI.Formlar;
using FilmDiziOyunTakip.UI.Modeller;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Gorunumler;

/// <summary>
/// Keşfet ekranı: açılışta Popüler içerikleri gösterir, üstte çip/kategori filtreleri
/// ve arama kutusu sunar; sağda posterli detay paneli ve Türkiye platform/mağaza bilgisi yer alır.
/// </summary>
public sealed class KesfetGorunumu : XtraUserControl
{
    public const string TurkiyeBosPlatformMesaji = "Şu an Türkiye'de hiçbir platformda bulunmuyor.";
    public const string TmdbAtifMetni =
        "This product uses the TMDB API but is not endorsed or certified by TMDB.";

    private readonly IDisKaynakServisi _disKaynakServisi;
    private readonly IIcerikServisi? _icerikServisi;

    private enum Durum { IlkAcilis, Yukleniyor, Sonuclar, Sonucsuz, Hata, Ekleniyor }
    private const string Yukleniyor = "Yükleniyor...";
    private const string SonucYok = "Sonuç bulunamadı";
    private Durum _durum = Durum.IlkAcilis;
    private bool IslemSuruyor => _durum is Durum.Yukleniyor or Durum.Ekleniyor;
    private bool _aramaModunda;
    private int _detayIstekNo;
    private KesfetKategorisi _aktifKategori = KesfetKategorisi.Populer;
    private HashSet<string> _kutuphaneDisIdleri = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _posterCts;

    private PanelControl _ustPanel = null!;
    private PanelControl _cipPanel = null!;
    private PanelControl _altPanel = null!;
    private PanelControl _detayKart = null!;

    private TextEdit _txtArama = null!;
    private ImageComboBoxEdit _cmbKaynak = null!;
    private SimpleButton _btnAra = null!;
    private LabelControl _lblDurum = null!;
    private readonly Dictionary<KesfetKategorisi, SimpleButton> _cipButonlari = [];

    private GridControl _grid = null!;
    private GridView _gridView = null!;
    private DevExpress.XtraGrid.Columns.GridColumn _colBaslik = null!;
    private DevExpress.XtraGrid.Columns.GridColumn _colPuan = null!;

    private PictureEdit _picPoster = null!;
    private LabelControl _lblSeciliBaslik = null!;
    private LabelControl _lblSeciliMeta = null!;
    private LabelControl _lblSeciliPuan = null!;
    private LabelControl _lblKutuphanedeRozet = null!;
    private MemoEdit _memoOzet = null!;
    private MemoEdit _memoPlatformlar = null!;
    private Panel _yorumBaslikPanel = null!;
    private LabelControl _lblYorumBaslik = null!;
    private SimpleButton _btnTumYorumlar = null!;
    private MemoEdit _memoYorumOzeti = null!;
    private SimpleButton _btnEkle = null!;
    private LabelControl _lblAtif = null!;
    private LabelControl _lblTmdbAtif = null!;

    public KesfetGorunumu(IDisKaynakServisi disKaynakServisi, IIcerikServisi? icerikServisi = null)
    {
        _disKaynakServisi = disKaynakServisi ?? throw new ArgumentNullException(nameof(disKaynakServisi));
        _icerikServisi = icerikServisi;
        ArayuzuOlustur();
        TemaUygula(TemaYoneticisi.AktifPalet);
        TemaYoneticisi.TemaDegisti += TemaUygula;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            TemaYoneticisi.TemaDegisti -= TemaUygula;
            _posterCts?.Cancel();
            _posterCts?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Bir içerik kütüphaneye aktarıldığında tetiklenir (Observer olayı).
    /// AnaForm bu olayı dinleyerek Kütüphane ekranını yeniler; iki ekran birbirini tanımaz.
    /// </summary>
    public event Action<int>? IcerikKutuphaneyeEklendi;
    internal event Action? IslemTamamlandi;

    public KesfetSonucSatiri? SeciliSatir =>
        _gridView.GetFocusedRow() is KesfetSonucSatiri satir ? satir : null;

    public AramaSonucu? SeciliSonuc => SeciliSatir?.Kaynak;

    /// <summary>
    /// Verilen dış kaynak sonucunun kütüphanede zaten kayıtlı olup olmadığını kontrol eder.
    /// "movie:123", "tv:456", "rawg:789" ve eski düz sayısal kimliklerle uyumludur.
    /// </summary>
    public static bool KutuphanedeMi(AramaSonucu sonuc, IReadOnlySet<string> mevcutDisKaynakIdleri)
    {
        if (string.IsNullOrWhiteSpace(sonuc.DisId) || mevcutDisKaynakIdleri.Count == 0)
            return false;

        if (mevcutDisKaynakIdleri.Contains(sonuc.DisId))
            return true;

        int ayirici = sonuc.DisId.IndexOf(':');
        if (ayirici > 0 && ayirici < sonuc.DisId.Length - 1)
        {
            string sadeId = sonuc.DisId[(ayirici + 1)..];
            return mevcutDisKaynakIdleri.Contains(sadeId);
        }

        return false;
    }

    /// <summary>
    /// Platform listesini tipe göre Türkçe gruplanmış okunaklı metne çevirir.
    /// </summary>
    public static string PlatformGruplariMetniOlustur(
        IReadOnlyList<PlatformBilgisi> platformlar,
        IcerikTipi icerikTipi)
    {
        if (platformlar.Count == 0)
            return TurkiyeBosPlatformMesaji;

        var sb = new StringBuilder();

        if (icerikTipi == IcerikTipi.Oyun)
        {
            GrupEkle(sb, "Mağazalar", platformlar.Where(p => p.Tur == "Mağaza"));
            GrupEkle(sb, "Platformlar", platformlar.Where(p => p.Tur != "Mağaza"));
        }
        else
        {
            GrupEkle(sb, "Abonelikle izle", platformlar.Where(p => p.Tur == "Abonelik"));
            GrupEkle(sb, "Kirala", platformlar.Where(p => p.Tur == "Kiralama"));
            GrupEkle(sb, "Satın al", platformlar.Where(p => p.Tur == "Satın Alma"));
            GrupEkle(sb, "Diğer", platformlar.Where(p => p.Tur is not ("Abonelik" or "Kiralama" or "Satın Alma")));
        }

        string sonuc = sb.ToString().Trim();
        return string.IsNullOrEmpty(sonuc) ? TurkiyeBosPlatformMesaji : sonuc;
    }

    private static void GrupEkle(StringBuilder sb, string baslik, IEnumerable<PlatformBilgisi> ogeler)
    {
        var adlar = ogeler
            .Select(p => p.PlatformAdi)
            .Where(ad => !string.IsNullOrWhiteSpace(ad))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (adlar.Count == 0)
            return;

        if (sb.Length > 0)
            sb.AppendLine();

        sb.Append(baslik).Append(": ").Append(string.Join(", ", adlar));
    }

    private void ArayuzuOlustur()
    {
        Padding = new Padding(12, 10, 12, 8);

        // Üst arama satırı
        _ustPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 48,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 6)
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));

        _txtArama = new TextEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 8, 6)
        };
        _txtArama.Properties.NullValuePrompt = "Film, dizi veya oyun adı yazın...";
        _txtArama.Properties.NullValuePromptShowForEmptyValue = true;
        _txtArama.KeyDown += TxtArama_KeyDown;
        _txtArama.EditValueChanged += TxtArama_EditValueChanged;

        _cmbKaynak = new ImageComboBoxEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 8, 6)
        };
        _cmbKaynak.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbKaynak.Properties.Items.Add(new ImageComboBoxItem("Film / Dizi (TMDB)", "TMDB"));
        _cmbKaynak.Properties.Items.Add(new ImageComboBoxItem("Oyun (RAWG)", "RAWG"));
        _cmbKaynak.EditValue = "TMDB";
        _cmbKaynak.SelectedIndex = 0;
        _cmbKaynak.EditValueChanged += (_, _) => YenidenDenemeyiSifirla();

        _btnAra = new SimpleButton
        {
            Text = "Ara",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 5, 8, 5),
            AllowFocus = false
        };
        _btnAra.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonKesfet);
        _btnAra.ImageOptions.SvgImageSize = new Size(15, 15);
        _btnAra.Click += async (_, _) => await AraAsync();

        _lblDurum = new LabelControl
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Margin = new Padding(4, 10, 0, 0)
        };

        tablo.Controls.Add(_txtArama, 0, 0);
        tablo.Controls.Add(_cmbKaynak, 1, 0);
        tablo.Controls.Add(_btnAra, 2, 0);
        tablo.Controls.Add(_lblDurum, 3, 0);
        _ustPanel.Controls.Add(tablo);

        // Kategori / çip filtresi satırı
        _cipPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 42,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 8)
        };

        var cipAkis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };

        CipEkle(cipAkis, KesfetKategorisi.Tumu, "Tümü", 68);
        CipEkle(cipAkis, KesfetKategorisi.Filmler, "Filmler", 76);
        CipEkle(cipAkis, KesfetKategorisi.Diziler, "Diziler", 72);
        CipEkle(cipAkis, KesfetKategorisi.Oyunlar, "Oyunlar", 80);
        CipEkle(cipAkis, KesfetKategorisi.TrendOlanlar, "Trend Olanlar", 108);
        CipEkle(cipAkis, KesfetKategorisi.Populer, "Popüler", 78);
        CipEkle(cipAkis, KesfetKategorisi.EnYuksekPuanli, "En Yüksek Puanlı", 128);
        CipEkle(cipAkis, KesfetKategorisi.YakindaCikacaklar, "Yakında Çıkacaklar", 132);
        _cipPanel.Controls.Add(cipAkis);

        // Alt kaynak atıf satırı (zorunlu TMDB cümlesi dahil)
        _altPanel = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(2, 6, 2, 0)
        };
        var altTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        altTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        altTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

        _lblAtif = new LabelControl
        {
            Dock = DockStyle.Fill,
            Text = "Platform verileri TMDB (JustWatch) ve RAWG'den alınır.",
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _lblTmdbAtif = new LabelControl
        {
            Dock = DockStyle.Fill,
            Text = TmdbAtifMetni,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _lblTmdbAtif.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
        altTablo.Controls.Add(_lblAtif, 0, 0);
        altTablo.Controls.Add(_lblTmdbAtif, 1, 0);
        _altPanel.Controls.Add(altTablo);

        // Sağ detay paneli
        var detayPaneli = DetayPaneliOlustur();

        // Ortadaki sonuç grid'i
        GridOlustur();

        // Dock ekleme sırası: Fill, Right, Bottom, Top paneller (içten dışa).
        Controls.Add(_grid);
        Controls.Add(detayPaneli);
        Controls.Add(_altPanel);
        Controls.Add(_cipPanel);
        Controls.Add(_ustPanel);
    }

    private void CipEkle(FlowLayoutPanel akis, KesfetKategorisi kategori, string metin, int genislik)
    {
        var btn = new SimpleButton
        {
            Text = metin,
            AutoSize = true,
            MinimumSize = new Size(genislik, 30),
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 2, 6, 0),
            AllowFocus = false
        };
        btn.Click += async (_, _) => await KategoriYukleAsync(kategori);
        _cipButonlari[kategori] = btn;
        akis.Controls.Add(btn);
    }

    private void GridOlustur()
    {
        _grid = new GridControl { Dock = DockStyle.Fill };
        _gridView = new GridView(_grid);
        _grid.MainView = _gridView;

        _gridView.OptionsBehavior.Editable = false;
        _gridView.OptionsBehavior.ReadOnly = true;
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.OptionsView.ShowIndicator = false;
        _gridView.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        _gridView.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        _gridView.OptionsView.ColumnAutoWidth = true;
        _gridView.OptionsView.EnableAppearanceEvenRow = true;
        _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gridView.RowHeight = 56;
        _gridView.FocusRectStyle = DrawFocusRectStyle.RowFocus;

        _colBaslik = SutunEkle(nameof(KesfetSonucSatiri.Baslik), "Başlık", 240, HorzAlignment.Near);
        SutunEkle(nameof(KesfetSonucSatiri.TipMetni), "Tip", 72, HorzAlignment.Center);
        SutunEkle(nameof(KesfetSonucSatiri.YilMetni), "Yıl", 62, HorzAlignment.Center);
        SutunEkle(nameof(KesfetSonucSatiri.KisaOzet), "Özet", 270, HorzAlignment.Near);
        _colPuan = SutunEkle(nameof(KesfetSonucSatiri.PuanMetni), "Puan", 96, HorzAlignment.Center);

        _gridView.CustomDrawCell += GridView_CustomDrawCell;
        _gridView.FocusedRowChanged += GridView_FocusedRowChanged;
        _gridView.CustomDrawEmptyForeground += GridView_CustomDrawEmptyForeground;
    }

    private DevExpress.XtraGrid.Columns.GridColumn SutunEkle(
        string alanAdi,
        string baslik,
        int genislik,
        HorzAlignment hiza)
    {
        var col = _gridView.Columns.AddVisible(alanAdi, baslik);
        col.Width = genislik;
        col.AppearanceHeader.TextOptions.HAlignment = hiza;
        col.AppearanceCell.TextOptions.HAlignment = hiza;
        return col;
    }

    private PanelControl DetayPaneliOlustur()
    {
        var sarmalayici = new PanelControl
        {
            Dock = DockStyle.Right,
            Width = 350,
            Padding = new Padding(12, 0, 0, 0),
            BorderStyle = BorderStyles.NoBorder
        };

        _detayKart = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(14)
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 11,
            Margin = new Padding(0)
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 152)); // Poster önizleme
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Başlık
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Meta (Yıl • Tip)
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Puan / Kütüphanede rozeti
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Özet etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 38));   // Özet
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Platform etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 28));   // Platform
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Topluluk yorumları başlık + "Tüm yorumlar"
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 34));   // İlk 3 yorum özeti
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));  // Ekle butonu

        _picPoster = new PictureEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10),
            Properties =
            {
                ReadOnly = true,
                ShowMenu = false,
                BorderStyle = BorderStyles.NoBorder,
                SizeMode = PictureSizeMode.Zoom,
                NullText = string.Empty
            }
        };

        _lblSeciliBaslik = new LabelControl
        {
            Text = "Bir içerik seçin.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, 2)
        };
        _lblSeciliBaslik.Appearance.Font = new Font(_lblSeciliBaslik.Appearance.Font.FontFamily, 12f, FontStyle.Bold);

        _lblSeciliMeta = new LabelControl
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, 6)
        };

        var rozetSatiri = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 10)
        };

        _lblSeciliPuan = new LabelControl
        {
            Text = string.Empty,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 0, 10, 0)
        };
        _lblSeciliPuan.Appearance.Font = new Font(_lblSeciliPuan.Appearance.Font.FontFamily, 9.5f, FontStyle.Bold);

        _lblKutuphanedeRozet = new LabelControl
        {
            Text = "  ✓ Kütüphanede  ",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Visible = false,
            Padding = new Padding(4, 2, 4, 2)
        };
        _lblKutuphanedeRozet.Appearance.Font = new Font(_lblKutuphanedeRozet.Appearance.Font.FontFamily, 8.5f, FontStyle.Bold);

        rozetSatiri.Controls.Add(_lblSeciliPuan);
        rozetSatiri.Controls.Add(_lblKutuphanedeRozet);

        var lblOzet = new LabelControl
        {
            Text = "Özet",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 4)
        };
        lblOzet.Appearance.Font = new Font(lblOzet.Appearance.Font, FontStyle.Bold);

        _memoOzet = new MemoEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10)
        };
        _memoOzet.Properties.ReadOnly = true;

        var lblPlatformlar = new LabelControl
        {
            Text = "Türkiye'de Bulunduğu Platformlar",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 4)
        };
        lblPlatformlar.Appearance.Font = new Font(lblPlatformlar.Appearance.Font, FontStyle.Bold);

        _memoPlatformlar = new MemoEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 8)
        };
        _memoPlatformlar.Properties.ReadOnly = true;

        _yorumBaslikPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 26,
            Margin = new Padding(0, 0, 0, 2),
            Visible = false
        };
        _lblYorumBaslik = new LabelControl
        {
            Text = "Topluluk Yorumları (TMDB)",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _lblYorumBaslik.Appearance.Font = new Font(_lblYorumBaslik.Appearance.Font, FontStyle.Bold);
        _lblYorumBaslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _btnTumYorumlar = new SimpleButton
        {
            Text = "Tüm yorumlar",
            Dock = DockStyle.Right,
            AutoSize = true,
            MinimumSize = new Size(94, 24),
            Padding = new Padding(6, 0, 6, 0),
            AllowFocus = false
        };
        _btnTumYorumlar.Click += (_, _) => SeciliToplulukYorumlariniAc();

        _yorumBaslikPanel.Controls.Add(_lblYorumBaslik);
        _yorumBaslikPanel.Controls.Add(_btnTumYorumlar);

        _memoYorumOzeti = new MemoEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10),
            Visible = false
        };
        _memoYorumOzeti.Properties.ReadOnly = true;

        _btnEkle = new SimpleButton
        {
            Text = "Kütüphaneye Ekle",
            Dock = DockStyle.Fill,
            Enabled = false,
            AllowFocus = false
        };
        _btnEkle.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonEkle);
        _btnEkle.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnEkle.Click += async (_, _) => await SeciliyiKutuphaneyeEkleAsync();

        tablo.Controls.Add(_picPoster, 0, 0);
        tablo.Controls.Add(_lblSeciliBaslik, 0, 1);
        tablo.Controls.Add(_lblSeciliMeta, 0, 2);
        tablo.Controls.Add(rozetSatiri, 0, 3);
        tablo.Controls.Add(lblOzet, 0, 4);
        tablo.Controls.Add(_memoOzet, 0, 5);
        tablo.Controls.Add(lblPlatformlar, 0, 6);
        tablo.Controls.Add(_memoPlatformlar, 0, 7);
        tablo.Controls.Add(_yorumBaslikPanel, 0, 8);
        tablo.Controls.Add(_memoYorumOzeti, 0, 9);
        tablo.Controls.Add(_btnEkle, 0, 10);

        _detayKart.Controls.Add(tablo);
        sarmalayici.Controls.Add(_detayKart);
        return sarmalayici;
    }

    private void TemaUygula(TemaRenkleri palet)
    {
        BackColor = palet.ArkaPlan;
        _ustPanel.Appearance.BackColor = palet.ArkaPlan;
        _ustPanel.Appearance.Options.UseBackColor = true;
        _cipPanel.Appearance.BackColor = palet.ArkaPlan;
        _cipPanel.Appearance.Options.UseBackColor = true;
        _altPanel.Appearance.BackColor = palet.ArkaPlan;
        _altPanel.Appearance.Options.UseBackColor = true;

        _detayKart.Appearance.BackColor = palet.KartYuzeyi;
        _detayKart.Appearance.BorderColor = palet.KenarRengi;
        _detayKart.Appearance.Options.UseBackColor = true;
        _detayKart.Appearance.Options.UseBorderColor = true;

        _picPoster.Properties.Appearance.BackColor = palet.ArkaPlan;
        _picPoster.Properties.Appearance.Options.UseBackColor = true;

        _lblDurum.Appearance.ForeColor = palet.IkincilYazi;
        _lblSeciliBaslik.Appearance.ForeColor = palet.AnaYazi;
        _lblSeciliMeta.Appearance.ForeColor = palet.IkincilYazi;
        _lblSeciliPuan.Appearance.ForeColor = palet.AltinYildiz;
        _lblAtif.Appearance.ForeColor = palet.IkincilYazi;
        _lblTmdbAtif.Appearance.ForeColor = palet.IkincilYazi;
        _yorumBaslikPanel.BackColor = palet.KartYuzeyi;
        _lblYorumBaslik.Appearance.ForeColor = palet.AnaYazi;
        bool ozelButon = palet.Tema != TemaSecimi.Orijinal;
        _btnTumYorumlar.Appearance.ForeColor = palet.Vurgu;
        _btnTumYorumlar.Appearance.BackColor = palet.KartYuzeyi;
        _btnTumYorumlar.Appearance.BorderColor = palet.KenarRengi;
        _btnTumYorumlar.Appearance.Options.UseForeColor = true;
        _btnTumYorumlar.Appearance.Options.UseBackColor = ozelButon;
        _btnTumYorumlar.Appearance.Options.UseBorderColor = ozelButon;
        _btnTumYorumlar.ButtonStyle = ozelButon ? BorderStyles.Simple : BorderStyles.Default;

        var (rozetArka, rozetYazi) = palet.DurumRenkleri(IzlemeDurumu.Tamamlandi);
        _lblKutuphanedeRozet.Appearance.BackColor = rozetArka;
        _lblKutuphanedeRozet.Appearance.ForeColor = rozetYazi;
        _lblKutuphanedeRozet.Appearance.Options.UseBackColor = true;
        _lblKutuphanedeRozet.Appearance.Options.UseForeColor = true;

        _btnAra.Appearance.BackColor = palet.Vurgu;
        _btnAra.Appearance.ForeColor = palet.VurguUzeriYazi;
        _btnAra.Appearance.Options.UseBackColor = true;
        _btnAra.Appearance.Options.UseForeColor = true;
        _btnAra.ButtonStyle = palet.Tema == TemaSecimi.Orijinal ? BorderStyles.Default : BorderStyles.Simple;

        _btnEkle.Appearance.BackColor = palet.Vurgu;
        _btnEkle.Appearance.ForeColor = palet.VurguUzeriYazi;
        _btnEkle.Appearance.Options.UseBackColor = true;
        _btnEkle.Appearance.Options.UseForeColor = true;
        _btnEkle.ButtonStyle = palet.Tema == TemaSecimi.Orijinal ? BorderStyles.Default : BorderStyles.Simple;

        _gridView.Appearance.Row.BackColor = palet.KartYuzeyi;
        _gridView.Appearance.Row.ForeColor = palet.AnaYazi;
        _gridView.Appearance.EvenRow.BackColor = palet.ZebraSatirArkaPlan;
        _gridView.Appearance.EvenRow.ForeColor = palet.AnaYazi;
        _gridView.Appearance.FocusedRow.BackColor = palet.SeciliSatirArkaPlan;
        _gridView.Appearance.FocusedRow.ForeColor = palet.AnaYazi;
        _gridView.Appearance.SelectedRow.BackColor = palet.SeciliSatirArkaPlan;
        _gridView.Appearance.SelectedRow.ForeColor = palet.AnaYazi;
        _gridView.Appearance.Empty.BackColor = palet.KartYuzeyi;
        _gridView.Appearance.HorzLine.BackColor = palet.KenarRengi;
        _gridView.Appearance.HeaderPanel.BackColor = palet.UstBarArkaPlan;
        _gridView.Appearance.HeaderPanel.ForeColor = palet.AnaYazi;
        _gridView.Appearance.HeaderPanel.Options.UseBackColor = true;
        _gridView.Appearance.HeaderPanel.Options.UseForeColor = true;

        CipStilleriniGuncelle(palet);
        _gridView.Invalidate();
    }

    private void CipStilleriniGuncelle(TemaRenkleri palet)
    {
        bool ozelStil = palet.Tema != TemaSecimi.Orijinal;
        foreach (var (kat, btn) in _cipButonlari)
        {
            bool aktif = !_aramaModunda && kat == _aktifKategori;
            btn.Appearance.BackColor = aktif ? palet.Vurgu : palet.KartYuzeyi;
            btn.Appearance.ForeColor = aktif ? palet.VurguUzeriYazi : palet.AnaYazi;
            btn.Appearance.BorderColor = aktif ? palet.Vurgu : palet.KenarRengi;
            btn.Appearance.Options.UseBackColor = aktif || ozelStil;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseBorderColor = aktif || ozelStil;
            btn.ButtonStyle = ozelStil ? BorderStyles.Simple : BorderStyles.Default;
        }
    }

    /// <summary>Sekmeye ilk geçişte Popüler listeyi otomatik yükler.</summary>
    public async Task IlkYuklemeyiYapAsync()
    {
        if (IslemSuruyor)
            return;
        if (_durum == Durum.IlkAcilis)
            await KategoriYukleAsync(KesfetKategorisi.Populer);
        else
            await KutuphaneIdleriniYenileAsync();
    }

    private async Task KutuphaneIdleriniYenileAsync()
    {
        if (_icerikServisi is null)
            return;

        try
        {
            var mevcutlar = await _icerikServisi.ListeleAsync();
            if (IsDisposed || Disposing)
                return;
            _kutuphaneDisIdleri = mevcutlar
                .Select(i => i.DisKaynakId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (_grid.DataSource is List<KesfetSonucSatiri> satirlar)
            {
                foreach (var satir in satirlar)
                    satir.Kutuphanede = KutuphanedeMi(satir.Kaynak, _kutuphaneDisIdleri);
                _gridView.RefreshData();
                if (SeciliSatir is { } secili)
                    EkleButonuDurumunuGuncelle(secili);
            }
        }
        catch
        {
            // Kütüphane kontrolü başarısız olursa Keşfet listesini bozma.
        }
    }

    public Task KategoriYukleAsync(KesfetKategorisi kategori) =>
        ListeYukleAsync(kategori, string.Empty);

    /// <summary>
    /// Başka bir ekrandan (örn. Yapay Zeka önerileri) gelen başlığı arama kutusuna
    /// yazar, tipe uygun kaynağı seçer ve aramayı başlatır.
    /// </summary>
    public async Task AramaKutusunaYazVeAraAsync(string sorgu, IcerikTipi tip)
    {
        if (string.IsNullOrWhiteSpace(sorgu))
            return;

        string kaynak = tip == IcerikTipi.Oyun ? "RAWG" : "TMDB";
        _cmbKaynak.EditValue = kaynak;
        _cmbKaynak.SelectedIndex = tip == IcerikTipi.Oyun ? 1 : 0;
        _txtArama.Text = sorgu.Trim();
        await AraAsync();
    }

    public Task AraAsync() => ListeYukleAsync(_aktifKategori, _txtArama.Text.Trim());

    private async Task ListeYukleAsync(KesfetKategorisi kategori, string sorgu)
    {
        if (IslemSuruyor || IsDisposed || Disposing)
            return;

        _aktifKategori = kategori;
        _aramaModunda = sorgu.Length > 0;
        bool rawg = string.Equals(_cmbKaynak.EditValue?.ToString(), "RAWG", StringComparison.OrdinalIgnoreCase);
        IslemDurumuAyarla(Durum.Yukleniyor, Yukleniyor);
        string? hata = null;
        Durum bitis = Durum.Hata;
        string mesaj = _aramaModunda ? "Arama tamamlanamadı." : "Liste yüklenemedi.";
        try
        {
            // Çip tıklanınca kutuyu ancak arama modundan çıktıktan sonra temizle.
            if (!_aramaModunda)
                _txtArama.Text = string.Empty;

            CipStilleriniGuncelle(TemaYoneticisi.AktifPalet);
            PuanBasliginiGuncelle(kategori, _aramaModunda);
            _posterCts?.Cancel();
            _grid.DataSource = null;
            DetayTemizle(Yukleniyor);
            await KutuphaneIdleriniYenileAsync();
            if (IsDisposed || Disposing)
                return;

            var sonuclar = !_aramaModunda
                ? await _disKaynakServisi.KesfetListesiGetirAsync(kategori)
                : rawg
                    ? await _disKaynakServisi.OyunAraAsync(sorgu)
                    : await _disKaynakServisi.FilmDiziAraAsync(sorgu);
            if (IsDisposed || Disposing)
                return;

            if (sonuclar.Count == 0)
            {
                bitis = Durum.Sonucsuz;
                mesaj = SonucYok;
                return;
            }

            var satirlar = sonuclar
                .Select(s => KesfetSonucSatiri.Olustur(s, KutuphanedeMi(s, _kutuphaneDisIdleri)))
                .ToList();
            _grid.DataSource = satirlar;
            _gridView.FocusedRowHandle = 0;
            _ = SeciliDetayiYukleAsync(satirlar[0]);
            _ = PosterleriYukleAsync(satirlar);
            bitis = Durum.Sonuclar;
            mesaj = _aramaModunda ? $"{satirlar.Count} sonuç bulundu." : $"{satirlar.Count} içerik.";
        }
        catch (ServisHatasi ex)
        {
            hata = ex.Message;
        }
        catch (Exception)
        {
            hata = mesaj;
        }
        finally
        {
            if (!IsDisposed && !Disposing)
            {
                if (bitis != Durum.Sonuclar)
                {
                    _grid.DataSource = null;
                    DetayTemizle(mesaj);
                }
                IslemDurumuAyarla(bitis, mesaj);
            }
        }

        if (hata is not null && !IsDisposed && !Disposing)
            GorunumYardimcisi.HataGoster(this, hata);
    }

    private void PuanBasliginiGuncelle(KesfetKategorisi kategori, bool aramaModu)
    {
        if (aramaModu)
        {
            bool rawg = string.Equals(_cmbKaynak.EditValue?.ToString(), "RAWG", StringComparison.OrdinalIgnoreCase);
            _colPuan.Caption = rawg ? "RAWG Puanı" : "TMDB Puanı";
            return;
        }

        _colPuan.Caption = kategori switch
        {
            KesfetKategorisi.Filmler or KesfetKategorisi.Diziler => "TMDB Puanı",
            KesfetKategorisi.Oyunlar => "RAWG Puanı",
            _ => "Puan"
        };
    }

    private async Task PosterleriYukleAsync(List<KesfetSonucSatiri> satirlar)
    {
        _posterCts?.Cancel();
        _posterCts?.Dispose();
        var cts = new CancellationTokenSource();
        _posterCts = cts;

        try
        {
            foreach (var satir in satirlar)
            {
                if (cts.IsCancellationRequested || string.IsNullOrWhiteSpace(satir.PosterUrl))
                    continue;

                var resim = await PosterOnbellekServisi.Varsayilan.KucukResimGetirAsync(
                    satir.DisId,
                    satir.PosterUrl,
                    34,
                    46,
                    cts.Token);

                if (resim is null || cts.IsCancellationRequested || IsDisposed)
                    continue;

                void SatiriYenile()
                {
                    if (IsDisposed || _grid.IsDisposed)
                        return;

                    int handle = SatirHandleBul(satir.DisId);
                    if (handle >= 0)
                        _gridView.RefreshRowCell(handle, _colBaslik);
                }

                if (InvokeRequired && IsHandleCreated)
                    BeginInvoke(SatiriYenile);
                else if (!InvokeRequired)
                    SatiriYenile();
            }
        }
        catch (OperationCanceledException) { }
    }

    private int SatirHandleBul(string disId)
    {
        for (int i = 0; i < _gridView.RowCount; i++)
        {
            if (_gridView.GetRow(i) is KesfetSonucSatiri s && s.DisId == disId)
                return i;
        }
        return -1;
    }

    private async Task SeciliDetayiYukleAsync(KesfetSonucSatiri satir)
    {
        int istekNo = ++_detayIstekNo;
        var sonuc = satir.Kaynak;
        var palet = TemaYoneticisi.AktifPalet;

        _lblSeciliBaslik.Text = sonuc.Baslik;
        _lblSeciliMeta.Text = sonuc.Yil is int yil
            ? $"{yil} • {GorunumYardimcisi.TipMetni(sonuc.IcerikTipi)}"
            : GorunumYardimcisi.TipMetni(sonuc.IcerikTipi);

        _lblSeciliPuan.Text = sonuc.Puan is double p
            ? $"★ {KesfetSonucSatiri.PuanBicimle(p, sonuc.PuanKaynagi)} {sonuc.PuanKaynagi}"
            : string.Empty;

        _memoOzet.Text = string.IsNullOrWhiteSpace(sonuc.Ozet) ? "Özet bulunmuyor." : sonuc.Ozet;
        _memoPlatformlar.Text = "Platform bilgileri yükleniyor...";
        bool tmdbIcerik = sonuc.IcerikTipi is IcerikTipi.Film or IcerikTipi.Dizi;
        _yorumBaslikPanel.Visible = tmdbIcerik;
        _memoYorumOzeti.Visible = tmdbIcerik;
        _memoYorumOzeti.Text = tmdbIcerik ? "Yorumlar yükleniyor..." : string.Empty;
        _picPoster.Image = PosterOnbellekServisi.YerTutucuGetir(sonuc.IcerikTipi, palet, 120, 160);
        EkleButonuDurumunuGuncelle(satir);

        // Detay posterini arka planda indir/yükle.
        if (!string.IsNullOrWhiteSpace(sonuc.PosterUrl))
        {
            _ = Task.Run(async () =>
            {
                var resim = await PosterOnbellekServisi.Varsayilan.KucukResimGetirAsync(
                    sonuc.DisId, sonuc.PosterUrl, 120, 160);
                if (resim is null || istekNo != _detayIstekNo || IsDisposed)
                    return;

                if (InvokeRequired && IsHandleCreated)
                    BeginInvoke(() => { if (!IsDisposed && !_picPoster.IsDisposed && istekNo == _detayIstekNo) _picPoster.Image = resim; });
            });
        }

        try
        {
            var platformlar = await _disKaynakServisi.PlatformlariGetirAsync(sonuc);
            if (istekNo != _detayIstekNo)
                return;

            _memoPlatformlar.Text = PlatformGruplariMetniOlustur(platformlar, sonuc.IcerikTipi);
        }
        catch (ServisHatasi ex)
        {
            if (istekNo != _detayIstekNo)
                return;

            _memoPlatformlar.Text = ex.Message;
        }

        if (tmdbIcerik)
            await SeciliYorumOzetiniYukleAsync(sonuc, istekNo);
    }

    private async Task SeciliYorumOzetiniYukleAsync(AramaSonucu sonuc, int istekNo)
    {
        try
        {
            var yorumlar = await _disKaynakServisi.ToplulukYorumlariniGetirAsync(sonuc.DisId, sonuc.IcerikTipi);
            if (istekNo != _detayIstekNo || IsDisposed)
                return;

            _memoYorumOzeti.Text = ToplulukYorumSatiri.KesfetOzetiOlustur(yorumlar, 3);
        }
        catch (ServisHatasi ex)
        {
            if (istekNo != _detayIstekNo || IsDisposed)
                return;

            _memoYorumOzeti.Text = ex.Message;
        }
    }

    private void SeciliToplulukYorumlariniAc()
    {
        if (SeciliSonuc is not { } sonuc || sonuc.IcerikTipi == IcerikTipi.Oyun)
            return;

        using var form = new IncelemelerFormu(
            incelemeServisi: null,
            icerikId: null,
            icerikBaslik: sonuc.Baslik,
            icerikTipi: sonuc.IcerikTipi,
            disKaynakId: sonuc.DisId,
            disKaynakServisi: _disKaynakServisi,
            toplulukSekmesiyleAc: true);
        form.ShowDialog(FindForm());
    }

    private void EkleButonuDurumunuGuncelle(KesfetSonucSatiri? satir)
    {
        bool kutuphanede = satir?.Kutuphanede == true;
        _lblKutuphanedeRozet.Visible = kutuphanede;
        _btnEkle.Text = kutuphanede ? "Kütüphanede" : "Kütüphaneye Ekle";
        _btnEkle.Enabled = !IslemSuruyor && satir is not null && !kutuphanede;
    }

    public async Task SeciliyiKutuphaneyeEkleAsync()
    {
        if (IslemSuruyor)
            return;

        if (SeciliSatir is not { } satir)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen kütüphaneye eklemek için bir sonuç seçin.");
            return;
        }

        if (satir.Kutuphanede)
            return;

        IslemDurumuAyarla(Durum.Ekleniyor, "Ekleniyor...");
        try
        {
            var eklenen = await _disKaynakServisi.KutuphaneyeAktarAsync(satir.Kaynak);
            _kutuphaneDisIdleri.Add(satir.DisId);
            satir.Kutuphanede = true;
            _gridView.RefreshRowCell(_gridView.FocusedRowHandle, _colBaslik);
            EkleButonuDurumunuGuncelle(satir);

            _lblDurum.Text = "Kütüphaneye eklendi.";
            IcerikKutuphaneyeEklendi?.Invoke(eklenen.Id);
            GorunumYardimcisi.BilgiGoster(this, $"\"{eklenen.Baslik}\" kütüphanenize eklendi.");
        }
        catch (ServisHatasi ex)
        {
            _lblDurum.Text = string.Empty;
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        finally
        {
            if (!IsDisposed && !Disposing)
                IslemDurumuAyarla(Durum.Sonuclar, _lblDurum.Text);
        }
    }

    private void IslemDurumuAyarla(Durum durum, string durumMesaji)
    {
        YenidenDenemeyiSifirla();
        _durum = durum;
        _lblDurum.Text = durumMesaji;
        _txtArama.Properties.ReadOnly = IslemSuruyor;
        _btnAra.Enabled = !IslemSuruyor;
        _cmbKaynak.Enabled = !IslemSuruyor;
        foreach (var btn in _cipButonlari.Values)
            btn.Enabled = !IslemSuruyor;
        if (durum == Durum.Hata)
        {
            // Mevcut düğme aynı sorguyu veya kutu boşsa aynı çipi yeniden yükler.
            _btnAra.ImageOptions.SvgImage = null;
            _btnAra.Text = "Yeniden dene";
        }
        EkleButonuDurumunuGuncelle(SeciliSatir);
        _gridView.Invalidate();
        if (!IslemSuruyor)
            IslemTamamlandi?.Invoke();
    }

    private void YenidenDenemeyiSifirla()
    {
        if (_durum != Durum.Hata)
            return;

        _btnAra.Text = "Ara";
        _btnAra.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonKesfet);
    }

    private void DetayTemizle(string baslik)
    {
        _detayIstekNo++;
        _picPoster.Image = null;
        _lblSeciliBaslik.Text = baslik;
        _lblSeciliMeta.Text = string.Empty;
        _lblSeciliPuan.Text = string.Empty;
        _lblKutuphanedeRozet.Visible = false;
        _memoOzet.Text = string.Empty;
        _memoPlatformlar.Text = string.Empty;
        _yorumBaslikPanel.Visible = false;
        _memoYorumOzeti.Visible = false;
        _memoYorumOzeti.Text = string.Empty;
        _btnEkle.Text = "Kütüphaneye Ekle";
        _btnEkle.Enabled = false;
    }

    private async void TxtArama_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            await AraAsync();
        }
    }

    private async void TxtArama_EditValueChanged(object? sender, EventArgs e)
    {
        YenidenDenemeyiSifirla();
        // Arama kutusu temizlenince aktif çip listesine geri dön.
        if (_aramaModunda && string.IsNullOrWhiteSpace(_txtArama.Text) && !IslemSuruyor)
            await KategoriYukleAsync(_aktifKategori);
    }

    private async void GridView_FocusedRowChanged(object sender, FocusedRowChangedEventArgs e)
    {
        // Liste bağlanırken ilk satırın detayını ListeYukleAsync yükler.
        if (_durum != Durum.Sonuclar && _durum != Durum.Ekleniyor)
            return;

        if (SeciliSatir is { } satir)
            await SeciliDetayiYukleAsync(satir);
        else
            DetayTemizle("Bir içerik seçin.");
    }

    private void GridView_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (_gridView.GetRow(e.RowHandle) is not KesfetSonucSatiri satir)
            return;

        var palet = TemaYoneticisi.AktifPalet;

        if (e.Column.FieldName == nameof(KesfetSonucSatiri.Baslik))
        {
            e.Cache.FillRectangle(e.Appearance.BackColor, e.Bounds);

            var poster = PosterOnbellekServisi.Varsayilan.BellektenKucukResimAl(satir.DisId, satir.PosterUrl, 34, 46)
                         ?? PosterOnbellekServisi.YerTutucuGetir(satir.TipDegeri, palet, 34, 46);

            int posterX = e.Bounds.X + 8;
            int posterY = e.Bounds.Y + (e.Bounds.Height - 46) / 2;
            e.Cache.DrawImage(poster, new Rectangle(posterX, posterY, 34, 46));

            int metinX = posterX + 44;
            int rozetGenislik = satir.Kutuphanede ? 96 : 0;
            var metinAlani = new Rectangle(
                metinX,
                e.Bounds.Y,
                Math.Max(10, e.Bounds.Right - metinX - rozetGenislik - 8),
                e.Bounds.Height);

            using var font = new Font(e.Appearance.Font.FontFamily, 9.5f, FontStyle.Bold);
            using var format = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            using var firca = new SolidBrush(palet.AnaYazi);
            e.Cache.DrawString(satir.Baslik, font, firca, metinAlani, format);

            if (satir.Kutuphanede)
            {
                var (arka, yazi) = palet.DurumRenkleri(IzlemeDurumu.Tamamlandi);
                var rozetAlani = new Rectangle(e.Bounds.Right - 94, e.Bounds.Y + (e.Bounds.Height - 22) / 2, 86, 22);
                e.Cache.FillRectangle(arka, rozetAlani);
                using var rFont = new Font(e.Appearance.Font.FontFamily, 7.6f, FontStyle.Bold);
                using var rFirca = new SolidBrush(yazi);
                using var rFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                e.Cache.DrawString("Kütüphanede", rFont, rFirca, rozetAlani, rFmt);
            }

            e.Handled = true;
            return;
        }

        if (e.Column.FieldName == nameof(KesfetSonucSatiri.PuanMetni))
        {
            e.Cache.FillRectangle(e.Appearance.BackColor, e.Bounds);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            if (satir.Puan is null)
            {
                using var firca = new SolidBrush(palet.IkincilYazi);
                e.Cache.DrawString("-", e.Appearance.Font, firca, e.Bounds, format);
            }
            else
            {
                string metin = $"★ {satir.PuanMetni}";
                using var font = new Font(e.Appearance.Font.FontFamily, 9.2f, FontStyle.Bold);
                var boyut = e.Cache.CalcTextSize(metin, font);
                var yildizBoyut = e.Cache.CalcTextSize("★ ", font);
                float basX = e.Bounds.X + (e.Bounds.Width - boyut.Width) / 2f;
                float basY = e.Bounds.Y + (e.Bounds.Height - boyut.Height) / 2f;

                using var yildizFirca = new SolidBrush(palet.AltinYildiz);
                using var sayiFirca = new SolidBrush(palet.AnaYazi);
                e.Cache.DrawString("★ ", font, yildizFirca, new PointF(basX, basY));
                e.Cache.DrawString(satir.PuanMetni, font, sayiFirca, new PointF(basX + yildizBoyut.Width, basY));
            }

            e.Handled = true;
        }
    }

    private void GridView_CustomDrawEmptyForeground(object sender, CustomDrawEventArgs e)
    {
        if (_gridView.RowCount > 0)
            return;

        string mesaj = _durum switch
        {
            Durum.IlkAcilis or Durum.Yukleniyor => Yukleniyor,
            Durum.Sonucsuz => SonucYok,
            Durum.Hata => _lblDurum.Text,
            _ => string.Empty
        };
        if (mesaj.Length == 0)
            return;
        using var font = new Font(_gridView.Appearance.Row.Font.FontFamily, 11f, FontStyle.Regular);
        var boyut = e.Cache.CalcTextSize(mesaj, font);
        var konum = new PointF(
            e.Bounds.X + (e.Bounds.Width - boyut.Width) / 2f,
            e.Bounds.Y + (e.Bounds.Height - boyut.Height) / 2f);

        using var firca = new SolidBrush(TemaYoneticisi.AktifPalet.IkincilYazi);
        e.Cache.DrawString(mesaj, font, firca, konum);
    }
}

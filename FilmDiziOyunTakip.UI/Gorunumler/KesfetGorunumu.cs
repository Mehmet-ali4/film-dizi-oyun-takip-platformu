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
using FilmDiziOyunTakip.UI.Modeller;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Gorunumler;

/// <summary>
/// Keşfet ekranı: TMDB (film/dizi) ve RAWG (oyun) üzerinden arama yapar, seçili sonucun
/// özetini ve Türkiye platform/mağaza bilgisini gruplu gösterir, tek tıkla kütüphaneye aktarır.
/// </summary>
public sealed class KesfetGorunumu : XtraUserControl
{
    public const string TurkiyeBosPlatformMesaji = "Şu an Türkiye'de hiçbir platformda bulunmuyor.";

    private readonly IDisKaynakServisi _disKaynakServisi;
    private bool _islemSuruyor;
    private int _detayIstekNo;

    private TextEdit _txtArama = null!;
    private ImageComboBoxEdit _cmbKaynak = null!;
    private SimpleButton _btnAra = null!;
    private LabelControl _lblDurum = null!;

    private GridControl _grid = null!;
    private GridView _gridView = null!;

    private LabelControl _lblSeciliBaslik = null!;
    private MemoEdit _memoOzet = null!;
    private MemoEdit _memoPlatformlar = null!;
    private SimpleButton _btnEkle = null!;

    public KesfetGorunumu(IDisKaynakServisi disKaynakServisi)
    {
        _disKaynakServisi = disKaynakServisi ?? throw new ArgumentNullException(nameof(disKaynakServisi));
        ArayuzuOlustur();
    }

    /// <summary>
    /// Bir içerik kütüphaneye aktarıldığında tetiklenir (Observer olayı).
    /// AnaForm bu olayı dinleyerek Kütüphane ekranını yeniler; iki ekran birbirini tanımaz.
    /// </summary>
    public event Action<int>? IcerikKutuphaneyeEklendi;

    public AramaSonucu? SeciliSonuc =>
        _gridView.GetFocusedRow() is KesfetSonucSatiri satir ? satir.Kaynak : null;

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
        Padding = new Padding(8);

        // Üst arama satırı
        var ustPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 56,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 8)
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Arama etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));  // Arama kutusu
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185)); // Kaynak seçimi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));  // Ara butonu
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160)); // Durum metni

        var lblAra = new LabelControl
        {
            Text = "Ara:",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 14, 6, 0)
        };

        _txtArama = new TextEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 10, 8, 10)
        };
        _txtArama.Properties.NullValuePrompt = "Film, dizi veya oyun adı yazın...";
        _txtArama.Properties.NullValuePromptShowForEmptyValue = true;
        _txtArama.KeyDown += TxtArama_KeyDown;

        _cmbKaynak = new ImageComboBoxEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 10, 8, 10)
        };
        _cmbKaynak.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbKaynak.Properties.Items.Add(new ImageComboBoxItem("Film / Dizi (TMDB)", "TMDB"));
        _cmbKaynak.Properties.Items.Add(new ImageComboBoxItem("Oyun (RAWG)", "RAWG"));
        _cmbKaynak.EditValue = "TMDB";
        _cmbKaynak.SelectedIndex = 0;

        _btnAra = new SimpleButton
        {
            Text = "Ara",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 9, 8, 9)
        };
        _btnAra.Click += async (_, _) => await AraAsync();

        _lblDurum = new LabelControl
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Margin = new Padding(4, 14, 0, 0)
        };

        tablo.Controls.Add(lblAra, 0, 0);
        tablo.Controls.Add(_txtArama, 1, 0);
        tablo.Controls.Add(_cmbKaynak, 2, 0);
        tablo.Controls.Add(_btnAra, 3, 0);
        tablo.Controls.Add(_lblDurum, 4, 0);
        ustPanel.Controls.Add(tablo);

        // Alt kaynak atıf satırı
        var altPanel = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(2, 6, 0, 0)
        };
        var lblAtif = new LabelControl
        {
            Dock = DockStyle.Fill,
            Text = "Platform verileri TMDB (JustWatch) ve RAWG'den alınır."
        };
        altPanel.Controls.Add(lblAtif);

        // Sağ detay paneli
        var detayPaneli = DetayPaneliOlustur();

        // Ortadaki sonuç grid'i
        GridOlustur();

        // Dock ekleme sırası: önce Fill, sonra Right, Bottom, Top.
        Controls.Add(_grid);
        Controls.Add(detayPaneli);
        Controls.Add(altPanel);
        Controls.Add(ustPanel);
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
        _gridView.OptionsView.ColumnAutoWidth = true;
        _gridView.OptionsView.EnableAppearanceEvenRow = true;
        _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gridView.RowHeight = 28;
        _gridView.FocusRectStyle = DrawFocusRectStyle.RowFocus;

        SutunEkle(nameof(KesfetSonucSatiri.Baslik), "Başlık", 200, HorzAlignment.Near);
        SutunEkle(nameof(KesfetSonucSatiri.TipMetni), "Tip", 75, HorzAlignment.Center);
        SutunEkle(nameof(KesfetSonucSatiri.YilMetni), "Yıl", 65, HorzAlignment.Center);
        SutunEkle(nameof(KesfetSonucSatiri.KisaOzet), "Özet", 320, HorzAlignment.Near);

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
        var panel = new PanelControl
        {
            Dock = DockStyle.Right,
            Width = 340,
            Padding = new Padding(10, 0, 0, 0),
            BorderStyle = BorderStyles.NoBorder
        };

        var icPanel = new GroupControl
        {
            Dock = DockStyle.Fill,
            Text = "Seçili İçerik Detayı",
            Padding = new Padding(10)
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Başlık
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Özet etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 55));   // Özet metni
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Platform etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 45));   // Platform metni
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));  // Kütüphaneye Ekle butonu

        _lblSeciliBaslik = new LabelControl
        {
            Text = "Bir arama sonucu seçin.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(0, 0, 0, 8)
        };
        _lblSeciliBaslik.Appearance.Font = new Font(_lblSeciliBaslik.Appearance.Font, FontStyle.Bold);

        var lblOzet = new LabelControl
        {
            Text = "Özet",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 4)
        };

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

        _memoPlatformlar = new MemoEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10)
        };
        _memoPlatformlar.Properties.ReadOnly = true;

        _btnEkle = new SimpleButton
        {
            Text = "Kütüphaneye Ekle",
            Dock = DockStyle.Fill,
            Enabled = false
        };
        _btnEkle.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonEkle);
        _btnEkle.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnEkle.Click += async (_, _) => await SeciliyiKutuphaneyeEkleAsync();

        tablo.Controls.Add(_lblSeciliBaslik, 0, 0);
        tablo.Controls.Add(lblOzet, 0, 1);
        tablo.Controls.Add(_memoOzet, 0, 2);
        tablo.Controls.Add(lblPlatformlar, 0, 3);
        tablo.Controls.Add(_memoPlatformlar, 0, 4);
        tablo.Controls.Add(_btnEkle, 0, 5);

        icPanel.Controls.Add(tablo);
        panel.Controls.Add(icPanel);
        return panel;
    }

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

    public async Task AraAsync()
    {
        if (_islemSuruyor)
            return;

        string sorgu = _txtArama.Text.Trim();
        if (string.IsNullOrEmpty(sorgu))
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen aranacak başlığı yazın.");
            return;
        }

        IslemDurumuAyarla(true, "Aranıyor...");
        DetayTemizle("Yükleniyor...");
        try
        {
            bool rawgSecili = string.Equals(_cmbKaynak.EditValue?.ToString(), "RAWG", StringComparison.OrdinalIgnoreCase);
            var sonuclar = rawgSecili
                ? await _disKaynakServisi.OyunAraAsync(sorgu)
                : await _disKaynakServisi.FilmDiziAraAsync(sorgu);

            var satirlar = sonuclar.Select(KesfetSonucSatiri.Olustur).ToList();
            _grid.DataSource = satirlar;

            if (satirlar.Count > 0)
            {
                _lblDurum.Text = $"{satirlar.Count} sonuç bulundu.";
                _gridView.FocusedRowHandle = 0;
                await SeciliDetayiYukleAsync(satirlar[0].Kaynak);
            }
            else
            {
                _lblDurum.Text = "Sonuç bulunamadı.";
                DetayTemizle("Bir arama sonucu seçin.");
            }
        }
        catch (ServisHatasi ex)
        {
            _grid.DataSource = null;
            _lblDurum.Text = "Hata oluştu.";
            DetayTemizle("Arama tamamlanamadı.");
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        finally
        {
            IslemDurumuAyarla(false, _lblDurum.Text);
        }
    }

    private async Task SeciliDetayiYukleAsync(AramaSonucu sonuc)
    {
        int istekNo = ++_detayIstekNo;
        _lblSeciliBaslik.Text = sonuc.Yil is int yil ? $"{sonuc.Baslik} ({yil})" : sonuc.Baslik;
        _memoOzet.Text = string.IsNullOrWhiteSpace(sonuc.Ozet) ? "Özet bulunmuyor." : sonuc.Ozet;
        _memoPlatformlar.Text = "Platform bilgileri yükleniyor...";
        _btnEkle.Enabled = !_islemSuruyor;

        try
        {
            var platformlar = await _disKaynakServisi.PlatformlariGetirAsync(sonuc);
            if (istekNo != _detayIstekNo)
                return; // Kullanıcı bu arada başka bir satıra geçti.

            _memoPlatformlar.Text = PlatformGruplariMetniOlustur(platformlar, sonuc.IcerikTipi);
        }
        catch (ServisHatasi ex)
        {
            if (istekNo != _detayIstekNo)
                return;

            _memoPlatformlar.Text = ex.Message;
        }
    }

    public async Task SeciliyiKutuphaneyeEkleAsync()
    {
        if (_islemSuruyor)
            return;

        if (SeciliSonuc is not { } secim)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen kütüphaneye eklemek için bir sonuç seçin.");
            return;
        }

        IslemDurumuAyarla(true, "Ekleniyor...");
        try
        {
            var eklenen = await _disKaynakServisi.KutuphaneyeAktarAsync(secim);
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
            IslemDurumuAyarla(false, _lblDurum.Text);
        }
    }

    private void IslemDurumuAyarla(bool calisiyor, string durumMesaji)
    {
        _islemSuruyor = calisiyor;
        _btnAra.Enabled = !calisiyor;
        _cmbKaynak.Enabled = !calisiyor;
        _btnEkle.Enabled = !calisiyor && SeciliSonuc is not null;
        _lblDurum.Text = durumMesaji;
    }

    private void DetayTemizle(string baslik)
    {
        _detayIstekNo++;
        _lblSeciliBaslik.Text = baslik;
        _memoOzet.Text = string.Empty;
        _memoPlatformlar.Text = string.Empty;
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

    private async void GridView_FocusedRowChanged(object sender, FocusedRowChangedEventArgs e)
    {
        if (SeciliSonuc is { } sonuc)
            await SeciliDetayiYukleAsync(sonuc);
        else
            DetayTemizle("Bir arama sonucu seçin.");
    }

    private void GridView_CustomDrawEmptyForeground(object sender, CustomDrawEventArgs e)
    {
        if (_gridView.RowCount > 0)
            return;

        const string mesaj = "Sonuç bulunamadı";
        using var font = new Font(_gridView.Appearance.Row.Font.FontFamily, 11f, FontStyle.Regular);
        var boyut = e.Cache.CalcTextSize(mesaj, font);
        var konum = new PointF(
            e.Bounds.X + (e.Bounds.Width - boyut.Width) / 2f,
            e.Bounds.Y + (e.Bounds.Height - boyut.Height) / 2f);

        using var firca = new SolidBrush(Color.Gray);
        e.Cache.DrawString(mesaj, font, firca, konum);
    }
}

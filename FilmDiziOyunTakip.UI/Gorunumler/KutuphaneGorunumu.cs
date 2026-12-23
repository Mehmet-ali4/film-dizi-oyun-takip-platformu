using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.UI.Formlar;
using FilmDiziOyunTakip.UI.Modeller;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Gorunumler;

/// <summary>
/// Kütüphane ekranı: sade araç çubuğu (İçerik Ekle, Yenile, Listeleri Yönet) + özet satırı,
/// filtre/arama satırı, sağ tık menülü GridControl içerik listesi.
/// Yalnızca Business servis arayüzleri üzerinden çalışır; veritabanını tanımaz.
/// </summary>
public sealed class KutuphaneGorunumu : XtraUserControl
{
    /// <summary>
    /// ImageComboBoxEdit'te Value=null bazı DevExpress sürümlerinde "seçim yok" ile
    /// karışabildiği için "Tümü" seçeneğinde açık bir sentinel değer kullanılır.
    /// </summary>
    public const string TumuDegeri = "__TUMU__";

    private readonly IIcerikServisi _icerikServisi;
    private readonly IIncelemeServisi _incelemeServisi;
    private readonly IDisKaynakServisi? _disKaynakServisi;
    private readonly IListeServisi? _listeServisi;

    private bool _filtrelerYukleniyor;

    // Araç çubuğu kontrolleri (sadece İçerik Ekle, Yenile, Listeleri Yönet)
    private PanelControl _aracCubugu = null!;
    private SimpleButton _btnEkle = null!;
    private SimpleButton _btnYenile = null!;
    private SimpleButton _btnListeleriYonet = null!;
    private LabelControl _lblOzet = null!;

    // Sağ tık menüleri
    private BarManager _barManager = null!;
    private PopupMenu _satirMenu = null!;
    private PopupMenu _bosAlanMenu = null!;
    private readonly List<BarButtonItem> _satirMenuOgeleri = [];

    // Filtre kontrolleri
    private PanelControl _filtrePanel = null!;
    private readonly List<LabelControl> _filtreEtiketleri = [];
    private ImageComboBoxEdit _cmbTip = null!;
    private ImageComboBoxEdit _cmbDurum = null!;
    private ImageComboBoxEdit _cmbTur = null!;
    private ImageComboBoxEdit _cmbPlatform = null!;
    private TextEdit _txtArama = null!;
    private SimpleButton _btnTemizle = null!;

    private GridControl _grid = null!;
    private GridView _gridView = null!;
    private DevExpress.XtraGrid.Columns.GridColumn _colBaslik = null!;
    private CancellationTokenSource? _posterCts;

    public KutuphaneGorunumu(
        IIcerikServisi icerikServisi,
        IIncelemeServisi incelemeServisi,
        IDisKaynakServisi? disKaynakServisi = null,
        IListeServisi? listeServisi = null)
    {
        _icerikServisi = icerikServisi ?? throw new ArgumentNullException(nameof(icerikServisi));
        _incelemeServisi = incelemeServisi ?? throw new ArgumentNullException(nameof(incelemeServisi));
        _disKaynakServisi = disKaynakServisi;
        _listeServisi = listeServisi;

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

    /// <summary>Liste yenilendiğinde (gösterilen, toplam) sayılarını bildirir (Observer olayı).</summary>
    public event Action<int, int>? ListeSayisiDegisti;

    /// <summary>Grid üzerinde seçili satırın içerik Id değeri; seçim yoksa null.</summary>
    public int? SeciliIcerikId =>
        _gridView.GetFocusedRow() is IcerikListeSatiri satir ? satir.Id : null;

    private void ArayuzuOlustur()
    {
        Padding = new Padding(12, 10, 12, 8);

        SagTikMenuleriniOlustur();
        AracCubuguOlustur();
        FiltrePaneliOlustur();
        GridOlustur();

        // Dock sırası: önce Fill, sonra Top paneller (içten dışa).
        Controls.Add(_grid);
        Controls.Add(_filtrePanel);
        Controls.Add(_aracCubugu);
    }

    private void SagTikMenuleriniOlustur()
    {
        _barManager = new BarManager { Form = this };
        _satirMenu = new PopupMenu(_barManager);
        _bosAlanMenu = new PopupMenu(_barManager);

        // Satır sağ tık menüsü: tüm içerik işlemleri
        SatirMenuOgesiEkle("Düzenle (F2)", GorunumYardimcisi.IkonDuzenle, async () => await SeciliIcerigiDuzenleAsync());
        SatirMenuOgesiEkle("Sil (Del)", GorunumYardimcisi.IkonSil, async () => await SeciliIcerigiSilAsync());
        var ilerlemeItem = SatirMenuOgesiEkle("İlerlemeyi Güncelle (Ctrl+U)", GorunumYardimcisi.IkonOnay, async () => await SeciliIlerlemeyiGuncelleAsync());
        _satirMenu.LinksPersistInfo.Clear(); // Elle ekleyerek grup ayraçlarını koru.

        _satirMenu.ItemLinks.Add(_satirMenuOgeleri[0]);
        _satirMenu.ItemLinks.Add(_satirMenuOgeleri[1]);
        _satirMenu.ItemLinks.Add(ilerlemeItem, beginGroup: true);
        _satirMenu.ItemLinks.Add(SatirMenuOgesiEkle("İncelemeler (Ctrl+I)", GorunumYardimcisi.IkonPuan, async () => await SeciliIncelemeleriAcAsync()));
        _satirMenu.ItemLinks.Add(SatirMenuOgesiEkle("Listeye Ekle", GorunumYardimcisi.IkonListe, SeciliIcerigiListeyeEkle), beginGroup: true);
        _satirMenu.ItemLinks.Add(SatirMenuOgesiEkle("Platformları Yenile", GorunumYardimcisi.IkonPlatform, async () => await SeciliPlatformlariYenileAsync(zorla: false)), beginGroup: true);
        _satirMenu.ItemLinks.Add(SatirMenuOgesiEkle("Zorla Yenile (Platformlar)", GorunumYardimcisi.IkonYenile, async () => await SeciliPlatformlariYenileAsync(zorla: true)));

        // Boş alan sağ tık menüsü: yalnızca "İçerik Ekle"
        var miEkle = new BarButtonItem(_barManager, "İçerik Ekle");
        miEkle.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonEkle);
        miEkle.ImageOptions.SvgImageSize = new Size(15, 15);
        miEkle.ItemClick += async (_, _) => await YeniIcerikEkleAsync();
        _bosAlanMenu.ItemLinks.Add(miEkle);
    }

    private BarButtonItem SatirMenuOgesiEkle(string metin, string ikonAnahtari, Action tiklama)
    {
        var item = new BarButtonItem(_barManager, metin);
        item.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
        item.ImageOptions.SvgImageSize = new Size(15, 15);
        item.ItemClick += (_, _) => tiklama();
        _satirMenuOgeleri.Add(item);
        return item;
    }

    private void AracCubuguOlustur()
    {
        _aracCubugu = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 48,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(4, 0, 4, 8)
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var butonAkis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0, 3, 0, 0)
        };

        _btnEkle = AracButonuOlustur("İçerik Ekle", GorunumYardimcisi.IkonEkle, "Yeni içerik ekler (Ctrl+N)", 128);
        _btnEkle.Click += async (_, _) => await YeniIcerikEkleAsync();

        _btnYenile = AracButonuOlustur("Yenile", GorunumYardimcisi.IkonYenile, "Listeyi yeniler (F5)", 100);
        _btnYenile.Click += async (_, _) => await ListeyiYenileAsync();

        _btnListeleriYonet = AracButonuOlustur("Listeleri Yönet", GorunumYardimcisi.IkonListe, "Özel listeleri yönetir", 148);
        _btnListeleriYonet.Click += (_, _) => ListeleriYonetAc();

        butonAkis.Controls.AddRange([_btnEkle, _btnYenile, _btnListeleriYonet]);

        _lblOzet = new LabelControl
        {
            Text = "0 içerik",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Dock = DockStyle.Fill,
            Margin = new Padding(12, 11, 4, 0)
        };
        _lblOzet.Appearance.Font = new Font(_lblOzet.Appearance.Font.FontFamily, 9.2f, FontStyle.Regular);

        tablo.Controls.Add(butonAkis, 0, 0);
        tablo.Controls.Add(_lblOzet, 1, 0);
        _aracCubugu.Controls.Add(tablo);
    }

    private static SimpleButton AracButonuOlustur(string metin, string ikonAnahtari, string ipucu, int minGenislik)
    {
        var btn = new SimpleButton
        {
            Text = metin,
            AutoSize = true,
            MinimumSize = new Size(minGenislik, 34),
            Padding = new Padding(8, 0, 8, 0),
            ToolTip = ipucu,
            Margin = new Padding(0, 0, 8, 0),
            AllowFocus = false
        };
        btn.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
        btn.ImageOptions.SvgImageSize = new Size(15, 15);
        btn.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        btn.ImageOptions.ImageToTextIndent = 6;
        return btn;
    }

    private void FiltrePaneliOlustur()
    {
        _filtrePanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 46,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 8)
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 11,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Tip etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110)); // Tip
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Durum etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170)); // Durum
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Tür etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130)); // Tür
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Platform etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135)); // Platform
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Arama etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));  // Arama
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));  // Temizle

        _cmbTip = FiltreComboOlustur();
        _cmbTip.SelectedIndexChanged += (_, _) =>
        {
            if (!_filtrelerYukleniyor)
                DurumFiltresiniGuncelle();
        };
        _cmbDurum = FiltreComboOlustur();
        _cmbTur = FiltreComboOlustur();
        _cmbPlatform = FiltreComboOlustur();

        _txtArama = new TextEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 5, 8, 5)
        };
        _txtArama.Properties.NullValuePrompt = "Başlık veya özet ara...";
        _txtArama.Properties.NullValuePromptShowForEmptyValue = true;
        _txtArama.EditValueChanged += FiltreDegisti;

        _btnTemizle = new SimpleButton
        {
            Text = "Temizle",
            Dock = DockStyle.Fill,
            MinimumSize = new Size(88, 28),
            Margin = new Padding(0, 4, 0, 4),
            AllowFocus = false
        };
        _btnTemizle.Click += (_, _) => FiltreleriTemizle();

        tablo.Controls.Add(EtiketOlustur("Tip:"), 0, 0);
        tablo.Controls.Add(_cmbTip, 1, 0);
        tablo.Controls.Add(EtiketOlustur("Durum:"), 2, 0);
        tablo.Controls.Add(_cmbDurum, 3, 0);
        tablo.Controls.Add(EtiketOlustur("Tür:"), 4, 0);
        tablo.Controls.Add(_cmbTur, 5, 0);
        tablo.Controls.Add(EtiketOlustur("Platform:"), 6, 0);
        tablo.Controls.Add(_cmbPlatform, 7, 0);
        tablo.Controls.Add(EtiketOlustur("Ara:"), 8, 0);
        tablo.Controls.Add(_txtArama, 9, 0);
        tablo.Controls.Add(_btnTemizle, 10, 0);

        _filtrePanel.Controls.Add(tablo);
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

        // 9 görünür Türkçe sütun: Durum'dan sonra "Kaldığı Bölüm", Platformlar'dan sonra "Süre".
        _colBaslik = SutunEkle(nameof(IcerikListeSatiri.Baslik), "Başlık", 215, HorzAlignment.Near);
        SutunEkle(nameof(IcerikListeSatiri.TipMetni), "Tip", 64, HorzAlignment.Center);
        SutunEkle(nameof(IcerikListeSatiri.YilMetni), "Yıl", 54, HorzAlignment.Center);
        SutunEkle(nameof(IcerikListeSatiri.DurumMetni), "Durum", 114, HorzAlignment.Center);
        SutunEkle(nameof(IcerikListeSatiri.KaldigiYerMetni), "Kaldığı Bölüm", 148, HorzAlignment.Center);
        var colIlerleme = SutunEkle(nameof(IcerikListeSatiri.IlerlemeYuzdesi), "İlerleme %", 155, HorzAlignment.Center);
        colIlerleme.MinWidth = 96;
        SutunEkle(nameof(IcerikListeSatiri.OrtalamaPuanMetni), "Ortalama Puan", 94, HorzAlignment.Center);
        SutunEkle(nameof(IcerikListeSatiri.PlatformlarMetni), "Platformlar", 145, HorzAlignment.Near);
        SutunEkle(nameof(IcerikListeSatiri.SureMetni), "Süre", 115, HorzAlignment.Center);

        _gridView.CustomDrawCell += GridView_CustomDrawCell;
        _gridView.RowCellStyle += GridView_RowCellStyle;
        _gridView.CustomDrawEmptyForeground += GridView_CustomDrawEmptyForeground;
        _gridView.DoubleClick += GridView_DoubleClick;
        _gridView.PopupMenuShowing += GridView_PopupMenuShowing;
        _grid.MouseUp += Grid_MouseUp;
        _grid.ProcessGridKey += Grid_ProcessGridKey;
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

    private void TemaUygula(TemaRenkleri palet)
    {
        BackColor = palet.ArkaPlan;

        _aracCubugu.Appearance.BackColor = palet.KartYuzeyi;
        _aracCubugu.Appearance.Options.UseBackColor = true;
        _filtrePanel.Appearance.BackColor = palet.ArkaPlan;
        _filtrePanel.Appearance.Options.UseBackColor = true;

        _lblOzet.Appearance.ForeColor = palet.IkincilYazi;
        foreach (var etiket in _filtreEtiketleri)
            etiket.Appearance.ForeColor = palet.AnaYazi;

        bool ozelButonStili = palet.Tema != TemaSecimi.Orijinal;

        // Birincil vurgu butonu: İçerik Ekle
        _btnEkle.Appearance.BackColor = palet.Vurgu;
        _btnEkle.Appearance.ForeColor = palet.VurguUzeriYazi;
        _btnEkle.Appearance.Options.UseBackColor = true;
        _btnEkle.Appearance.Options.UseForeColor = true;
        _btnEkle.ButtonStyle = ozelButonStili ? BorderStyles.Simple : BorderStyles.Default;

        // İkincil araç çubuğu butonları (Orijinal temada WXI varsayılan açık stilini koru)
        foreach (var btn in new[] { _btnYenile, _btnListeleriYonet, _btnTemizle })
        {
            btn.Appearance.BackColor = palet.KartYuzeyi;
            btn.Appearance.ForeColor = palet.AnaYazi;
            btn.Appearance.BorderColor = palet.KenarRengi;
            btn.Appearance.Options.UseBackColor = ozelButonStili;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseBorderColor = ozelButonStili;
            btn.ButtonStyle = ozelButonStili ? BorderStyles.Simple : BorderStyles.Default;
        }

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

        _gridView.Invalidate();
    }

    /// <summary>Filtre seçeneklerini doldurur ve ilk listeyi yükler.</summary>
    public async Task BaslatAsync()
    {
        await FiltreKaynaklariniYukleAsync();
        await ListeyiYenileAsync();
    }

    private async Task FiltreKaynaklariniYukleAsync()
    {
        _filtrelerYukleniyor = true;
        try
        {
            _cmbTip.Properties.Items.Clear();
            _cmbTip.Properties.Items.Add(new ImageComboBoxItem("Tümü", TumuDegeri));
            foreach (var tip in Enum.GetValues<IcerikTipi>())
                _cmbTip.Properties.Items.Add(new ImageComboBoxItem(GorunumYardimcisi.TipMetni(tip), tip));
            ComboTumuSec(_cmbTip);

            DurumFiltresiniGuncelle(TumuDegeri);

            var turler = await _icerikServisi.TurleriListeleAsync();
            _cmbTur.Properties.Items.Clear();
            _cmbTur.Properties.Items.Add(new ImageComboBoxItem("Tümü", TumuDegeri));
            foreach (var tur in turler)
                _cmbTur.Properties.Items.Add(new ImageComboBoxItem(tur.Ad, tur.Id));
            ComboTumuSec(_cmbTur);

            var platformlar = await _icerikServisi.PlatformlariListeleAsync();
            _cmbPlatform.Properties.Items.Clear();
            _cmbPlatform.Properties.Items.Add(new ImageComboBoxItem("Tümü", TumuDegeri));
            foreach (var platform in platformlar)
                _cmbPlatform.Properties.Items.Add(new ImageComboBoxItem(platform.Ad, platform.Id));
            ComboTumuSec(_cmbPlatform);
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        finally
        {
            _filtrelerYukleniyor = false;
        }
    }

    private void DurumFiltresiniGuncelle(object? hedefDeger = null)
    {
        bool onceki = _filtrelerYukleniyor;
        _filtrelerYukleniyor = true;
        try
        {
            object? secili = hedefDeger ?? _cmbDurum.EditValue ?? TumuDegeri;
            IcerikTipi? aktifTip = _cmbTip.EditValue is IcerikTipi t ? t : null;

            _cmbDurum.Properties.Items.Clear();
            _cmbDurum.Properties.Items.Add(new ImageComboBoxItem("Tümü", TumuDegeri));
            foreach (var durum in Enum.GetValues<IzlemeDurumu>())
                _cmbDurum.Properties.Items.Add(new ImageComboBoxItem(GorunumYardimcisi.DurumMetni(durum, aktifTip), durum));

            if (secili is IzlemeDurumu d)
                _cmbDurum.EditValue = d;
            else
                ComboTumuSec(_cmbDurum);
        }
        finally
        {
            _filtrelerYukleniyor = onceki;
        }
    }

    private static void ComboTumuSec(ImageComboBoxEdit combo)
    {
        combo.EditValue = TumuDegeri;
        combo.SelectedIndex = 0;
    }

    /// <summary>Aktif filtre ve aramaya göre listeyi servis üzerinden yeniden çeker.</summary>
    public async Task ListeyiYenileAsync(int? secilecekId = null)
    {
        try
        {
            int? hedefId = secilecekId ?? SeciliIcerikId;

            var tip = _cmbTip.EditValue is IcerikTipi t ? (IcerikTipi?)t : null;
            var durum = _cmbDurum.EditValue is IzlemeDurumu d ? (IzlemeDurumu?)d : null;
            int? turId = _cmbTur.EditValue is int trId ? trId : null;
            int? platformId = _cmbPlatform.EditValue is int plId ? plId : null;
            string arama = _txtArama.Text.Trim();

            var filtrelenmis = await _icerikServisi.FiltreleAsync(durum, tip, turId, platformId);

            if (!string.IsNullOrEmpty(arama))
            {
                filtrelenmis = filtrelenmis
                    .Where(i => i.Baslik.Contains(arama, StringComparison.CurrentCultureIgnoreCase)
                             || (i.Aciklama?.Contains(arama, StringComparison.CurrentCultureIgnoreCase) ?? false))
                    .ToList();
            }

            bool filtreAktif = tip is not null || durum is not null || turId is not null
                               || platformId is not null || !string.IsNullOrEmpty(arama);

            var tumIcerikler = filtreAktif
                ? await _icerikServisi.ListeleAsync()
                : filtrelenmis;

            int toplamSayi = tumIcerikler.Count;
            int izleniyor = tumIcerikler.Count(i => i.Tip != IcerikTipi.Oyun && i.Durum == IzlemeDurumu.DevamEdiyor);
            int oynaniyor = tumIcerikler.Count(i => i.Tip == IcerikTipi.Oyun && i.Durum == IzlemeDurumu.DevamEdiyor);
            _lblOzet.Text = $"{toplamSayi} içerik • {izleniyor} izleniyor • {oynaniyor} oynanıyor";

            var satirlar = filtrelenmis.Select(IcerikListeSatiri.Olustur).ToList();
            _grid.DataSource = satirlar;

            if (hedefId is int id)
                SatiriSec(id);

            ListeSayisiDegisti?.Invoke(satirlar.Count, toplamSayi);

            _ = PosterleriYukleAsync(satirlar);
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    public async Task YeniIcerikEkleAsync()
    {
        using var form = new IcerikDuzenleFormu(_icerikServisi, _incelemeServisi);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            await ListeyiYenileAsync(form.KaydedilenIcerikId);
    }

    public async Task SeciliIcerigiDuzenleAsync()
    {
        if (SeciliIcerikId is not int id)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen düzenlemek için bir içerik seçin.");
            return;
        }

        using var form = new IcerikDuzenleFormu(_icerikServisi, _incelemeServisi, id);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            await ListeyiYenileAsync(id);
    }

    public async Task SeciliIcerigiSilAsync()
    {
        if (_gridView.GetFocusedRow() is not IcerikListeSatiri satir)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen silmek için bir içerik seçin.");
            return;
        }

        if (!GorunumYardimcisi.OnaySor(this, $"\"{satir.Baslik}\" içeriğini silmek istediğinize emin misiniz?"))
            return;

        try
        {
            await _icerikServisi.SilAsync(satir.Id);
            await ListeyiYenileAsync();
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    public async Task SeciliIlerlemeyiGuncelleAsync()
    {
        if (SeciliIcerikId is not int id)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen ilerlemesini güncellemek için bir içerik seçin.");
            return;
        }

        try
        {
            var icerik = await _icerikServisi.GetirAsync(id);
            using var form = new IlerlemeGuncelleFormu(_icerikServisi, icerik);
            if (form.ShowDialog(FindForm()) == DialogResult.OK)
                await ListeyiYenileAsync(id);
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

    public async Task SeciliIncelemeleriAcAsync()
    {
        if (_gridView.GetFocusedRow() is not IcerikListeSatiri satir)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen incelemelerini görmek için bir içerik seçin.");
            return;
        }

        using var form = new IncelemelerFormu(
            _incelemeServisi,
            satir.Id,
            satir.Baslik,
            satir.TipDegeri,
            satir.DisKaynakId,
            _disKaynakServisi);
        form.ShowDialog(FindForm());

        if (form.DegisiklikOldu)
            await ListeyiYenileAsync(satir.Id);
    }

    public void SeciliIcerigiListeyeEkle()
    {
        if (_listeServisi is null)
        {
            GorunumYardimcisi.HataGoster(this, "Liste servisi bağlı değil.");
            return;
        }

        if (_gridView.GetFocusedRow() is not IcerikListeSatiri satir)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen listeye eklemek için bir içerik seçin.");
            return;
        }

        using var form = new ListeyeEkleFormu(_listeServisi, satir.Id, satir.Baslik);
        form.ShowDialog(FindForm());
    }

    public void ListeleriYonetAc()
    {
        if (_listeServisi is null)
        {
            GorunumYardimcisi.HataGoster(this, "Liste servisi bağlı değil.");
            return;
        }

        using var form = new ListeleriYonetFormu(_listeServisi);
        form.ShowDialog(FindForm());
    }

    public async Task SeciliPlatformlariYenileAsync(bool zorla = false)
    {
        if (_disKaynakServisi is null)
        {
            GorunumYardimcisi.HataGoster(this, "Dış kaynak servisi bağlı değil.");
            return;
        }

        if (SeciliIcerikId is not int id)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen platformlarını yenilemek için bir içerik seçin.");
            return;
        }

        try
        {
            if (zorla)
            {
                await _disKaynakServisi.PlatformlariZorlaYenileAsync(id);
                await ListeyiYenileAsync(id);
                GorunumYardimcisi.BilgiGoster(this, "Platform bilgileri dış kaynaktan yenilendi.");
            }
            else
            {
                bool yenilendi = await _disKaynakServisi.GerekirsePlatformlariYenileAsync(id);
                await ListeyiYenileAsync(id);
                GorunumYardimcisi.BilgiGoster(
                    this,
                    yenilendi
                        ? "Platform bilgileri güncellendi."
                        : "Platform bilgileri güncel (son 7 gün içinde kontrol edildi). Gerekirse \"Zorla Yenile\"yi kullanın.");
            }
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    public void FiltreleriTemizle()
    {
        _filtrelerYukleniyor = true;
        try
        {
            ComboTumuSec(_cmbTip);
            DurumFiltresiniGuncelle(TumuDegeri);
            ComboTumuSec(_cmbTur);
            ComboTumuSec(_cmbPlatform);
            _txtArama.Text = string.Empty;
        }
        finally
        {
            _filtrelerYukleniyor = false;
        }

        _ = ListeyiYenileAsync();
    }

    private void SatiriSec(int icerikId)
    {
        for (int i = 0; i < _gridView.RowCount; i++)
        {
            if (_gridView.GetRow(i) is IcerikListeSatiri satir && satir.Id == icerikId)
            {
                _gridView.FocusedRowHandle = i;
                return;
            }
        }
    }

    private async Task PosterleriYukleAsync(List<IcerikListeSatiri> satirlar)
    {
        _posterCts?.Cancel();
        _posterCts?.Dispose();
        var cts = new CancellationTokenSource();
        _posterCts = cts;

        try
        {
            foreach (var satir in satirlar)
            {
                if (cts.IsCancellationRequested || string.IsNullOrWhiteSpace(satir.PosterYolu))
                    continue;

                string anahtar = string.IsNullOrWhiteSpace(satir.DisKaynakId)
                    ? $"icerik_{satir.Id}"
                    : satir.DisKaynakId;

                var resim = await PosterOnbellekServisi.Varsayilan.KucukResimGetirAsync(
                    anahtar,
                    satir.PosterYolu,
                    34,
                    46,
                    cts.Token);

                if (resim is null || cts.IsCancellationRequested || IsDisposed)
                    continue;

                void SatiriYenile()
                {
                    if (IsDisposed || _grid.IsDisposed)
                        return;

                    int rowHandle = SatirHandleBul(satir.Id);
                    if (rowHandle >= 0)
                        _gridView.RefreshRowCell(rowHandle, _colBaslik);
                }

                if (InvokeRequired && IsHandleCreated)
                    BeginInvoke(SatiriYenile);
                else if (!InvokeRequired)
                    SatiriYenile();
            }
        }
        catch (OperationCanceledException) { }
    }

    private int SatirHandleBul(int icerikId)
    {
        for (int i = 0; i < _gridView.RowCount; i++)
        {
            if (_gridView.GetRow(i) is IcerikListeSatiri satir && satir.Id == icerikId)
                return i;
        }
        return -1;
    }

    /// <summary>
    /// İlerleme hücresini ikiye ayırır: sağda ölçülen "%100" genişliğinde sabit metin alanı,
    /// solda kalan alanda çubuk. Hücre daraldığında önce çubuk daralır; metin kesilmez.
    /// </summary>
    public static (Rectangle CubukAlani, Rectangle MetinAlani) IlerlemeAlaniHesapla(
        Rectangle hucreSiniri,
        int olculenMaksMetinGenisligi,
        int icBosluk = 8,
        int aralik = 6,
        int cubukYukseklik = 8)
    {
        int metinGenislik = Math.Max(1, olculenMaksMetinGenisligi + 6);
        int sagBosluk = Math.Max(2, icBosluk);
        int metinX = Math.Max(hucreSiniri.X + 2, hucreSiniri.Right - sagBosluk - metinGenislik);
        int gercekMetinGenislik = Math.Max(1, hucreSiniri.Right - sagBosluk - metinX);

        int cubukX = hucreSiniri.X + icBosluk;
        int cubukGenislik = Math.Max(0, metinX - aralik - cubukX);
        int cubukY = hucreSiniri.Y + (hucreSiniri.Height - cubukYukseklik) / 2;

        return (
            new Rectangle(cubukX, cubukY, cubukGenislik, cubukYukseklik),
            new Rectangle(metinX, hucreSiniri.Y, gercekMetinGenislik, hucreSiniri.Height));
    }

    private void GridView_CustomDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (_gridView.GetRow(e.RowHandle) is not IcerikListeSatiri satir)
            return;

        var palet = TemaYoneticisi.AktifPalet;

        // 1) Başlık sütunu: küçük poster + kalın başlık
        if (e.Column.FieldName == nameof(IcerikListeSatiri.Baslik))
        {
            e.Cache.FillRectangle(e.Appearance.BackColor, e.Bounds);

            string anahtar = string.IsNullOrWhiteSpace(satir.DisKaynakId)
                ? $"icerik_{satir.Id}"
                : satir.DisKaynakId;

            var poster = PosterOnbellekServisi.Varsayilan.BellektenKucukResimAl(anahtar, satir.PosterYolu, 34, 46)
                         ?? PosterOnbellekServisi.YerTutucuGetir(satir.TipDegeri, palet, 34, 46);

            int posterX = e.Bounds.X + 8;
            int posterY = e.Bounds.Y + (e.Bounds.Height - 46) / 2;
            e.Cache.DrawImage(poster, new Rectangle(posterX, posterY, 34, 46));

            var metinAlani = new Rectangle(
                posterX + 44,
                e.Bounds.Y,
                Math.Max(10, e.Bounds.Width - 58),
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
            e.Handled = true;
            return;
        }

        // 2) İlerleme % sütunu: sağda ölçülen "%100" metin alanı, solda kalan alana çubuk
        if (e.Column.FieldName == nameof(IcerikListeSatiri.IlerlemeYuzdesi))
        {
            e.Cache.FillRectangle(e.Appearance.BackColor, e.Bounds);

            int yuzde = Math.Clamp(satir.IlerlemeYuzdesi, 0, 100);
            string yuzdeMetni = $"%{yuzde}";

            using var yuzdeFont = new Font(e.Appearance.Font.FontFamily, 8.8f, FontStyle.Bold);
            int maksMetinGenislik = (int)Math.Ceiling(e.Cache.CalcTextSize("%100", yuzdeFont).Width);
            var (cubukAlani, metinAlani) = IlerlemeAlaniHesapla(e.Bounds, maksMetinGenislik);

            if (cubukAlani.Width >= 8)
            {
                e.Cache.FillRectangle(palet.IlerlemeIzi, cubukAlani);

                if (yuzde > 0)
                {
                    int doluGenislik = Math.Max(4, (int)Math.Round(cubukAlani.Width * (yuzde / 100.0)));
                    var doluAlani = new Rectangle(
                        cubukAlani.X,
                        cubukAlani.Y,
                        Math.Min(doluGenislik, cubukAlani.Width),
                        cubukAlani.Height);
                    Color dolguRengi = yuzde == 100 ? palet.Basari : palet.Vurgu;
                    e.Cache.FillRectangle(dolguRengi, doluAlani);
                }
            }

            using var yuzdeFirca = new SolidBrush(palet.AnaYazi);
            using var yuzdeFmt = new StringFormat(StringFormat.GenericTypographic)
            {
                Alignment = StringAlignment.Far,
                LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
            };
            e.Cache.DrawString(yuzdeMetni, yuzdeFont, yuzdeFirca, metinAlani, yuzdeFmt);
            e.Handled = true;
            return;
        }

        // 3) Ortalama puan sütunu: altın yıldız simgesi + puan sayısı
        if (e.Column.FieldName == nameof(IcerikListeSatiri.OrtalamaPuanMetni))
        {
            e.Cache.FillRectangle(e.Appearance.BackColor, e.Bounds);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            if (satir.OrtalamaPuan is null)
            {
                using var firca = new SolidBrush(palet.IkincilYazi);
                e.Cache.DrawString("-", e.Appearance.Font, firca, e.Bounds, format);
            }
            else
            {
                string metin = $"★ {satir.OrtalamaPuanMetni}";
                using var font = new Font(e.Appearance.Font.FontFamily, 9.5f, FontStyle.Bold);
                var boyut = e.Cache.CalcTextSize(metin, font);
                var yildizBoyut = e.Cache.CalcTextSize("★ ", font);
                float basX = e.Bounds.X + (e.Bounds.Width - boyut.Width) / 2f;
                float basY = e.Bounds.Y + (e.Bounds.Height - boyut.Height) / 2f;

                using var yildizFirca = new SolidBrush(palet.AltinYildiz);
                using var sayiFirca = new SolidBrush(palet.AnaYazi);
                e.Cache.DrawString("★ ", font, yildizFirca, new PointF(basX, basY));
                e.Cache.DrawString(satir.OrtalamaPuanMetni, font, sayiFirca, new PointF(basX + yildizBoyut.Width, basY));
            }

            e.Handled = true;
        }
    }

    private void GridView_RowCellStyle(object sender, RowCellStyleEventArgs e)
    {
        if (e.Column.FieldName != nameof(IcerikListeSatiri.DurumMetni))
            return;

        if (_gridView.GetRow(e.RowHandle) is not IcerikListeSatiri satir)
            return;

        var (arkaPlan, yazi) = GorunumYardimcisi.DurumRenkleri(satir.DurumDegeri);
        e.Appearance.BackColor = arkaPlan;
        e.Appearance.ForeColor = yazi;
    }

    private void GridView_CustomDrawEmptyForeground(object sender, CustomDrawEventArgs e)
    {
        if (_gridView.RowCount > 0)
            return;

        const string mesaj = "Kayıt bulunamadı";
        using var font = new Font(_gridView.Appearance.Row.Font.FontFamily, 11f, FontStyle.Regular);
        var boyut = e.Cache.CalcTextSize(mesaj, font);
        var konum = new PointF(
            e.Bounds.X + (e.Bounds.Width - boyut.Width) / 2f,
            e.Bounds.Y + (e.Bounds.Height - boyut.Height) / 2f);

        using var firca = new SolidBrush(TemaYoneticisi.AktifPalet.IkincilYazi);
        e.Cache.DrawString(mesaj, font, firca, konum);
    }

    private void GridView_PopupMenuShowing(object sender, PopupMenuShowingEventArgs e)
    {
        // Satır ve boş alan sağ tık menüsünü kendi DevExpress PopupMenu'lerimizle yönet.
        if (e.MenuType is GridMenuType.Row or GridMenuType.User)
            e.Allow = false;
    }

    private void Grid_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right)
            return;

        var hit = _gridView.CalcHitInfo(e.Location);
        if (hit.InColumn || hit.InColumnPanel)
            return;

        Point ekranNoktasi = _grid.PointToScreen(e.Location);

        if ((hit.InRow || hit.InRowCell) && hit.RowHandle >= 0)
        {
            _gridView.FocusedRowHandle = hit.RowHandle;
            foreach (var oge in _satirMenuOgeleri)
                oge.Enabled = SeciliIcerikId is not null;

            _satirMenu.ShowPopup(ekranNoktasi);
        }
        else
        {
            _bosAlanMenu.ShowPopup(ekranNoktasi);
        }
    }

    private async void FiltreDegisti(object? sender, EventArgs e)
    {
        if (_filtrelerYukleniyor)
            return;

        await ListeyiYenileAsync();
    }

    private async void GridView_DoubleClick(object? sender, EventArgs e)
    {
        var nokta = _grid.PointToClient(Control.MousePosition);
        var hit = _gridView.CalcHitInfo(nokta);
        if (hit.InRow || hit.InRowCell)
            await SeciliIcerigiDuzenleAsync();
    }

    private async void Grid_ProcessGridKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Delete && e.Modifiers == Keys.None && _gridView.FocusedRowHandle >= 0)
        {
            e.Handled = true;
            await SeciliIcerigiSilAsync();
        }
    }

    private ImageComboBoxEdit FiltreComboOlustur()
    {
        var combo = new ImageComboBoxEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 5, 10, 5)
        };
        combo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        combo.SelectedIndexChanged += FiltreDegisti;
        return combo;
    }

    private LabelControl EtiketOlustur(string metin)
    {
        var label = new LabelControl
        {
            Text = metin,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 9, 4, 0)
        };
        _filtreEtiketleri.Add(label);
        return label;
    }
}

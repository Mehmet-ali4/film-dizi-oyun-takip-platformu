using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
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
/// Kütüphane ekranı: üstte filtre/arama satırı, altta GridControl içerik listesi.
/// Yalnızca IIcerikServisi ve IIncelemeServisi üzerinden çalışır; veritabanını tanımaz.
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

    private ImageComboBoxEdit _cmbTip = null!;
    private ImageComboBoxEdit _cmbDurum = null!;
    private ImageComboBoxEdit _cmbTur = null!;
    private ImageComboBoxEdit _cmbPlatform = null!;
    private TextEdit _txtArama = null!;
    private SimpleButton _btnTemizle = null!;

    private GridControl _grid = null!;
    private GridView _gridView = null!;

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
    }

    /// <summary>Liste yenilendiğinde (gösterilen, toplam) sayılarını bildirir (Observer olayı).</summary>
    public event Action<int, int>? ListeSayisiDegisti;

    /// <summary>Grid üzerinde seçili satırın içerik Id değeri; seçim yoksa null.</summary>
    public int? SeciliIcerikId =>
        _gridView.GetFocusedRow() is IcerikListeSatiri satir ? satir.Id : null;

    private void ArayuzuOlustur()
    {
        Padding = new Padding(8);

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
            ColumnCount = 11,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Tip etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110)); // Tip
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Durum etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130)); // Durum
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Tür etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130)); // Tür
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Platform etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135)); // Platform
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));      // Arama etiketi
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));  // Arama
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));  // Temizle

        _cmbTip = FiltreComboOlustur();
        _cmbDurum = FiltreComboOlustur();
        _cmbTur = FiltreComboOlustur();
        _cmbPlatform = FiltreComboOlustur();

        _txtArama = new TextEdit
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 10, 8, 10)
        };
        _txtArama.Properties.NullValuePrompt = "Başlık veya özet ara...";
        _txtArama.Properties.NullValuePromptShowForEmptyValue = true;
        _txtArama.EditValueChanged += FiltreDegisti;

        _btnTemizle = new SimpleButton
        {
            Text = "Temizle",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 9, 0, 9)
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

        ustPanel.Controls.Add(tablo);

        GridOlustur();

        // Dock sırası: önce Fill, sonra Top eklenir ki grid üst panelin altında kalsın.
        Controls.Add(_grid);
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
        _gridView.OptionsView.EnableAppearanceEvenRow = true; // Zebra satırlar
        _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gridView.RowHeight = 28;
        _gridView.FocusRectStyle = DrawFocusRectStyle.RowFocus;

        // İlerleme % sütunu için hazır ProgressBar editörü.
        var progressRepo = new RepositoryItemProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            PercentView = true,
            ShowTitle = true
        };
        _grid.RepositoryItems.Add(progressRepo);

        // Tam 7 görünür Türkçe sütun; diğer özellikler sütun olarak eklenmez.
        SutunEkle(nameof(IcerikListeSatiri.Baslik), "Başlık", 220, HorzAlignment.Near);
        SutunEkle(nameof(IcerikListeSatiri.TipMetni), "Tip", 75, HorzAlignment.Center);
        SutunEkle(nameof(IcerikListeSatiri.YilMetni), "Yıl", 65, HorzAlignment.Center);
        SutunEkle(nameof(IcerikListeSatiri.DurumMetni), "Durum", 115, HorzAlignment.Center);

        var colIlerleme = SutunEkle(nameof(IcerikListeSatiri.IlerlemeYuzdesi), "İlerleme %", 130, HorzAlignment.Center);
        colIlerleme.ColumnEdit = progressRepo;

        SutunEkle(nameof(IcerikListeSatiri.OrtalamaPuanMetni), "Ortalama Puan", 95, HorzAlignment.Center);
        SutunEkle(nameof(IcerikListeSatiri.PlatformlarMetni), "Platformlar", 180, HorzAlignment.Near);

        _gridView.RowCellStyle += GridView_RowCellStyle;
        _gridView.CustomDrawEmptyForeground += GridView_CustomDrawEmptyForeground;
        _gridView.DoubleClick += GridView_DoubleClick;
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

            _cmbDurum.Properties.Items.Clear();
            _cmbDurum.Properties.Items.Add(new ImageComboBoxItem("Tümü", TumuDegeri));
            foreach (var durum in Enum.GetValues<IzlemeDurumu>())
                _cmbDurum.Properties.Items.Add(new ImageComboBoxItem(GorunumYardimcisi.DurumMetni(durum), durum));
            ComboTumuSec(_cmbDurum);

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

            int toplamSayi = filtreAktif
                ? (await _icerikServisi.ListeleAsync()).Count
                : filtrelenmis.Count;

            var satirlar = filtrelenmis.Select(IcerikListeSatiri.Olustur).ToList();
            _grid.DataSource = satirlar;

            if (hedefId is int id)
                SatiriSec(id);

            ListeSayisiDegisti?.Invoke(satirlar.Count, toplamSayi);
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

        using var form = new IncelemelerFormu(_incelemeServisi, satir.Id, satir.Baslik);
        form.ShowDialog(FindForm());

        // İnceleme eklenip/silindiyse ortalama puanı güncellemek için listeyi tazele.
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
            ComboTumuSec(_cmbDurum);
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

    private async void FiltreDegisti(object? sender, EventArgs e)
    {
        if (_filtrelerYukleniyor)
            return;

        await ListeyiYenileAsync();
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

        using var firca = new SolidBrush(Color.Gray);
        e.Cache.DrawString(mesaj, font, firca, konum);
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
            Margin = new Padding(0, 10, 10, 10)
        };
        combo.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        combo.SelectedIndexChanged += FiltreDegisti;
        return combo;
    }

    private static LabelControl EtiketOlustur(string metin)
    {
        var label = new LabelControl
        {
            Text = metin,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 14, 4, 0)
        };
        return label;
    }
}

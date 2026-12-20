using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Gorunumler;

/// <summary>
/// İstatistik ekranı: üstte özet satırı, altta 2x2 düzende 4 DevExpress ChartControl grafiği.
/// Yalnızca IIstatistikServisi üzerinden çalışır; veritabanına doğrudan erişmez.
/// </summary>
public sealed class IstatistikGorunumu : XtraUserControl
{
    private readonly IIstatistikServisi _istatistikServisi;
    private bool _yukleniyor;

    private LabelControl _lblToplam = null!;
    private LabelControl _lblTamamlanan = null!;
    private LabelControl _lblOrtalamaPuan = null!;
    private LabelControl _lblDurum = null!;
    private SimpleButton _btnYenile = null!;

    private GrafikKarti _turKarti = null!;
    private GrafikKarti _durumKarti = null!;
    private GrafikKarti _platformKarti = null!;
    private GrafikKarti _yilKarti = null!;

    public IstatistikGorunumu(IIstatistikServisi istatistikServisi)
    {
        _istatistikServisi = istatistikServisi ?? throw new ArgumentNullException(nameof(istatistikServisi));
        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        Padding = new Padding(8);

        // Üst özet satırı
        var ustPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 52,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 8)
        };

        var ozetTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        ozetTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        ozetTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        ozetTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        ozetTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        ozetTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ozetTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));

        _lblToplam = OzetEtiketiOlustur("Toplam içerik: 0");
        _lblTamamlanan = OzetEtiketiOlustur("Tamamlanan: 0");
        _lblOrtalamaPuan = OzetEtiketiOlustur("Ortalama puan: -");
        _lblDurum = new LabelControl
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Margin = new Padding(8, 12, 8, 0)
        };

        _btnYenile = new SimpleButton
        {
            Text = "Yenile",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 6)
        };
        _btnYenile.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonYenile);
        _btnYenile.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnYenile.Click += async (_, _) => await YenileAsync();

        ozetTablo.Controls.Add(_lblToplam, 0, 0);
        ozetTablo.Controls.Add(_lblTamamlanan, 1, 0);
        ozetTablo.Controls.Add(_lblOrtalamaPuan, 2, 0);
        ozetTablo.Controls.Add(_lblDurum, 3, 0);
        ozetTablo.Controls.Add(_btnYenile, 4, 0);
        ustPanel.Controls.Add(ozetTablo);

        // 2x2 grafik tablosu (pencere yeniden boyutlandırıldığında eşit ölçeklenir)
        var grafikTablosu = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        grafikTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grafikTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grafikTablosu.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        grafikTablosu.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        _turKarti = new GrafikKarti("Tür Dağılımı") { Margin = new Padding(0, 0, 6, 6) };
        _durumKarti = new GrafikKarti("Durum Dağılımı") { Margin = new Padding(6, 0, 0, 6) };
        _platformKarti = new GrafikKarti("Platform Dağılımı") { Margin = new Padding(0, 6, 6, 0) };
        _yilKarti = new GrafikKarti("Yıllara Göre Tamamlanan") { Margin = new Padding(6, 6, 0, 0) };

        grafikTablosu.Controls.Add(_turKarti, 0, 0);
        grafikTablosu.Controls.Add(_durumKarti, 1, 0);
        grafikTablosu.Controls.Add(_platformKarti, 0, 1);
        grafikTablosu.Controls.Add(_yilKarti, 1, 1);

        // Dock sırası: önce Fill, sonra Top.
        Controls.Add(grafikTablosu);
        Controls.Add(ustPanel);
    }

    /// <summary>Tüm istatistik verilerini yeniden hesaplayıp özet ve grafikleri günceller.</summary>
    public async Task YenileAsync()
    {
        if (_yukleniyor)
            return;

        _yukleniyor = true;
        _btnYenile.Enabled = false;
        _lblDurum.Text = "Hesaplanıyor...";
        try
        {
            var turDagilimi = await _istatistikServisi.TurDagilimiAsync();
            var durumDagilimi = await _istatistikServisi.DurumDagilimiAsync();
            var platformDagilimi = await _istatistikServisi.PlatformDagilimiAsync();
            var ortalamaPuan = await _istatistikServisi.OrtalamaPuanAsync();
            var yilDagilimi = await _istatistikServisi.YillaraGoreTamamlananAsync();

            int toplam = durumDagilimi.Values.Sum();
            int tamamlanan = durumDagilimi.GetValueOrDefault(IzlemeDurumu.Tamamlandi);

            _lblToplam.Text = $"Toplam içerik: {toplam}";
            _lblTamamlanan.Text = $"Tamamlanan: {tamamlanan}";
            _lblOrtalamaPuan.Text = ortalamaPuan is double p
                ? $"Ortalama puan: {p:0.0}"
                : "Ortalama puan: -";

            PastaGrafigiDoldur(
                _turKarti,
                turDagilimi.Select(kv => (kv.Key.Ad, kv.Value)).ToList());

            CubukGrafigiDoldur(
                _durumKarti,
                toplam == 0
                    ? []
                    : durumDagilimi.Select(kv => (GorunumYardimcisi.DurumMetni(kv.Key), kv.Value)).ToList());

            CubukGrafigiDoldur(
                _platformKarti,
                platformDagilimi.Select(kv => (kv.Key.Ad, kv.Value)).ToList());

            CubukGrafigiDoldur(
                _yilKarti,
                yilDagilimi.Select(kv => (kv.Key.ToString(), kv.Value)).ToList());

            _lblDurum.Text = string.Empty;
        }
        catch (ServisHatasi ex)
        {
            _lblDurum.Text = "Hata oluştu.";
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        finally
        {
            _btnYenile.Enabled = true;
            _yukleniyor = false;
        }
    }

    private static void PastaGrafigiDoldur(GrafikKarti kart, List<(string Etiket, int Deger)> veriler)
    {
        if (veriler.Count == 0)
        {
            kart.BosGoster();
            return;
        }

        var seri = new Series("Tür", ViewType.Pie);
        foreach (var (etiket, deger) in veriler)
            seri.Points.Add(new SeriesPoint(etiket, deger));

        seri.Label.TextPattern = "{A}: {V}";
        seri.LegendTextPattern = "{A}";
        kart.SeriGoster(seri, legendGorunur: true);
    }

    private static void CubukGrafigiDoldur(GrafikKarti kart, List<(string Etiket, int Deger)> veriler)
    {
        if (veriler.Count == 0)
        {
            kart.BosGoster();
            return;
        }

        var seri = new Series("Sayı", ViewType.Bar);
        foreach (var (etiket, deger) in veriler)
            seri.Points.Add(new SeriesPoint(etiket, deger));

        seri.LabelsVisibility = DefaultBoolean.True;
        kart.SeriGoster(seri, legendGorunur: false);
    }

    private static LabelControl OzetEtiketiOlustur(string metin)
    {
        var label = new LabelControl
        {
            Text = metin,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Margin = new Padding(0, 12, 8, 0)
        };
        label.Appearance.Font = new Font(label.Appearance.Font, FontStyle.Bold);
        return label;
    }

    /// <summary>
    /// Her grafik hücresini kapsülleyen sade kart: veri varsa ChartControl,
    /// veri yoksa "Henüz veri yok" etiketi gösterir.
    /// </summary>
    private sealed class GrafikKarti : GroupControl
    {
        private readonly ChartControl _chart;
        private readonly LabelControl _lblBos;

        public GrafikKarti(string baslik)
        {
            Text = baslik;
            Dock = DockStyle.Fill;
            Padding = new Padding(6);

            _chart = new ChartControl
            {
                Dock = DockStyle.Fill,
                Visible = false
            };

            _lblBos = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = "Henüz veri yok",
                Visible = true
            };
            _lblBos.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            _lblBos.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            Controls.Add(_chart);
            Controls.Add(_lblBos);
        }

        public void BosGoster()
        {
            _chart.Series.Clear();
            _chart.Visible = false;
            _lblBos.Visible = true;
        }

        public void SeriGoster(Series seri, bool legendGorunur)
        {
            _chart.Series.Clear();
            _chart.Series.Add(seri);
            _chart.Legend.Visibility = legendGorunur ? DefaultBoolean.True : DefaultBoolean.False;

            if (_chart.Diagram is XYDiagram xy)
            {
                xy.AxisY.NumericScaleOptions.AutoGrid = false;
                xy.AxisY.NumericScaleOptions.GridSpacing = 1;
            }

            _lblBos.Visible = false;
            _chart.Visible = true;
        }
    }
}

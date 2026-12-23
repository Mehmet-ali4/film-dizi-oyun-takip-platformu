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
/// İstatistik ekranı: üstte 4 KPI özet kartı, altta 2x2 düzende 4 DevExpress ChartControl grafiği.
/// Tüm değerler IstatistikServisi üzerinden gerçek verilerle hesaplanır; renkler aktif temadan gelir.
/// </summary>
public sealed class IstatistikGorunumu : XtraUserControl
{
    private readonly IIstatistikServisi _istatistikServisi;
    private bool _yukleniyor;

    // Son çekilen veriler: tema değişiminde veritabanına gitmeden grafikleri yeniden renklendirmek için.
    private Dictionary<Entities.Varliklar.Tur, int> _sonTurDagilimi = [];
    private Dictionary<IzlemeDurumu, int> _sonDurumDagilimi = [];
    private Dictionary<Entities.Varliklar.Platform, int> _sonPlatformDagilimi = [];
    private Dictionary<int, int> _sonYilDagilimi = [];
    private double? _sonOrtalamaPuan;

    private OzetKarti _kartToplam = null!;
    private OzetKarti _kartTamamlanan = null!;
    private OzetKarti _kartOrtalamaPuan = null!;
    private OzetKarti _kartAktifTakip = null!;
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
        TemaUygula(TemaYoneticisi.AktifPalet);
        TemaYoneticisi.TemaDegisti += TemaUygula;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            TemaYoneticisi.TemaDegisti -= TemaUygula;

        base.Dispose(disposing);
    }

    private void ArayuzuOlustur()
    {
        Padding = new Padding(12, 10, 12, 8);

        // Üst 4 özet KPI kartı
        var kartTablosu = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 96,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        kartTablosu.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kartTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kartTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kartTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kartTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        _kartToplam = new OzetKarti("Toplam İçerik", "0", "Kayıtlı tüm içerikler", GorunumYardimcisi.IkonKutuphane)
        {
            Margin = new Padding(0, 0, 6, 0)
        };
        _kartTamamlanan = new OzetKarti("Tamamlanan", "0", "%0 tamamlanma oranı", GorunumYardimcisi.IkonOnay)
        {
            Margin = new Padding(6, 0, 6, 0)
        };
        _kartOrtalamaPuan = new OzetKarti("Ortalama Puan", "-", "Değerlendirilen içerikler", GorunumYardimcisi.IkonPuan)
        {
            Margin = new Padding(6, 0, 6, 0)
        };
        _kartAktifTakip = new OzetKarti("Aktif Takip", "0", "İzleniyor / Oynanıyor", GorunumYardimcisi.IkonYapayZeka)
        {
            Margin = new Padding(6, 0, 0, 0)
        };

        kartTablosu.Controls.Add(_kartToplam, 0, 0);
        kartTablosu.Controls.Add(_kartTamamlanan, 1, 0);
        kartTablosu.Controls.Add(_kartOrtalamaPuan, 2, 0);
        kartTablosu.Controls.Add(_kartAktifTakip, 3, 0);

        // Kartların altında ince Yenile şeridi
        var aracPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 40,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 6, 0, 6)
        };

        _lblDurum = new LabelControl
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _lblDurum.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        _btnYenile = new SimpleButton
        {
            Text = "Yenile",
            Dock = DockStyle.Right,
            AutoSize = true,
            MinimumSize = new Size(104, 28),
            Padding = new Padding(8, 0, 8, 0),
            AllowFocus = false
        };
        _btnYenile.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonYenile);
        _btnYenile.ImageOptions.SvgImageSize = new Size(15, 15);
        _btnYenile.Click += async (_, _) => await YenileAsync();

        aracPanel.Controls.Add(_lblDurum);
        aracPanel.Controls.Add(_btnYenile);

        // 2x2 grafik tablosu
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

        // Dock sırası: önce Fill, sonra Top paneller (içten dışa).
        Controls.Add(grafikTablosu);
        Controls.Add(aracPanel);
        Controls.Add(kartTablosu);
    }

    /// <summary>Tüm istatistik verilerini yeniden hesaplayıp kart ve grafikleri günceller.</summary>
    public async Task YenileAsync()
    {
        if (_yukleniyor)
            return;

        _yukleniyor = true;
        _btnYenile.Enabled = false;
        _lblDurum.Text = "Hesaplanıyor...";
        try
        {
            _sonTurDagilimi = await _istatistikServisi.TurDagilimiAsync();
            _sonDurumDagilimi = await _istatistikServisi.DurumDagilimiAsync();
            _sonPlatformDagilimi = await _istatistikServisi.PlatformDagilimiAsync();
            _sonOrtalamaPuan = await _istatistikServisi.OrtalamaPuanAsync();
            _sonYilDagilimi = await _istatistikServisi.YillaraGoreTamamlananAsync();

            VerileriCiz(TemaYoneticisi.AktifPalet);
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

    /// <summary>
    /// Verilen istatistik sözlüklerini doğrudan kart ve grafiklere uygular.
    /// Pencere açmadan birim/konsol testinde üretim çizim kodunu doğrulamak için de kullanılabilir.
    /// </summary>
    public void VerileriUygula(
        Dictionary<Entities.Varliklar.Tur, int> turDagilimi,
        Dictionary<IzlemeDurumu, int> durumDagilimi,
        Dictionary<Entities.Varliklar.Platform, int> platformDagilimi,
        double? ortalamaPuan,
        Dictionary<int, int> yilDagilimi)
    {
        _sonTurDagilimi = turDagilimi ?? [];
        _sonDurumDagilimi = durumDagilimi ?? [];
        _sonPlatformDagilimi = platformDagilimi ?? [];
        _sonOrtalamaPuan = ortalamaPuan;
        _sonYilDagilimi = yilDagilimi ?? [];

        VerileriCiz(TemaYoneticisi.AktifPalet);
    }

    private void TemaUygula(TemaRenkleri palet)
    {
        BackColor = palet.ArkaPlan;
        _lblDurum.Appearance.ForeColor = palet.IkincilYazi;

        bool ozelButon = palet.Tema != TemaSecimi.Orijinal;
        _btnYenile.Appearance.ForeColor = palet.AnaYazi;
        _btnYenile.Appearance.BackColor = palet.KartYuzeyi;
        _btnYenile.Appearance.BorderColor = palet.KenarRengi;
        _btnYenile.Appearance.Options.UseForeColor = true;
        _btnYenile.Appearance.Options.UseBackColor = ozelButon;
        _btnYenile.Appearance.Options.UseBorderColor = ozelButon;
        _btnYenile.ButtonStyle = ozelButon ? BorderStyles.Simple : BorderStyles.Default;

        _kartToplam.TemaUygula(palet, palet.Vurgu);
        _kartTamamlanan.TemaUygula(palet, palet.Basari);
        _kartOrtalamaPuan.TemaUygula(palet, palet.AltinYildiz);
        _kartAktifTakip.TemaUygula(palet, palet.VurguIkincil);

        _turKarti.TemaUygula(palet);
        _durumKarti.TemaUygula(palet);
        _platformKarti.TemaUygula(palet);
        _yilKarti.TemaUygula(palet);

        VerileriCiz(palet);
    }

    private void VerileriCiz(TemaRenkleri palet)
    {
        int toplam = _sonDurumDagilimi.Values.Sum();
        int tamamlanan = _sonDurumDagilimi.GetValueOrDefault(IzlemeDurumu.Tamamlandi);
        int aktifTakip = _sonDurumDagilimi.GetValueOrDefault(IzlemeDurumu.DevamEdiyor);
        double oran = toplam == 0 ? 0 : (tamamlanan * 100.0) / toplam;

        _kartToplam.Guncelle(toplam.ToString(), "Kayıtlı tüm içerikler");
        _kartTamamlanan.Guncelle(tamamlanan.ToString(), $"%{oran:0.0} tamamlanma oranı");
        _kartOrtalamaPuan.Guncelle(
            _sonOrtalamaPuan is double p ? p.ToString("0.0") : "-",
            _sonOrtalamaPuan is null ? "Henüz puan yok" : "10 üzerinden ortalama");
        _kartAktifTakip.Guncelle(aktifTakip.ToString(), "İzleniyor / Oynanıyor");

        GuvenliGrafikCiz(_turKarti, () =>
            HalkaGrafigiDoldur(_turKarti, _sonTurDagilimi.Select(kv => (kv.Key.Ad, kv.Value)).ToList(), palet));

        GuvenliGrafikCiz(_durumKarti, () =>
            YatayCubukGrafigiDoldur(
                _durumKarti,
                toplam == 0
                    ? []
                    : _sonDurumDagilimi.Select(kv => (GorunumYardimcisi.DurumMetni(kv.Key, null), kv.Value, palet.DurumRengi(kv.Key))).ToList(),
                palet));

        GuvenliGrafikCiz(_platformKarti, () =>
            YatayCubukGrafigiDoldur(
                _platformKarti,
                _sonPlatformDagilimi.Select((kv, i) => (kv.Key.Ad, kv.Value, palet.GrafikPaleti[i % palet.GrafikPaleti.Length])).ToList(),
                palet));

        GuvenliGrafikCiz(_yilKarti, () =>
            AlanGrafigiDoldur(
                _yilKarti,
                _sonYilDagilimi.OrderBy(kv => kv.Key).Select(kv => (kv.Key.ToString(), kv.Value)).ToList(),
                palet));
    }

    private static void GuvenliGrafikCiz(GrafikKarti kart, Action ciz)
    {
        try
        {
            ciz();
        }
        catch (Exception)
        {
            kart.HataGoster("Grafik çizilemedi");
        }
    }

    private static void HalkaGrafigiDoldur(GrafikKarti kart, List<(string Etiket, int Deger)> veriler, TemaRenkleri palet)
    {
        var pozitif = veriler.Where(v => v.Deger > 0).ToList();
        if (pozitif.Count == 0)
        {
            kart.BosGoster();
            return;
        }

        var seri = new Series("Tür", ViewType.Doughnut);
        for (int i = 0; i < pozitif.Count; i++)
        {
            var nokta = new SeriesPoint(pozitif[i].Etiket, pozitif[i].Deger)
            {
                Color = palet.GrafikPaleti[i % palet.GrafikPaleti.Length]
            };
            seri.Points.Add(nokta);
        }

        if (seri.Label is not null)
        {
            seri.Label.TextPattern = "{VP:P0}";
            seri.Label.TextColor = palet.AnaYazi;
            seri.Label.BackColor = Color.Transparent;
            seri.Label.Border.Visibility = DefaultBoolean.False;
        }
        seri.LegendTextPattern = "{A} ({V})";

        if (seri.View is DoughnutSeriesView halka)
        {
            halka.HoleRadiusPercent = 58;
            if (halka.TotalLabel is not null)
            {
                halka.TotalLabel.Visible = true;
                halka.TotalLabel.TextPattern = "{TV}\nToplam";
                halka.TotalLabel.TextColor = palet.AnaYazi;
            }
            halka.Border.Color = palet.KartYuzeyi;
            halka.Border.Visibility = DefaultBoolean.True;
        }

        kart.SeriGoster(seri, palet, legendGorunur: true, yatayCubuk: false);
    }

    private static void YatayCubukGrafigiDoldur(
        GrafikKarti kart,
        List<(string Etiket, int Deger, Color Renk)> veriler,
        TemaRenkleri palet)
    {
        if (veriler.Count == 0)
        {
            kart.BosGoster();
            return;
        }

        var seri = new Series("Sayı", ViewType.Bar);
        foreach (var (etiket, deger, renk) in veriler)
        {
            var nokta = new SeriesPoint(etiket, deger) { Color = renk };
            seri.Points.Add(nokta);
        }

        seri.LabelsVisibility = DefaultBoolean.True;
        if (seri.Label is not null)
        {
            seri.Label.TextPattern = "{V}";
            seri.Label.TextColor = palet.AnaYazi;
            seri.Label.BackColor = Color.Transparent;
            seri.Label.Border.Visibility = DefaultBoolean.False;
        }

        if (seri.View is SideBySideBarSeriesView bar)
        {
            bar.BarWidth = 0.52;
            bar.Border.Visibility = DefaultBoolean.False;
        }

        kart.SeriGoster(seri, palet, legendGorunur: false, yatayCubuk: true);
    }

    private static void AlanGrafigiDoldur(GrafikKarti kart, List<(string Etiket, int Deger)> veriler, TemaRenkleri palet)
    {
        if (veriler.Count == 0)
        {
            kart.BosGoster();
            return;
        }

        var seri = new Series("Tamamlanan", ViewType.Area)
        {
            ArgumentScaleType = ScaleType.Qualitative
        };
        foreach (var (etiket, deger) in veriler)
            seri.Points.Add(new SeriesPoint(etiket, deger));

        seri.LabelsVisibility = DefaultBoolean.True;
        if (seri.Label is not null)
        {
            seri.Label.TextPattern = "{V}";
            seri.Label.TextColor = palet.AnaYazi;
            seri.Label.BackColor = Color.Transparent;
            seri.Label.Border.Visibility = DefaultBoolean.False;
        }

        if (seri.View is AreaSeriesView alan)
        {
            alan.Color = Color.FromArgb(110, palet.VurguIkincil);
            alan.Border.Color = palet.Vurgu;
            alan.Border.Thickness = 2;
            alan.MarkerVisibility = DefaultBoolean.True;
        }

        kart.SeriGoster(seri, palet, legendGorunur: false, yatayCubuk: false);
    }

    /// <summary>Üst satırdaki sade KPI özet kartı.</summary>
    private sealed class OzetKarti : PanelControl
    {
        private readonly Panel _vurguCizgisi;
        private readonly LabelControl _lblBaslik;
        private readonly LabelControl _lblDeger;
        private readonly LabelControl _lblAlt;

        public OzetKarti(string baslik, string deger, string altYazi, string ikonAnahtari)
        {
            Dock = DockStyle.Fill;
            BorderStyle = BorderStyles.Simple;
            Padding = new Padding(14, 12, 14, 10);

            _vurguCizgisi = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4
            };

            var tablo = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(10, 0, 0, 0),
                Margin = new Padding(0)
            };
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 32));
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _lblBaslik = new LabelControl
            {
                Text = baslik,
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None
            };
            _lblBaslik.Appearance.Font = new Font(_lblBaslik.Appearance.Font.FontFamily, 9f, FontStyle.Regular);

            _lblDeger = new LabelControl
            {
                Text = deger,
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None
            };
            _lblDeger.Appearance.Font = new Font(_lblDeger.Appearance.Font.FontFamily, 21f, FontStyle.Bold);
            _lblDeger.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            _lblAlt = new LabelControl
            {
                Text = altYazi,
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None
            };
            _lblAlt.Appearance.Font = new Font(_lblAlt.Appearance.Font.FontFamily, 8.2f, FontStyle.Regular);

            var ikon = new PictureEdit
            {
                Dock = DockStyle.Top,
                Height = 28,
                Properties =
                {
                    ReadOnly = true,
                    ShowMenu = false,
                    BorderStyle = BorderStyles.NoBorder,
                    SizeMode = PictureSizeMode.Zoom,
                    NullText = string.Empty
                }
            };
            ikon.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
            ikon.BackColor = Color.Transparent;
            ikon.Properties.Appearance.BackColor = Color.Transparent;
            ikon.Properties.Appearance.Options.UseBackColor = true;

            tablo.Controls.Add(_lblBaslik, 0, 0);
            tablo.Controls.Add(ikon, 1, 0);
            tablo.SetRowSpan(ikon, 2);
            tablo.Controls.Add(_lblDeger, 0, 1);
            tablo.Controls.Add(_lblAlt, 0, 2);
            tablo.SetColumnSpan(_lblAlt, 2);

            Controls.Add(tablo);
            Controls.Add(_vurguCizgisi);
        }

        public void Guncelle(string deger, string altYazi)
        {
            _lblDeger.Text = deger;
            _lblAlt.Text = altYazi;
        }

        public void TemaUygula(TemaRenkleri palet, Color vurguRengi)
        {
            Appearance.BackColor = palet.KartYuzeyi;
            Appearance.BorderColor = palet.KenarRengi;
            Appearance.Options.UseBackColor = true;
            Appearance.Options.UseBorderColor = true;

            _vurguCizgisi.BackColor = vurguRengi;
            _lblBaslik.Appearance.ForeColor = palet.IkincilYazi;
            _lblDeger.Appearance.ForeColor = palet.AnaYazi;
            _lblAlt.Appearance.ForeColor = palet.IkincilYazi;
        }
    }

    /// <summary>Her grafik hücresini kapsülleyen tema uyumlu kart.</summary>
    private sealed class GrafikKarti : PanelControl
    {
        private readonly LabelControl _lblBaslik;
        private readonly ChartControl _chart;
        private readonly LabelControl _lblBos;

        public GrafikKarti(string baslik)
        {
            Dock = DockStyle.Fill;
            BorderStyle = BorderStyles.Simple;
            Padding = new Padding(12, 10, 12, 8);

            _lblBaslik = new LabelControl
            {
                Text = baslik,
                Dock = DockStyle.Top,
                Height = 24,
                AutoSizeMode = LabelAutoSizeMode.None
            };
            _lblBaslik.Appearance.Font = new Font(_lblBaslik.Appearance.Font.FontFamily, 10f, FontStyle.Bold);

            _chart = new ChartControl
            {
                Dock = DockStyle.Fill,
                Visible = false,
                AnimationStartMode = ChartAnimationMode.None,
                BorderOptions = { Visibility = DefaultBoolean.False }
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
            Controls.Add(_lblBaslik);
        }

        internal bool GrafikGorunur => _chart.Visible;
        internal string DurumMetni => _lblBos.Text;

        public void TemaUygula(TemaRenkleri palet)
        {
            Appearance.BackColor = palet.KartYuzeyi;
            Appearance.BorderColor = palet.KenarRengi;
            Appearance.Options.UseBackColor = true;
            Appearance.Options.UseBorderColor = true;

            _lblBaslik.Appearance.ForeColor = palet.AnaYazi;
            _lblBos.Appearance.ForeColor = palet.IkincilYazi;
            _chart.BackColor = palet.KartYuzeyi;
            if (_chart.Legend is not null)
            {
                _chart.Legend.BackColor = palet.KartYuzeyi;
                _chart.Legend.TextColor = palet.AnaYazi;
                _chart.Legend.Border.Visibility = DefaultBoolean.False;
            }
        }

        public void BosGoster()
        {
            _chart.Series.Clear();
            _chart.Visible = false;
            _lblBos.Text = "Henüz veri yok";
            _lblBos.Visible = true;
        }

        public void HataGoster(string mesaj = "Grafik çizilemedi")
        {
            _chart.Series.Clear();
            _chart.Visible = false;
            _lblBos.Text = mesaj;
            _lblBos.Visible = true;
        }

        public void SeriGoster(Series seri, TemaRenkleri palet, bool legendGorunur, bool yatayCubuk)
        {
            _chart.Series.Clear();
            _chart.Series.Add(seri);
            _chart.BackColor = palet.KartYuzeyi;

            if (_chart.Legend is not null)
            {
                _chart.Legend.Visibility = legendGorunur ? DefaultBoolean.True : DefaultBoolean.False;
                _chart.Legend.BackColor = palet.KartYuzeyi;
                _chart.Legend.TextColor = palet.AnaYazi;
                _chart.Legend.Border.Visibility = DefaultBoolean.False;
            }

            if (_chart.Diagram is XYDiagram xy)
            {
                xy.Rotated = yatayCubuk;
                if (xy.DefaultPane is not null)
                {
                    xy.DefaultPane.BackColor = palet.KartYuzeyi;
                    xy.DefaultPane.BorderVisible = false;
                }

                if (xy.AxisX is not null)
                {
                    xy.AxisX.Label.TextColor = palet.AnaYazi;
                    xy.AxisX.Color = palet.KenarRengi;
                    xy.AxisX.GridLines.Visible = false;
                }

                if (xy.AxisY is not null)
                {
                    xy.AxisY.Label.TextColor = palet.IkincilYazi;
                    xy.AxisY.Color = palet.KenarRengi;
                    xy.AxisY.GridLines.Visible = true;
                    xy.AxisY.GridLines.Color = palet.KenarRengi;

                    double maksDeger = 1;
                    foreach (SeriesPoint p in seri.Points)
                    {
                        if (p.Values.Length > 0 && p.Values[0] > maksDeger)
                            maksDeger = p.Values[0];
                    }

                    xy.AxisY.NumericScaleOptions.AutoGrid = false;
                    xy.AxisY.NumericScaleOptions.GridSpacing = maksDeger <= 15 ? 1 : Math.Ceiling(maksDeger / 6.0);
                }
            }

            _lblBos.Visible = false;
            _chart.Visible = true;
        }
    }
}

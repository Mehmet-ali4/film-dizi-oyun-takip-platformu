using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using FilmDiziOyunTakip.Business.DisKaynaklar;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.UI.Modeller;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Seçili içeriğin kişisel incelemelerini ("Benim İncelemelerim") ve film/dizi için
/// salt okunur TMDB topluluk yorumlarını ("Topluluk Yorumları (TMDB)") sekmeli olarak gösterir.
/// Topluluk yorumları veritabanına kaydedilmez ve ortalama puana karışmaz.
/// </summary>
public sealed class IncelemelerFormu : XtraForm
{
    public const string ElleEklenmisMesaji =
        "Bu içerik dış kaynaktan eklenmediği için topluluk yorumu yok.";
    public const string YorumYokMesaji =
        "Bu içerik için henüz topluluk yorumu bulunmuyor.";
    public const string SpoilerVeDilUyarisi =
        "Yorumlar spoiler içerebilir. • Yorumların çoğu İngilizcedir.";
    public const string TmdbYorumAtifMetni =
        "Yorumlar TMDB topluluğundan alınmıştır.";

    private readonly IIncelemeServisi? _incelemeServisi;
    private readonly int? _icerikId;
    private readonly string _icerikBaslik;
    private readonly IcerikTipi _icerikTipi;
    private readonly string? _disKaynakId;
    private readonly IDisKaynakServisi? _disKaynakServisi;
    private readonly bool _toplulukSekmesiyleAc;

    private bool _toplulukYuklendi;
    private bool _toplulukYukleniyor;

    private XtraTabControl _tabControl = null!;
    private XtraTabPage _tabBenim = null!;
    private XtraTabPage _tabTopluluk = null!;

    // Benim İncelemelerim kontrolleri
    private LabelControl _lblBaslik = null!;
    private LabelControl _lblOrtalama = null!;
    private GridControl _grid = null!;
    private GridView _gridView = null!;

    // Topluluk Yorumları kontrolleri
    private Panel _toplulukUyariPanel = null!;
    private LabelControl _lblToplulukUyari = null!;
    private Panel _toplulukKaydirmaPanel = null!;
    private TableLayoutPanel _toplulukKartTablosu = null!;
    private LabelControl _lblToplulukDurum = null!;
    private Panel _toplulukAtifPanel = null!;
    private LabelControl _lblToplulukAtif = null!;
    private readonly List<Action<TemaRenkleri>> _kartTemaUygulayicilari = [];

    // Sabit alt buton paneli
    private PanelControl _altPanel = null!;
    private FlowLayoutPanel _solButonlar = null!;
    private SimpleButton _btnKapat = null!;

    public IncelemelerFormu(
        IIncelemeServisi? incelemeServisi,
        int? icerikId,
        string icerikBaslik,
        IcerikTipi icerikTipi = IcerikTipi.Film,
        string? disKaynakId = null,
        IDisKaynakServisi? disKaynakServisi = null,
        bool toplulukSekmesiyleAc = false)
    {
        _incelemeServisi = incelemeServisi;
        _icerikId = icerikId;
        _icerikBaslik = icerikBaslik;
        _icerikTipi = icerikTipi;
        _disKaynakId = disKaynakId;
        _disKaynakServisi = disKaynakServisi;
        _toplulukSekmesiyleAc = toplulukSekmesiyleAc;

        ArayuzuOlustur();
        TemaUygula(TemaYoneticisi.AktifPalet);
        TemaYoneticisi.TemaDegisti += TemaUygula;
        Shown += IncelemelerFormu_Shown;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            TemaYoneticisi.TemaDegisti -= TemaUygula;

        base.Dispose(disposing);
    }

    public bool DegisiklikOldu { get; private set; }

    private bool KisiselSekmeAktif => _incelemeServisi is not null && _icerikId is not null;

    // RAWG'de resmi yorum uç noktası olmadığından oyunlarda topluluk sekmesi gizlenir.
    private bool ToplulukSekmesiGorunur =>
        _icerikTipi is IcerikTipi.Film or IcerikTipi.Dizi && _disKaynakServisi is not null;

    private IncelemeSatiri? SeciliInceleme =>
        _gridView?.GetFocusedRow() is IncelemeSatiri satir ? satir : null;

    private void ArayuzuOlustur()
    {
        Text = KisiselSekmeAktif
            ? $"İncelemeler — {_icerikBaslik}"
            : $"Topluluk Yorumları — {_icerikBaslik}";
        AutoScaleMode = AutoScaleMode.Dpi;
        Size = new Size(800, 540);
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(12, 10, 12, 10);

        var ikon = GorunumYardimcisi.UygulamaIkonuGetir();
        if (ikon is not null)
            Icon = ikon;

        _tabControl = new XtraTabControl { Dock = DockStyle.Fill };

        // Sekme 1: Benim İncelemelerim
        _tabBenim = new XtraTabPage { Text = "Benim İncelemelerim" };
        _tabBenim.PageVisible = KisiselSekmeAktif;
        if (KisiselSekmeAktif)
            BenimIncelemelerSekmesiniOlustur(_tabBenim);

        // Sekme 2: Topluluk Yorumları (TMDB) — salt okunur
        _tabTopluluk = new XtraTabPage { Text = "Topluluk Yorumları (TMDB)" };
        _tabTopluluk.PageVisible = ToplulukSekmesiGorunur;
        if (ToplulukSekmesiGorunur)
            ToplulukSekmesiniOlustur(_tabTopluluk);

        _tabControl.TabPages.Add(_tabBenim);
        _tabControl.TabPages.Add(_tabTopluluk);

        if ((_toplulukSekmesiyleAc || !KisiselSekmeAktif) && ToplulukSekmesiGorunur)
            _tabControl.SelectedTabPage = _tabTopluluk;
        else
            _tabControl.SelectedTabPage = _tabBenim;

        _tabControl.SelectedPageChanged += async (_, _) =>
        {
            ButonGorunurlugunuGuncelle();
            if (_tabControl.SelectedTabPage == _tabTopluluk && !_toplulukYuklendi)
                await ToplulukYorumlariniYukleAsync();
        };

        // Sabit alt buton paneli (yüksekliği DPI ve buton boyutuna göre dinamik hesaplanır)
        _altPanel = new PanelControl
        {
            Dock = DockStyle.Bottom,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 10, 0, 0)
        };

        var btnEkle = ButonOlustur("Ekle", GorunumYardimcisi.IkonEkle);
        btnEkle.Click += async (_, _) => await EkleAsync();

        var btnDuzenle = ButonOlustur("Düzenle", GorunumYardimcisi.IkonDuzenle);
        btnDuzenle.Click += async (_, _) => await DuzenleAsync();

        var btnSil = ButonOlustur("Sil", GorunumYardimcisi.IkonSil);
        btnSil.Click += async (_, _) => await SilAsync();

        _btnKapat = new SimpleButton
        {
            Text = "Kapat",
            Dock = DockStyle.Right,
            AutoSize = true,
            MinimumSize = new Size(96, 34),
            Padding = new Padding(12, 0, 12, 0),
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
        _solButonlar.Controls.AddRange([btnEkle, btnDuzenle, btnSil]);

        _altPanel.Controls.Add(_btnKapat);
        _altPanel.Controls.Add(_solButonlar);

        // Dock Z-sırası: önce Fill, sonra Bottom.
        Controls.Add(_tabControl);
        Controls.Add(_altPanel);
        CancelButton = _btnKapat;

        ButonGorunurlugunuGuncelle();
        BoyutlariHesaplaVeUygula();
    }

    private void BenimIncelemelerSekmesiniOlustur(XtraTabPage sayfa)
    {
        sayfa.Padding = new Padding(6);

        var ustPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 44,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 8)
        };

        var ustTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty
        };
        ustTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ustTablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _lblBaslik = new LabelControl
        {
            Text = _icerikBaslik,
            ToolTip = _icerikBaslik,
            AutoEllipsis = true,
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 8, 12, 0)
        };
        _lblBaslik.Appearance.Font = new Font(_lblBaslik.Appearance.Font, FontStyle.Bold);
        _lblBaslik.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
        _lblBaslik.Appearance.TextOptions.WordWrap = WordWrap.NoWrap;

        _lblOrtalama = new LabelControl
        {
            Text = "Ortalama puan: -",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(12, 8, 0, 0)
        };

        ustTablo.Controls.Add(_lblBaslik, 0, 0);
        ustTablo.Controls.Add(_lblOrtalama, 1, 0);
        ustPanel.Controls.Add(ustTablo);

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

        SutunEkle(nameof(IncelemeSatiri.Puan), "Puan", 65, HorzAlignment.Center);
        SutunEkle(nameof(IncelemeSatiri.Yorum), "Yorum", 400, HorzAlignment.Near);
        SutunEkle(nameof(IncelemeSatiri.TarihMetni), "Tarih", 130, HorzAlignment.Center);

        _gridView.DoubleClick += async (_, _) =>
        {
            var hit = _gridView.CalcHitInfo(_grid.PointToClient(Control.MousePosition));
            if (hit.InRow || hit.InRowCell)
                await DuzenleAsync();
        };
        _gridView.CustomDrawEmptyForeground += GridView_CustomDrawEmptyForeground;

        // Dock Z-sırası: önce Fill, sonra Top.
        sayfa.Controls.Add(_grid);
        sayfa.Controls.Add(ustPanel);
    }

    private void ToplulukSekmesiniOlustur(XtraTabPage sayfa)
    {
        sayfa.Padding = new Padding(6);

        // Üst uyarı şeridi (spoiler + dil notu)
        _toplulukUyariPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 32,
            Padding = new Padding(10, 6, 10, 6)
        };
        _lblToplulukUyari = new LabelControl
        {
            Text = SpoilerVeDilUyarisi,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _lblToplulukUyari.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _toplulukUyariPanel.Controls.Add(_lblToplulukUyari);

        // Alt kaynak atfı
        _toplulukAtifPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            Padding = new Padding(4, 6, 4, 2)
        };
        _lblToplulukAtif = new LabelControl
        {
            Text = TmdbYorumAtifMetni,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        _lblToplulukAtif.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
        _lblToplulukAtif.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _toplulukAtifPanel.Controls.Add(_lblToplulukAtif);

        // Dikey kaydırılabilir kart alanı (yatay kaydırma kapalı)
        _toplulukKaydirmaPanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(0, 8, 8, 8)
        };
        _toplulukKaydirmaPanel.HorizontalScroll.Enabled = false;
        _toplulukKaydirmaPanel.HorizontalScroll.Visible = false;

        _toplulukKartTablosu = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 0,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _toplulukKartTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _lblToplulukDurum = new LabelControl
        {
            Text = "Yükleniyor...",
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Margin = new Padding(4, 16, 4, 8)
        };
        _lblToplulukDurum.Appearance.TextOptions.HAlignment = HorzAlignment.Center;

        _toplulukKaydirmaPanel.Controls.Add(_toplulukKartTablosu);
        _toplulukKaydirmaPanel.Controls.Add(_lblToplulukDurum);

        // Dock Z-sırası: Fill, Bottom, Top.
        sayfa.Controls.Add(_toplulukKaydirmaPanel);
        sayfa.Controls.Add(_toplulukAtifPanel);
        sayfa.Controls.Add(_toplulukUyariPanel);
    }

    private void ButonGorunurlugunuGuncelle()
    {
        bool benimSekmede = _tabControl.SelectedTabPage == _tabBenim && KisiselSekmeAktif;
        // Topluluk yorumları salt okunurdur: Ekle/Düzenle/Sil butonları gizlenir.
        _solButonlar.Visible = benimSekmede;
    }

    private async void IncelemelerFormu_Shown(object? sender, EventArgs e)
    {
        if (KisiselSekmeAktif)
            await YenileAsync();

        if (_tabControl.SelectedTabPage == _tabTopluluk && ToplulukSekmesiGorunur && !_toplulukYuklendi)
            await ToplulukYorumlariniYukleAsync();
    }

    private async Task ToplulukYorumlariniYukleAsync()
    {
        if (_toplulukYukleniyor || !ToplulukSekmesiGorunur)
            return;

        if (DisKaynakServisi.TmdbKimligiCozumle(_disKaynakId, _icerikTipi) is null)
        {
            _toplulukYuklendi = true;
            ToplulukDurumGoster(ElleEklenmisMesaji);
            return;
        }

        _toplulukYukleniyor = true;
        ToplulukDurumGoster("Yükleniyor...");
        try
        {
            var yorumlar = await _disKaynakServisi!.ToplulukYorumlariniGetirAsync(_disKaynakId, _icerikTipi);
            _toplulukYuklendi = true;

            if (IsDisposed || _toplulukKartTablosu.IsDisposed)
                return;

            if (yorumlar.Count == 0)
            {
                ToplulukDurumGoster(YorumYokMesaji);
                return;
            }

            ToplulukKartlariniCiz(yorumlar);
        }
        catch (ServisHatasi ex)
        {
            if (!IsDisposed && !_lblToplulukDurum.IsDisposed)
                ToplulukDurumGoster(ex.Message);
        }
        catch (Exception)
        {
            if (!IsDisposed && !_lblToplulukDurum.IsDisposed)
                ToplulukDurumGoster("Topluluk yorumları yüklenirken beklenmeyen bir hata oluştu.");
        }
        finally
        {
            _toplulukYukleniyor = false;
        }
    }

    private void ToplulukDurumGoster(string mesaj)
    {
        _kartTemaUygulayicilari.Clear();
        _toplulukKartTablosu.Controls.Clear();
        _toplulukKartTablosu.RowStyles.Clear();
        _toplulukKartTablosu.RowCount = 0;
        _toplulukKartTablosu.Visible = false;

        _lblToplulukDurum.Text = mesaj;
        _lblToplulukDurum.Visible = true;
    }

    private void ToplulukKartlariniCiz(List<ToplulukYorumu> yorumlar)
    {
        _kartTemaUygulayicilari.Clear();
        _toplulukKartTablosu.SuspendLayout();
        try
        {
            _toplulukKartTablosu.Controls.Clear();
            _toplulukKartTablosu.RowStyles.Clear();
            _toplulukKartTablosu.RowCount = 0;

            var palet = TemaYoneticisi.AktifPalet;
            foreach (var yorum in yorumlar)
            {
                var kart = YorumKartiOlustur(yorum, palet);
                int satir = _toplulukKartTablosu.RowCount++;
                _toplulukKartTablosu.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                _toplulukKartTablosu.Controls.Add(kart, 0, satir);
            }

            _lblToplulukDurum.Visible = false;
            _toplulukKartTablosu.Visible = true;
        }
        finally
        {
            _toplulukKartTablosu.ResumeLayout(true);
        }
    }

    private Control YorumKartiOlustur(ToplulukYorumu yorum, TemaRenkleri palet)
    {
        var kart = new Panel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle,
            Padding = new Padding(12, 10, 12, 10),
            Margin = new Padding(0, 0, 0, 10)
        };

        var icTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 0,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        icTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // Üst satır: Yazar + tarih/dil (solda), puan (sağda)
        var ustSatir = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 6),
            Padding = Padding.Empty
        };
        ustSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ustSatir.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ustSatir.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        string tarihMetni = ToplulukYorumSatiri.TarihMetniOlustur(yorum.Tarih);
        string meta = string.IsNullOrWhiteSpace(yorum.Dil)
            ? $"{yorum.Yazar}  •  {tarihMetni}"
            : $"{yorum.Yazar}  •  {tarihMetni}  •  {yorum.Dil.ToUpperInvariant()}";

        var lblMeta = new LabelControl
        {
            Text = meta,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            Margin = Padding.Empty
        };
        lblMeta.Appearance.Font = new Font(lblMeta.Appearance.Font, FontStyle.Bold);

        string puanMetni = ToplulukYorumSatiri.PuanMetniOlustur(yorum.Puan);
        var lblPuan = new LabelControl
        {
            Text = puanMetni,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(10, 0, 0, 0),
            Visible = !string.IsNullOrEmpty(puanMetni)
        };
        lblPuan.Appearance.Font = new Font(lblPuan.Appearance.Font, FontStyle.Bold);

        ustSatir.Controls.Add(lblMeta, 0, 0);
        ustSatir.Controls.Add(lblPuan, 1, 0);

        int r0 = icTablo.RowCount++;
        icTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        icTablo.Controls.Add(ustSatir, 0, r0);

        // Yorum metni (~300 karakter kırpma + "Devamını oku" / "Daha az göster")
        var (kisaMetin, kirpildi) = ToplulukYorumSatiri.MetniKisalt(yorum.Metin);
        var lblMetin = new LabelControl
        {
            Text = kisaMetin,
            ToolTip = kirpildi ? yorum.Metin : string.Empty,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            Margin = Padding.Empty
        };
        int r1 = icTablo.RowCount++;
        icTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        icTablo.Controls.Add(lblMetin, 0, r1);

        SimpleButton? btnDevam = null;
        if (kirpildi)
        {
            bool genisletildi = false;
            btnDevam = new SimpleButton
            {
                Text = "Devamını oku",
                AutoSize = true,
                MinimumSize = new Size(106, 26),
                Padding = new Padding(8, 0, 8, 0),
                Margin = new Padding(0, 8, 0, 0),
                AllowFocus = false
            };
            btnDevam.Click += (_, _) =>
            {
                genisletildi = !genisletildi;
                lblMetin.Text = genisletildi ? yorum.Metin : kisaMetin;
                btnDevam.Text = genisletildi ? "Daha az göster" : "Devamını oku";
                _toplulukKartTablosu.PerformLayout();
            };

            int r2 = icTablo.RowCount++;
            icTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            icTablo.Controls.Add(btnDevam, 0, r2);
        }

        kart.Controls.Add(icTablo);

        void KartTemasiUygula(TemaRenkleri p)
        {
            kart.BackColor = p.KartYuzeyi;
            icTablo.BackColor = p.KartYuzeyi;
            ustSatir.BackColor = p.KartYuzeyi;
            lblMeta.Appearance.ForeColor = p.AnaYazi;
            lblPuan.Appearance.ForeColor = p.AltinYildiz;
            lblMetin.Appearance.ForeColor = p.AnaYazi;
            if (btnDevam is not null)
            {
                bool ozel = p.Tema != TemaSecimi.Orijinal;
                btnDevam.Appearance.ForeColor = p.Vurgu;
                btnDevam.Appearance.BackColor = p.KartYuzeyi;
                btnDevam.Appearance.BorderColor = p.KenarRengi;
                btnDevam.Appearance.Options.UseForeColor = true;
                btnDevam.Appearance.Options.UseBackColor = ozel;
                btnDevam.Appearance.Options.UseBorderColor = ozel;
                btnDevam.ButtonStyle = ozel ? BorderStyles.Simple : BorderStyles.Default;
            }
        }

        KartTemasiUygula(palet);
        _kartTemaUygulayicilari.Add(KartTemasiUygula);
        return kart;
    }

    private void TemaUygula(TemaRenkleri palet)
    {
        BackColor = palet.ArkaPlan;

        if (_lblBaslik is not null)
            _lblBaslik.Appearance.ForeColor = palet.AnaYazi;
        if (_lblOrtalama is not null)
            _lblOrtalama.Appearance.ForeColor = palet.IkincilYazi;

        if (_toplulukUyariPanel is not null)
        {
            _toplulukUyariPanel.BackColor = palet.KartYuzeyi;
            _lblToplulukUyari.Appearance.ForeColor = palet.Uyari;
            _toplulukKaydirmaPanel.BackColor = palet.ArkaPlan;
            _toplulukKartTablosu.BackColor = palet.ArkaPlan;
            _lblToplulukDurum.Appearance.ForeColor = palet.IkincilYazi;
            _toplulukAtifPanel.BackColor = palet.ArkaPlan;
            _lblToplulukAtif.Appearance.ForeColor = palet.IkincilYazi;
        }

        foreach (var uygula in _kartTemaUygulayicilari)
            uygula(palet);

        if (_gridView is not null)
        {
            _gridView.Appearance.Row.BackColor = palet.KartYuzeyi;
            _gridView.Appearance.Row.ForeColor = palet.AnaYazi;
            _gridView.Appearance.EvenRow.BackColor = palet.ZebraSatirArkaPlan;
            _gridView.Appearance.EvenRow.ForeColor = palet.AnaYazi;
            _gridView.Appearance.FocusedRow.BackColor = palet.SeciliSatirArkaPlan;
            _gridView.Appearance.FocusedRow.ForeColor = palet.AnaYazi;
            _gridView.Appearance.Empty.BackColor = palet.KartYuzeyi;
            _gridView.Appearance.HorzLine.BackColor = palet.KenarRengi;
            _gridView.Appearance.HeaderPanel.BackColor = palet.UstBarArkaPlan;
            _gridView.Appearance.HeaderPanel.ForeColor = palet.AnaYazi;
            _gridView.Appearance.HeaderPanel.Options.UseBackColor = true;
            _gridView.Appearance.HeaderPanel.Options.UseForeColor = true;
            _gridView.Invalidate();
        }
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

        int minGenislik = Math.Max((int)Math.Ceiling(580 * olcek), solTercih.Width + kapatW + (int)Math.Ceiling(64 * olcek));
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

    private async Task YenileAsync()
    {
        if (!KisiselSekmeAktif)
            return;

        try
        {
            var incelemeler = await _incelemeServisi!.IcerigeGoreListeleAsync(_icerikId!.Value);
            var satirlar = incelemeler.Select(IncelemeSatiri.Olustur).ToList();
            _grid.DataSource = satirlar;

            _lblOrtalama.Text = incelemeler.Count == 0
                ? "Ortalama puan: -"
                : $"Ortalama puan: {incelemeler.Average(i => i.Puan):0.0} ({incelemeler.Count} inceleme)";
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    private async Task EkleAsync()
    {
        if (!KisiselSekmeAktif)
            return;

        using var form = new IncelemeDuzenleFormu(_incelemeServisi!, _icerikId!.Value);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            DegisiklikOldu = true;
            await YenileAsync();
        }
    }

    private async Task DuzenleAsync()
    {
        if (!KisiselSekmeAktif)
            return;

        if (SeciliInceleme is not { } satir)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen düzenlemek için bir inceleme seçin.");
            return;
        }

        using var form = new IncelemeDuzenleFormu(_incelemeServisi!, _icerikId!.Value, satir.Kaynak);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            DegisiklikOldu = true;
            await YenileAsync();
        }
    }

    private async Task SilAsync()
    {
        if (!KisiselSekmeAktif)
            return;

        if (SeciliInceleme is not { } satir)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen silmek için bir inceleme seçin.");
            return;
        }

        if (!GorunumYardimcisi.OnaySor(this, "Seçili incelemeyi silmek istediğinize emin misiniz?"))
            return;

        try
        {
            await _incelemeServisi!.SilAsync(satir.Id);
            DegisiklikOldu = true;
            await YenileAsync();
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    private void SutunEkle(string alanAdi, string baslik, int genislik, HorzAlignment hiza)
    {
        var col = _gridView.Columns.AddVisible(alanAdi, baslik);
        col.Width = genislik;
        col.AppearanceHeader.TextOptions.HAlignment = hiza;
        col.AppearanceCell.TextOptions.HAlignment = hiza;
    }

    private static SimpleButton ButonOlustur(string metin, string ikonAnahtari)
    {
        var btn = new SimpleButton
        {
            Text = metin,
            AutoSize = true,
            MinimumSize = new Size(104, 34),
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 0, 8, 0)
        };
        btn.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(ikonAnahtari);
        btn.ImageOptions.SvgImageSize = new Size(16, 16);
        return btn;
    }

    private void GridView_CustomDrawEmptyForeground(object sender, CustomDrawEventArgs e)
    {
        if (_gridView.RowCount > 0)
            return;

        const string mesaj = "Bu içerik için henüz inceleme yok";
        using var font = new Font(_gridView.Appearance.Row.Font.FontFamily, 10.5f, FontStyle.Regular);
        var boyut = e.Cache.CalcTextSize(mesaj, font);
        var konum = new PointF(
            e.Bounds.X + (e.Bounds.Width - boyut.Width) / 2f,
            e.Bounds.Y + (e.Bounds.Height - boyut.Height) / 2f);

        using var firca = new SolidBrush(TemaYoneticisi.AktifPalet.IkincilYazi);
        e.Cache.DrawString(mesaj, font, firca, konum);
    }
}

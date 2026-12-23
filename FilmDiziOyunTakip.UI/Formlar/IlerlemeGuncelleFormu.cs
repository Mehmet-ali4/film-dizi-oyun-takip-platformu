using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.Entities.Varliklar;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Seçili içeriğin ilerlemesini hızlıca güncellemek için DPI-uyumlu, yeniden boyutlanabilir diyalog.
/// LayoutControl yerine esnek TableLayoutPanel/FlowLayoutPanel kullanır; yatay kaydırma çıkmaz.
/// Kutu, canlı önizleme ve kaydetme işlemleri aynı DegeriSinirla metodunu kullanır (tek doğruluk kaynağı).
/// </summary>
public sealed class IlerlemeGuncelleFormu : XtraForm
{
    public const string FilmSuresizNotu =
        "Film süresi kayıtlı değil; düzenleyip süre girebilirsiniz.";

    private readonly IIcerikServisi _icerikServisi;
    private readonly Icerik _icerik;
    private bool _senkronizeEdiliyor;

    private Panel _icerikPanel = null!;
    private TableLayoutPanel _icerikTablo = null!;
    private Panel _altPanel = null!;
    private Panel _altAyirici = null!;
    private FlowLayoutPanel _butonAkis = null!;
    private LabelControl _lblBaslik = null!;
    private LabelControl _lblMevcut = null!;
    private LabelControl? _lblGirisEtiketi;
    private LabelControl? _lblHedef;
    private LabelControl? _lblEkBilgi;
    private LabelControl _lblOnizleme = null!;
    private LabelControl _lblNotEtiketi = null!;
    private CheckEdit? _chkFilmIzlendi;
    private SpinEdit? _spinDeger;
    private SimpleButton? _btnArti;
    private SimpleButton? _btnBitti;
    private TextEdit _txtNot = null!;
    private SimpleButton _btnKaydet = null!;
    private SimpleButton _btnIptal = null!;

    public IlerlemeGuncelleFormu(IIcerikServisi icerikServisi, Icerik icerik)
    {
        _icerikServisi = icerikServisi ?? throw new ArgumentNullException(nameof(icerikServisi));
        _icerik = icerik ?? throw new ArgumentNullException(nameof(icerik));

        ArayuzuOlustur();
        TemaUygula(TemaYoneticisi.AktifPalet);
        TemaYoneticisi.TemaDegisti += TemaUygula;
        OnizlemeyiGuncelle();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            TemaYoneticisi.TemaDegisti -= TemaUygula;

        base.Dispose(disposing);
    }

    /// <summary>
    /// İçerik tipine göre girilen sayısal ilerleme değerini tek yerde sınırlandırır.
    /// Kutu (EditValueChanging), canlı önizleme ve Kaydet hep bu metodu çağırır.
    /// </summary>
    public static double DegeriSinirla(Icerik icerik, double deger)
    {
        if (!double.IsFinite(deger))
            return 0;

        return icerik switch
        {
            Film film when film.SureDakika is > 0 =>
                Math.Clamp(Math.Round(deger), 0, film.SureDakika.Value),
            Film =>
                0,
            Dizi dizi when dizi.ToplamBolum > 0 =>
                Math.Clamp(Math.Round(deger), 0, dizi.ToplamBolum),
            Dizi =>
                Math.Max(0, Math.Round(deger)),
            Oyun =>
                Math.Max(0, Math.Round(deger, 1)),
            _ =>
                Math.Max(0, deger)
        };
    }

    /// <summary>Film için +10 dk hesabı: süreyi aşmaz.</summary>
    public static int FilmOnDakikaArtir(int mevcutDakika, int sureDakika) =>
        Math.Min(Math.Max(0, mevcutDakika) + 10, Math.Max(0, sureDakika));

    /// <summary>Film için "Bitti" değeri: film süresine eşitler.</summary>
    public static int FilmBittiDegeri(int sureDakika) =>
        Math.Max(0, sureDakika);

    /// <summary>Dakikayı "= 1 sa 25 dk" gibi okunaklı süre metnine çevirir.</summary>
    public static string DakikaSaatMetni(int dakika)
    {
        int temiz = Math.Max(0, dakika);
        int saat = temiz / 60;
        int kalan = temiz % 60;

        if (saat == 0)
            return $"= {kalan} dk";
        if (kalan == 0)
            return $"= {saat} sa";
        return $"= {saat} sa {kalan} dk";
    }

    /// <summary>Dizi için +1 bölüm hesabı: toplam biliniyorsa üst sınırı aşmaz.</summary>
    public static int DiziBirArtir(int mevcutBolum, int toplamBolum)
    {
        int sonraki = Math.Max(0, mevcutBolum) + 1;
        return toplamBolum > 0 ? Math.Min(sonraki, toplamBolum) : sonraki;
    }

    /// <summary>Dizi için "Bitti" değeri: toplam biliniyorsa toplamı, bilinmiyorsa mevcut değeri döner.</summary>
    public static int DiziBittiDegeri(int mevcutBolum, int toplamBolum) =>
        toplamBolum > 0 ? toplamBolum : Math.Max(0, mevcutBolum);

    /// <summary>Oyun için +1 saat hesabı.</summary>
    public static double OyunBirArtir(double mevcutSaat) =>
        Math.Max(0, mevcutSaat) + 1.0;

    /// <summary>Oyun için "Bitti" değeri: hedef biliniyorsa hedefi, bilinmiyorsa mevcut değeri döner.</summary>
    public static double OyunBittiDegeri(double mevcutSaat, double hedefSaat) =>
        hedefSaat > 0 ? hedefSaat : Math.Max(0, mevcutSaat);

    /// <summary>
    /// Girilen değere göre canlı önizleme metnini üretir (asıl entity nesnesini değiştirmez).
    /// Örn: "Yeni ilerleme: %36 • Durum: İzleniyor"
    /// </summary>
    public static string OnizlemeMetniOlustur(Icerik icerik, double yeniDeger, bool? filmIzlendi = null)
    {
        double sinirli = DegeriSinirla(icerik, yeniDeger);
        int yuzde;
        IzlemeDurumu yeniDurum;

        if (icerik is Film film)
        {
            if (film.SureDakika is > 0)
            {
                int dak = (int)sinirli;
                bool bitti = filmIzlendi == true || dak >= film.SureDakika.Value;
                yuzde = bitti
                    ? 100
                    : (int)Math.Clamp(Math.Round(100.0 * dak / film.SureDakika.Value, MidpointRounding.AwayFromZero), 0, 99);

                yeniDurum = icerik.Durum == IzlemeDurumu.Birakildi
                    ? IzlemeDurumu.Birakildi
                    : bitti ? IzlemeDurumu.Tamamlandi : (dak > 0 ? IzlemeDurumu.DevamEdiyor : IzlemeDurumu.Izlenecek);
            }
            else
            {
                bool izlendi = filmIzlendi ?? (icerik.Durum == IzlemeDurumu.Tamamlandi);
                yuzde = izlendi ? 100 : 0;
                yeniDurum = icerik.Durum == IzlemeDurumu.Birakildi
                    ? IzlemeDurumu.Birakildi
                    : izlendi ? IzlemeDurumu.Tamamlandi : IzlemeDurumu.Izlenecek;
            }
        }
        else if (icerik is Dizi dizi)
        {
            int bolum = (int)sinirli;
            if (dizi.ToplamBolum > 0)
                yuzde = (int)Math.Clamp(Math.Round(100.0 * bolum / dizi.ToplamBolum, MidpointRounding.AwayFromZero), 0, 100);
            else
                yuzde = 0;

            yeniDurum = icerik.Durum == IzlemeDurumu.Birakildi
                ? IzlemeDurumu.Birakildi
                : yuzde >= 100 ? IzlemeDurumu.Tamamlandi : (bolum > 0 ? IzlemeDurumu.DevamEdiyor : IzlemeDurumu.Izlenecek);
        }
        else if (icerik is Oyun oyun)
        {
            double saat = sinirli;
            yuzde = oyun.HedefSaat > 0
                ? (int)Math.Clamp(Math.Round(Math.Min(100.0, 100.0 * saat / oyun.HedefSaat), MidpointRounding.AwayFromZero), 0, 100)
                : (icerik.Durum == IzlemeDurumu.Tamamlandi ? 100 : 0);

            yeniDurum = icerik.Durum == IzlemeDurumu.Birakildi
                ? IzlemeDurumu.Birakildi
                : yuzde >= 100 ? IzlemeDurumu.Tamamlandi : (saat > 0 ? IzlemeDurumu.DevamEdiyor : IzlemeDurumu.Izlenecek);
        }
        else
        {
            yuzde = 0;
            yeniDurum = icerik.Durum;
        }

        return $"Yeni ilerleme: %{yuzde} • Durum: {GorunumYardimcisi.DurumMetni(yeniDurum, icerik.Tip)}";
    }

    private void ArayuzuOlustur()
    {
        Text = $"İlerlemeyi Güncelle — {_icerik.Baslik}";
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        Padding = Padding.Empty;

        var ikon = GorunumYardimcisi.UygulamaIkonuGetir();
        if (ikon is not null)
            Icon = ikon;

        // İçerik paneli (Dock = Fill): satırlar AutoSize, esneyen boşluk yalnızca en altta.
        _icerikPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = DiyalogYerlesimYardimcisi.VarsayilanIcerikPadding,
            Margin = Padding.Empty
        };

        _icerikTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 0,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _icerikTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        // 0: İçerik başlığı (uzunsa "..." ile kısaltılır, tamamı ipucunda görünür)
        _lblBaslik = new LabelControl
        {
            Text = _icerik.Baslik,
            ToolTip = _icerik.Baslik,
            AutoEllipsis = true,
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Top,
            Height = 28,
            Margin = new Padding(0, 0, 0, 2)
        };
        _lblBaslik.Appearance.Font = new Font(_lblBaslik.Appearance.Font.FontFamily, 13f, FontStyle.Bold);
        _lblBaslik.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
        _lblBaslik.Appearance.TextOptions.WordWrap = WordWrap.NoWrap;
        SatirEkle(_lblBaslik);

        // 1: Mevcut durum özeti
        int mevcutYuzde = (int)Math.Clamp(Math.Round(_icerik.IlerlemeYuzdesiHesapla(), MidpointRounding.AwayFromZero), 0, 100);
        _lblMevcut = new LabelControl
        {
            Text = $"{GorunumYardimcisi.TipMetni(_icerik.Tip)} • {GorunumYardimcisi.DurumMetni(_icerik.Durum, _icerik.Tip)} • {_icerik.KaldigiYerOzeti()} (%{mevcutYuzde})",
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, 14)
        };
        SatirEkle(_lblMevcut);

        // 2: Tipe özel sayısal giriş satırı
        Control girisPanel = _icerik switch
        {
            Film film => FilmGirisPaneliOlustur(film),
            Dizi dizi => SayisalGirisPaneliOlustur(
                etiket: "Kaldığın bölüm",
                baslangic: dizi.IzlenenBolum,
                ondalik: false,
                min: 0,
                maks: dizi.ToplamBolum > 0 ? dizi.ToplamBolum : 100000,
                etkin: true,
                hedefMetni: dizi.ToplamBolum > 0 ? $"/ {dizi.ToplamBolum} bölüm" : "/ ? bölüm",
                artiMetni: "+1 Bölüm",
                artiTikla: () =>
                {
                    int mevcut = Convert.ToInt32(_spinDeger!.EditValue ?? 0);
                    _spinDeger.EditValue = (decimal)DiziBirArtir(mevcut, dizi.ToplamBolum);
                },
                bittiEtkin: dizi.ToplamBolum > 0,
                bittiTikla: () =>
                {
                    int mevcut = Convert.ToInt32(_spinDeger!.EditValue ?? 0);
                    _spinDeger.EditValue = (decimal)DiziBittiDegeri(mevcut, dizi.ToplamBolum);
                }),
            Oyun oyun => SayisalGirisPaneliOlustur(
                etiket: "Oynanan saat",
                baslangic: (decimal)oyun.OynananSaat,
                ondalik: true,
                min: 0,
                maks: 100000,
                etkin: true,
                hedefMetni: oyun.HedefSaat > 0 ? $"/ {oyun.HedefSaat:0.#} saat" : "/ ? saat",
                artiMetni: "+1 Saat",
                artiTikla: () =>
                {
                    double mevcut = Convert.ToDouble(_spinDeger!.EditValue ?? 0);
                    _spinDeger.EditValue = (decimal)OyunBirArtir(mevcut);
                },
                bittiEtkin: oyun.HedefSaat > 0,
                bittiTikla: () =>
                {
                    double mevcut = Convert.ToDouble(_spinDeger!.EditValue ?? 0);
                    _spinDeger.EditValue = (decimal)OyunBittiDegeri(mevcut, oyun.HedefSaat);
                }),
            _ => new Panel { Height = 0 }
        };
        SatirEkle(girisPanel);

        // 3: Yalnızca Film için ek bilgi + "Bu filmi izledim" onay kutusu (Dizi/Oyun'da yer kaplamaz).
        if (_icerik is Film fEk)
        {
            bool sureli = fEk.SureDakika is > 0;
            int sure = sureli ? fEk.SureDakika!.Value : 0;

            var ekPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, 2, 0, 4),
                Padding = Padding.Empty
            };
            ekPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ekPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ekPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _lblEkBilgi = new LabelControl
            {
                Text = sureli ? DakikaSaatMetni(fEk.IzlenenDakika) : FilmSuresizNotu,
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 0, 0, 6)
            };

            _chkFilmIzlendi = new CheckEdit
            {
                Text = "Bu filmi izledim (Tamamlandı)",
                Checked = fEk.Durum == IzlemeDurumu.Tamamlandi,
                AutoSize = true,
                Margin = new Padding(0, 2, 0, 0)
            };
            _chkFilmIzlendi.CheckedChanged += (_, _) =>
            {
                if (!_senkronizeEdiliyor && sureli && _spinDeger is not null)
                {
                    _senkronizeEdiliyor = true;
                    try { _spinDeger.EditValue = _chkFilmIzlendi.Checked ? (decimal)sure : 0m; }
                    finally { _senkronizeEdiliyor = false; }
                }
                OnizlemeyiGuncelle();
            };

            ekPanel.Controls.Add(_lblEkBilgi, 0, 0);
            ekPanel.Controls.Add(_chkFilmIzlendi, 0, 1);
            SatirEkle(ekPanel);
        }

        // 4: Canlı önizleme etiketi
        _lblOnizleme = new LabelControl
        {
            Text = string.Empty,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 10, 0, 12)
        };
        _lblOnizleme.Appearance.Font = new Font(_lblOnizleme.Appearance.Font.FontFamily, 10f, FontStyle.Bold);
        SatirEkle(_lblOnizleme);

        // 5: Not alanı (AutoSize + GrowAndShrink: kesilmez, gereksiz boşluk üretmez)
        var notTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 0, 4),
            Padding = Padding.Empty
        };
        notTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        notTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        notTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblNotEtiketi = new LabelControl
        {
            Text = "Not",
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 0, 0, 4)
        };

        _txtNot = new TextEdit
        {
            Dock = DockStyle.Top,
            MinimumSize = new Size(120, 32),
            Margin = Padding.Empty
        };
        _txtNot.Properties.MaxLength = 500;
        _txtNot.Properties.NullValuePrompt = "İsteğe bağlı kısa not...";
        _txtNot.Properties.NullValuePromptShowForEmptyValue = true;

        notTablo.Controls.Add(_lblNotEtiketi, 0, 0);
        notTablo.Controls.Add(_txtNot, 0, 1);
        SatirEkle(notTablo);

        // En altta boş esneyen yer tutucu satır (ortada büyük boşluk oluşmasını ve
        // varsayılan 100px Panel tercih yüksekliğini engeller).
        _icerikTablo.RowCount++;
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _icerikPanel.Controls.Add(_icerikTablo);

        // Sabit alt buton paneli (Dock = Bottom): pencere ne kadar küçülse de HER ZAMAN görünür.
        _btnIptal = new SimpleButton
        {
            Text = "İptal",
            AutoSize = true,
            MinimumSize = new Size(100, 36),
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(10, 0, 0, 0),
            DialogResult = DialogResult.Cancel
        };

        _btnKaydet = new SimpleButton
        {
            Text = "Kaydet",
            AutoSize = true,
            MinimumSize = new Size(118, 36),
            Padding = new Padding(14, 0, 14, 0),
            Margin = Padding.Empty
        };
        _btnKaydet.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonOnay);
        _btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnKaydet.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        _btnKaydet.ImageOptions.ImageToTextIndent = 6;
        _btnKaydet.Click += BtnKaydet_Click;

        (_altPanel, _altAyirici, _butonAkis) = DiyalogYerlesimYardimcisi.AltButonPaneliOlustur(
            DiyalogYerlesimYardimcisi.VarsayilanAltPanelPadding,
            _btnIptal,
            _btnKaydet);

        // WinForms Dock Z-sırası: önce Fill eklenir, sonra Bottom; böylece Bottom ilk yerleşir.
        Controls.Add(_icerikPanel);
        Controls.Add(_altPanel);

        AcceptButton = _btnKaydet;
        CancelButton = _btnIptal;
        BoyutlariHesaplaVeUygula();
    }

    private void SatirEkle(Control kontrol)
    {
        int satir = _icerikTablo.RowCount++;
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _icerikTablo.Controls.Add(kontrol, 0, satir);
    }

    private void BoyutlariHesaplaVeUygula()
    {
        DiyalogYerlesimYardimcisi.BoyutlariUygula(
            this,
            _icerikTablo,
            _icerikPanel,
            _altPanel,
            _butonAkis,
            minIcerikGenislik: 500);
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

    private Control FilmGirisPaneliOlustur(Film film)
    {
        bool sureli = film.SureDakika is > 0;
        int sure = sureli ? film.SureDakika!.Value : 0;

        return SayisalGirisPaneliOlustur(
            etiket: "Kaldığın dakika",
            baslangic: sureli ? film.IzlenenDakika : 0,
            ondalik: false,
            min: 0,
            maks: sureli ? sure : 0,
            etkin: sureli,
            hedefMetni: sureli ? $"/ {sure} dk" : "/ ? dk",
            artiMetni: "+10 dk",
            artiTikla: () =>
            {
                int mevcut = Convert.ToInt32(_spinDeger!.EditValue ?? 0);
                _spinDeger.EditValue = (decimal)FilmOnDakikaArtir(mevcut, sure);
            },
            bittiEtkin: sureli,
            bittiTikla: () => _spinDeger!.EditValue = (decimal)FilmBittiDegeri(sure));
    }

    private Control SayisalGirisPaneliOlustur(
        string etiket,
        decimal baslangic,
        bool ondalik,
        decimal min,
        decimal maks,
        bool etkin,
        string hedefMetni,
        string artiMetni,
        Action artiTikla,
        bool bittiEtkin,
        Action bittiTikla)
    {
        var kapsayici = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0, 0, 0, 4),
            Padding = Padding.Empty
        };
        kapsayici.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kapsayici.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        kapsayici.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblGirisEtiketi = new LabelControl
        {
            Text = etiket,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 0, 0, 6)
        };
        _lblGirisEtiketi.Appearance.Font = new Font(_lblGirisEtiketi.Appearance.Font, FontStyle.Bold);

        var akis = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        _spinDeger = new SpinEdit
        {
            Enabled = etkin,
            Size = new Size(118, 34),
            Margin = new Padding(0, 2, 10, 4)
        };
        // Önemli: Önce Min/Max/AllowNullInput ayarlanır, sonra sınırlandırılmış EditValue atanır.
        _spinDeger.Properties.IsFloatValue = ondalik;
        _spinDeger.Properties.MinValue = min;
        _spinDeger.Properties.MaxValue = maks;
        _spinDeger.Properties.AllowNullInput = DefaultBoolean.False;
        _spinDeger.Properties.Increment = ondalik ? 0.5m : 1m;
        if (ondalik)
            _spinDeger.Properties.EditMask = "f1";

        double sinirliBaslangic = DegeriSinirla(_icerik, (double)baslangic);
        _spinDeger.EditValue = (decimal)sinirliBaslangic;
        _spinDeger.EditValueChanging += SpinDeger_EditValueChanging;
        _spinDeger.EditValueChanged += SpinDeger_EditValueChanged;

        _lblHedef = new LabelControl
        {
            Text = hedefMetni,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Margin = new Padding(0, 9, 16, 4)
        };

        _btnArti = new SimpleButton
        {
            Text = artiMetni,
            AutoSize = true,
            MinimumSize = new Size(106, 36),
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 0, 8, 4),
            Enabled = etkin,
            AllowFocus = false
        };
        _btnArti.Click += (_, _) => artiTikla();

        _btnBitti = new SimpleButton
        {
            Text = "Bitti",
            AutoSize = true,
            MinimumSize = new Size(84, 36),
            Padding = new Padding(10, 0, 10, 0),
            Margin = new Padding(0, 0, 0, 4),
            Enabled = bittiEtkin,
            AllowFocus = false
        };
        _btnBitti.Click += (_, _) => bittiTikla();

        akis.Controls.Add(_spinDeger);
        akis.Controls.Add(_lblHedef);
        akis.Controls.Add(_btnArti);
        akis.Controls.Add(_btnBitti);

        kapsayici.Controls.Add(_lblGirisEtiketi, 0, 0);
        kapsayici.Controls.Add(akis, 0, 1);
        return kapsayici;
    }

    private void SpinDeger_EditValueChanging(object? sender, ChangingEventArgs e)
    {
        if (e.NewValue is null)
        {
            e.NewValue = 0m;
            return;
        }

        if (!decimal.TryParse(e.NewValue.ToString(), out decimal hamDeger))
        {
            e.Cancel = true;
            return;
        }

        // Yazım anında üst/alt sınırı uygula: ekranda "12 / 8 bölüm" gibi tutarsızlık oluşamaz.
        decimal sinirli = (decimal)DegeriSinirla(_icerik, (double)hamDeger);
        if (sinirli != hamDeger)
            e.NewValue = sinirli;
    }

    private void SpinDeger_EditValueChanged(object? sender, EventArgs e)
    {
        if (_spinDeger is not null)
        {
            double mevcut = Convert.ToDouble(_spinDeger.EditValue ?? 0);
            double sinirli = DegeriSinirla(_icerik, mevcut);
            if (Math.Abs(sinirli - mevcut) > 0.0001)
            {
                _spinDeger.EditValue = (decimal)sinirli;
                return;
            }

            if (_icerik is Film { SureDakika: > 0 } film)
            {
                int dakika = (int)sinirli;
                if (_lblEkBilgi is not null)
                    _lblEkBilgi.Text = DakikaSaatMetni(dakika);

                if (!_senkronizeEdiliyor && _chkFilmIzlendi is not null)
                {
                    _senkronizeEdiliyor = true;
                    try { _chkFilmIzlendi.Checked = dakika >= film.SureDakika.Value; }
                    finally { _senkronizeEdiliyor = false; }
                }
            }
        }

        OnizlemeyiGuncelle();
    }

    private void OnizlemeyiGuncelle()
    {
        double deger = _spinDeger is null ? 0 : DegeriSinirla(_icerik, Convert.ToDouble(_spinDeger.EditValue ?? 0));
        bool? filmIzlendi = _chkFilmIzlendi?.Checked;
        _lblOnizleme.Text = OnizlemeMetniOlustur(_icerik, deger, filmIzlendi);
    }

    private void TemaUygula(TemaRenkleri palet)
    {
        BackColor = palet.ArkaPlan;
        _icerikPanel.BackColor = palet.ArkaPlan;
        DiyalogYerlesimYardimcisi.AltPanelTemaUygula(_altPanel, _altAyirici, palet);
        _lblBaslik.Appearance.ForeColor = palet.AnaYazi;
        _lblMevcut.Appearance.ForeColor = palet.IkincilYazi;
        _lblOnizleme.Appearance.ForeColor = palet.Vurgu;
        _lblNotEtiketi.Appearance.ForeColor = palet.AnaYazi;

        if (_lblGirisEtiketi is not null)
            _lblGirisEtiketi.Appearance.ForeColor = palet.AnaYazi;
        if (_lblHedef is not null)
            _lblHedef.Appearance.ForeColor = palet.AnaYazi;
        if (_lblEkBilgi is not null)
            _lblEkBilgi.Appearance.ForeColor = palet.IkincilYazi;
        if (_chkFilmIzlendi is not null)
        {
            _chkFilmIzlendi.Properties.Appearance.ForeColor = palet.AnaYazi;
            _chkFilmIzlendi.Properties.Appearance.Options.UseForeColor = true;
        }

        bool ozelButon = palet.Tema != TemaSecimi.Orijinal;
        _btnKaydet.Appearance.BackColor = palet.Vurgu;
        _btnKaydet.Appearance.ForeColor = palet.VurguUzeriYazi;
        _btnKaydet.Appearance.Options.UseBackColor = true;
        _btnKaydet.Appearance.Options.UseForeColor = true;
        _btnKaydet.ButtonStyle = ozelButon ? BorderStyles.Simple : BorderStyles.Default;

        foreach (var btn in new[] { _btnIptal, _btnArti, _btnBitti })
        {
            if (btn is null) continue;
            btn.Appearance.ForeColor = palet.AnaYazi;
            btn.Appearance.BackColor = palet.KartYuzeyi;
            btn.Appearance.BorderColor = palet.KenarRengi;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseBackColor = ozelButon;
            btn.Appearance.Options.UseBorderColor = ozelButon;
            btn.ButtonStyle = ozelButon ? BorderStyles.Simple : BorderStyles.Default;
        }
    }

    private async void BtnKaydet_Click(object? sender, EventArgs e)
    {
        await KaydetAsync();
    }

    /// <summary>Girilen ilerleme değerini tek sınır kuralından geçirip servis üzerinden kaydeder.</summary>
    public async Task<bool> KaydetAsync()
    {
        _btnKaydet.Enabled = false;
        try
        {
            string? not = string.IsNullOrWhiteSpace(_txtNot.Text) ? null : _txtNot.Text.Trim();

            if (_icerik is Film film && film.SureDakika is null or <= 0)
            {
                await _icerikServisi.TamamlanmaDurumuGuncelleAsync(film.Id, _chkFilmIzlendi!.Checked, not);
            }
            else
            {
                double sinirli = DegeriSinirla(_icerik, Convert.ToDouble(_spinDeger!.EditValue ?? 0));
                await _icerikServisi.IlerlemeGuncelleAsync(_icerik.Id, sinirli, not);
            }

            DialogResult = DialogResult.OK;
            Close();
            return true;
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
            return false;
        }
        catch (DogrulamaHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
            return false;
        }
        finally
        {
            _btnKaydet.Enabled = true;
        }
    }
}

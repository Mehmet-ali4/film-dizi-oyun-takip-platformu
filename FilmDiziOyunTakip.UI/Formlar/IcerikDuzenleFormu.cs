using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.Entities.Varliklar;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Yeni içerik ekleme ve mevcut içeriği düzenleme formu.
/// Seçilen tipe (Film/Dizi/Oyun) göre ilgili alanları dinamik olarak gösterir/gizler.
/// Doğrudan veritabanına erişmez; tüm işlemleri IIcerikServisi ve IIncelemeServisi ile yapar.
/// </summary>
public sealed class IcerikDuzenleFormu : XtraForm
{
    private readonly IIcerikServisi _icerikServisi;
    private readonly IIncelemeServisi _incelemeServisi;
    private readonly int? _duzenlenecekIcerikId;

    private Icerik? _duzenlenenIcerik;
    private List<Inceleme> _mevcutIncelemeler = [];
    private bool _yuklendi;

    private LayoutControl _layout = null!;
    private TextEdit _txtBaslik = null!;
    private ImageComboBoxEdit _cmbTip = null!;
    private TextEdit _txtYil = null!;
    private ImageComboBoxEdit _cmbDurum = null!;

    // Tipe özel alanlar
    private SpinEdit _spinSureDakika = null!;
    private LayoutControlItem _itemSure = null!;

    private SpinEdit _spinSezonSayisi = null!;
    private SpinEdit _spinToplamBolum = null!;
    private SpinEdit _spinIzlenenBolum = null!;
    private LayoutControlItem _itemSezon = null!;
    private LayoutControlItem _itemToplamBolum = null!;
    private LayoutControlItem _itemIzlenenBolum = null!;

    private SpinEdit _spinHedefSaat = null!;
    private SpinEdit _spinOynananSaat = null!;
    private LayoutControlItem _itemHedefSaat = null!;
    private LayoutControlItem _itemOynananSaat = null!;

    private CheckedComboBoxEdit _cmbTurler = null!;
    private CheckedComboBoxEdit _cmbPlatformlar = null!;
    private RatingControl _ratingPuan = null!;
    private MemoEdit _memoOzet = null!;
    private ButtonEdit _txtPoster = null!;
    private SimpleButton _btnKaydet = null!;
    private SimpleButton _btnIptal = null!;
    private Panel _altPanel = null!;
    private Panel _altAyirici = null!;
    private FlowLayoutPanel _butonAkis = null!;

    public IcerikDuzenleFormu(
        IIcerikServisi icerikServisi,
        IIncelemeServisi incelemeServisi,
        int? duzenlenecekIcerikId = null)
    {
        _icerikServisi = icerikServisi ?? throw new ArgumentNullException(nameof(icerikServisi));
        _incelemeServisi = incelemeServisi ?? throw new ArgumentNullException(nameof(incelemeServisi));
        _duzenlenecekIcerikId = duzenlenecekIcerikId;

        ArayuzuOlustur();
        Shown += IcerikDuzenleFormu_Shown;
    }

    /// <summary>Kaydetme başarılı olduktan sonra oluşturulan/güncellenen içeriğin kimliği.</summary>
    public int? KaydedilenIcerikId { get; private set; }

    private void ArayuzuOlustur()
    {
        Text = _duzenlenecekIcerikId is null ? "Yeni İçerik Ekle" : "İçerik Düzenle";
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        Padding = System.Windows.Forms.Padding.Empty;

        var ikon = GorunumYardimcisi.UygulamaIkonuGetir();
        if (ikon is not null)
            Icon = ikon;

        _layout = new LayoutControl { Dock = DockStyle.Fill };
        var root = _layout.Root;
        root.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(12);

        _layout.BeginUpdate();
        try
        {
            // 1. Başlık
            _txtBaslik = new TextEdit();
            _txtBaslik.Properties.MaxLength = 200;
            root.AddItem("Başlık", _txtBaslik);

            // 2. Tip
            _cmbTip = new ImageComboBoxEdit();
            _cmbTip.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbTip.Properties.Items.Add(new ImageComboBoxItem(GorunumYardimcisi.TipMetni(IcerikTipi.Film), IcerikTipi.Film));
            _cmbTip.Properties.Items.Add(new ImageComboBoxItem(GorunumYardimcisi.TipMetni(IcerikTipi.Dizi), IcerikTipi.Dizi));
            _cmbTip.Properties.Items.Add(new ImageComboBoxItem(GorunumYardimcisi.TipMetni(IcerikTipi.Oyun), IcerikTipi.Oyun));
            _cmbTip.EditValue = IcerikTipi.Film;
            _cmbTip.SelectedIndexChanged += (_, _) => TipAlanlariniGuncelle();
            root.AddItem("Tip", _cmbTip);

            // 3. Yayın Yılı
            _txtYil = new TextEdit();
            _txtYil.Properties.MaxLength = 4;
            _txtYil.Properties.NullValuePrompt = "Örn: 2024 (isteğe bağlı)";
            root.AddItem("Yayın Yılı", _txtYil);

            // 4. Durum (etiketler seçilen içerik tipine göre güncellenir)
            _cmbDurum = new ImageComboBoxEdit();
            _cmbDurum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            DurumSecenekleriniGuncelle(IcerikTipi.Film, IzlemeDurumu.Izlenecek);
            root.AddItem("Durum", _cmbDurum);

            // 5. Tipe özel alanlar: Film
            _spinSureDakika = TamSayiSpinOlustur(0, 2000);
            _itemSure = root.AddItem("Süre (dk)", _spinSureDakika);

            // 5. Tipe özel alanlar: Dizi
            _spinSezonSayisi = TamSayiSpinOlustur(0, 200);
            _itemSezon = root.AddItem("Sezon Sayısı", _spinSezonSayisi);

            _spinToplamBolum = TamSayiSpinOlustur(0, 10000);
            _itemToplamBolum = root.AddItem("Toplam Bölüm", _spinToplamBolum);

            _spinIzlenenBolum = TamSayiSpinOlustur(0, 10000);
            _itemIzlenenBolum = root.AddItem("İzlenen Bölüm", _spinIzlenenBolum);

            // 5. Tipe özel alanlar: Oyun
            _spinHedefSaat = OndalikSpinOlustur(0, 20000, 1m);
            _itemHedefSaat = root.AddItem("Hedef Saat", _spinHedefSaat);

            _spinOynananSaat = OndalikSpinOlustur(0, 20000, 0.5m);
            _itemOynananSaat = root.AddItem("Oynanan Saat", _spinOynananSaat);

            // 6. Türler
            _cmbTurler = new CheckedComboBoxEdit();
            _cmbTurler.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbTurler.Properties.SelectAllItemVisible = false;
            root.AddItem("Türler", _cmbTurler);

            // 7. Platformlar
            _cmbPlatformlar = new CheckedComboBoxEdit();
            _cmbPlatformlar.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbPlatformlar.Properties.SelectAllItemVisible = false;
            root.AddItem("Platformlar", _cmbPlatformlar);

            // 8. Puan (10 yıldız, tam yıldız seçimi = 1..10 Inceleme.Puan ile birebir; 0 = puansız)
            var puanGrubu = root.AddGroup();
            puanGrubu.GroupBordersVisible = false;
            puanGrubu.LayoutMode = LayoutMode.Table;
            puanGrubu.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
            puanGrubu.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition(puanGrubu, 100, SizeType.Percent));
            puanGrubu.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition(puanGrubu, 104, SizeType.Absolute));
            puanGrubu.OptionsTableLayoutGroup.RowDefinitions.Clear();
            puanGrubu.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition(puanGrubu, 0, SizeType.AutoSize));

            _ratingPuan = new RatingControl();
            _ratingPuan.Properties.ItemCount = 10;
            _ratingPuan.Properties.FirstItemValue = 1m;
            _ratingPuan.Properties.FillPrecision = RatingItemFillPrecision.Full;
            _ratingPuan.Rating = 0m;
            var itemPuan = puanGrubu.AddItem("Puan (1-10)", _ratingPuan);
            itemPuan.OptionsTableLayoutItem.RowIndex = 0;
            itemPuan.OptionsTableLayoutItem.ColumnIndex = 0;

            var btnPuanSifirla = new SimpleButton { Text = "Sıfırla" };
            btnPuanSifirla.Click += (_, _) => _ratingPuan.Rating = 0m;
            var itemSifirla = puanGrubu.AddItem(string.Empty, btnPuanSifirla);
            itemSifirla.TextVisible = false;
            itemSifirla.OptionsTableLayoutItem.RowIndex = 0;
            itemSifirla.OptionsTableLayoutItem.ColumnIndex = 1;

            // 9. Özet
            _memoOzet = new MemoEdit();
            _memoOzet.Properties.MaxLength = 2000;
            var itemOzet = root.AddItem("Özet", _memoOzet);
            itemOzet.SizeConstraintsType = SizeConstraintsType.Custom;
            itemOzet.MinSize = new Size(0, 90);
            itemOzet.MaxSize = new Size(0, 160);

            // 10. Poster yolu / URL
            _txtPoster = new ButtonEdit();
            _txtPoster.Properties.MaxLength = 500;
            _txtPoster.Properties.NullValuePrompt = "Dosya yolu veya görsel URL'si...";
            _txtPoster.ButtonClick += TxtPoster_ButtonClick;
            root.AddItem("Poster Yolu / URL", _txtPoster);

            // 11. Sabit alt buton paneli (LayoutControl dışında: kaydırmanın altında kalmaz)
            _btnIptal = new SimpleButton
            {
                Text = "İptal",
                AutoSize = true,
                MinimumSize = new Size(100, 36),
                Padding = new System.Windows.Forms.Padding(12, 0, 12, 0),
                Margin = new System.Windows.Forms.Padding(10, 0, 0, 0),
                DialogResult = DialogResult.Cancel
            };

            _btnKaydet = new SimpleButton
            {
                Text = "Kaydet",
                AutoSize = true,
                MinimumSize = new Size(118, 36),
                Padding = new System.Windows.Forms.Padding(14, 0, 14, 0),
                Margin = System.Windows.Forms.Padding.Empty
            };
            _btnKaydet.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonOnay);
            _btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
            _btnKaydet.ImageOptions.ImageToTextAlignment = DevExpress.XtraEditors.ImageAlignToText.LeftCenter;
            _btnKaydet.ImageOptions.ImageToTextIndent = 6;
            _btnKaydet.Click += BtnKaydet_Click;

            (_altPanel, _altAyirici, _butonAkis) = DiyalogYerlesimYardimcisi.AltButonPaneliOlustur(
                DiyalogYerlesimYardimcisi.VarsayilanAltPanelPadding,
                _btnIptal,
                _btnKaydet);
            DiyalogYerlesimYardimcisi.AltPanelTemaUygula(_altPanel, _altAyirici, TemaYoneticisi.AktifPalet);

            // WinForms Dock Z-sırası: önce Fill (_layout), sonra Bottom (_altPanel).
            Controls.Add(_layout);
            Controls.Add(_altPanel);

            AcceptButton = _btnKaydet;
            CancelButton = _btnIptal;

            TipAlanlariniGuncelle();
        }
        finally
        {
            _layout.EndUpdate();
        }

        BoyutlariHesaplaVeUygula();
    }

    private void BoyutlariHesaplaVeUygula()
    {
        DiyalogYerlesimYardimcisi.EsnekDiyalogBoyutlariUygula(
            this,
            _altPanel,
            _butonAkis,
            minIcerikGenislik: 500,
            minIcerikYukseklik: 440,
            hedefBoyut: new Size(640, 720));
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

    private async void IcerikDuzenleFormu_Shown(object? sender, EventArgs e)
    {
        await VerileriYukleAsync();
    }

    /// <summary>Tür/platform listelerini ve düzenleme modunda mevcut içeriği yükler.</summary>
    public async Task VerileriYukleAsync()
    {
        if (_yuklendi)
            return;

        _btnKaydet.Enabled = false;
        try
        {
            var turler = await _icerikServisi.TurleriListeleAsync();
            _cmbTurler.Properties.Items.Clear();
            foreach (var tur in turler)
                _cmbTurler.Properties.Items.Add(new CheckedListBoxItem(tur.Id, tur.Ad, CheckState.Unchecked));

            var platformlar = await _icerikServisi.PlatformlariListeleAsync();
            _cmbPlatformlar.Properties.Items.Clear();
            foreach (var platform in platformlar)
                _cmbPlatformlar.Properties.Items.Add(new CheckedListBoxItem(platform.Id, platform.Ad, CheckState.Unchecked));

            if (_duzenlenecekIcerikId is int icerikId)
            {
                _duzenlenenIcerik = await _icerikServisi.GetirAsync(icerikId);
                _mevcutIncelemeler = await _incelemeServisi.IcerigeGoreListeleAsync(icerikId);
                FormuDoldur(_duzenlenenIcerik);
            }

            _yuklendi = true;
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
            Close();
        }
        finally
        {
            _btnKaydet.Enabled = true;
        }
    }

    private void FormuDoldur(Icerik icerik)
    {
        _txtBaslik.Text = icerik.Baslik;
        _cmbTip.EditValue = icerik.Tip;
        _cmbTip.Properties.ReadOnly = true; // Düzenlemede içerik tipi değiştirilemez (TPH).
        _txtYil.Text = icerik.YayinYili?.ToString() ?? string.Empty;
        DurumSecenekleriniGuncelle(icerik.Tip, icerik.Durum);
        _memoOzet.Text = icerik.Aciklama ?? string.Empty;
        _txtPoster.Text = icerik.PosterYolu ?? string.Empty;

        switch (icerik)
        {
            case Film film:
                _spinSureDakika.EditValue = (decimal)(film.SureDakika ?? 0);
                break;
            case Dizi dizi:
                _spinSezonSayisi.EditValue = (decimal)(dizi.SezonSayisi ?? 0);
                _spinToplamBolum.EditValue = (decimal)dizi.ToplamBolum;
                _spinIzlenenBolum.EditValue = (decimal)dizi.IzlenenBolum;
                break;
            case Oyun oyun:
                _spinHedefSaat.EditValue = (decimal)oyun.HedefSaat;
                _spinOynananSaat.EditValue = (decimal)oyun.OynananSaat;
                break;
        }

        TipAlanlariniGuncelle();

        var seciliTurIdleri = icerik.IcerikTurler.Select(it => it.TurId).ToHashSet();
        foreach (CheckedListBoxItem item in _cmbTurler.Properties.Items)
            item.CheckState = seciliTurIdleri.Contains((int)item.Value) ? CheckState.Checked : CheckState.Unchecked;
        _cmbTurler.RefreshEditValue();

        var seciliPlatformIdleri = icerik.IcerikPlatformlar.Select(ip => ip.PlatformId).ToHashSet();
        foreach (CheckedListBoxItem item in _cmbPlatformlar.Properties.Items)
            item.CheckState = seciliPlatformIdleri.Contains((int)item.Value) ? CheckState.Checked : CheckState.Unchecked;
        _cmbPlatformlar.RefreshEditValue();

        // Son inceleme varsa puanını göster.
        var sonInceleme = _mevcutIncelemeler.FirstOrDefault();
        _ratingPuan.Rating = sonInceleme is null ? 0m : sonInceleme.Puan;
    }

    private void TipAlanlariniGuncelle()
    {
        var tip = SeciliTip();
        bool filmMi = tip == IcerikTipi.Film;
        bool diziMi = tip == IcerikTipi.Dizi;
        bool oyunMi = tip == IcerikTipi.Oyun;

        _layout.BeginUpdate();
        try
        {
            _itemSure.Visibility = filmMi ? LayoutVisibility.Always : LayoutVisibility.Never;

            _itemSezon.Visibility = diziMi ? LayoutVisibility.Always : LayoutVisibility.Never;
            _itemToplamBolum.Visibility = diziMi ? LayoutVisibility.Always : LayoutVisibility.Never;
            _itemIzlenenBolum.Visibility = diziMi ? LayoutVisibility.Always : LayoutVisibility.Never;

            _itemHedefSaat.Visibility = oyunMi ? LayoutVisibility.Always : LayoutVisibility.Never;
            _itemOynananSaat.Visibility = oyunMi ? LayoutVisibility.Always : LayoutVisibility.Never;

            var seciliDurum = _cmbDurum.EditValue is IzlemeDurumu d ? d : IzlemeDurumu.Izlenecek;
            DurumSecenekleriniGuncelle(tip, seciliDurum);
        }
        finally
        {
            _layout.EndUpdate();
        }
    }

    private void DurumSecenekleriniGuncelle(IcerikTipi tip, IzlemeDurumu seciliDurum)
    {
        _cmbDurum.Properties.Items.Clear();
        foreach (var durum in Enum.GetValues<IzlemeDurumu>())
            _cmbDurum.Properties.Items.Add(new ImageComboBoxItem(GorunumYardimcisi.DurumMetni(durum, tip), durum));

        _cmbDurum.EditValue = seciliDurum;
    }

    private async void BtnKaydet_Click(object? sender, EventArgs e)
    {
        await KaydetAsync();
    }

    /// <summary>Form alanlarını doğrulayıp servisler üzerinden kaydeder.</summary>
    public async Task<bool> KaydetAsync()
    {
        _btnKaydet.Enabled = false;
        try
        {
            // Yıl sayısal kontrolü (aralık doğrulamasını Icerik.YayinYili yapar).
            int? yayinYili = null;
            if (!string.IsNullOrWhiteSpace(_txtYil.Text))
            {
                if (!int.TryParse(_txtYil.Text.Trim(), out int yilSayi))
                {
                    GorunumYardimcisi.HataGoster(this, "Yayın yılı geçerli bir sayı olmalıdır.");
                    return false;
                }
                yayinYili = yilSayi;
            }

            string baslik = _txtBaslik.Text;
            var durum = _cmbDurum.EditValue is IzlemeDurumu d ? d : IzlemeDurumu.Izlenecek;
            string? aciklama = string.IsNullOrWhiteSpace(_memoOzet.Text) ? null : _memoOzet.Text.Trim();
            string? posterYolu = string.IsNullOrWhiteSpace(_txtPoster.Text) ? null : _txtPoster.Text.Trim();
            int secilenPuan = (int)Math.Round(_ratingPuan.Rating);
            var seciliTurIdleri = SeciliIdleriAl(_cmbTurler);
            var seciliPlatformIdleri = SeciliIdleriAl(_cmbPlatformlar);

            int icerikId;
            if (_duzenlenenIcerik is null)
            {
                var yeni = YeniIcerikOlustur(baslik, SeciliTip());
                yeni.YayinYili = yayinYili;
                yeni.Durum = durum;
                yeni.Aciklama = aciklama;
                yeni.PosterYolu = posterYolu;

                var eklenen = await _icerikServisi.EkleAsync(yeni);
                icerikId = eklenen.Id;

                foreach (int turId in seciliTurIdleri)
                    await _icerikServisi.TurAtaAsync(icerikId, turId);

                foreach (int platformId in seciliPlatformIdleri)
                    await _icerikServisi.PlatformAtaAsync(icerikId, platformId);

                if (secilenPuan > 0)
                    await _incelemeServisi.EkleAsync(icerikId, secilenPuan, null);
            }
            else
            {
                icerikId = _duzenlenenIcerik.Id;
                await MevcutIcerigiGuncelleAsync(
                    _duzenlenenIcerik,
                    baslik,
                    yayinYili,
                    durum,
                    aciklama,
                    posterYolu,
                    seciliTurIdleri,
                    seciliPlatformIdleri,
                    secilenPuan);
            }

            KaydedilenIcerikId = icerikId;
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

    private Icerik YeniIcerikOlustur(string baslik, IcerikTipi tip)
    {
        switch (tip)
        {
            case IcerikTipi.Film:
                int sure = Convert.ToInt32(_spinSureDakika.EditValue ?? 0);
                return new Film(baslik) { SureDakika = sure > 0 ? sure : null };

            case IcerikTipi.Dizi:
                int sezon = Convert.ToInt32(_spinSezonSayisi.EditValue ?? 0);
                int toplamBolum = Convert.ToInt32(_spinToplamBolum.EditValue ?? 0);
                int izlenenBolum = Convert.ToInt32(_spinIzlenenBolum.EditValue ?? 0);
                return new Dizi(baslik, toplamBolum)
                {
                    SezonSayisi = sezon > 0 ? sezon : null,
                    IzlenenBolum = izlenenBolum
                };

            case IcerikTipi.Oyun:
                double hedefSaat = Convert.ToDouble(_spinHedefSaat.EditValue ?? 0);
                double oynananSaat = Convert.ToDouble(_spinOynananSaat.EditValue ?? 0);
                return new Oyun(baslik)
                {
                    HedefSaat = hedefSaat,
                    OynananSaat = oynananSaat
                };

            default:
                throw new DogrulamaHatasi("Geçersiz içerik tipi.");
        }
    }

    private async Task MevcutIcerigiGuncelleAsync(
        Icerik mevcut,
        string baslik,
        int? yayinYili,
        IzlemeDurumu durum,
        string? aciklama,
        string? posterYolu,
        HashSet<int> seciliTurIdleri,
        HashSet<int> seciliPlatformIdleri,
        int secilenPuan)
    {
        // Hata olursa bellekteki nesneyi bozmamak için eski değerleri yedekle.
        string eskiBaslik = mevcut.Baslik;
        int? eskiYil = mevcut.YayinYili;
        IzlemeDurumu eskiDurum = mevcut.Durum;
        string? eskiAciklama = mevcut.Aciklama;
        string? eskiPoster = mevcut.PosterYolu;
        int? eskiSure = (mevcut as Film)?.SureDakika;
        int eskiIzlenenDakika = (mevcut as Film)?.IzlenenDakika ?? 0;
        int? eskiSezon = (mevcut as Dizi)?.SezonSayisi;
        int eskiToplam = (mevcut as Dizi)?.ToplamBolum ?? 0;
        int eskiIzlenen = (mevcut as Dizi)?.IzlenenBolum ?? 0;
        double eskiHedef = (mevcut as Oyun)?.HedefSaat ?? 0;
        double eskiOynanan = (mevcut as Oyun)?.OynananSaat ?? 0;

        try
        {
            mevcut.Baslik = baslik;
            mevcut.YayinYili = yayinYili;
            mevcut.Aciklama = aciklama;
            mevcut.PosterYolu = posterYolu;

            // Önemli: Film süresi Durum'dan önce atanır; aksi halde Durum=Tamamlandi
            // önce çalışıp IzlenenDakika'yı eski süreye çeker ve yeni küçük sürede yanlış hata verir.
            if (mevcut is Film film)
            {
                int sure = Convert.ToInt32(_spinSureDakika.EditValue ?? 0);
                film.SureDakika = sure > 0 ? sure : null;
            }
            else if (mevcut is Dizi dizi)
            {
                int sezon = Convert.ToInt32(_spinSezonSayisi.EditValue ?? 0);
                int yeniToplam = Convert.ToInt32(_spinToplamBolum.EditValue ?? 0);
                int yeniIzlenen = Convert.ToInt32(_spinIzlenenBolum.EditValue ?? 0);

                dizi.SezonSayisi = sezon > 0 ? sezon : null;

                // Ara durum doğrulama hatasını önlemek için atama sırasını yöne göre seç.
                if (yeniToplam >= dizi.ToplamBolum)
                {
                    dizi.ToplamBolum = yeniToplam;
                    dizi.IzlenenBolum = yeniIzlenen;
                }
                else
                {
                    dizi.IzlenenBolum = yeniIzlenen;
                    dizi.ToplamBolum = yeniToplam;
                }
            }
            else if (mevcut is Oyun oyun)
            {
                oyun.HedefSaat = Convert.ToDouble(_spinHedefSaat.EditValue ?? 0);
                oyun.OynananSaat = Convert.ToDouble(_spinOynananSaat.EditValue ?? 0);
            }

            mevcut.Durum = durum;
            await _icerikServisi.GuncelleAsync(mevcut);
        }
        catch
        {
            mevcut.Baslik = eskiBaslik;
            mevcut.YayinYili = eskiYil;
            mevcut.Durum = eskiDurum;
            mevcut.Aciklama = eskiAciklama;
            mevcut.PosterYolu = eskiPoster;

            if (mevcut is Film f)
            {
                if (eskiSure is > 0 && eskiSure >= f.IzlenenDakika) { f.SureDakika = eskiSure; f.IzlenenDakika = eskiIzlenenDakika; }
                else { f.IzlenenDakika = eskiIzlenenDakika; f.SureDakika = eskiSure; }
            }
            if (mevcut is Dizi d)
            {
                d.SezonSayisi = eskiSezon;
                if (eskiToplam >= d.ToplamBolum) { d.ToplamBolum = eskiToplam; d.IzlenenBolum = eskiIzlenen; }
                else { d.IzlenenBolum = eskiIzlenen; d.ToplamBolum = eskiToplam; }
            }
            if (mevcut is Oyun o) { o.HedefSaat = eskiHedef; o.OynananSaat = eskiOynanan; }

            throw;
        }

        // Tür farkları
        var mevcutTurIdleri = mevcut.IcerikTurler.Select(it => it.TurId).ToHashSet();
        foreach (int turId in seciliTurIdleri.Except(mevcutTurIdleri))
            await _icerikServisi.TurAtaAsync(mevcut.Id, turId);
        foreach (int turId in mevcutTurIdleri.Except(seciliTurIdleri))
            await _icerikServisi.TurKaldirAsync(mevcut.Id, turId);

        // Platform farkları: zaten ekli olana dokunulmaz (fiyat/bağlantı bilgisi korunur).
        var mevcutPlatformIdleri = mevcut.IcerikPlatformlar.Select(ip => ip.PlatformId).ToHashSet();
        foreach (int platformId in seciliPlatformIdleri.Except(mevcutPlatformIdleri))
            await _icerikServisi.PlatformAtaAsync(mevcut.Id, platformId);
        foreach (int platformId in mevcutPlatformIdleri.Except(seciliPlatformIdleri))
            await _icerikServisi.PlatformKaldirAsync(mevcut.Id, platformId);

        // Puan farkı
        var sonInceleme = _mevcutIncelemeler.FirstOrDefault();
        if (secilenPuan > 0)
        {
            if (sonInceleme is null)
                await _incelemeServisi.EkleAsync(mevcut.Id, secilenPuan, null);
            else if (sonInceleme.Puan != secilenPuan)
                await _incelemeServisi.GuncelleAsync(sonInceleme.Id, secilenPuan, sonInceleme.Metin);
        }
        else if (sonInceleme is not null && _mevcutIncelemeler.Count == 1 && string.IsNullOrWhiteSpace(sonInceleme.Metin))
        {
            await _incelemeServisi.SilAsync(sonInceleme.Id);
        }
    }

    private void TxtPoster_ButtonClick(object? sender, ButtonPressedEventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Poster Görseli Seç",
            Filter = "Görsel Dosyaları|*.png;*.jpg;*.jpeg;*.webp;*.bmp|Tüm Dosyalar|*.*"
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            _txtPoster.Text = dialog.FileName;
    }

    private IcerikTipi SeciliTip() =>
        _cmbTip.EditValue is IcerikTipi tip ? tip : IcerikTipi.Film;

    private static HashSet<int> SeciliIdleriAl(CheckedComboBoxEdit combo)
    {
        var idSet = new HashSet<int>();
        foreach (CheckedListBoxItem item in combo.Properties.Items)
        {
            if (item.CheckState == CheckState.Checked && item.Value is int id)
                idSet.Add(id);
        }
        return idSet;
    }

    private static SpinEdit TamSayiSpinOlustur(int min, int max)
    {
        var spin = new SpinEdit { EditValue = 0m };
        spin.Properties.IsFloatValue = false;
        spin.Properties.MinValue = min;
        spin.Properties.MaxValue = max;
        spin.Properties.Increment = 1;
        return spin;
    }

    private static SpinEdit OndalikSpinOlustur(int min, int max, decimal adim)
    {
        var spin = new SpinEdit { EditValue = 0m };
        spin.Properties.IsFloatValue = true;
        spin.Properties.MinValue = min;
        spin.Properties.MaxValue = max;
        spin.Properties.Increment = adim;
        spin.Properties.EditMask = "f1";
        return spin;
    }
}

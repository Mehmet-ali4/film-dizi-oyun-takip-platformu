using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Seçili içeriği var olan bir özel listeye ekleme veya yeni liste oluşturup ekleme diyaloğu.
/// DPI-uyumlu ve yatay kaydırmasız TableLayoutPanel düzeni kullanır.
/// </summary>
public sealed class ListeyeEkleFormu : XtraForm
{
    private readonly IListeServisi _listeServisi;
    private readonly int _icerikId;
    private readonly string _icerikBaslik;

    private RadioGroup _radioSecim = null!;
    private ImageComboBoxEdit _cmbListeler = null!;
    private TextEdit _txtYeniListeAdi = null!;
    private LabelControl _lblMevcut = null!;
    private LabelControl _lblYeni = null!;
    private SimpleButton _btnEkle = null!;
    private SimpleButton _btnIptal = null!;
    private Panel _icerikPanel = null!;
    private TableLayoutPanel _icerikTablo = null!;
    private Panel _altPanel = null!;
    private Panel _altAyirici = null!;
    private FlowLayoutPanel _butonAkis = null!;

    public ListeyeEkleFormu(IListeServisi listeServisi, int icerikId, string icerikBaslik)
    {
        _listeServisi = listeServisi ?? throw new ArgumentNullException(nameof(listeServisi));
        _icerikId = icerikId;
        _icerikBaslik = icerikBaslik;

        ArayuzuOlustur();
        Shown += async (_, _) => await ListeleriYukleAsync();
    }

    private void ArayuzuOlustur()
    {
        Text = "Listeye Ekle";
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;
        Padding = Padding.Empty;

        var ikon = GorunumYardimcisi.UygulamaIkonuGetir();
        if (ikon is not null)
            Icon = ikon;

        _icerikPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18, 18, 18, 12),
            Margin = Padding.Empty
        };

        _icerikTablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _icerikTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Başlık
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // RadioGroup
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Liste etiketi
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Liste combo
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Yeni liste etiketi
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Yeni liste textbox
        _icerikTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Yer tutucu boşluk

        var lblIcerik = new LabelControl
        {
            Text = _icerikBaslik,
            ToolTip = _icerikBaslik,
            AutoEllipsis = true,
            AutoSizeMode = LabelAutoSizeMode.None,
            Dock = DockStyle.Top,
            Height = 26,
            Margin = new Padding(0, 0, 0, 8)
        };
        lblIcerik.Appearance.Font = new Font(lblIcerik.Appearance.Font.FontFamily, 11f, FontStyle.Bold);
        lblIcerik.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
        lblIcerik.Appearance.TextOptions.WordWrap = WordWrap.NoWrap;

        _radioSecim = new RadioGroup
        {
            Dock = DockStyle.Top,
            Height = 52,
            Margin = new Padding(0, 0, 0, 10)
        };
        _radioSecim.Properties.Items.Add(new RadioGroupItem(0, "Mevcut listeye ekle"));
        _radioSecim.Properties.Items.Add(new RadioGroupItem(1, "Yeni liste oluştur ve ekle"));
        _radioSecim.SelectedIndex = 0;
        _radioSecim.SelectedIndexChanged += (_, _) => ModGuncelle();

        _lblMevcut = new LabelControl { Text = "Liste", Margin = new Padding(0, 0, 0, 4) };
        _cmbListeler = new ImageComboBoxEdit
        {
            Dock = DockStyle.Top,
            MinimumSize = new Size(120, 30),
            Margin = new Padding(0, 0, 0, 10)
        };
        _cmbListeler.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

        _lblYeni = new LabelControl { Text = "Yeni Liste Adı", Margin = new Padding(0, 0, 0, 4) };
        _txtYeniListeAdi = new TextEdit
        {
            Dock = DockStyle.Top,
            MinimumSize = new Size(120, 30),
            Margin = new Padding(0, 0, 0, 4)
        };
        _txtYeniListeAdi.Properties.MaxLength = 100;
        _txtYeniListeAdi.Properties.NullValuePrompt = "Örn: Hafta sonu izlenecekler";
        _txtYeniListeAdi.Properties.NullValuePromptShowForEmptyValue = true;

        _icerikTablo.Controls.Add(lblIcerik, 0, 0);
        _icerikTablo.Controls.Add(_radioSecim, 0, 1);
        _icerikTablo.Controls.Add(_lblMevcut, 0, 2);
        _icerikTablo.Controls.Add(_cmbListeler, 0, 3);
        _icerikTablo.Controls.Add(_lblYeni, 0, 4);
        _icerikTablo.Controls.Add(_txtYeniListeAdi, 0, 5);
        _icerikPanel.Controls.Add(_icerikTablo);

        // Sabit alt buton paneli (Dock = Bottom)
        _btnIptal = new SimpleButton
        {
            Text = "İptal",
            AutoSize = true,
            MinimumSize = new Size(96, 36),
            Padding = new Padding(12, 0, 12, 0),
            Margin = new Padding(10, 0, 0, 0),
            DialogResult = DialogResult.Cancel
        };

        _btnEkle = new SimpleButton
        {
            Text = "Ekle",
            AutoSize = true,
            MinimumSize = new Size(106, 36),
            Padding = new Padding(14, 0, 14, 0),
            Margin = Padding.Empty
        };
        _btnEkle.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonEkle);
        _btnEkle.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnEkle.Click += async (_, _) => await EkleAsync();

        (_altPanel, _altAyirici, _butonAkis) = DiyalogYerlesimYardimcisi.AltButonPaneliOlustur(
            new Padding(18, 12, 18, 14),
            _btnIptal,
            _btnEkle);
        DiyalogYerlesimYardimcisi.AltPanelTemaUygula(_altPanel, _altAyirici, TemaYoneticisi.AktifPalet);

        // Dock Z-sırası: önce Fill, sonra Bottom.
        Controls.Add(_icerikPanel);
        Controls.Add(_altPanel);
        AcceptButton = _btnEkle;
        CancelButton = _btnIptal;
        ModGuncelle();
        BoyutlariHesaplaVeUygula();
    }

    private void BoyutlariHesaplaVeUygula()
    {
        DiyalogYerlesimYardimcisi.BoyutlariUygula(
            this,
            _icerikTablo,
            _icerikPanel,
            _altPanel,
            _butonAkis,
            minIcerikGenislik: 440);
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

    private async Task ListeleriYukleAsync()
    {
        try
        {
            var listeler = await _listeServisi.ListeleAsync();
            _cmbListeler.Properties.Items.Clear();
            foreach (var liste in listeler)
                _cmbListeler.Properties.Items.Add(new ImageComboBoxItem(liste.Ad, liste.Id));

            if (_cmbListeler.Properties.Items.Count > 0)
            {
                _cmbListeler.SelectedIndex = 0;
                _radioSecim.SelectedIndex = 0;
            }
            else
            {
                _radioSecim.SelectedIndex = 1;
            }

            ModGuncelle();
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
    }

    private void ModGuncelle()
    {
        bool yeniMod = _radioSecim.SelectedIndex == 1;
        _lblMevcut.Enabled = !yeniMod;
        _cmbListeler.Enabled = !yeniMod;
        _lblYeni.Enabled = yeniMod;
        _txtYeniListeAdi.Enabled = yeniMod;
    }

    private async Task EkleAsync()
    {
        _btnEkle.Enabled = false;
        try
        {
            int listeId;
            if (_radioSecim.SelectedIndex == 1)
            {
                var yeniListe = await _listeServisi.OlusturAsync(_txtYeniListeAdi.Text);
                listeId = yeniListe.Id;
            }
            else
            {
                if (_cmbListeler.EditValue is not int seciliId)
                {
                    GorunumYardimcisi.HataGoster(this, "Lütfen bir liste seçin veya yeni liste oluşturun.");
                    return;
                }
                listeId = seciliId;
            }

            await _listeServisi.IcerikEkleAsync(listeId, _icerikId);
            GorunumYardimcisi.BilgiGoster(this, $"\"{_icerikBaslik}\" listeye eklendi.");
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (ServisHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        catch (DogrulamaHatasi ex)
        {
            GorunumYardimcisi.HataGoster(this, ex.Message);
        }
        finally
        {
            _btnEkle.Enabled = true;
        }
    }
}

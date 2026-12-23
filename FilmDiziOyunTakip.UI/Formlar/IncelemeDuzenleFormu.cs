using DevExpress.XtraEditors;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.Entities.Varliklar;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Tek bir inceleme (puan + yorum) ekleme veya düzenleme diyaloğu (DPI-uyumlu, yatay kaydırmasız).
/// Puan eşlemesi IcerikDuzenleFormu ile aynıdır: 10 yıldız, tam seçim (1-10).
/// </summary>
public sealed class IncelemeDuzenleFormu : XtraForm
{
    private readonly IIncelemeServisi _incelemeServisi;
    private readonly int _icerikId;
    private readonly Inceleme? _mevcutInceleme;

    private RatingControl _ratingPuan = null!;
    private MemoEdit _memoYorum = null!;
    private SimpleButton _btnKaydet = null!;
    private SimpleButton _btnIptal = null!;
    private Panel _altPanel = null!;
    private Panel _altAyirici = null!;
    private FlowLayoutPanel _butonAkis = null!;

    public IncelemeDuzenleFormu(
        IIncelemeServisi incelemeServisi,
        int icerikId,
        Inceleme? mevcutInceleme = null)
    {
        _incelemeServisi = incelemeServisi ?? throw new ArgumentNullException(nameof(incelemeServisi));
        _icerikId = icerikId;
        _mevcutInceleme = mevcutInceleme;

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        Text = _mevcutInceleme is null ? "Yeni İnceleme Ekle" : "İncelemeyi Düzenle";
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;
        Padding = Padding.Empty;

        var ikon = GorunumYardimcisi.UygulamaIkonuGetir();
        if (ikon is not null)
            Icon = ikon;

        var icerikPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18, 18, 18, 12),
            Margin = Padding.Empty
        };

        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Puan etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // RatingControl
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Yorum etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // MemoEdit

        var lblPuan = new LabelControl { Text = "Puan (1-10)", Margin = new Padding(0, 0, 0, 4) };
        _ratingPuan = new RatingControl { Margin = new Padding(0, 0, 0, 12) };
        _ratingPuan.Properties.ItemCount = 10;
        _ratingPuan.Properties.FirstItemValue = 1m;
        _ratingPuan.Properties.FillPrecision = RatingItemFillPrecision.Full;
        _ratingPuan.Rating = _mevcutInceleme?.Puan ?? 0m;

        var lblYorum = new LabelControl { Text = "Yorum", Margin = new Padding(0, 0, 0, 4) };
        _memoYorum = new MemoEdit
        {
            Text = _mevcutInceleme?.Metin ?? string.Empty,
            Dock = DockStyle.Fill,
            MinimumSize = new Size(120, 110),
            Margin = Padding.Empty
        };
        _memoYorum.Properties.MaxLength = 4000;
        _memoYorum.Properties.NullValuePrompt = "İsteğe bağlı yorumunuz...";

        tablo.Controls.Add(lblPuan, 0, 0);
        tablo.Controls.Add(_ratingPuan, 0, 1);
        tablo.Controls.Add(lblYorum, 0, 2);
        tablo.Controls.Add(_memoYorum, 0, 3);
        icerikPanel.Controls.Add(tablo);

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

        _btnKaydet = new SimpleButton
        {
            Text = "Kaydet",
            AutoSize = true,
            MinimumSize = new Size(112, 36),
            Padding = new Padding(14, 0, 14, 0),
            Margin = Padding.Empty
        };
        _btnKaydet.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonOnay);
        _btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnKaydet.Click += async (_, _) => await KaydetAsync();

        (_altPanel, _altAyirici, _butonAkis) = DiyalogYerlesimYardimcisi.AltButonPaneliOlustur(
            new Padding(18, 12, 18, 14),
            _btnIptal,
            _btnKaydet);
        DiyalogYerlesimYardimcisi.AltPanelTemaUygula(_altPanel, _altAyirici, TemaYoneticisi.AktifPalet);

        // Dock Z-sırası: önce Fill, sonra Bottom.
        Controls.Add(icerikPanel);
        Controls.Add(_altPanel);
        AcceptButton = _btnKaydet;
        CancelButton = _btnIptal;
        BoyutlariHesaplaVeUygula();
    }

    private void BoyutlariHesaplaVeUygula()
    {
        DiyalogYerlesimYardimcisi.EsnekDiyalogBoyutlariUygula(
            this,
            _altPanel,
            _butonAkis,
            minIcerikGenislik: 440,
            minIcerikYukseklik: 240,
            hedefBoyut: new Size(560, 360));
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

    private async Task KaydetAsync()
    {
        _btnKaydet.Enabled = false;
        try
        {
            int puan = (int)Math.Round(_ratingPuan.Rating);
            string? yorum = string.IsNullOrWhiteSpace(_memoYorum.Text) ? null : _memoYorum.Text.Trim();

            if (_mevcutInceleme is null)
                await _incelemeServisi.EkleAsync(_icerikId, puan, yorum);
            else
                await _incelemeServisi.GuncelleAsync(_mevcutInceleme.Id, puan, yorum);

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
            _btnKaydet.Enabled = true;
        }
    }
}

using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.Entities.Varliklar;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Tek bir inceleme (puan + yorum) ekleme veya düzenleme diyaloğu.
/// Puan eşlemesi IcerikDuzenleFormu ile aynıdır: 10 yıldız, tam seçim (1-10).
/// Doğrulamayı servis/entity katmanına bırakır.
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
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 270);

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        var root = layout.Root;
        root.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(12);
        Controls.Add(layout);

        layout.BeginUpdate();
        try
        {
            _ratingPuan = new RatingControl();
            _ratingPuan.Properties.ItemCount = 10;
            _ratingPuan.Properties.FirstItemValue = 1m;
            _ratingPuan.Properties.FillPrecision = RatingItemFillPrecision.Full;
            _ratingPuan.Rating = _mevcutInceleme?.Puan ?? 0m;
            root.AddItem("Puan (1-10)", _ratingPuan);

            _memoYorum = new MemoEdit { Text = _mevcutInceleme?.Metin ?? string.Empty };
            _memoYorum.Properties.MaxLength = 4000;
            _memoYorum.Properties.NullValuePrompt = "İsteğe bağlı yorumunuz...";
            var itemYorum = root.AddItem("Yorum", _memoYorum);
            itemYorum.SizeConstraintsType = SizeConstraintsType.Custom;
            itemYorum.MinSize = new Size(0, 120);

            root.AddItem(new EmptySpaceItem());

            var butonGrubu = root.AddGroup();
            butonGrubu.GroupBordersVisible = false;
            butonGrubu.LayoutMode = LayoutMode.Table;
            butonGrubu.OptionsTableLayoutGroup.ColumnDefinitions.Clear();
            butonGrubu.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition(butonGrubu, 100, SizeType.Percent));
            butonGrubu.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition(butonGrubu, 110, SizeType.Absolute));
            butonGrubu.OptionsTableLayoutGroup.ColumnDefinitions.Add(new ColumnDefinition(butonGrubu, 95, SizeType.Absolute));
            butonGrubu.OptionsTableLayoutGroup.RowDefinitions.Clear();
            butonGrubu.OptionsTableLayoutGroup.RowDefinitions.Add(new RowDefinition(butonGrubu, 0, SizeType.AutoSize));

            var bosluk = new EmptySpaceItem();
            bosluk.OptionsTableLayoutItem.RowIndex = 0;
            bosluk.OptionsTableLayoutItem.ColumnIndex = 0;
            butonGrubu.AddItem(bosluk);

            _btnKaydet = new SimpleButton { Text = "Kaydet" };
            _btnKaydet.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonOnay);
            _btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
            _btnKaydet.Click += async (_, _) => await KaydetAsync();
            var itemKaydet = butonGrubu.AddItem(string.Empty, _btnKaydet);
            itemKaydet.TextVisible = false;
            itemKaydet.OptionsTableLayoutItem.RowIndex = 0;
            itemKaydet.OptionsTableLayoutItem.ColumnIndex = 1;

            _btnIptal = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel };
            var itemIptal = butonGrubu.AddItem(string.Empty, _btnIptal);
            itemIptal.TextVisible = false;
            itemIptal.OptionsTableLayoutItem.RowIndex = 0;
            itemIptal.OptionsTableLayoutItem.ColumnIndex = 2;

            AcceptButton = _btnKaydet;
            CancelButton = _btnIptal;
        }
        finally
        {
            layout.EndUpdate();
        }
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

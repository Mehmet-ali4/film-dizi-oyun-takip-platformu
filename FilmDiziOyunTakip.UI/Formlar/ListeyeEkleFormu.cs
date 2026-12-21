using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Seçili içeriği var olan bir özel listeye ekleme veya yeni liste oluşturup ekleme diyaloğu.
/// </summary>
public sealed class ListeyeEkleFormu : XtraForm
{
    private readonly IListeServisi _listeServisi;
    private readonly int _icerikId;
    private readonly string _icerikBaslik;

    private RadioGroup _radioSecim = null!;
    private ImageComboBoxEdit _cmbListeler = null!;
    private TextEdit _txtYeniListeAdi = null!;
    private LayoutControlItem _itemMevcut = null!;
    private LayoutControlItem _itemYeni = null!;
    private SimpleButton _btnEkle = null!;
    private SimpleButton _btnIptal = null!;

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
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(440, 230);

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        var root = layout.Root;
        root.EnableIndentsWithoutBorders = DevExpress.Utils.DefaultBoolean.True;
        root.Padding = new DevExpress.XtraLayout.Utils.Padding(12);
        Controls.Add(layout);

        layout.BeginUpdate();
        try
        {
            var lblIcerik = new LabelControl
            {
                Text = _icerikBaslik,
                AutoSizeMode = LabelAutoSizeMode.Vertical
            };
            lblIcerik.Appearance.Font = new Font(lblIcerik.Appearance.Font, FontStyle.Bold);
            var itemBaslik = root.AddItem(string.Empty, lblIcerik);
            itemBaslik.TextVisible = false;

            _radioSecim = new RadioGroup();
            _radioSecim.Properties.Items.Add(new RadioGroupItem(0, "Mevcut listeye ekle"));
            _radioSecim.Properties.Items.Add(new RadioGroupItem(1, "Yeni liste oluştur ve ekle"));
            _radioSecim.SelectedIndex = 0;
            _radioSecim.SelectedIndexChanged += (_, _) => ModGuncelle();
            var itemRadio = root.AddItem(string.Empty, _radioSecim);
            itemRadio.TextVisible = false;

            _cmbListeler = new ImageComboBoxEdit();
            _cmbListeler.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _itemMevcut = root.AddItem("Liste", _cmbListeler);

            _txtYeniListeAdi = new TextEdit();
            _txtYeniListeAdi.Properties.MaxLength = 100;
            _txtYeniListeAdi.Properties.NullValuePrompt = "Örn: Hafta sonu izlenecekler";
            _itemYeni = root.AddItem("Yeni Liste Adı", _txtYeniListeAdi);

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

            _btnEkle = new SimpleButton { Text = "Ekle" };
            _btnEkle.ImageOptions.SvgImage = GorunumYardimcisi.IkonGetir(GorunumYardimcisi.IkonEkle);
            _btnEkle.ImageOptions.SvgImageSize = new Size(16, 16);
            _btnEkle.Click += async (_, _) => await EkleAsync();
            var itemEkle = butonGrubu.AddItem(string.Empty, _btnEkle);
            itemEkle.TextVisible = false;
            itemEkle.OptionsTableLayoutItem.RowIndex = 0;
            itemEkle.OptionsTableLayoutItem.ColumnIndex = 1;

            _btnIptal = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel };
            var itemIptal = butonGrubu.AddItem(string.Empty, _btnIptal);
            itemIptal.TextVisible = false;
            itemIptal.OptionsTableLayoutItem.RowIndex = 0;
            itemIptal.OptionsTableLayoutItem.ColumnIndex = 2;

            AcceptButton = _btnEkle;
            CancelButton = _btnIptal;
            ModGuncelle();
        }
        finally
        {
            layout.EndUpdate();
        }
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
                // Henüz liste yoksa doğrudan "Yeni liste oluştur" moduna geç.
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
        _itemMevcut.Enabled = !yeniMod;
        _itemYeni.Enabled = yeniMod;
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

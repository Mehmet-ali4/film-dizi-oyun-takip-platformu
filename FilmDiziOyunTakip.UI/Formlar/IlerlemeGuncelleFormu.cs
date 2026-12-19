using DevExpress.Utils.Layout;
using DevExpress.XtraEditors;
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
/// Seçili içeriğin ilerlemesini hızlıca güncellemek için diyalog.
/// İçerik tipine göre (Film/Dizi/Oyun) uygun giriş kontrolünü gösterir ve
/// Business katmanındaki IlerlemeGuncelleAsync metodunu çağırır.
/// </summary>
public sealed class IlerlemeGuncelleFormu : XtraForm
{
    private readonly IIcerikServisi _icerikServisi;
    private readonly Icerik _icerik;

    private CheckEdit? _chkFilmIzlendi;
    private SpinEdit? _spinDeger;
    private TextEdit _txtNot = null!;
    private SimpleButton _btnKaydet = null!;
    private SimpleButton _btnIptal = null!;

    public IlerlemeGuncelleFormu(IIcerikServisi icerikServisi, Icerik icerik)
    {
        _icerikServisi = icerikServisi ?? throw new ArgumentNullException(nameof(icerikServisi));
        _icerik = icerik ?? throw new ArgumentNullException(nameof(icerik));

        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        Text = "İlerlemeyi Güncelle";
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
            var lblBaslik = new LabelControl
            {
                Text = _icerik.Baslik,
                AutoSizeMode = LabelAutoSizeMode.Vertical
            };
            lblBaslik.Appearance.Font = new Font(lblBaslik.Appearance.Font, FontStyle.Bold);

            var lblMevcut = new LabelControl
            {
                Text = $"{GorunumYardimcisi.TipMetni(_icerik.Tip)} | {GorunumYardimcisi.DurumMetni(_icerik.Durum)} | Mevcut ilerleme: %{_icerik.IlerlemeYuzdesiHesapla():0.#}"
            };

            var itemBaslik = root.AddItem(string.Empty, lblBaslik);
            itemBaslik.TextVisible = false;

            var itemMevcut = root.AddItem(string.Empty, lblMevcut);
            itemMevcut.TextVisible = false;
            itemMevcut.Spacing = new DevExpress.XtraLayout.Utils.Padding(0, 0, 0, 8);

            // Çok biçimli alan seçimi: her içerik tipi kendi ilerleme birimini gösterir.
            if (_icerik is Film film)
            {
                _chkFilmIzlendi = new CheckEdit
                {
                    Text = "Bu filmi izledim (Tamamlandı)",
                    Checked = film.Durum == IzlemeDurumu.Tamamlandi
                };
                var itemFilm = root.AddItem(string.Empty, _chkFilmIzlendi);
                itemFilm.TextVisible = false;
            }
            else if (_icerik is Dizi dizi)
            {
                _spinDeger = new SpinEdit
                {
                    EditValue = (decimal)dizi.IzlenenBolum
                };
                _spinDeger.Properties.IsFloatValue = false;
                _spinDeger.Properties.MinValue = 0;
                _spinDeger.Properties.MaxValue = 10000;
                _spinDeger.Properties.Increment = 1;

                string etiket = dizi.ToplamBolum > 0
                    ? $"İzlenen Bölüm (Toplam: {dizi.ToplamBolum})"
                    : "İzlenen Bölüm";
                root.AddItem(etiket, _spinDeger);
            }
            else if (_icerik is Oyun oyun)
            {
                _spinDeger = new SpinEdit
                {
                    EditValue = (decimal)oyun.OynananSaat
                };
                _spinDeger.Properties.IsFloatValue = true;
                _spinDeger.Properties.MinValue = 0;
                _spinDeger.Properties.MaxValue = 20000;
                _spinDeger.Properties.Increment = 0.5m;
                _spinDeger.Properties.EditMask = "f1";

                string etiket = oyun.HedefSaat > 0
                    ? $"Oynanan Saat (Hedef: {oyun.HedefSaat:0.#})"
                    : "Oynanan Saat";
                root.AddItem(etiket, _spinDeger);
            }

            _txtNot = new TextEdit();
            _txtNot.Properties.MaxLength = 500;
            _txtNot.Properties.NullValuePrompt = "İsteğe bağlı kısa not...";
            root.AddItem("Not", _txtNot);

            root.AddItem(new EmptySpaceItem());

            // Alt buton satırı (sağa hizalı Kaydet / İptal)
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
            _btnKaydet.Click += BtnKaydet_Click;
            var itemKaydet = butonGrubu.AddItem(string.Empty, _btnKaydet);
            itemKaydet.TextVisible = false;
            itemKaydet.OptionsTableLayoutItem.RowIndex = 0;
            itemKaydet.OptionsTableLayoutItem.ColumnIndex = 1;

            _btnIptal = new SimpleButton
            {
                Text = "İptal",
                DialogResult = DialogResult.Cancel
            };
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

    private async void BtnKaydet_Click(object? sender, EventArgs e)
    {
        await KaydetAsync();
    }

    /// <summary>Girilen ilerleme değerini servis üzerinden kaydeder.</summary>
    public async Task<bool> KaydetAsync()
    {
        _btnKaydet.Enabled = false;
        try
        {
            double deger = _icerik is Film
                ? (_chkFilmIzlendi!.Checked ? 1.0 : 0.0)
                : Convert.ToDouble(_spinDeger!.EditValue ?? 0);

            string? not = string.IsNullOrWhiteSpace(_txtNot.Text) ? null : _txtNot.Text.Trim();
            await _icerikServisi.IlerlemeGuncelleAsync(_icerik.Id, deger, not);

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

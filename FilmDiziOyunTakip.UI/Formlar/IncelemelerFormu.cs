using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.UI.Modeller;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Formlar;

/// <summary>
/// Seçili bir içeriğin puan ve yazılı incelemelerini yönetme penceresi.
/// </summary>
public sealed class IncelemelerFormu : XtraForm
{
    private readonly IIncelemeServisi _incelemeServisi;
    private readonly int _icerikId;
    private readonly string _icerikBaslik;

    private LabelControl _lblOrtalama = null!;
    private GridControl _grid = null!;
    private GridView _gridView = null!;

    public IncelemelerFormu(
        IIncelemeServisi incelemeServisi,
        int icerikId,
        string icerikBaslik)
    {
        _incelemeServisi = incelemeServisi ?? throw new ArgumentNullException(nameof(incelemeServisi));
        _icerikId = icerikId;
        _icerikBaslik = icerikBaslik;

        ArayuzuOlustur();
        Shown += async (_, _) => await YenileAsync();
    }

    public bool DegisiklikOldu { get; private set; }

    private IncelemeSatiri? SeciliInceleme =>
        _gridView.GetFocusedRow() is IncelemeSatiri satir ? satir : null;

    private void ArayuzuOlustur()
    {
        Text = $"İncelemeler — {_icerikBaslik}";
        Size = new Size(700, 440);
        MinimumSize = new Size(560, 340);
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(10);

        // Üst özet paneli
        var ustPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 46,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 0, 0, 8)
        };

        var lblBaslik = new LabelControl
        {
            Text = _icerikBaslik,
            Dock = DockStyle.Left,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(0, 8, 12, 0)
        };
        lblBaslik.Appearance.Font = new Font(lblBaslik.Appearance.Font, FontStyle.Bold);

        _lblOrtalama = new LabelControl
        {
            Text = "Ortalama puan: -",
            Dock = DockStyle.Right,
            AutoSizeMode = LabelAutoSizeMode.Horizontal,
            Padding = new Padding(12, 8, 0, 0)
        };

        ustPanel.Controls.Add(_lblOrtalama);
        ustPanel.Controls.Add(lblBaslik);

        // Alt buton satırı
        var altPanel = new PanelControl
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(0, 8, 0, 0)
        };

        var btnEkle = ButonOlustur("Ekle", GorunumYardimcisi.IkonEkle);
        btnEkle.Click += async (_, _) => await EkleAsync();

        var btnDuzenle = ButonOlustur("Düzenle", GorunumYardimcisi.IkonDuzenle);
        btnDuzenle.Click += async (_, _) => await DuzenleAsync();

        var btnSil = ButonOlustur("Sil", GorunumYardimcisi.IkonSil);
        btnSil.Click += async (_, _) => await SilAsync();

        var btnKapat = new SimpleButton
        {
            Text = "Kapat",
            Dock = DockStyle.Right,
            Width = 90,
            DialogResult = DialogResult.OK
        };

        var solButonlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        solButonlar.Controls.AddRange([btnEkle, btnDuzenle, btnSil]);

        altPanel.Controls.Add(btnKapat);
        altPanel.Controls.Add(solButonlar);

        // İncelemeler grid'i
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

        // Dock sırası: Fill, Bottom, Top.
        Controls.Add(_grid);
        Controls.Add(altPanel);
        Controls.Add(ustPanel);
        CancelButton = btnKapat;
    }

    private async Task YenileAsync()
    {
        try
        {
            var incelemeler = await _incelemeServisi.IcerigeGoreListeleAsync(_icerikId);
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
        using var form = new IncelemeDuzenleFormu(_incelemeServisi, _icerikId);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            DegisiklikOldu = true;
            await YenileAsync();
        }
    }

    private async Task DuzenleAsync()
    {
        if (SeciliInceleme is not { } satir)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen düzenlemek için bir inceleme seçin.");
            return;
        }

        using var form = new IncelemeDuzenleFormu(_incelemeServisi, _icerikId, satir.Kaynak);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            DegisiklikOldu = true;
            await YenileAsync();
        }
    }

    private async Task SilAsync()
    {
        if (SeciliInceleme is not { } satir)
        {
            GorunumYardimcisi.HataGoster(this, "Lütfen silmek için bir inceleme seçin.");
            return;
        }

        if (!GorunumYardimcisi.OnaySor(this, "Seçili incelemeyi silmek istediğinize emin misiniz?"))
            return;

        try
        {
            await _incelemeServisi.SilAsync(satir.Id);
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
            Width = 100,
            Height = 32,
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

        using var firca = new SolidBrush(Color.Gray);
        e.Cache.DrawString(mesaj, font, firca, konum);
    }
}

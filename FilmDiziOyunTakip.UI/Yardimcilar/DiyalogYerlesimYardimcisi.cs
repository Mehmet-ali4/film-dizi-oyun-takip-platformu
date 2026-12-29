namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>
/// Diyalogların hesaplanan minimum/başlangıç pencere ve alt buton paneli ölçülerini taşır.
/// </summary>
public readonly record struct DiyalogOlcuSonucu(
    Size MinimumBoyut,
    Size BaslangicBoyut,
    int AltPanelYuksekligi);

/// <summary>
/// Tüm modal diyaloglar için ortak, DPI-uyumlu yerleşim yardımcısı.
/// Alt buton satırını içerik tablosundan ayırarak Dock=Bottom sabit panele alır,
/// MinimumSize değerini içeriğin gerçek tercih edilen boyutundan hesaplar ve
/// pencereyi ekran çalışma alanına (Screen.WorkingArea) sığdırır.
/// </summary>
public static class DiyalogYerlesimYardimcisi
{
    public static readonly Padding VarsayilanAltPanelPadding = new(20, 12, 20, 14);
    public static readonly Padding VarsayilanIcerikPadding = new(20, 18, 20, 12);

    /// <summary>
    /// Saf, test edilebilir ölçü hesaplama metodu.
    /// Hem çalışma zamanında hem penceresiz DPI/yerleşim testlerinde doğrudan kullanılır.
    /// </summary>
    public static DiyalogOlcuSonucu DiyalogOlculeriHesapla(
        Size icerikTercih,
        Size altPanelButonTercih,
        Size cerceveFarki,
        Padding icerikPadding,
        Padding altPanelPadding,
        Rectangle calismaAlani,
        float dpiOlcek = 1f,
        int minIcerikGenislik = 460,
        Size? hedefBoyut = null)
    {
        float olcek = Math.Max(1f, dpiOlcek);

        int altYukseklik = Math.Max(
            (int)Math.Ceiling(56 * olcek),
            altPanelButonTercih.Height + altPanelPadding.Vertical + 1); // +1: üst ayırıcı çizgi

        int icGenislik = Math.Max(
            (int)Math.Ceiling(minIcerikGenislik * olcek),
            Math.Max(
                icerikTercih.Width + icerikPadding.Horizontal,
                altPanelButonTercih.Width + altPanelPadding.Horizontal));

        int icYukseklik = Math.Max(0, icerikTercih.Height) + icerikPadding.Vertical;

        int guvenlikX = (int)Math.Ceiling(16 * olcek);
        int guvenlikY = (int)Math.Ceiling(12 * olcek);

        int minW = icGenislik + Math.Max(0, cerceveFarki.Width) + guvenlikX;
        int minH = icYukseklik + altYukseklik + Math.Max(0, cerceveFarki.Height) + guvenlikY;

        int maksW = Math.Max(320, calismaAlani.Width - 24);
        int maksH = Math.Max(260, calismaAlani.Height - 24);

        var minBoyut = new Size(Math.Min(minW, maksW), Math.Min(minH, maksH));

        int hedefW = hedefBoyut?.Width ?? minBoyut.Width + (int)Math.Ceiling(40 * olcek);
        int hedefH = hedefBoyut?.Height ?? minBoyut.Height + (int)Math.Ceiling(16 * olcek);

        var baslangicBoyut = new Size(
            Math.Clamp(hedefW, minBoyut.Width, maksW),
            Math.Clamp(hedefH, minBoyut.Height, maksH));

        return new DiyalogOlcuSonucu(minBoyut, baslangicBoyut, altYukseklik);
    }

    /// <summary>
    /// İçerik alanından bağımsız, kenardan kenara ayırıcı çizgili sabit alt buton paneli üretir.
    /// sağdanSolaButonlar ilk öğesi en sağda olacak şekilde eklenir (örn. İptal, Kaydet).
    /// </summary>
    public static (Panel AltPanel, Panel Ayirici, FlowLayoutPanel ButonAkis) AltButonPaneliOlustur(
        Padding? icBosluk = null,
        params Control[] sagdanSolaButonlar)
    {
        Padding padding = icBosluk ?? VarsayilanAltPanelPadding;

        var altPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Padding = Padding.Empty,
            Margin = Padding.Empty,
            Tag = padding
        };

        var ayirici = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1
        };

        var icSarmalayici = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = padding,
            Margin = Padding.Empty
        };

        var butonAkis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = false,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        foreach (var buton in sagdanSolaButonlar)
            butonAkis.Controls.Add(buton);

        icSarmalayici.Controls.Add(butonAkis);
        // Z-sırası: önce Fill, sonra Top eklenir; ayırıcı kenardan kenara üstte kalır.
        altPanel.Controls.Add(icSarmalayici);
        altPanel.Controls.Add(ayirici);

        var tercih = AkisTercihOlc(butonAkis);
        altPanel.Height = Math.Max(56, tercih.Height + padding.Vertical + 1);

        return (altPanel, ayirici, butonAkis);
    }

    /// <summary>Bir FlowLayoutPanel içindeki görünür butonların toplam genişlik ve maksimum yüksekliğini ölçer.</summary>
    public static Size AkisTercihOlc(FlowLayoutPanel akis)
    {
        int toplamW = 0;
        int maksH = 0;

        foreach (Control c in akis.Controls)
        {
            if (!c.Visible)
                continue;

            Size tercih = c.GetPreferredSize(Size.Empty);
            int w = Math.Max(c.MinimumSize.Width, tercih.Width);
            int h = Math.Max(c.MinimumSize.Height, tercih.Height);

            toplamW += w + c.Margin.Horizontal;
            maksH = Math.Max(maksH, h + c.Margin.Vertical);
        }

        return new Size(toplamW + akis.Padding.Horizontal, maksH + akis.Padding.Vertical);
    }

    /// <summary>
    /// Diyaloğun alt panel yüksekliğini, MinimumSize değerini ve başlangıç boyutunu
    /// gerçek kontrol tercih boyutları ve DPI ölçeğine göre günceller.
    /// </summary>
    public static void BoyutlariUygula(
        Form form,
        Control icerikOlcumKontrolu,
        Control icerikPanel,
        Panel altPanel,
        FlowLayoutPanel butonAkis,
        int minIcerikGenislik = 460,
        Size? hedefBoyut = null)
    {
        float olcek = Math.Max(1f, form.DeviceDpi / 96f);
        Padding altPadding = altPanel.Tag is Padding p ? p : VarsayilanAltPanelPadding;

        Size altTercih = AkisTercihOlc(butonAkis);
        int olcumGenislik = Math.Max(
            (int)Math.Ceiling(minIcerikGenislik * olcek),
            altTercih.Width + altPadding.Horizontal);

        icerikOlcumKontrolu.PerformLayout();
        Size icerikTercih = icerikOlcumKontrolu.GetPreferredSize(new Size(olcumGenislik, 0));

        Size cerceve = CerceveFarkiHesapla(form, olcek);
        Rectangle calismaAlani = CalismaAlaniGetir(form);

        var olcu = DiyalogOlculeriHesapla(
            icerikTercih,
            altTercih,
            cerceve,
            icerikPanel.Padding,
            altPadding,
            calismaAlani,
            olcek,
            minIcerikGenislik,
            hedefBoyut);

        altPanel.Height = olcu.AltPanelYuksekligi;
        form.MinimumSize = olcu.MinimumBoyut;

        if (!form.IsHandleCreated || form.Width < olcu.MinimumBoyut.Width || form.Height < olcu.MinimumBoyut.Height)
            form.Size = olcu.BaslangicBoyut;

        EkranIcindeOrtala(form, calismaAlani);
    }

    /// <summary>
    /// Grid/LayoutControl gibi içeriği kaydırılabilen formlarda alt panel yüksekliğini
    /// ve minimum pencere boyutunu güvenli şekilde ayarlar.
    /// </summary>
    public static void EsnekDiyalogBoyutlariUygula(
        Form form,
        Panel altPanel,
        FlowLayoutPanel butonAkis,
        int minIcerikGenislik,
        int minIcerikYukseklik,
        Size? hedefBoyut = null)
    {
        float olcek = Math.Max(1f, form.DeviceDpi / 96f);
        Padding altPadding = altPanel.Tag is Padding p ? p : VarsayilanAltPanelPadding;

        Size altTercih = AkisTercihOlc(butonAkis);
        Size cerceve = CerceveFarkiHesapla(form, olcek);
        Rectangle calismaAlani = CalismaAlaniGetir(form);

        var icerikTercih = new Size(
            (int)Math.Ceiling(minIcerikGenislik * olcek),
            (int)Math.Ceiling(minIcerikYukseklik * olcek));

        Size? olcekliHedef = hedefBoyut is Size h
            ? new Size((int)Math.Ceiling(h.Width * olcek), (int)Math.Ceiling(h.Height * olcek))
            : null;

        var olcu = DiyalogOlculeriHesapla(
            icerikTercih,
            altTercih,
            cerceve,
            form.Padding,
            altPadding,
            calismaAlani,
            olcek,
            minIcerikGenislik,
            olcekliHedef);

        altPanel.Height = olcu.AltPanelYuksekligi;
        form.MinimumSize = olcu.MinimumBoyut;

        if (!form.IsHandleCreated || form.Width < olcu.MinimumBoyut.Width || form.Height < olcu.MinimumBoyut.Height)
            form.Size = olcu.BaslangicBoyut;

        EkranIcindeOrtala(form, calismaAlani);
    }

    /// <summary>Pencere ekran çalışma alanını aşıyorsa küçültür ve ekranda ortalar.</summary>
    public static void EkranIcindeOrtala(Form form, Rectangle? calismaAlani = null)
    {
        Rectangle alan = calismaAlani ?? CalismaAlaniGetir(form);
        int maksW = Math.Max(320, alan.Width - 24);
        int maksH = Math.Max(260, alan.Height - 24);

        if (form.Width > maksW || form.Height > maksH)
            form.Size = new Size(Math.Min(form.Width, maksW), Math.Min(form.Height, maksH));

        int yeniX = form.Left;
        int yeniY = form.Top;
        bool disarida = yeniX < alan.Left || yeniY < alan.Top
                        || form.Right > alan.Right || form.Bottom > alan.Bottom;

        if (disarida || !form.IsHandleCreated)
        {
            yeniX = alan.Left + Math.Max(0, (alan.Width - form.Width) / 2);
            yeniY = alan.Top + Math.Max(0, (alan.Height - form.Height) / 2);
            form.Location = new Point(yeniX, yeniY);
        }
    }

    /// <summary>Alt panel ve ayırıcı çizgiyi aktif tema paletine göre boyar.</summary>
    public static void AltPanelTemaUygula(Panel altPanel, Panel ayirici, TemaRenkleri palet)
    {
        altPanel.BackColor = palet.ArkaPlan;
        ayirici.BackColor = palet.KenarRengi;
        foreach (Control c in altPanel.Controls)
        {
            if (c != ayirici)
                c.BackColor = palet.ArkaPlan;
        }
    }

    private static Size CerceveFarkiHesapla(Form form, float olcek)
    {
        if (form.IsHandleCreated && form.ClientSize.Width > 0 && form.ClientSize.Height > 0)
        {
            return new Size(
                Math.Max(0, form.Width - form.ClientSize.Width),
                Math.Max(0, form.Height - form.ClientSize.Height));
        }

        return new Size((int)Math.Ceiling(16 * olcek), (int)Math.Ceiling(39 * olcek));
    }

    private static Rectangle CalismaAlaniGetir(Form form)
    {
        if (form.Owner is not null)
            return Screen.FromControl(form.Owner).WorkingArea;

        if (form.IsHandleCreated)
            return Screen.FromControl(form).WorkingArea;

        return Screen.FromPoint(Cursor.Position).WorkingArea;
    }
}

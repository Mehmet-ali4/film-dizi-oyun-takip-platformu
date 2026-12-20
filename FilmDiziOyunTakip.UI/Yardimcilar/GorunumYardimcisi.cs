using DevExpress.Images;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using FilmDiziOyunTakip.Entities.Enums;

namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>
/// Arayüzde ortak kullanılan Türkçe metinler, durum renkleri, hazır DevExpress
/// SVG ikonları ve standart mesaj kutuları tek sınıfta toplanır.
/// </summary>
public static class GorunumYardimcisi
{
    // DevExpress.Images paketinde bulunan hazır vektörel ikon anahtarları.
    public const string IkonEkle = "svgimages/icon%20builder/actions_add.svg";
    public const string IkonDuzenle = "svgimages/icon%20builder/actions_edit.svg";
    public const string IkonSil = "svgimages/icon%20builder/actions_delete.svg";
    public const string IkonYenile = "svgimages/icon%20builder/actions_refresh.svg";
    public const string IkonOnay = "svgimages/icon%20builder/actions_check.svg";

    public static string TipMetni(IcerikTipi tip) => tip switch
    {
        IcerikTipi.Film => "Film",
        IcerikTipi.Dizi => "Dizi",
        IcerikTipi.Oyun => "Oyun",
        _ => tip.ToString()
    };

    public static string DurumMetni(IzlemeDurumu durum) => durum switch
    {
        IzlemeDurumu.Izlenecek => "İzlenecek",
        IzlemeDurumu.DevamEdiyor => "Devam Ediyor",
        IzlemeDurumu.Tamamlandi => "Tamamlandı",
        IzlemeDurumu.Birakildi => "Bırakıldı",
        _ => durum.ToString()
    };

    /// <summary>
    /// Durum sütunu için sade ve okunaklı etiket renkleri
    /// (Tamamlandı yeşil, Devam Ediyor mavi, İzlenecek sarı, Bırakıldı gri).
    /// </summary>
    public static (Color ArkaPlan, Color Yazi) DurumRenkleri(IzlemeDurumu durum) => durum switch
    {
        IzlemeDurumu.Tamamlandi => (Color.FromArgb(220, 245, 226), Color.FromArgb(22, 101, 52)),
        IzlemeDurumu.DevamEdiyor => (Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175)),
        IzlemeDurumu.Izlenecek => (Color.FromArgb(254, 249, 195), Color.FromArgb(133, 77, 14)),
        IzlemeDurumu.Birakildi => (Color.FromArgb(241, 245, 249), Color.FromArgb(71, 85, 105)),
        _ => (Color.Empty, Color.Empty)
    };

    public static SvgImage? IkonGetir(string kaynakAnahtari)
    {
        return ImageResourceCache.Default.GetSvgImage(kaynakAnahtari);
    }

    public static void HataGoster(IWin32Window? sahip, string mesaj)
    {
        XtraMessageBox.Show(sahip, mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    public static void BilgiGoster(IWin32Window? sahip, string mesaj)
    {
        XtraMessageBox.Show(sahip, mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static bool OnaySor(IWin32Window? sahip, string mesaj)
    {
        return XtraMessageBox.Show(
            sahip,
            mesaj,
            "Onay",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) == DialogResult.Yes;
    }
}

using System.Drawing.Drawing2D;
using System.IO;
using DevExpress.Images;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using FilmDiziOyunTakip.Entities.Enums;

namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>
/// Arayüzde ortak kullanılan Türkçe metinler, durum etiketleri, hazır DevExpress
/// SVG ikonları, logo yükleyicisi ve standart mesaj kutuları tek sınıfta toplanır.
/// Renklerin tek kaynağı TemaYoneticisi / TemaRenkleri'dir.
/// </summary>
public static class GorunumYardimcisi
{
    // Kurulu DevExpress.Images v26.1.5 paketinden doğrulanmış SVG ikon anahtarları.
    public const string IkonEkle = "svgimages/icon%20builder/actions_add.svg";
    public const string IkonDuzenle = "svgimages/icon%20builder/actions_edit.svg";
    public const string IkonSil = "svgimages/icon%20builder/actions_delete.svg";
    public const string IkonYenile = "svgimages/icon%20builder/actions_refresh.svg";
    public const string IkonOnay = "svgimages/icon%20builder/actions_check.svg";
    public const string IkonKutuphane = "svgimages/icon%20builder/actions_book.svg";
    public const string IkonKesfet = "svgimages/icon%20builder/actions_zoom.svg";
    public const string IkonIstatistik = "svgimages/icon%20builder/business_barchart.svg";
    public const string IkonYapayZeka = "svgimages/icon%20builder/weather_lightning.svg";
    public const string IkonListe = "svgimages/icon%20builder/actions_list.svg";
    public const string IkonPuan = "svgimages/icon%20builder/actions_rating.svg";
    public const string IkonPlatform = "svgimages/icon%20builder/electronics_tv.svg";
    public const string IkonAyarlar = "svgimages/icon%20builder/actions_settings.svg";
    public const string IkonBilgi = "svgimages/icon%20builder/actions_info.svg";
    public const string IkonKoyuTema = "svgimages/icon%20builder/weather_moon.svg";
    public const string IkonAcikTema = "svgimages/icon%20builder/weather_sunny.svg";
    public const string IkonOrijinalTema = "svgimages/business%20objects/bo_appearance.svg";

    private static Image? _onbellekLogo;
    private static bool _logoDenendi;

    public static string TipMetni(IcerikTipi tip) => tip switch
    {
        IcerikTipi.Film => "Film",
        IcerikTipi.Dizi => "Dizi",
        IcerikTipi.Oyun => "Oyun",
        _ => tip.ToString()
    };

    /// <summary>
    /// İçerik tipine göre Türkçe durum etiketi döner. Enum ve veritabanı değişmez.
    /// Film/Dizi: İzlenecek, İzleniyor, Tamamlandı, Bırakıldı.
    /// Oyun: Oynanacak, Oynanıyor, Tamamlandı, Bırakıldı.
    /// tip == null (karışık tipli filtre/grafik): nötr birleşik etiket.
    /// </summary>
    public static string DurumMetni(IzlemeDurumu durum, IcerikTipi? tip = null) => durum switch
    {
        IzlemeDurumu.Izlenecek => tip switch
        {
            IcerikTipi.Oyun => "Oynanacak",
            IcerikTipi.Film or IcerikTipi.Dizi => "İzlenecek",
            _ => "İzlenecek / Oynanacak"
        },
        IzlemeDurumu.DevamEdiyor => tip switch
        {
            IcerikTipi.Oyun => "Oynanıyor",
            IcerikTipi.Film or IcerikTipi.Dizi => "İzleniyor",
            _ => "İzleniyor / Oynanıyor"
        },
        IzlemeDurumu.Tamamlandi => "Tamamlandı",
        IzlemeDurumu.Birakildi => "Bırakıldı",
        _ => durum.ToString()
    };

    /// <summary>Durum etiketi renklerini aktif tema paletinden döner.</summary>
    public static (Color ArkaPlan, Color Yazi) DurumRenkleri(IzlemeDurumu durum) =>
        TemaYoneticisi.AktifPalet.DurumRenkleri(durum);

    public static SvgImage? IkonGetir(string kaynakAnahtari)
    {
        return ImageResourceCache.Default.GetSvgImage(kaynakAnahtari);
    }

    /// <summary>
    /// Üst bar ve Hakkında ekranı için yalnızca Resources\logo-simge.png dosyasını yükler;
    /// yazısız simge olduğu için hem koyu hem açık temada okunaklıdır.
    /// Dosya yoksa null döner (dosya uydurmaz).
    /// </summary>
    public static Image? LogoResmiGetir(int hedefYukseklik = 34)
    {
        if (_logoDenendi)
            return _onbellekLogo;

        _logoDenendi = true;
        try
        {
            string yol = Path.Combine(AppContext.BaseDirectory, "Resources", "logo-simge.png");
            if (!File.Exists(yol))
                return null;

            byte[] baytlar = File.ReadAllBytes(yol);
            using var ms = new MemoryStream(baytlar);
            using var ham = Image.FromStream(ms);

            int h = Math.Max(16, hedefYukseklik);
            int w = Math.Max(16, (int)Math.Round((double)ham.Width * h / ham.Height));
            var olcekli = new Bitmap(w, h);
            using var g = Graphics.FromImage(olcekli);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            g.DrawImage(ham, 0, 0, w, h);

            _onbellekLogo = olcekli;
            return _onbellekLogo;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Resources\logo.ico dosyası varsa Icon olarak döner; yoksa null döner.
    /// </summary>
    public static Icon? UygulamaIkonuGetir()
    {
        try
        {
            string yol = Path.Combine(AppContext.BaseDirectory, "Resources", "logo.ico");
            return File.Exists(yol) ? new Icon(yol) : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Bir metin kutusu veya editörün odaklı olup olmadığını kontrol eder.</summary>
    public static bool MetinGirisiOdakliMi(Control? aktif) =>
        aktif is TextBoxBase or TextEdit;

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

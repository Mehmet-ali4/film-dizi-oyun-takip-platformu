using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// Harici API'lerden gelen platform/mağaza adlarını veritabanındaki mevcut
/// Platform tablosuyla eşler. Veritabanında yoksa null döner (asla yeni platform uydurulmaz).
/// </summary>
public static class PlatformEsleyici
{
    private static readonly Dictionary<string, string> EslemeTablosu = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Netflix"] = "Netflix",
        ["Netflix Basic with Ads"] = "Netflix",
        ["Netflix Standard with Ads"] = "Netflix",
        ["Prime Video"] = "Prime Video",
        ["Amazon Prime Video"] = "Prime Video",
        ["Amazon Prime Video with Ads"] = "Prime Video",
        ["Amazon Video"] = "Prime Video",
        ["Disney+"] = "Disney+",
        ["Disney Plus"] = "Disney+",
        ["HBO Max"] = "HBO Max",
        ["Max"] = "HBO Max",
        ["Steam"] = "Steam",
        ["Epic Games"] = "Epic Games",
        ["Epic Games Store"] = "Epic Games",
        ["PlayStation"] = "PlayStation",
        ["PlayStation Store"] = "PlayStation",
        ["PlayStation 5"] = "PlayStation",
        ["PlayStation 4"] = "PlayStation",
        ["PlayStation 3"] = "PlayStation",
        ["PS5"] = "PlayStation",
        ["PS4"] = "PlayStation",
        ["Xbox"] = "Xbox",
        ["Xbox Store"] = "Xbox",
        ["Xbox Games Store"] = "Xbox",
        ["Xbox 360 Store"] = "Xbox",
        ["Xbox Series S/X"] = "Xbox",
        ["Xbox One"] = "Xbox",
        ["Xbox 360"] = "Xbox"
    };

    public static Platform? Eslestir(string? disPlatformAdi, IEnumerable<Platform> veritabaniPlatformlari)
    {
        if (string.IsNullOrWhiteSpace(disPlatformAdi))
            return null;

        string temiz = disPlatformAdi.Trim();
        string arananAd = EslemeTablosu.TryGetValue(temiz, out string? kanonik) ? kanonik : temiz;

        return veritabaniPlatformlari.FirstOrDefault(
            p => string.Equals(p.Ad, arananAd, StringComparison.OrdinalIgnoreCase));
    }
}

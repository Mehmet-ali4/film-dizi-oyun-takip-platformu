using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// Harici API'lerden (TMDB, RAWG) gelen tür adlarını veritabanındaki mevcut
/// Tur kayıtlarıyla eşler. Tanınmayan veya veritabanında olmayan türler atlanır.
/// </summary>
public static class TurEsleyici
{
    private static readonly Dictionary<string, string[]> EslemeTablosu = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Action"] = ["Aksiyon"],
        ["Aksiyon"] = ["Aksiyon"],
        ["Adventure"] = ["Macera"],
        ["Macera"] = ["Macera"],
        ["Action & Adventure"] = ["Aksiyon", "Macera"],
        ["Aksiyon & Macera"] = ["Aksiyon", "Macera"],
        ["Comedy"] = ["Komedi"],
        ["Komedi"] = ["Komedi"],
        ["Drama"] = ["Dram"],
        ["Dram"] = ["Dram"],
        ["Science Fiction"] = ["Bilim Kurgu"],
        ["Sci-Fi"] = ["Bilim Kurgu"],
        ["Bilim Kurgu"] = ["Bilim Kurgu"],
        ["Bilim-Kurgu"] = ["Bilim Kurgu"],
        ["Sci-Fi & Fantasy"] = ["Bilim Kurgu"],
        ["Bilim Kurgu & Fantazi"] = ["Bilim Kurgu"],
        ["Horror"] = ["Korku"],
        ["Korku"] = ["Korku"],
        ["Animation"] = ["Animasyon"],
        ["Animasyon"] = ["Animasyon"],
        ["Documentary"] = ["Belgesel"],
        ["Belgesel"] = ["Belgesel"],
        ["RPG"] = ["RPG"],
        ["Role-Playing"] = ["RPG"],
        ["Role-playing (RPG)"] = ["RPG"],
        ["Strategy"] = ["Strateji"],
        ["Strateji"] = ["Strateji"]
    };

    public static List<Tur> Eslestir(IEnumerable<string> disTurAdlari, IEnumerable<Tur> veritabaniTurleri)
    {
        var turSozlugu = veritabaniTurleri.ToDictionary(t => t.Ad, t => t, StringComparer.OrdinalIgnoreCase);
        var bulunanlar = new List<Tur>();

        foreach (string hamAd in disTurAdlari)
        {
            if (string.IsNullOrWhiteSpace(hamAd))
                continue;

            string temiz = hamAd.Trim();
            if (EslemeTablosu.TryGetValue(temiz, out string[]? hedefAdlar))
            {
                foreach (string hedef in hedefAdlar)
                {
                    if (turSozlugu.TryGetValue(hedef, out Tur? tur))
                        bulunanlar.Add(tur);
                }
            }
            else if (turSozlugu.TryGetValue(temiz, out Tur? dogrudanTur))
            {
                bulunanlar.Add(dogrudanTur);
            }
        }

        return bulunanlar.DistinctBy(t => t.Id).ToList();
    }
}

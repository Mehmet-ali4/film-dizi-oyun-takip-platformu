using System.Text.Json;
using FilmDiziOyunTakip.Business.DisKaynaklar;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.YapayZeka;

/// <summary>
/// Yapay zeka yanıtlarını temizler ve whitelist / aralık kurallarıyla güvenli biçimde ayrıştırır.
/// Markdown çiti (` ```json ... ``` `), açıklama metni, bilinmeyen alanlar ve bozuk JSON
/// durumları burada ele alınır (prompt injection'a karşı savunma katmanı).
/// </summary>
public static class AiCiktiAyristirici
{
    /// <summary>Ham AI yanıtından saf JSON nesnesi veya dizisi metnini çıkarır.</summary>
    public static string JsonMetniniTemizle(string? hamCikti)
    {
        if (string.IsNullOrWhiteSpace(hamCikti))
            throw new YapayZekaHatasi("Yapay zeka boş bir yanıt döndürdü.");

        string metin = hamCikti.Trim();

        // Markdown kod çiti varsa (```json ... ``` veya ``` ... ```) içini al.
        int citBas = metin.IndexOf("```", StringComparison.Ordinal);
        if (citBas >= 0)
        {
            int icerikBas = metin.IndexOf('\n', citBas);
            int citSon = metin.LastIndexOf("```", StringComparison.Ordinal);
            if (icerikBas >= 0 && citSon > icerikBas)
                metin = metin[(icerikBas + 1)..citSon].Trim();
        }

        // Başta/sonda hala açıklama metni varsa ilk JSON başlangıcı ile son kapanışı arasını çıkar.
        int ilkSuslu = metin.IndexOf('{');
        int ilkKoseli = metin.IndexOf('[');

        int baslangic;
        char kapanis;
        if (ilkKoseli >= 0 && (ilkSuslu < 0 || ilkKoseli < ilkSuslu))
        {
            baslangic = ilkKoseli;
            kapanis = ']';
        }
        else if (ilkSuslu >= 0)
        {
            baslangic = ilkSuslu;
            kapanis = '}';
        }
        else
        {
            throw new YapayZekaHatasi("Yapay zeka yanıtında geçerli JSON verisi bulunamadı.");
        }

        int bitis = metin.LastIndexOf(kapanis);
        if (bitis <= baslangic)
            throw new YapayZekaHatasi("Yapay zeka yanıtındaki JSON yapısı eksik veya bozuk.");

        return metin[baslangic..(bitis + 1)].Trim();
    }

    /// <summary>AI öneri çıktısını doğrulanmış OneriSonucu listesine dönüştürür.</summary>
    public static List<OneriSonucu> OnerileriAyristir(string? hamCikti)
    {
        string jsonMetni = JsonMetniniTemizle(hamCikti);

        JsonDocument dokuman;
        try
        {
            dokuman = JsonDocument.Parse(jsonMetni);
        }
        catch (JsonException)
        {
            throw new YapayZekaHatasi("Yapay zeka öneri yanıtı geçerli bir JSON olarak okunamadı.");
        }

        using (dokuman)
        {
            JsonElement dizi;
            if (dokuman.RootElement.ValueKind == JsonValueKind.Array)
            {
                dizi = dokuman.RootElement;
            }
            else if (dokuman.RootElement.ValueKind == JsonValueKind.Object
                     && AlanBul(dokuman.RootElement, "oneriler", out var sarili)
                     && sarili.ValueKind == JsonValueKind.Array)
            {
                dizi = sarili;
            }
            else
            {
                throw new YapayZekaHatasi("Yapay zeka öneri yanıtı beklenen liste biçiminde değil.");
            }

            var sonuc = new List<OneriSonucu>();
            foreach (var oge in dizi.EnumerateArray())
            {
                if (oge.ValueKind != JsonValueKind.Object)
                    continue;

                string? baslik = MetinAl(oge, "baslik");
                IcerikTipi? tip = TipCozumle(MetinAl(oge, "tip"));
                string? gerekce = MetinAl(oge, "gerekce");

                // Platform gibi bilinmeyen alanlar kasıtlı olarak okunmaz ve yok sayılır.
                if (string.IsNullOrWhiteSpace(baslik) || tip is null)
                    continue;

                sonuc.Add(new OneriSonucu
                {
                    Baslik = baslik.Length > 200 ? baslik[..200] : baslik,
                    Tip = tip.Value,
                    Gerekce = gerekce is null ? string.Empty : (gerekce.Length > 500 ? gerekce[..500] : gerekce)
                });
            }

            if (sonuc.Count == 0)
                throw new YapayZekaHatasi("Yapay zeka yanıtından geçerli bir öneri çıkarılamadı.");

            return sonuc;
        }
    }

    /// <summary>
    /// AI filtre çıktısını whitelist ve sayısal aralık kurallarıyla doğrulanmış
    /// AramaFiltresi nesnesine dönüştürür. Bilinmeyen alanlar yok sayılır.
    /// </summary>
    public static AramaFiltresi AramaFiltresiAyristir(
        string? hamCikti,
        IReadOnlyList<Tur> veritabaniTurleri,
        IReadOnlyList<Platform> veritabaniPlatformlari)
    {
        string jsonMetni = JsonMetniniTemizle(hamCikti);

        JsonDocument dokuman;
        try
        {
            dokuman = JsonDocument.Parse(jsonMetni);
        }
        catch (JsonException)
        {
            throw new YapayZekaHatasi("Yapay zeka yanıtı anlaşılır bir filtreye dönüştürülemedi.");
        }

        using (dokuman)
        {
            if (dokuman.RootElement.ValueKind != JsonValueKind.Object)
                throw new YapayZekaHatasi("Yapay zeka yanıtı anlaşılır bir filtreye dönüştürülemedi.");

            var kok = dokuman.RootElement;
            string? hamTur = MetinAl(kok, "tur");
            string? kanonikTur = null;
            if (!string.IsNullOrWhiteSpace(hamTur))
                kanonikTur = TurEsleyici.Eslestir([hamTur], veritabaniTurleri).FirstOrDefault()?.Ad;

            string? hamPlatform = MetinAl(kok, "platform");
            string? kanonikPlatform = PlatformEsleyici.Eslestir(hamPlatform, veritabaniPlatformlari)?.Ad;

            double? minPuan = OndalikAl(kok, "minPuan");
            if (minPuan is < 1 or > 10)
                minPuan = null;

            int maksYil = DateTime.Now.Year + 10;
            int? baslangicYili = TamSayiAl(kok, "baslangicYili");
            if (baslangicYili is < 1888 || baslangicYili > maksYil)
                baslangicYili = null;

            int? bitisYili = TamSayiAl(kok, "bitisYili");
            if (bitisYili is < 1888 || bitisYili > maksYil)
                bitisYili = null;

            int? maksSure = TamSayiAl(kok, "maksSureDakika");
            if (maksSure is < 1 or > 1000)
                maksSure = null;

            int? maksBolum = TamSayiAl(kok, "maksBolumSayisi");
            if (maksBolum is < 1 or > 5000)
                maksBolum = null;

            string? anahtarKelime = MetinAl(kok, "anahtarKelime");
            if (anahtarKelime is not null && anahtarKelime.Length > 100)
                anahtarKelime = anahtarKelime[..100];

            return new AramaFiltresi
            {
                Tip = TipCozumle(MetinAl(kok, "tip")),
                Durum = DurumCozumle(MetinAl(kok, "durum")),
                TurAdi = kanonikTur,
                PlatformAdi = kanonikPlatform,
                MinPuan = minPuan,
                BaslangicYili = baslangicYili,
                BitisYili = bitisYili,
                MaksSureDakika = maksSure,
                MaksBolumSayisi = maksBolum,
                AnahtarKelime = anahtarKelime
            };
        }
    }

    private static IcerikTipi? TipCozumle(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return null;

        return deger.Trim().ToLowerInvariant() switch
        {
            "film" or "movie" => IcerikTipi.Film,
            "dizi" or "tv" or "series" => IcerikTipi.Dizi,
            "oyun" or "game" => IcerikTipi.Oyun,
            _ => null
        };
    }

    private static IzlemeDurumu? DurumCozumle(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return null;

        return Enum.TryParse<IzlemeDurumu>(deger.Trim(), ignoreCase: true, out var durum) && Enum.IsDefined(durum)
            ? durum
            : null;
    }

    private static bool AlanBul(JsonElement nesne, string alanAdi, out JsonElement bulunan)
    {
        foreach (var ozellik in nesne.EnumerateObject())
        {
            if (string.Equals(ozellik.Name, alanAdi, StringComparison.OrdinalIgnoreCase))
            {
                bulunan = ozellik.Value;
                return true;
            }
        }

        bulunan = default;
        return false;
    }

    private static string? MetinAl(JsonElement nesne, string alanAdi)
    {
        if (!AlanBul(nesne, alanAdi, out var eleman) || eleman.ValueKind != JsonValueKind.String)
            return null;

        string? deger = eleman.GetString();
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }

    private static int? TamSayiAl(JsonElement nesne, string alanAdi)
    {
        if (!AlanBul(nesne, alanAdi, out var eleman))
            return null;

        if (eleman.ValueKind == JsonValueKind.Number && eleman.TryGetInt32(out int sayi))
            return sayi;

        return null;
    }

    private static double? OndalikAl(JsonElement nesne, string alanAdi)
    {
        if (!AlanBul(nesne, alanAdi, out var eleman))
            return null;

        if (eleman.ValueKind == JsonValueKind.Number && eleman.TryGetDouble(out double sayi) && double.IsFinite(sayi))
            return sayi;

        return null;
    }
}

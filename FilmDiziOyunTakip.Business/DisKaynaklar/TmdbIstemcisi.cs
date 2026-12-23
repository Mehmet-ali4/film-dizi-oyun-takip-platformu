using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Data.Ayarlar;
using FilmDiziOyunTakip.Entities.Enums;
using Microsoft.Extensions.Configuration;

namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// TMDB v3 REST API istemcisi (film ve dizi arama, detay, Türkiye izleme sağlayıcıları).
/// Bearer token ile kimlik doğrulama yapar; anahtar koda sabit yazılmaz.
/// </summary>
public class TmdbIstemcisi : DisKaynakIstemciTabani, IDisKaynakIstemcisi
{
    private const string KaynakAdi = "TMDB";
    private const string TabanUrl = "https://api.themoviedb.org/3";
    private const string PosterTabanUrl = "https://image.tmdb.org/t/p/w500";

    // /search/multi yanıtı yalnızca genre_ids içerdiği için temel TMDB tür ID eşlemesi.
    private static readonly Dictionary<int, string> TmdbTurIdleri = new()
    {
        [28] = "Aksiyon",
        [12] = "Macera",
        [16] = "Animasyon",
        [35] = "Komedi",
        [18] = "Dram",
        [99] = "Belgesel",
        [27] = "Korku",
        [878] = "Bilim Kurgu",
        [10759] = "Aksiyon & Macera",
        [10765] = "Bilim Kurgu"
    };

    private readonly Func<string> _tokenGetir;

    /// <summary>Token'ı doğrudan alıp anında doğrular (birim testleri ve doğrudan kullanım için).</summary>
    public TmdbIstemcisi(HttpClient httpClient, string readAccessToken, TimeSpan? zamanAsimi = null)
        : base(httpClient, zamanAsimi)
    {
        string dogrulanmis = AyarYukleyici.ZorunluDegerDogrula(readAccessToken, AyarYukleyici.TmdbTokenAnahtari);
        _tokenGetir = () => dogrulanmis;
    }

    /// <summary>
    /// Token'ı istek anında IConfiguration'dan okur; böylece anahtar henüz girilmemişken
    /// uygulama açılışta çökmez, yalnızca TMDB çağrıldığında anlaşılır hata verir.
    /// </summary>
    public TmdbIstemcisi(HttpClient httpClient, IConfiguration ayarlar, TimeSpan? zamanAsimi = null)
        : base(httpClient, zamanAsimi)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        _tokenGetir = () => AyarYukleyici.TmdbTokenGetir(ayarlar);
    }

    public async Task<List<AramaSonucu>> AraAsync(string sorgu)
    {
        if (string.IsNullOrWhiteSpace(sorgu))
            return [];

        string url = $"{TabanUrl}/search/multi?query={Uri.EscapeDataString(sorgu.Trim())}&language=tr-TR&include_adult=false&page=1";
        using var istek = IstekOlustur(url);
        using var json = await JsonGetirAsync(istek, KaynakAdi);

        var sonuclar = new List<AramaSonucu>();
        if (!json.RootElement.TryGetProperty("results", out var dizi) || dizi.ValueKind != JsonValueKind.Array)
            return sonuclar;

        foreach (var oge in dizi.EnumerateArray())
        {
            string? medyaTipi = MetinOku(oge, "media_type");
            if (medyaTipi is not ("movie" or "tv"))
                continue; // Kişi (person) vb. sonuçları atla.

            var sonuc = AramaSonucuOku(oge, medyaTipi);
            if (sonuc is not null)
                sonuclar.Add(sonuc);
        }

        return sonuclar;
    }

    public async Task<List<AramaSonucu>> ListeGetirAsync(KesfetKategorisi kategori)
    {
        return kategori switch
        {
            KesfetKategorisi.Oyunlar => [],
            KesfetKategorisi.TrendOlanlar => await CokluListeGetirAsync($"{TabanUrl}/trending/all/week?language=tr-TR&page=1"),
            KesfetKategorisi.Filmler => await TekTipListeGetirAsync($"{TabanUrl}/movie/popular?language=tr-TR&page=1", "movie"),
            KesfetKategorisi.Diziler => await TekTipListeGetirAsync($"{TabanUrl}/tv/popular?language=tr-TR&page=1", "tv"),
            KesfetKategorisi.Populer or KesfetKategorisi.Tumu => await BirlestirVeKaristirAsync(
                await TekTipListeGetirAsync($"{TabanUrl}/movie/popular?language=tr-TR&page=1", "movie"),
                await TekTipListeGetirAsync($"{TabanUrl}/tv/popular?language=tr-TR&page=1", "tv")),
            KesfetKategorisi.EnYuksekPuanli => await BirlestirVeKaristirAsync(
                await TekTipListeGetirAsync($"{TabanUrl}/movie/top_rated?language=tr-TR&page=1", "movie"),
                await TekTipListeGetirAsync($"{TabanUrl}/tv/top_rated?language=tr-TR&page=1", "tv")),
            KesfetKategorisi.YakindaCikacaklar => await BirlestirVeKaristirAsync(
                await TekTipListeGetirAsync($"{TabanUrl}/movie/upcoming?language=tr-TR&page=1&region=TR", "movie"),
                await TekTipListeGetirAsync($"{TabanUrl}/tv/on_the_air?language=tr-TR&page=1", "tv")),
            _ => []
        };
    }

    private async Task<List<AramaSonucu>> CokluListeGetirAsync(string url)
    {
        using var istek = IstekOlustur(url);
        using var json = await JsonGetirAsync(istek, KaynakAdi);

        var sonuclar = new List<AramaSonucu>();
        if (!json.RootElement.TryGetProperty("results", out var dizi) || dizi.ValueKind != JsonValueKind.Array)
            return sonuclar;

        foreach (var oge in dizi.EnumerateArray())
        {
            string? medyaTipi = MetinOku(oge, "media_type");
            if (medyaTipi is not ("movie" or "tv"))
                continue;

            var sonuc = AramaSonucuOku(oge, medyaTipi);
            if (sonuc is not null)
                sonuclar.Add(sonuc);
        }

        return sonuclar;
    }

    private async Task<List<AramaSonucu>> TekTipListeGetirAsync(string url, string medyaTipi)
    {
        using var istek = IstekOlustur(url);
        using var json = await JsonGetirAsync(istek, KaynakAdi);

        var sonuclar = new List<AramaSonucu>();
        if (!json.RootElement.TryGetProperty("results", out var dizi) || dizi.ValueKind != JsonValueKind.Array)
            return sonuclar;

        foreach (var oge in dizi.EnumerateArray())
        {
            var sonuc = AramaSonucuOku(oge, medyaTipi);
            if (sonuc is not null)
                sonuclar.Add(sonuc);
        }

        return sonuclar;
    }

    private static AramaSonucu? AramaSonucuOku(JsonElement oge, string medyaTipi)
    {
        int? id = TamSayiOku(oge, "id");
        bool filmMi = medyaTipi == "movie";
        string? baslik = filmMi
            ? MetinOku(oge, "title") ?? MetinOku(oge, "original_title")
            : MetinOku(oge, "name") ?? MetinOku(oge, "original_name");

        if (id is null || string.IsNullOrWhiteSpace(baslik))
            return null;

        string? tarih = filmMi ? MetinOku(oge, "release_date") : MetinOku(oge, "first_air_date");
        double? puan = OndalikOku(oge, "vote_average");

        return new AramaSonucu
        {
            DisId = $"{medyaTipi}:{id}",
            Baslik = baslik,
            Yil = TarihtenYilOku(tarih),
            PosterUrl = PosterUrlOlustur(MetinOku(oge, "poster_path")),
            Ozet = MetinOku(oge, "overview"),
            IcerikTipi = filmMi ? IcerikTipi.Film : IcerikTipi.Dizi,
            Puan = puan > 0 ? Math.Round(puan.Value, 1) : null,
            PuanKaynagi = puan > 0 ? KaynakAdi : null,
            Turler = TurIdleriniOku(oge)
        };
    }

    private static Task<List<AramaSonucu>> BirlestirVeKaristirAsync(List<AramaSonucu> birinci, List<AramaSonucu> ikinci)
    {
        var sonuc = new List<AramaSonucu>();
        var gorulen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int max = Math.Max(birinci.Count, ikinci.Count);

        for (int i = 0; i < max; i++)
        {
            if (i < birinci.Count && gorulen.Add(birinci[i].DisId))
                sonuc.Add(birinci[i]);
            if (i < ikinci.Count && gorulen.Add(ikinci[i].DisId))
                sonuc.Add(ikinci[i]);
        }

        return Task.FromResult(sonuc);
    }

    public async Task<DisIcerikDetayi> DetayGetirAsync(string disId)
    {
        var (medyaTipi, id) = DisIdCozumle(disId);
        bool filmMi = medyaTipi == "movie";

        string url = $"{TabanUrl}/{medyaTipi}/{id}?language=tr-TR";
        using var istek = IstekOlustur(url);
        using var json = await JsonGetirAsync(istek, KaynakAdi);

        var kok = json.RootElement;
        string? baslik = filmMi
            ? MetinOku(kok, "title") ?? MetinOku(kok, "original_title")
            : MetinOku(kok, "name") ?? MetinOku(kok, "original_name");

        if (string.IsNullOrWhiteSpace(baslik))
            throw new DisKaynakHatasi("TMDB detay yanıtında içerik başlığı bulunamadı.");

        string? tarih = filmMi ? MetinOku(kok, "release_date") : MetinOku(kok, "first_air_date");
        int? sureDakika = null;
        int? sezonSayisi = null;
        int? toplamBolum = null;

        if (filmMi)
        {
            int? sure = TamSayiOku(kok, "runtime");
            sureDakika = sure > 0 ? sure : null;
        }
        else
        {
            sezonSayisi = TamSayiOku(kok, "number_of_seasons");
            toplamBolum = TamSayiOku(kok, "number_of_episodes");
        }

        double? detayPuan = OndalikOku(kok, "vote_average");

        return new DisIcerikDetayi
        {
            DisId = $"{medyaTipi}:{id}",
            Baslik = baslik,
            Yil = TarihtenYilOku(tarih),
            PosterUrl = PosterUrlOlustur(MetinOku(kok, "poster_path")),
            Ozet = MetinOku(kok, "overview"),
            IcerikTipi = filmMi ? IcerikTipi.Film : IcerikTipi.Dizi,
            Puan = detayPuan > 0 ? Math.Round(detayPuan.Value, 1) : null,
            PuanKaynagi = detayPuan > 0 ? KaynakAdi : null,
            Turler = TurAdlariniOku(kok),
            SureDakika = sureDakika,
            SezonSayisi = sezonSayisi > 0 ? sezonSayisi : null,
            ToplamBolum = toplamBolum > 0 ? toplamBolum : null
        };
    }

    public async Task<List<PlatformBilgisi>> PlatformlariGetirAsync(string disId)
    {
        var (medyaTipi, id) = DisIdCozumle(disId);

        string url = $"{TabanUrl}/{medyaTipi}/{id}/watch/providers";
        using var istek = IstekOlustur(url);
        using var json = await JsonGetirAsync(istek, KaynakAdi);

        var platformlar = new List<PlatformBilgisi>();
        if (!json.RootElement.TryGetProperty("results", out var sonuclar)
            || sonuclar.ValueKind != JsonValueKind.Object
            || !sonuclar.TryGetProperty("TR", out var turkiye)
            || turkiye.ValueKind != JsonValueKind.Object)
        {
            return platformlar; // Türkiye için veri yoksa boş liste döner.
        }

        string? baglanti = MetinOku(turkiye, "link");
        SaglayiciListesiEkle(turkiye, "flatrate", "Abonelik", baglanti, platformlar);
        SaglayiciListesiEkle(turkiye, "rent", "Kiralama", baglanti, platformlar);
        SaglayiciListesiEkle(turkiye, "buy", "Satın Alma", baglanti, platformlar);

        return platformlar;
    }

    public async Task<List<ToplulukYorumu>> YorumlariGetirAsync(string disId)
    {
        var (medyaTipi, id) = DisIdCozumle(disId);

        // TMDB v3: language parametresi verilmeden çağrıldığında topluluk yorumları (varsayılan en-US) döner.
        string url = $"{TabanUrl}/{medyaTipi}/{id}/reviews?page=1";
        using var istek = IstekOlustur(url);
        using var json = await JsonGetirAsync(istek, KaynakAdi);

        var yorumlar = new List<ToplulukYorumu>();
        if (!json.RootElement.TryGetProperty("results", out var dizi) || dizi.ValueKind != JsonValueKind.Array)
            return yorumlar;

        foreach (var oge in dizi.EnumerateArray())
        {
            if (yorumlar.Count >= 20)
                break;

            string? metin = MetinOku(oge, "content");
            if (string.IsNullOrWhiteSpace(metin))
                continue;

            string? yazar = MetinOku(oge, "author");
            double? puan = null;

            if (oge.TryGetProperty("author_details", out var yazarDetay)
                && yazarDetay.ValueKind == JsonValueKind.Object)
            {
                yazar ??= MetinOku(yazarDetay, "name") ?? MetinOku(yazarDetay, "username");
                double? hamPuan = OndalikOku(yazarDetay, "rating");
                if (hamPuan is > 0 and <= 10)
                    puan = Math.Round(hamPuan.Value, 1);
            }

            DateTime? tarih = null;
            string? tarihMetni = MetinOku(oge, "created_at");
            if (tarihMetni is not null
                && DateTimeOffset.TryParse(
                    tarihMetni,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal,
                    out var dto))
            {
                tarih = dto.ToLocalTime().DateTime;
            }

            yorumlar.Add(new ToplulukYorumu
            {
                Yazar = string.IsNullOrWhiteSpace(yazar) ? "Anonim" : yazar,
                Metin = metin,
                Tarih = tarih,
                Puan = puan,
                Dil = MetinOku(oge, "iso_639_1")
            });
        }

        return yorumlar;
    }

    private HttpRequestMessage IstekOlustur(string url)
    {
        string token;
        try
        {
            token = _tokenGetir();
        }
        catch (AyarHatasi ex)
        {
            throw new DisKaynakHatasi(ex.Message, icHata: ex);
        }

        var istek = new HttpRequestMessage(HttpMethod.Get, url);
        istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        istek.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return istek;
    }

    private static (string MedyaTipi, string Id) DisIdCozumle(string disId)
    {
        if (string.IsNullOrWhiteSpace(disId))
            throw new DisKaynakHatasi("Geçersiz TMDB içerik kimliği.");

        string temiz = disId.Trim();
        int ayiriciIndex = temiz.IndexOf(':');
        if (ayiriciIndex <= 0 || ayiriciIndex >= temiz.Length - 1)
            throw new DisKaynakHatasi("TMDB içerik kimliği 'movie:<id>' veya 'tv:<id>' biçiminde olmalıdır.");

        string tip = temiz[..ayiriciIndex].ToLowerInvariant() switch
        {
            "movie" or "film" => "movie",
            "tv" or "dizi" => "tv",
            _ => throw new DisKaynakHatasi("Desteklenmeyen TMDB içerik tipi.")
        };

        string id = temiz[(ayiriciIndex + 1)..].Trim();
        if (!int.TryParse(id, out int sayisalId) || sayisalId <= 0)
            throw new DisKaynakHatasi("TMDB içerik kimliği pozitif bir sayı olmalıdır.");

        return (tip, sayisalId.ToString());
    }

    private static string? PosterUrlOlustur(string? posterPath)
    {
        if (string.IsNullOrWhiteSpace(posterPath))
            return null;

        return posterPath.StartsWith('/')
            ? $"{PosterTabanUrl}{posterPath}"
            : $"{PosterTabanUrl}/{posterPath}";
    }

    private static List<string> TurIdleriniOku(JsonElement oge)
    {
        var turler = new List<string>();
        if (!oge.TryGetProperty("genre_ids", out var dizi) || dizi.ValueKind != JsonValueKind.Array)
            return turler;

        foreach (var eleman in dizi.EnumerateArray())
        {
            if (eleman.ValueKind == JsonValueKind.Number
                && eleman.TryGetInt32(out int turId)
                && TmdbTurIdleri.TryGetValue(turId, out string? turAdi))
            {
                turler.Add(turAdi);
            }
        }

        return turler;
    }

    private static List<string> TurAdlariniOku(JsonElement oge)
    {
        var turler = new List<string>();
        if (!oge.TryGetProperty("genres", out var dizi) || dizi.ValueKind != JsonValueKind.Array)
            return turler;

        foreach (var tur in dizi.EnumerateArray())
        {
            string? ad = MetinOku(tur, "name");
            if (!string.IsNullOrWhiteSpace(ad))
                turler.Add(ad);
        }

        return turler;
    }

    private static void SaglayiciListesiEkle(
        JsonElement ulkeNesnesi,
        string kategoriAlani,
        string turEtiketi,
        string? baglanti,
        List<PlatformBilgisi> hedef)
    {
        if (!ulkeNesnesi.TryGetProperty(kategoriAlani, out var dizi) || dizi.ValueKind != JsonValueKind.Array)
            return;

        foreach (var saglayici in dizi.EnumerateArray())
        {
            string? ad = MetinOku(saglayici, "provider_name");
            if (string.IsNullOrWhiteSpace(ad))
                continue;

            hedef.Add(new PlatformBilgisi
            {
                PlatformAdi = ad,
                Tur = turEtiketi,
                Baglanti = baglanti
            });
        }
    }
}

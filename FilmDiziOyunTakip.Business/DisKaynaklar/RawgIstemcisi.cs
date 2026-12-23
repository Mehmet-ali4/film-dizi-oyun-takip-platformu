using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Data.Ayarlar;
using FilmDiziOyunTakip.Entities.Enums;
using Microsoft.Extensions.Configuration;

namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// RAWG REST API istemcisi (oyun arama, detay, mağaza ve platform bilgileri).
/// RAWG güvenilir fiyat verisi sunmadığı için fiyat hiçbir zaman okunmaz.
/// </summary>
public partial class RawgIstemcisi : DisKaynakIstemciTabani, IDisKaynakIstemcisi
{
    private const string KaynakAdi = "RAWG";
    private const string TabanUrl = "https://api.rawg.io/api";

    // /games/{id}/stores yanıtı yalnızca store_id döndürdüğü için bilinen RAWG mağaza ID'leri.
    private static readonly Dictionary<int, string> RawgMagazaIdleri = new()
    {
        [1] = "Steam",
        [2] = "Xbox Store",
        [3] = "PlayStation Store",
        [4] = "App Store",
        [5] = "GOG",
        [6] = "Nintendo Store",
        [7] = "Xbox 360 Store",
        [8] = "Google Play",
        [9] = "itch.io",
        [11] = "Epic Games"
    };

    private readonly Func<string> _apiKeyGetir;

    /// <summary>Anahtarı doğrudan alıp anında doğrular (birim testleri ve doğrudan kullanım için).</summary>
    public RawgIstemcisi(HttpClient httpClient, string apiKey, TimeSpan? zamanAsimi = null)
        : base(httpClient, zamanAsimi)
    {
        string dogrulanmis = AyarYukleyici.ZorunluDegerDogrula(apiKey, AyarYukleyici.RawgApiKeyAnahtari);
        _apiKeyGetir = () => dogrulanmis;
    }

    /// <summary>Anahtarı istek anında IConfiguration'dan okur (eksikse uygulama açılışta çökmez).</summary>
    public RawgIstemcisi(HttpClient httpClient, IConfiguration ayarlar, TimeSpan? zamanAsimi = null)
        : base(httpClient, zamanAsimi)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        _apiKeyGetir = () => AyarYukleyici.RawgAnahtariGetir(ayarlar);
    }

    public async Task<List<AramaSonucu>> AraAsync(string sorgu)
    {
        if (string.IsNullOrWhiteSpace(sorgu))
            return [];

        string key = AnahtarAl();
        string url = $"{TabanUrl}/games?key={Uri.EscapeDataString(key)}&search={Uri.EscapeDataString(sorgu.Trim())}&page_size=15";
        return await OyunListesiGetirAsync(url);
    }

    public async Task<List<AramaSonucu>> ListeGetirAsync(KesfetKategorisi kategori)
    {
        if (kategori is KesfetKategorisi.Filmler or KesfetKategorisi.Diziler)
            return [];

        string key = Uri.EscapeDataString(AnahtarAl());
        string url = kategori switch
        {
            KesfetKategorisi.EnYuksekPuanli =>
                $"{TabanUrl}/games?key={key}&ordering=-rating&page_size=15",
            KesfetKategorisi.YakindaCikacaklar =>
                $"{TabanUrl}/games?key={key}&dates={DateTime.Today:yyyy-MM-dd},{DateTime.Today.AddDays(180):yyyy-MM-dd}&ordering=-added&page_size=15",
            // Populer, Tumu, Oyunlar, TrendOlanlar: kullanıcıların en çok eklediği popüler oyunlar.
            _ =>
                $"{TabanUrl}/games?key={key}&ordering=-added&page_size=15"
        };

        return await OyunListesiGetirAsync(url);
    }

    private async Task<List<AramaSonucu>> OyunListesiGetirAsync(string url)
    {
        using var istek = IstekOlustur(url);
        using var json = await JsonGetirAsync(istek, KaynakAdi);

        var sonuclar = new List<AramaSonucu>();
        if (!json.RootElement.TryGetProperty("results", out var dizi) || dizi.ValueKind != JsonValueKind.Array)
            return sonuclar;

        foreach (var oge in dizi.EnumerateArray())
        {
            int? id = TamSayiOku(oge, "id");
            string? baslik = MetinOku(oge, "name");
            if (id is null || string.IsNullOrWhiteSpace(baslik))
                continue;

            double? puan = OndalikOku(oge, "rating");
            sonuclar.Add(new AramaSonucu
            {
                DisId = $"rawg:{id}",
                Baslik = baslik,
                Yil = TarihtenYilOku(MetinOku(oge, "released")),
                PosterUrl = MetinOku(oge, "background_image"),
                IcerikTipi = IcerikTipi.Oyun,
                Puan = puan > 0 ? Math.Round(puan.Value, 1) : null,
                PuanKaynagi = puan > 0 ? KaynakAdi : null,
                Turler = TurAdlariniOku(oge)
            });
        }

        return sonuclar;
    }

    public async Task<DisIcerikDetayi> DetayGetirAsync(string disId)
    {
        string oyunId = OyunIdCozumle(disId);
        string key = AnahtarAl();
        string url = $"{TabanUrl}/games/{Uri.EscapeDataString(oyunId)}?key={Uri.EscapeDataString(key)}";

        using var istek = IstekOlustur(url);
        using var json = await JsonGetirAsync(istek, KaynakAdi);

        var kok = json.RootElement;
        string? baslik = MetinOku(kok, "name");
        if (string.IsNullOrWhiteSpace(baslik))
            throw new DisKaynakHatasi("RAWG detay yanıtında oyun başlığı bulunamadı.");

        string? ozet = MetinOku(kok, "description_raw");
        if (string.IsNullOrWhiteSpace(ozet))
            ozet = HtmlEtiketleriniTemizle(MetinOku(kok, "description"));

        int? oynanisSaati = TamSayiOku(kok, "playtime");
        double? puan = OndalikOku(kok, "rating");

        return new DisIcerikDetayi
        {
            DisId = $"rawg:{oyunId}",
            Baslik = baslik,
            Yil = TarihtenYilOku(MetinOku(kok, "released")),
            PosterUrl = MetinOku(kok, "background_image"),
            Ozet = ozet,
            IcerikTipi = IcerikTipi.Oyun,
            Puan = puan > 0 ? Math.Round(puan.Value, 1) : null,
            PuanKaynagi = puan > 0 ? KaynakAdi : null,
            Turler = TurAdlariniOku(kok),
            HedefSaat = oynanisSaati > 0 ? oynanisSaati : null
        };
    }

    public async Task<List<PlatformBilgisi>> PlatformlariGetirAsync(string disId)
    {
        string oyunId = OyunIdCozumle(disId);
        string key = AnahtarAl();
        string encodedId = Uri.EscapeDataString(oyunId);
        string encodedKey = Uri.EscapeDataString(key);

        using var magazaIstek = IstekOlustur($"{TabanUrl}/games/{encodedId}/stores?key={encodedKey}");
        using var magazaJson = await JsonGetirAsync(magazaIstek, KaynakAdi);

        using var detayIstek = IstekOlustur($"{TabanUrl}/games/{encodedId}?key={encodedKey}");
        using var detayJson = await JsonGetirAsync(detayIstek, KaynakAdi);

        var sonuc = new List<PlatformBilgisi>();
        var eklenenler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1) /stores yanıtından mağaza bağlantıları (URL'li öncelikli kayıtlar).
        var magazaUrlSozlugu = new Dictionary<int, string?>();
        if (magazaJson.RootElement.TryGetProperty("results", out var magazaSonuclari)
            && magazaSonuclari.ValueKind == JsonValueKind.Array)
        {
            foreach (var kayit in magazaSonuclari.EnumerateArray())
            {
                int? magazaId = StoreIdOku(kayit);
                string? url = MetinOku(kayit, "url");
                if (magazaId is null)
                    continue;

                magazaUrlSozlugu[magazaId.Value] = url;
                if (RawgMagazaIdleri.TryGetValue(magazaId.Value, out string? magazaAdi)
                    && eklenenler.Add(magazaAdi))
                {
                    sonuc.Add(new PlatformBilgisi
                    {
                        PlatformAdi = magazaAdi,
                        Tur = "Mağaza",
                        Baglanti = url
                    });
                }
            }
        }

        // 2) Detay yanıtındaki mağaza adları (bilinmeyen store_id'ler de adıyla yakalanır).
        if (detayJson.RootElement.TryGetProperty("stores", out var detayMagazalar)
            && detayMagazalar.ValueKind == JsonValueKind.Array)
        {
            foreach (var sarili in detayMagazalar.EnumerateArray())
            {
                if (!sarili.TryGetProperty("store", out var magaza) || magaza.ValueKind != JsonValueKind.Object)
                    continue;

                string? ad = MetinOku(magaza, "name");
                if (string.IsNullOrWhiteSpace(ad))
                    continue;

                int? id = TamSayiOku(magaza, "id");
                string? url = id is not null && magazaUrlSozlugu.TryGetValue(id.Value, out var u) ? u : null;

                if (eklenenler.Add(ad))
                {
                    sonuc.Add(new PlatformBilgisi
                    {
                        PlatformAdi = ad,
                        Tur = "Mağaza",
                        Baglanti = url
                    });
                }
            }
        }

        // 3) Detay yanıtındaki platformlar (PlayStation 5, Xbox Series S/X vb.).
        if (detayJson.RootElement.TryGetProperty("platforms", out var detayPlatformlar)
            && detayPlatformlar.ValueKind == JsonValueKind.Array)
        {
            foreach (var sarili in detayPlatformlar.EnumerateArray())
            {
                if (!sarili.TryGetProperty("platform", out var platform) || platform.ValueKind != JsonValueKind.Object)
                    continue;

                string? ad = MetinOku(platform, "name");
                if (string.IsNullOrWhiteSpace(ad) || !eklenenler.Add(ad))
                    continue;

                sonuc.Add(new PlatformBilgisi
                {
                    PlatformAdi = ad,
                    Tur = "Platform",
                    Baglanti = null
                });
            }
        }

        return sonuc;
    }

    public Task<List<ToplulukYorumu>> YorumlariGetirAsync(string disId)
    {
        // RAWG resmi OpenAPI şemasında metin tabanlı kullanıcı yorumu uç noktası (/games/{id}/reviews)
        // bulunmadığı için ağ isteği yapmadan boş liste döner.
        return Task.FromResult(new List<ToplulukYorumu>());
    }

    private string AnahtarAl()
    {
        try
        {
            return _apiKeyGetir();
        }
        catch (AyarHatasi ex)
        {
            throw new DisKaynakHatasi(ex.Message, icHata: ex);
        }
    }

    private static HttpRequestMessage IstekOlustur(string url)
    {
        var istek = new HttpRequestMessage(HttpMethod.Get, url);
        istek.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return istek;
    }

    private static string OyunIdCozumle(string disId)
    {
        if (string.IsNullOrWhiteSpace(disId))
            throw new DisKaynakHatasi("Geçersiz RAWG oyun kimliği.");

        string temiz = disId.Trim();
        if (temiz.StartsWith("rawg:", StringComparison.OrdinalIgnoreCase))
            temiz = temiz[5..].Trim();

        if (string.IsNullOrWhiteSpace(temiz))
            throw new DisKaynakHatasi("Geçersiz RAWG oyun kimliği.");

        return temiz;
    }

    private static int? StoreIdOku(JsonElement oge)
    {
        if (!oge.TryGetProperty("store_id", out var eleman))
            return null;

        if (eleman.ValueKind == JsonValueKind.Number && eleman.TryGetInt32(out int sayi))
            return sayi;

        if (eleman.ValueKind == JsonValueKind.String && int.TryParse(eleman.GetString(), out int metinSayi))
            return metinSayi;

        return null;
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

    private static string? HtmlEtiketleriniTemizle(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return null;

        string temiz = HtmlEtiketRegex().Replace(html, " ").Trim();
        return string.IsNullOrWhiteSpace(temiz) ? null : temiz;
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlEtiketRegex();
}

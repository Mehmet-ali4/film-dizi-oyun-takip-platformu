using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Data.Ayarlar;
using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.YapayZeka;

/// <summary>
/// Google Gemini REST API stratejisi.
/// Anahtar URL'de değil "x-goog-api-key" başlığında gönderilir; model adı ayardan gelir.
/// </summary>
public class GeminiServisi : YapayZekaServisiTabani
{
    private const string SaglayiciAdi = "Gemini";
    private const string TabanUrl = "https://generativelanguage.googleapis.com/v1beta/models";

    private readonly string _apiKey;
    private readonly string _model;

    public GeminiServisi(
        HttpClient httpClient,
        string apiKey,
        string model,
        IIcerikServisi icerikServisi,
        IRepository<Tur> turRepository,
        IRepository<Platform> platformRepository,
        TimeSpan? zamanAsimi = null)
        : base(httpClient, icerikServisi, turRepository, platformRepository, zamanAsimi)
    {
        _apiKey = AyarYukleyici.ZorunluDegerDogrula(apiKey, AyarYukleyici.AiApiKeyAnahtari);
        _model = AyarYukleyici.ZorunluDegerDogrula(model, AyarYukleyici.AiModelAnahtari);
    }

    protected override async Task<string> MetinUretAsync(string sistemTalimati, string kullaniciMesaji)
    {
        string url = $"{TabanUrl}/{Uri.EscapeDataString(_model)}:generateContent";

        var govdeNesnesi = new
        {
            system_instruction = new
            {
                parts = new[] { new { text = sistemTalimati } }
            },
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = kullaniciMesaji } }
                }
            }
        };

        string govdeJson = JsonSerializer.Serialize(govdeNesnesi);
        using var json = await JsonGonderAsync(() =>
        {
            var istek = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(govdeJson, Encoding.UTF8, "application/json")
            };
            istek.Headers.Add("x-goog-api-key", _apiKey);
            istek.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return istek;
        }, SaglayiciAdi);

        if (!json.RootElement.TryGetProperty("candidates", out var adaylar)
            || adaylar.ValueKind != JsonValueKind.Array
            || adaylar.GetArrayLength() == 0)
        {
            throw new YapayZekaHatasi("Gemini yanıtında içerik bulunamadı.");
        }

        var parcaMetinleri = new List<string>();
        var ilkAday = adaylar[0];
        if (ilkAday.TryGetProperty("content", out var content)
            && content.TryGetProperty("parts", out var parts)
            && parts.ValueKind == JsonValueKind.Array)
        {
            foreach (var parca in parts.EnumerateArray())
            {
                if (parca.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                {
                    string? parcaMetni = text.GetString();
                    if (!string.IsNullOrWhiteSpace(parcaMetni))
                        parcaMetinleri.Add(parcaMetni);
                }
            }
        }

        if (parcaMetinleri.Count == 0)
            throw new YapayZekaHatasi("Gemini yanıtında metin içeriği bulunamadı.");

        return string.Join('\n', parcaMetinleri);
    }
}

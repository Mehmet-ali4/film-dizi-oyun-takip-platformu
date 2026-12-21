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
/// Anthropic Claude Messages API stratejisi.
/// Anahtar "x-api-key" başlığında gönderilir; model adı ayardan gelir.
/// </summary>
public class ClaudeServisi : YapayZekaServisiTabani
{
    private const string SaglayiciAdi = "Claude";
    private const string EndpointUrl = "https://api.anthropic.com/v1/messages";
    private const string AnthropicVersiyon = "2023-06-01";
    private const int MaksToken = 1024;

    private readonly string _apiKey;
    private readonly string _model;

    public ClaudeServisi(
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
        var govdeNesnesi = new
        {
            model = _model,
            max_tokens = MaksToken,
            system = sistemTalimati,
            messages = new[]
            {
                new { role = "user", content = kullaniciMesaji }
            }
        };

        string govdeJson = JsonSerializer.Serialize(govdeNesnesi);
        using var json = await JsonGonderAsync(() =>
        {
            var istek = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            {
                Content = new StringContent(govdeJson, Encoding.UTF8, "application/json")
            };
            istek.Headers.Add("x-api-key", _apiKey);
            istek.Headers.Add("anthropic-version", AnthropicVersiyon);
            istek.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return istek;
        }, SaglayiciAdi);

        if (!json.RootElement.TryGetProperty("content", out var bloklar)
            || bloklar.ValueKind != JsonValueKind.Array)
        {
            throw new YapayZekaHatasi("Claude yanıtında içerik bulunamadı.");
        }

        var metinParcalari = new List<string>();
        foreach (var blok in bloklar.EnumerateArray())
        {
            if (blok.ValueKind != JsonValueKind.Object)
                continue;

            if (blok.TryGetProperty("type", out var tip)
                && tip.ValueKind == JsonValueKind.String
                && tip.GetString() == "text"
                && blok.TryGetProperty("text", out var text)
                && text.ValueKind == JsonValueKind.String)
            {
                string? metin = text.GetString();
                if (!string.IsNullOrWhiteSpace(metin))
                    metinParcalari.Add(metin);
            }
        }

        if (metinParcalari.Count == 0)
            throw new YapayZekaHatasi("Claude yanıtında metin içeriği bulunamadı.");

        return string.Join('\n', metinParcalari);
    }
}

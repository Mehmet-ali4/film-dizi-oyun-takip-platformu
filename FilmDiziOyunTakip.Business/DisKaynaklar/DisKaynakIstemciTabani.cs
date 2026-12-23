using System.Net;
using System.Text.Json;
using FilmDiziOyunTakip.Business.Hatalar;

namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// Harici API istemcilerinin (TMDB, RAWG) ortak taban sınıfı (KALITIM).
/// Paylaşılan HttpClient örneğini dışarıdan alır, zaman aşımını istek bazlı uygular
/// ve ağ/HTTP/JSON hatalarını Türkçe mesajlı DisKaynakHatasi'na dönüştürür.
/// </summary>
public abstract class DisKaynakIstemciTabani
{
    private static readonly TimeSpan VarsayilanZamanAsimi = TimeSpan.FromSeconds(15);

    protected readonly HttpClient Http;
    private readonly TimeSpan _zamanAsimi;

    protected DisKaynakIstemciTabani(HttpClient httpClient, TimeSpan? zamanAsimi = null)
    {
        Http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _zamanAsimi = zamanAsimi ?? VarsayilanZamanAsimi;
    }

    /// <summary>
    /// HTTP isteğini zaman aşımıyla gönderir ve kök JSON nesnesini döner.
    /// Paylaşılan HttpClient.Timeout değiştirilmez; her istek kendi CancellationToken'ını kullanır.
    /// </summary>
    protected async Task<JsonDocument> JsonGetirAsync(HttpRequestMessage istek, string kaynakAdi)
    {
        using var cts = new CancellationTokenSource(_zamanAsimi);
        HttpResponseMessage yanit;

        try
        {
            yanit = await Http.SendAsync(istek, cts.Token);
        }
        catch (OperationCanceledException)
        {
            throw new DisKaynakHatasi($"{kaynakAdi} isteği zaman aşımına uğradı. İnternet bağlantınızı kontrol edin.");
        }
        catch (TimeoutException)
        {
            throw new DisKaynakHatasi($"{kaynakAdi} isteği zaman aşımına uğradı. İnternet bağlantınızı kontrol edin.");
        }
        catch (HttpRequestException)
        {
            // URL içinde sorgu parametresi (örn. RAWG api key) olabileceğinden InnerException sızdırılmaz.
            throw new DisKaynakHatasi($"{kaynakAdi} servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.");
        }

        using (yanit)
        {
            if (!yanit.IsSuccessStatusCode)
            {
                string mesaj = yanit.StatusCode switch
                {
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                        $"{kaynakAdi} kimlik doğrulaması başarısız. Lütfen appsettings.json içindeki API anahtarınızı kontrol edin.",
                    HttpStatusCode.NotFound =>
                        $"{kaynakAdi} üzerinde aranan içerik bulunamadı.",
                    (HttpStatusCode)429 =>
                        $"{kaynakAdi} istek sınırı aşıldı (çok fazla istek). Lütfen biraz bekleyip tekrar deneyin.",
                    _ =>
                        $"{kaynakAdi} servisi hatası (HTTP {(int)yanit.StatusCode})."
                };

                throw new DisKaynakHatasi(mesaj, yanit.StatusCode);
            }

            string govde;
            try
            {
                govde = await yanit.Content.ReadAsStringAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                throw new DisKaynakHatasi($"{kaynakAdi} yanıtı okunurken zaman aşımına uğradı.");
            }
            catch (HttpRequestException)
            {
                throw new DisKaynakHatasi($"{kaynakAdi} yanıtı alınırken bağlantı kesildi.");
            }

            try
            {
                var dokuman = JsonDocument.Parse(govde);
                if (dokuman.RootElement.ValueKind != JsonValueKind.Object)
                {
                    dokuman.Dispose();
                    throw new DisKaynakHatasi($"{kaynakAdi} servisinden geçersiz (bozuk JSON) yanıt geldi.");
                }

                return dokuman;
            }
            catch (JsonException)
            {
                throw new DisKaynakHatasi($"{kaynakAdi} servisinden geçersiz (bozuk JSON) yanıt geldi.");
            }
        }
    }

    protected static string? MetinOku(JsonElement nesne, string alanAdi)
    {
        if (nesne.ValueKind == JsonValueKind.Object
            && nesne.TryGetProperty(alanAdi, out var eleman)
            && eleman.ValueKind == JsonValueKind.String)
        {
            string? deger = eleman.GetString();
            return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
        }

        return null;
    }

    protected static int? TamSayiOku(JsonElement nesne, string alanAdi)
    {
        if (nesne.ValueKind == JsonValueKind.Object
            && nesne.TryGetProperty(alanAdi, out var eleman)
            && eleman.ValueKind == JsonValueKind.Number
            && eleman.TryGetInt32(out int deger))
        {
            return deger;
        }

        return null;
    }

    protected static double? OndalikOku(JsonElement nesne, string alanAdi)
    {
        if (nesne.ValueKind == JsonValueKind.Object
            && nesne.TryGetProperty(alanAdi, out var eleman)
            && eleman.ValueKind == JsonValueKind.Number
            && eleman.TryGetDouble(out double deger))
        {
            return deger;
        }

        return null;
    }

    protected static int? TarihtenYilOku(string? tarihMetni)
    {
        if (string.IsNullOrWhiteSpace(tarihMetni) || tarihMetni.Length < 4)
            return null;

        return int.TryParse(tarihMetni.AsSpan(0, 4), out int yil) && yil >= 1888 ? yil : null;
    }
}

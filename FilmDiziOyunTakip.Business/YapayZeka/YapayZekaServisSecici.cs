using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Data.Ayarlar;
using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Varliklar;
using Microsoft.Extensions.Configuration;

namespace FilmDiziOyunTakip.Business.YapayZeka;

/// <summary>
/// FACTORY / STRATEGY seçicisi: appsettings.json içindeki "Ai:Saglayici" değerine göre
/// uygun IYapayZekaServisi uygulamasını (Gemini veya Claude) oluşturur.
/// </summary>
public static class YapayZekaServisSecici
{
    public static IYapayZekaServisi Olustur(
        IConfiguration ayarlar,
        HttpClient httpClient,
        IIcerikServisi icerikServisi,
        IRepository<Tur> turRepository,
        IRepository<Platform> platformRepository,
        TimeSpan? zamanAsimi = null)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);

        AiAyarlari ai;
        try
        {
            ai = AyarYukleyici.AiAyarlariGetir(ayarlar);
        }
        catch (AyarHatasi ex)
        {
            throw new YapayZekaHatasi(ex.Message, icHata: ex);
        }

        return ai.Saglayici.ToLowerInvariant() switch
        {
            "gemini" => new GeminiServisi(
                httpClient, ai.ApiKey, ai.Model, icerikServisi, turRepository, platformRepository, zamanAsimi),
            "claude" or "anthropic" => new ClaudeServisi(
                httpClient, ai.ApiKey, ai.Model, icerikServisi, turRepository, platformRepository, zamanAsimi),
            _ => throw new YapayZekaHatasi(
                $"Desteklenmeyen yapay zeka sağlayıcısı: '{ai.Saglayici}'. Geçerli değerler: 'Gemini' veya 'Claude'.")
        };
    }

    /// <summary>
    /// Uygulama açılışında AI anahtarı henüz girilmemişken çökmemesi için gecikmeli
    /// (Proxy) sarmalayıcı döner; ayar doğrulaması ilk AI çağrısında yapılır.
    /// </summary>
    public static IYapayZekaServisi OlusturGecikmeli(
        IConfiguration ayarlar,
        HttpClient httpClient,
        IIcerikServisi icerikServisi,
        IRepository<Tur> turRepository,
        IRepository<Platform> platformRepository,
        TimeSpan? zamanAsimi = null)
    {
        return new GecikmeliYapayZekaServisi(() =>
            Olustur(ayarlar, httpClient, icerikServisi, turRepository, platformRepository, zamanAsimi));
    }

    private sealed class GecikmeliYapayZekaServisi(Func<IYapayZekaServisi> fabrika) : IYapayZekaServisi
    {
        private IYapayZekaServisi? _gercek;

        private IYapayZekaServisi GercekGetir() => _gercek ??= fabrika();

        public Task<List<OneriSonucu>> OneriAlAsync(int adet = 5) =>
            GercekGetir().OneriAlAsync(adet);

        public Task<AramaFiltresi> DogalDilFiltresiCozumleAsync(string kullaniciSorgusu) =>
            GercekGetir().DogalDilFiltresiCozumleAsync(kullaniciSorgusu);

        public Task<List<Icerik>> DogalDilIleAraAsync(string kullaniciSorgusu) =>
            GercekGetir().DogalDilIleAraAsync(kullaniciSorgusu);

        public Task<DogalDilAramaSonucu> DogalDilIleDetayliAraAsync(string kullaniciSorgusu) =>
            GercekGetir().DogalDilIleDetayliAraAsync(kullaniciSorgusu);
    }
}

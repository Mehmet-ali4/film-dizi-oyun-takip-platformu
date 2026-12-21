using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.YapayZeka;

/// <summary>
/// Yapay zeka servisi sözleşmesi (STRATEGY deseninin ortak arayüzü).
/// GeminiServisi ve ClaudeServisi bu arayüzü uygular; istemci kod hangi sağlayıcının
/// çalıştığını bilmez.
/// </summary>
public interface IYapayZekaServisi
{
    /// <summary>Kullanıcının kütüphane özetine göre kişisel içerik önerileri üretir.</summary>
    Task<List<OneriSonucu>> OneriAlAsync(int adet = 5);

    /// <summary>Doğal dil sorgusunu doğrulanmış bir AramaFiltresi nesnesine çevirir.</summary>
    Task<AramaFiltresi> DogalDilFiltresiCozumleAsync(string kullaniciSorgusu);

    /// <summary>Doğal dil sorgusunu filtreye çevirip kendi veritabanımızda sorgular.</summary>
    Task<List<Icerik>> DogalDilIleAraAsync(string kullaniciSorgusu);

    /// <summary>
    /// Doğal dil sorgusunu tek AI çağrısıyla çözer; hem anlaşılan filtreyi
    /// hem veritabanından gelen sonuçları birlikte döndürür.
    /// </summary>
    Task<DogalDilAramaSonucu> DogalDilIleDetayliAraAsync(string kullaniciSorgusu);
}

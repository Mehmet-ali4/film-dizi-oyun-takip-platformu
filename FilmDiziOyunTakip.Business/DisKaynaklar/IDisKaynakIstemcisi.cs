namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// Harici içerik sağlayıcıları (TMDB, RAWG) için ortak sözleşme (Soyutlama / Çok Biçimlilik).
/// DisKaynakServisi hangi API ile konuştuğunu bilmeden aynı metotları çağırır.
/// </summary>
public interface IDisKaynakIstemcisi
{
    Task<List<AramaSonucu>> AraAsync(string sorgu);
    Task<DisIcerikDetayi> DetayGetirAsync(string disId);
    Task<List<PlatformBilgisi>> PlatformlariGetirAsync(string disId);
}

namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// Harici içerik sağlayıcıları (TMDB, RAWG) için ortak sözleşme (Soyutlama / Çok Biçimlilik).
/// DisKaynakServisi hangi API ile konuştuğunu bilmeden aynı metotları çağırır.
/// </summary>
public interface IDisKaynakIstemcisi
{
    Task<List<AramaSonucu>> AraAsync(string sorgu);
    Task<List<AramaSonucu>> ListeGetirAsync(KesfetKategorisi kategori);
    Task<DisIcerikDetayi> DetayGetirAsync(string disId);
    Task<List<PlatformBilgisi>> PlatformlariGetirAsync(string disId);

    /// <summary>
    /// İçerik için salt okunur topluluk yorumlarını (ilk sayfa, en fazla 20) getirir.
    /// Desteklemeyen kaynaklarda (örn. RAWG) boş liste döner.
    /// </summary>
    Task<List<ToplulukYorumu>> YorumlariGetirAsync(string disId);
}

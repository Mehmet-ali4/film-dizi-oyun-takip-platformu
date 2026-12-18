namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// Bir içeriğin hangi platform/mağazada bulunduğunu belirten DTO.
/// Fiyat verisine güvenilmediği için bu DTO fiyat alanı taşımaz; yalnızca
/// TMDB/RAWG kaynaklı bulunabilirlik bilgisini tutar.
/// </summary>
public class PlatformBilgisi
{
    public string PlatformAdi { get; set; } = string.Empty;

    /// <summary>Örn: "Abonelik", "Kiralama", "Satın Alma", "Mağaza", "Konsol".</summary>
    public string Tur { get; set; } = string.Empty;

    public string? Baglanti { get; set; }
}

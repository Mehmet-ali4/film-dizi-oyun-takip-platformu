namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// TMDB topluluk yorumunu temsil eden salt okunur veri transfer nesnesi (DTO).
/// Veritabanına kaydedilmez ve kullanıcının kendi Inceleme / ortalama puanına karışmaz.
/// </summary>
public sealed class ToplulukYorumu
{
    public string Yazar { get; init; } = "Anonim";
    public string Metin { get; init; } = string.Empty;
    public DateTime? Tarih { get; init; }

    /// <summary>10 üzerinden topluluk puanı; yazar puan vermemişse null.</summary>
    public double? Puan { get; init; }

    /// <summary>Yorumun ISO 639-1 dil kodu (örn. "en", "tr"); yoksa null.</summary>
    public string? Dil { get; init; }
}

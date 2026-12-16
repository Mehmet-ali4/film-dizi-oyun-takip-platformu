namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>
/// Icerik - Tur çoka çok ara tablosu. Anahtar: (IcerikId, TurId).
/// Ek alanı yok; ileride ihtiyaç olursa eklenebilsin diye açık sınıf olarak tanımlandı.
/// </summary>
public class IcerikTur
{
    public int IcerikId { get; set; }
    public Icerik Icerik { get; set; } = null!;

    public int TurId { get; set; }
    public Tur Tur { get; set; } = null!;
}

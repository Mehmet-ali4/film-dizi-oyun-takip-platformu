using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>
/// Icerik - Platform çoka çok ara tablosu. Anahtar: (IcerikId, PlatformId).
/// Ek bilgi taşıdığı için (fiyat, bağlantı) açık bir sınıf olarak modellendi.
/// </summary>
public class IcerikPlatform
{
    private decimal? _fiyat;

    public int IcerikId { get; set; }
    public Icerik Icerik { get; set; } = null!;

    public int PlatformId { get; set; }
    public Platform Platform { get; set; } = null!;

    /// <summary>
    /// Satın alma/kiralama fiyatı (abonelikle izleniyorsa boş).
    /// Para birimi için double değil decimal: double ikili kayan nokta olduğu için
    /// 0.1 gibi değerleri tam tutamaz, decimal ise ondalık hassasiyette tutar.
    /// </summary>
    public decimal? Fiyat
    {
        get => _fiyat;
        set
        {
            if (value < 0)
                throw new DogrulamaHatasi(nameof(Fiyat), "Fiyat negatif olamaz.");
            _fiyat = value;
        }
    }

    /// <summary>İçeriğin platformdaki sayfasının adresi (opsiyonel).</summary>
    public string? Baglanti { get; set; }

    /// <summary>Fiyat/bağlantı bilgisinin en son ne zaman güncellendiği.</summary>
    public DateTime SonGuncelleme { get; set; } = DateTime.Now;
}

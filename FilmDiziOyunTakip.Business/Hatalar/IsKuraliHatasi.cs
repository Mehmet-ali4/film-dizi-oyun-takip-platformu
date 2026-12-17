namespace FilmDiziOyunTakip.Business.Hatalar;

/// <summary>
/// İş kuralı ihlali: kullanıcının düzeltebileceği hatalar.
/// Örn: aynı içerik zaten var, silinecek kayıt bulunamadı, puan 1-10 dışında
/// (varlıklardaki DogrulamaHatasi bu tipe sarılarak iletilir).
/// </summary>
public class IsKuraliHatasi : ServisHatasi
{
    public IsKuraliHatasi(string mesaj, Exception? icHata = null) : base(mesaj, icHata)
    {
    }
}

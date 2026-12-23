using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>
/// İçerik işlemlerinin sözleşmesi. UI somut sınıfı değil bu arayüzü kullanır.
/// Tüm metotlar hata durumunda ServisHatasi (IsKuraliHatasi / VeriErisimHatasi) fırlatır.
/// </summary>
public interface IIcerikServisi
{
    Task<Icerik> EkleAsync(Icerik icerik);
    Task GuncelleAsync(Icerik icerik);
    Task SilAsync(int icerikId);

    /// <summary>İçeriği ilişkili verileriyle getirir; yoksa IsKuraliHatasi.</summary>
    Task<Icerik> GetirAsync(int icerikId);
    Task<List<Icerik>> ListeleAsync();
    Task<List<Icerik>> AraAsync(string metin);
    Task<List<Icerik>> FiltreleAsync(
        IzlemeDurumu? durum = null,
        IcerikTipi? tip = null,
        int? turId = null,
        int? platformId = null);

    /// <summary>
    /// İlerlemeyi günceller. Değerin anlamı tipe göre değişir:
    /// film: izlenen dakika, dizi: izlenen bölüm, oyun: oynanan saat.
    /// Durum otomatik ayarlanır ve bir ilerleme kaydı eklenir.
    /// </summary>
    Task<IlerlemeKaydi> IlerlemeGuncelleAsync(int icerikId, double deger, string? not = null);

    /// <summary>
    /// Süresi bilinmeyen film gibi sayısal değer girilemeyen durumlarda doğrudan
    /// tamamlandı / izlenecek bilgisini günceller ve ilerleme kaydı ekler.
    /// </summary>
    Task<IlerlemeKaydi> TamamlanmaDurumuGuncelleAsync(int icerikId, bool tamamlandi, string? not = null);

    /// <summary>Platform atar; zaten atanmışsa fiyat/bağlantı bilgisini günceller.</summary>
    Task PlatformAtaAsync(int icerikId, int platformId, decimal? fiyat = null, string? baglanti = null);
    Task PlatformKaldirAsync(int icerikId, int platformId);

    Task TurAtaAsync(int icerikId, int turId);
    Task TurKaldirAsync(int icerikId, int turId);

    Task<List<Tur>> TurleriListeleAsync();
    Task<List<Platform>> PlatformlariListeleAsync();
}

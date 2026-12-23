using FilmDiziOyunTakip.Business.DisKaynaklar;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>
/// Harici kaynaklardan (TMDB / RAWG) arama, içeriği kütüphaneye aktarma ve
/// 7 günlük platform önbelleğini yönetme sözleşmesi.
/// Platform bilgisi yalnızca TMDB/RAWG'den alınır; yapay zekadan ASLA istenmez.
/// </summary>
public interface IDisKaynakServisi
{
    Task<List<AramaSonucu>> FilmDiziAraAsync(string sorgu);
    Task<List<AramaSonucu>> OyunAraAsync(string sorgu);

    /// <summary>
    /// Keşfet kategorisi için içerik listesi getirir (10 dakika bellek önbellekli).
    /// </summary>
    Task<List<AramaSonucu>> KesfetListesiGetirAsync(KesfetKategorisi kategori, bool zorlaYenile = false);

    /// <summary>Seçilen arama sonucunun platform/mağaza bilgilerini dış kaynaktan getirir.</summary>
    Task<List<PlatformBilgisi>> PlatformlariGetirAsync(AramaSonucu secim);

    /// <summary>
    /// Seçilen arama sonucunun detay ve platformlarını çeker, uygun Film/Dizi/Oyun
    /// nesnesini oluşturur ve kütüphaneye ekler. Tekrar varsa IsKuraliHatasi fırlatır.
    /// </summary>
    Task<Icerik> KutuphaneyeAktarAsync(AramaSonucu secim);

    /// <summary>
    /// İçeriğin platform bilgisinin yenilenmesi gerekip gerekmediğini söyler
    /// (dış kaynaklı ve hiç platform yoksa ya da en eski kayıt 7 günden eskiyse true).
    /// </summary>
    bool PlatformYenilemeGerekliMi(Icerik icerik);

    /// <summary>7 günlük önbellek dolmuşsa platformları yeniler (true); tazeyse ağa gitmez (false).</summary>
    Task<bool> GerekirsePlatformlariYenileAsync(int icerikId);

    /// <summary>Önbellek süresine bakmadan platform bilgilerini dış kaynaktan yeniler.</summary>
    Task PlatformlariZorlaYenileAsync(int icerikId);

    /// <summary>
    /// Film veya dizi için TMDB topluluk yorumlarını salt okunur olarak getirir (10 dk bellek önbellekli).
    /// Veritabanına kaydedilmez. Oyun veya dış kaynak kimliği olmayan içerikte boş liste döner.
    /// </summary>
    Task<List<ToplulukYorumu>> ToplulukYorumlariniGetirAsync(
        string? disKaynakId,
        Entities.Enums.IcerikTipi tip,
        bool zorlaYenile = false);
}

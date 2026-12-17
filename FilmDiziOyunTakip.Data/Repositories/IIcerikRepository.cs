using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Data.Repositories;

/// <summary>
/// İçeriğe özgü sorgular. IRepository&lt;Icerik&gt;'in tüm CRUD metotlarını miras alır
/// (interface kalıtımı) ve üzerine filtreleme/arama metotları ekler.
/// Servisler somut sınıfı değil bu arayüzü tanır; böylece test için sahte bir
/// repository verilebilir.
/// </summary>
public interface IIcerikRepository : IRepository<Icerik>
{
    /// <summary>Verilen kriterlere göre filtreler; null olan kriter dikkate alınmaz.</summary>
    Task<List<Icerik>> FiltreleAsync(
        IzlemeDurumu? durum = null,
        IcerikTipi? tip = null,
        int? turId = null,
        int? platformId = null);

    /// <summary>Başlık veya açıklamada metni geçen içerikleri getirir.</summary>
    Task<List<Icerik>> AraAsync(string metin);

    /// <summary>Bir özel listedeki içerikleri, listeye eklenme sırasıyla getirir.</summary>
    Task<List<Icerik>> ListedekileriGetirAsync(int listeId);

    /// <summary>Verilen id'de bir içerik kayıtlı mı? Nesneyi belleğe yüklemeden kontrol eder.</summary>
    Task<bool> VarMiAsync(int id);

    /// <summary>
    /// Aynı içerik zaten kayıtlı mı? Aynı tipte aynı DisKaynakId varsa tekrardır;
    /// DisKaynakId yoksa aynı Tip + Başlık (büyük/küçük harf duyarsız) + YayinYili tekrardır.
    /// Güncellemede içeriğin kendisi (aynı Id) sayılmaz.
    /// </summary>
    Task<bool> TekrarVarMiAsync(Icerik icerik);
}

using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>Kullanıcının özel listeleriyle ilgili işlemlerin sözleşmesi.</summary>
public interface IListeServisi
{
    Task<Liste> OlusturAsync(string ad, string? aciklama = null);
    Task SilAsync(int listeId);
    Task<List<Liste>> ListeleAsync();

    Task IcerikEkleAsync(int listeId, int icerikId);
    Task IcerikCikarAsync(int listeId, int icerikId);

    /// <summary>Listedeki içerikleri, listeye eklenme sırasıyla getirir.</summary>
    Task<List<Icerik>> IcerikleriGetirAsync(int listeId);
}

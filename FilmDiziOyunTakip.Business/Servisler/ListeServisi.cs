using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>
/// Özel liste iş kuralları. Ara tablo (ListeIcerik) için ayrı bir repository sınıfı
/// yazılmadı; generic EfRepository&lt;ListeIcerik&gt; yeterli (GENERIC'in faydası).
/// </summary>
public class ListeServisi : ServisTabani, IListeServisi
{
    private readonly IRepository<Liste> _listeRepository;
    private readonly IRepository<ListeIcerik> _listeIcerikRepository;
    private readonly IIcerikRepository _icerikRepository;

    public ListeServisi(
        IRepository<Liste> listeRepository,
        IRepository<ListeIcerik> listeIcerikRepository,
        IIcerikRepository icerikRepository)
    {
        _listeRepository = listeRepository;
        _listeIcerikRepository = listeIcerikRepository;
        _icerikRepository = icerikRepository;
    }

    public Task<Liste> OlusturAsync(string ad, string? aciklama = null) => CalistirAsync(async () =>
    {
        var liste = new Liste(ad) // Boş adda DogrulamaHatasi.
        {
            Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim()
        };

        // Aynı adlı iki liste kafa karıştırır (büyük/küçük harf duyarsız kontrol).
        string kucukAd = liste.Ad.ToLowerInvariant();
        if ((await _listeRepository.BulAsync(l => l.Ad.ToLower() == kucukAd)).Count > 0)
            throw new IsKuraliHatasi($"\"{liste.Ad}\" adında bir liste zaten var.");

        await _listeRepository.EkleAsync(liste);
        await _listeRepository.KaydetAsync();
        return liste;
    });

    public Task SilAsync(int listeId) => CalistirAsync(async () =>
    {
        var liste = Bulunmali(await _listeRepository.IdIleGetirAsync(listeId), "Silinecek liste bulunamadı.");

        // Listedeki bağlantılar (ListeIcerik) Cascade ile silinir; içeriklerin kendisi silinmez.
        _listeRepository.Sil(liste);
        await _listeRepository.KaydetAsync();
    });

    public Task<List<Liste>> ListeleAsync() => CalistirAsync(async () =>
    {
        var listeler = await _listeRepository.TumunuGetirAsync();
        return listeler.OrderBy(l => l.Ad).ToList();
    });

    public Task IcerikEkleAsync(int listeId, int icerikId) => CalistirAsync(async () =>
    {
        var liste = Bulunmali(await _listeRepository.IdIleGetirAsync(listeId), "Liste bulunamadı.");
        var icerik = Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "Listeye eklenecek içerik bulunamadı.");

        if (await ListedeMiAsync(listeId, icerikId))
            throw new IsKuraliHatasi($"\"{icerik.Baslik}\" zaten \"{liste.Ad}\" listesinde.");

        await _listeIcerikRepository.EkleAsync(new ListeIcerik { ListeId = listeId, IcerikId = icerikId });
        await _listeIcerikRepository.KaydetAsync();
    });

    public Task IcerikCikarAsync(int listeId, int icerikId) => CalistirAsync(async () =>
    {
        var baglantilar = await _listeIcerikRepository.BulAsync(li => li.ListeId == listeId && li.IcerikId == icerikId);
        var baglanti = Bulunmali(baglantilar.FirstOrDefault(), "Bu içerik listede bulunmuyor.");

        _listeIcerikRepository.Sil(baglanti);
        await _listeIcerikRepository.KaydetAsync();
    });

    public Task<List<Icerik>> IcerikleriGetirAsync(int listeId) => CalistirAsync(async () =>
    {
        Bulunmali(await _listeRepository.IdIleGetirAsync(listeId), "Liste bulunamadı.");
        return await _icerikRepository.ListedekileriGetirAsync(listeId);
    });

    private async Task<bool> ListedeMiAsync(int listeId, int icerikId)
    {
        var mevcut = await _listeIcerikRepository.BulAsync(li => li.ListeId == listeId && li.IcerikId == icerikId);
        return mevcut.Count > 0;
    }
}

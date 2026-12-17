using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>
/// İstatistikler LINQ ile bellekte hesaplanır: içerikler ilişkileriyle bir kez yüklenir,
/// sonra GroupBy / SelectMany / Average ile gruplanır. Kişisel bir kütüphane için
/// (yüzlerce-binlerce kayıt) bu yaklaşım hem hızlı hem okunaklıdır.
/// </summary>
public class IstatistikServisi : ServisTabani, IIstatistikServisi
{
    private readonly IIcerikRepository _icerikRepository;

    public IstatistikServisi(IIcerikRepository icerikRepository)
    {
        _icerikRepository = icerikRepository;
    }

    public Task<Dictionary<Tur, int>> TurDagilimiAsync() => CalistirAsync(async () =>
    {
        var icerikler = await _icerikRepository.TumunuGetirAsync();

        // SelectMany: "içerik -> türleri" listelerini tek bir tür listesine düzleştirir.
        // TurId'ye göre gruplamak, nesne referansı farklı olsa bile aynı türü tek grupta toplar.
        return icerikler
            .SelectMany(i => i.IcerikTurler)
            .GroupBy(it => it.TurId)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.First().Tur.Ad)
            .ToDictionary(g => g.First().Tur, g => g.Count());
    });

    public Task<Dictionary<IzlemeDurumu, int>> DurumDagilimiAsync() => CalistirAsync(async () =>
    {
        var icerikler = await _icerikRepository.TumunuGetirAsync();

        // Tüm enum değerleri üzerinden gidilir ki grafikte 0 olan durumlar da görünsün.
        return Enum.GetValues<IzlemeDurumu>()
            .ToDictionary(durum => durum, durum => icerikler.Count(i => i.Durum == durum));
    });

    public Task<Dictionary<Platform, int>> PlatformDagilimiAsync() => CalistirAsync(async () =>
    {
        var icerikler = await _icerikRepository.TumunuGetirAsync();

        return icerikler
            .SelectMany(i => i.IcerikPlatformlar)
            .GroupBy(ip => ip.PlatformId)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.First().Platform.Ad)
            .ToDictionary(g => g.First().Platform, g => g.Count());
    });

    public Task<double?> OrtalamaPuanAsync() => CalistirAsync(async () =>
    {
        var icerikler = await _icerikRepository.TumunuGetirAsync();
        var puanlar = icerikler.SelectMany(i => i.Incelemeler).Select(inc => inc.Puan).ToList();

        return puanlar.Count == 0 ? (double?)null : Math.Round(puanlar.Average(), 1);
    });

    public Task<Dictionary<int, int>> YillaraGoreTamamlananAsync() => CalistirAsync(async () =>
    {
        var icerikler = await _icerikRepository.TumunuGetirAsync();

        return icerikler
            .Where(i => i.Durum == IzlemeDurumu.Tamamlandi && i.TamamlanmaTarihi is not null)
            .GroupBy(i => i.TamamlanmaTarihi!.Value.Year)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.Count());
    });
}

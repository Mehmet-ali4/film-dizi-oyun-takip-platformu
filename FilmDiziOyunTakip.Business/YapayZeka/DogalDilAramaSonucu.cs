using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.YapayZeka;

/// <summary>
/// Doğal dil aramasının tek bir AI çağrısından dönen birleşik sonucu:
/// AI'ın çözümlediği filtre ve kendi veritabanımızdan gelen eşleşen içerikler.
/// </summary>
public sealed class DogalDilAramaSonucu
{
    public AramaFiltresi Filtre { get; init; } = new();
    public List<Icerik> Sonuclar { get; init; } = [];
}

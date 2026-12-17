using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>İstatistik ekranı için hesaplamaların sözleşmesi.</summary>
public interface IIstatistikServisi
{
    /// <summary>Her türde kaç içerik var (çok sayıdan aza).</summary>
    Task<Dictionary<Tur, int>> TurDagilimiAsync();

    /// <summary>Her durumda kaç içerik var; sıfır olan durumlar da dahil.</summary>
    Task<Dictionary<IzlemeDurumu, int>> DurumDagilimiAsync();

    /// <summary>Her platformda kaç içerik var (çok sayıdan aza).</summary>
    Task<Dictionary<Platform, int>> PlatformDagilimiAsync();

    /// <summary>Tüm incelemelerdeki puanların ortalaması; hiç inceleme yoksa null.</summary>
    Task<double?> OrtalamaPuanAsync();

    /// <summary>Yıl -> o yıl tamamlanan içerik sayısı (eski yıldan yeniye).</summary>
    Task<Dictionary<int, int>> YillaraGoreTamamlananAsync();
}

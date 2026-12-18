using FilmDiziOyunTakip.Entities.Enums;

namespace FilmDiziOyunTakip.Business.YapayZeka;

/// <summary>
/// Doğal dille yapılan aramanın yapay zeka tarafından çözümlenmiş yapılandırılmış filtresi.
/// Arama sonuçları AI'dan değil, bu filtreyle kendi veritabanımızdan sorgulanır.
/// </summary>
public class AramaFiltresi
{
    public IcerikTipi? Tip { get; set; }
    public IzlemeDurumu? Durum { get; set; }
    public string? TurAdi { get; set; }
    public string? PlatformAdi { get; set; }
    public double? MinPuan { get; set; }
    public int? BaslangicYili { get; set; }
    public int? BitisYili { get; set; }
    public int? MaksSureDakika { get; set; }
    public int? MaksBolumSayisi { get; set; }
    public string? AnahtarKelime { get; set; }
}

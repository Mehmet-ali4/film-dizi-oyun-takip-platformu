using FilmDiziOyunTakip.Business.YapayZeka;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Modeller;

/// <summary>
/// Yapay Zeka öneri grid'ine bağlanan satır modeli.
/// Platform bilgisi AI'dan istenmediği için burada platform alanı YOKTUR.
/// </summary>
public sealed class OneriSatiri
{
    public string Baslik { get; init; } = string.Empty;
    public IcerikTipi TipDegeri { get; init; }
    public string TipMetni { get; init; } = string.Empty;
    public string Gerekce { get; init; } = string.Empty;

    public static OneriSatiri Olustur(OneriSonucu oneri) => new()
    {
        Baslik = oneri.Baslik,
        TipDegeri = oneri.Tip,
        TipMetni = GorunumYardimcisi.TipMetni(oneri.Tip),
        Gerekce = oneri.Gerekce
    };
}

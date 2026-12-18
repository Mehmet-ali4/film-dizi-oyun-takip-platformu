using FilmDiziOyunTakip.Entities.Enums;

namespace FilmDiziOyunTakip.Business.YapayZeka;

/// <summary>
/// Yapay zekadan dönen tek bir içerik önerisi.
/// "Bunlar öneridir, doğrulayın" ilkesi gereği platform bilgisi KESİNLİKLE taşımaz;
/// platform bilgisi yalnızca TMDB/RAWG üzerinden alınır.
/// </summary>
public class OneriSonucu
{
    public const string VarsayilanUyari =
        "Bu bir yapay zeka önerisidir; lütfen dış kaynaktan doğrulayın.";

    public string Baslik { get; set; } = string.Empty;
    public IcerikTipi Tip { get; set; }
    public string Gerekce { get; set; } = string.Empty;
    public string UyariNotu { get; set; } = VarsayilanUyari;
}

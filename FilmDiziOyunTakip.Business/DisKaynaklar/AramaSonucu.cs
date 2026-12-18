using FilmDiziOyunTakip.Entities.Enums;

namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// Harici API aramalarından (TMDB, RAWG) dönen ortak sade veri taşıma nesnesi (DTO).
/// API'ye özgü ham JSON yapısını diğer katmanlardan gizler (Soyutlama).
/// </summary>
public class AramaSonucu
{
    public string DisId { get; set; } = string.Empty;
    public string Baslik { get; set; } = string.Empty;
    public int? Yil { get; set; }
    public string? PosterUrl { get; set; }
    public string? Ozet { get; set; }
    public IcerikTipi IcerikTipi { get; set; }
    public List<string> Turler { get; set; } = [];
}

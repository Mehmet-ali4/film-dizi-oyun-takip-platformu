using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>İçeriğin bulunduğu platform (Netflix, Steam, PlayStation...).</summary>
public class Platform
{
    private string _ad = string.Empty;

    private Platform()
    {
    }

    public Platform(string ad, PlatformTipi tip)
    {
        Ad = ad;
        Tip = tip;
    }

    public int Id { get; set; }

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Ad), "Platform adı boş olamaz.");
            _ad = value.Trim();
        }
    }

    public PlatformTipi Tip { get; set; }

    public ICollection<IcerikPlatform> IcerikPlatformlar { get; private set; } = new List<IcerikPlatform>();
}

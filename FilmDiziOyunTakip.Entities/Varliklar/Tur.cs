using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>İçerik türü (Aksiyon, Komedi, RPG...). İçerik ile çoka çok ilişkili.</summary>
public class Tur
{
    private string _ad = string.Empty;

    private Tur()
    {
    }

    public Tur(string ad)
    {
        Ad = ad;
    }

    public int Id { get; set; }

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Ad), "Tür adı boş olamaz.");
            _ad = value.Trim();
        }
    }

    public ICollection<IcerikTur> IcerikTurler { get; private set; } = new List<IcerikTur>();
}

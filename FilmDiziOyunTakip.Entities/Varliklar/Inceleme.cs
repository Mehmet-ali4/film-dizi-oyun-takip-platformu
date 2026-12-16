using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>Kullanıcının bir içeriğe verdiği puan ve yazdığı inceleme.</summary>
public class Inceleme
{
    public const int EnDusukPuan = 1;
    public const int EnYuksekPuan = 10;

    private int _puan;

    private Inceleme()
    {
    }

    /// <summary>Puansız inceleme olmasın diye puan zorunlu parametre.</summary>
    public Inceleme(int puan, string? metin = null)
    {
        Puan = puan;
        Metin = metin;
    }

    public int Id { get; set; }

    public int IcerikId { get; set; }
    public Icerik Icerik { get; set; } = null!;

    public int Puan
    {
        get => _puan;
        set
        {
            if (value < EnDusukPuan || value > EnYuksekPuan)
                throw new DogrulamaHatasi(nameof(Puan), $"Puan {EnDusukPuan} ile {EnYuksekPuan} arasında olmalıdır.");
            _puan = value;
        }
    }

    public string? Metin { get; set; }

    public DateTime Tarih { get; set; } = DateTime.Now;
}

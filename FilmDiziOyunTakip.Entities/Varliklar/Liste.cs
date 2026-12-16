using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>Kullanıcının oluşturduğu özel liste ("Hafta sonu izlenecekler" gibi).</summary>
public class Liste
{
    private string _ad = string.Empty;

    private Liste()
    {
    }

    public Liste(string ad)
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
                throw new DogrulamaHatasi(nameof(Ad), "Liste adı boş olamaz.");
            _ad = value.Trim();
        }
    }

    public string? Aciklama { get; set; }

    public DateTime OlusturmaTarihi { get; private set; } = DateTime.Now;

    public ICollection<ListeIcerik> ListeIcerikler { get; private set; } = new List<ListeIcerik>();
}

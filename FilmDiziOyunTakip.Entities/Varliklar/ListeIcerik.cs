namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>Liste - Icerik çoka çok ara tablosu. Anahtar: (ListeId, IcerikId).</summary>
public class ListeIcerik
{
    public int ListeId { get; set; }
    public Liste Liste { get; set; } = null!;

    public int IcerikId { get; set; }
    public Icerik Icerik { get; set; } = null!;

    public DateTime EklenmeTarihi { get; set; } = DateTime.Now;
}

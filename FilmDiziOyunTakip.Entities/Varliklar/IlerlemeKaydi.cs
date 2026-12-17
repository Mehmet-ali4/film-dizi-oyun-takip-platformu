using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>
/// Bir içeriğin belirli bir andaki ilerleme yüzdesinin kaydı.
/// İstatistik ekranında "zaman içinde ilerleme" grafiği çizmek için kullanılacak.
/// </summary>
public class IlerlemeKaydi
{
    private double _yuzde;

    private IlerlemeKaydi()
    {
    }

    public IlerlemeKaydi(double yuzde, string? not = null)
    {
        Yuzde = yuzde;
        Not = not;
    }

    public int Id { get; set; }

    public int IcerikId { get; set; }
    public Icerik Icerik { get; set; } = null!;

    public DateTime Tarih { get; set; } = DateTime.Now;

    /// <summary>Kayıt anındaki ilerleme (0-100). Genelde Icerik.IlerlemeYuzdesiHesapla() sonucudur.</summary>
    public double Yuzde
    {
        get => _yuzde;
        set
        {
            if (!double.IsFinite(value) || value < 0 || value > 100)
                throw new DogrulamaHatasi(nameof(Yuzde), "İlerleme yüzdesi 0 ile 100 arasında olmalıdır.");
            _yuzde = value;
        }
    }

    public string? Not { get; set; }
}

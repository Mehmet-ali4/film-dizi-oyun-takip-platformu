using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>Film: Icerik'ten türer (KALITIM), süre bilgisini ekler.</summary>
public class Film : Icerik
{
    private int? _sureDakika;

    private Film()
    {
    }

    public Film(string baslik) : base(baslik)
    {
    }

    public override IcerikTipi Tip => IcerikTipi.Film;

    public int? SureDakika
    {
        get => _sureDakika;
        set
        {
            if (value < 0)
                throw new DogrulamaHatasi(nameof(SureDakika), "Süre negatif olamaz.");
            _sureDakika = value;
        }
    }

    /// <summary>Film ya izlenmiştir (%100) ya da izlenmemiştir (%0).</summary>
    public override double IlerlemeYuzdesiHesapla()
    {
        return Durum == IzlemeDurumu.Tamamlandi ? 100 : 0;
    }

    /// <summary>
    /// Film için ilerleme değeri: 1 = izlendi, 0 = izlenmedi.
    /// Filmin ilerlemesi durumdan hesaplandığı için değer doğrudan durumu belirler.
    /// </summary>
    protected override void IlerlemeDegeriAta(double deger)
    {
        if (deger != 0 && deger != 1)
            throw new DogrulamaHatasi("Izlendi", "Film için ilerleme değeri 1 (izlendi) veya 0 (izlenmedi) olmalıdır.");

        if (deger == 1)
            Durum = IzlemeDurumu.Tamamlandi;
        else if (Durum == IzlemeDurumu.Tamamlandi)
            Durum = IzlemeDurumu.Izlenecek;
    }
}

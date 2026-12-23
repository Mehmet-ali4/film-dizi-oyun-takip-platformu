using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>Oyun: Icerik'ten türer (KALITIM), oynama saati takibi ekler.</summary>
public class Oyun : Icerik
{
    private double _hedefSaat;
    private double _oynananSaat;

    private Oyun()
    {
    }

    public Oyun(string baslik) : base(baslik)
    {
    }

    public override IcerikTipi Tip => IcerikTipi.Oyun;

    /// <summary>Oyunu bitirmek için tahmini/hedeflenen süre (saat). 0 = belirlenmedi.</summary>
    public double HedefSaat
    {
        get => _hedefSaat;
        set
        {
            if (value < 0 || !double.IsFinite(value))
                throw new DogrulamaHatasi(nameof(HedefSaat), "Hedef saat negatif olamaz.");
            _hedefSaat = value;
        }
    }

    public double OynananSaat
    {
        get => _oynananSaat;
        set
        {
            if (value < 0 || !double.IsFinite(value))
                throw new DogrulamaHatasi(nameof(OynananSaat), "Oynanan saat negatif olamaz.");
            _oynananSaat = value;
        }
    }

    /// <summary>
    /// İlerleme = oynanan saat / hedef saat. Hedef aşılabilir (oyuncu fazla oynayabilir)
    /// ama yüzde 100'de sınırlanır. Hedef girilmemişse duruma bakılır.
    /// </summary>
    public override double IlerlemeYuzdesiHesapla()
    {
        if (HedefSaat == 0)
            return Durum == IzlemeDurumu.Tamamlandi ? 100 : 0;

        return Math.Round(Math.Min(100.0, 100.0 * OynananSaat / HedefSaat), 1);
    }

    /// <summary>Oyun için ilerleme değeri: toplam oynanan saat.</summary>
    protected override void IlerlemeDegeriAta(double deger)
    {
        OynananSaat = deger; // Negatiflik kontrolü property'de.
    }

    public override string KaldigiYerOzeti()
    {
        if (OynananSaat <= 0)
            return "Başlanmadı";

        return HedefSaat > 0
            ? $"{OynananSaat:0.#} / {HedefSaat:0.#} saat"
            : $"{OynananSaat:0.#} saat";
    }

    public override string SureOzeti()
    {
        return HedefSaat > 0 ? $"{HedefSaat:0.#} saat" : "-";
    }
}

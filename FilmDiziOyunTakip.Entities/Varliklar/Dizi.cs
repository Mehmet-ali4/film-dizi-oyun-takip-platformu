using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>Dizi: Icerik'ten türer (KALITIM), bölüm takibi ekler.</summary>
public class Dizi : Icerik
{
    private int? _sezonSayisi;
    private int _toplamBolum;
    private int _izlenenBolum;

    private Dizi()
    {
    }

    /// <summary>
    /// Toplam bölüm yapıcıda alınır; böylece IzlenenBolum atanırken karşılaştırılacak
    /// üst sınır baştan bellidir. 0 = "toplam bölüm henüz bilinmiyor".
    /// </summary>
    public Dizi(string baslik, int toplamBolum = 0) : base(baslik)
    {
        ToplamBolum = toplamBolum;
    }

    public override IcerikTipi Tip => IcerikTipi.Dizi;

    public int? SezonSayisi
    {
        get => _sezonSayisi;
        set
        {
            if (value < 0)
                throw new DogrulamaHatasi(nameof(SezonSayisi), "Sezon sayısı negatif olamaz.");
            _sezonSayisi = value;
        }
    }

    public int ToplamBolum
    {
        get => _toplamBolum;
        set
        {
            if (value < 0)
                throw new DogrulamaHatasi(nameof(ToplamBolum), "Toplam bölüm sayısı negatif olamaz.");
            if (value < _izlenenBolum)
                throw new DogrulamaHatasi(nameof(ToplamBolum), "Toplam bölüm sayısı, izlenen bölüm sayısından küçük olamaz.");
            _toplamBolum = value;
        }
    }

    public int IzlenenBolum
    {
        get => _izlenenBolum;
        set
        {
            if (value < 0)
                throw new DogrulamaHatasi(nameof(IzlenenBolum), "İzlenen bölüm sayısı negatif olamaz.");
            if (value > _toplamBolum)
                throw new DogrulamaHatasi(nameof(IzlenenBolum), "İzlenen bölüm sayısı toplam bölüm sayısını aşamaz.");
            _izlenenBolum = value;
        }
    }

    /// <summary>İlerleme = izlenen bölüm / toplam bölüm.</summary>
    public override double IlerlemeYuzdesiHesapla()
    {
        if (ToplamBolum == 0)
            return 0; // Toplam bilinmiyorsa sıfıra bölmeyi önle.

        return Math.Round(100.0 * IzlenenBolum / ToplamBolum, 1);
    }

    /// <summary>Dizi için ilerleme değeri: izlenen bölüm sayısı (tam sayı).</summary>
    protected override void IlerlemeDegeriAta(double deger)
    {
        if (deger != Math.Floor(deger))
            throw new DogrulamaHatasi(nameof(IzlenenBolum), "İzlenen bölüm sayısı tam sayı olmalıdır.");

        IzlenenBolum = (int)deger; // Negatiflik ve toplamı aşma kontrolü property'de.
    }

    public override string KaldigiYerOzeti()
    {
        if (IzlenenBolum <= 0)
            return "Başlanmadı";

        string bolum = ToplamBolum > 0
            ? $"Bölüm {IzlenenBolum} / {ToplamBolum}"
            : $"Bölüm {IzlenenBolum}";

        return SezonSayisi is > 0
            ? $"{bolum} · {SezonSayisi.Value} sezon"
            : bolum;
    }

    public override string SureOzeti()
    {
        if (ToplamBolum > 0 && SezonSayisi is > 0)
            return $"{ToplamBolum} bölüm · {SezonSayisi.Value} sezon";
        if (ToplamBolum > 0)
            return $"{ToplamBolum} bölüm";
        if (SezonSayisi is > 0)
            return $"{SezonSayisi.Value} sezon";
        return "-";
    }
}

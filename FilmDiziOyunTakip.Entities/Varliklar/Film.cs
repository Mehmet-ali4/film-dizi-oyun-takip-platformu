using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>Film: Icerik'ten türer (KALITIM), süre ve dakika bazlı ilerleme takibi ekler.</summary>
public class Film : Icerik
{
    private int? _sureDakika;
    private int _izlenenDakika;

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
            if ((value is null or 0) && _izlenenDakika > 0)
                throw new DogrulamaHatasi(nameof(SureDakika), $"İzlenen dakika ({_izlenenDakika} dk) kayıtlıyken film süresi kaldırılamaz.");
            if (value is > 0 && value < _izlenenDakika)
                throw new DogrulamaHatasi(nameof(SureDakika), $"Film süresi ({value} dk), izlenen dakikadan ({_izlenenDakika} dk) küçük olamaz.");
            _sureDakika = value;
        }
    }

    public int IzlenenDakika
    {
        get => _izlenenDakika;
        set
        {
            if (value < 0)
                throw new DogrulamaHatasi(nameof(IzlenenDakika), "İzlenen dakika negatif olamaz.");
            if (value > 0 && (_sureDakika is null or <= 0))
                throw new DogrulamaHatasi(nameof(IzlenenDakika), "Film süresi kayıtlı değilken izlenen dakika girilemez.");
            if (_sureDakika is > 0 && value > _sureDakika)
                throw new DogrulamaHatasi(nameof(IzlenenDakika), $"İzlenen dakika ({value} dk), film süresini ({_sureDakika} dk) aşamaz.");
            _izlenenDakika = value;
        }
    }

    /// <summary>Durum Tamamlandı'ya geçince ve süre kayıtlıysa izlenen dakika otomatik süreye eşitlenir.</summary>
    protected override void DurumDegisti(IzlemeDurumu yeniDurum)
    {
        if (yeniDurum == IzlemeDurumu.Tamamlandi && _sureDakika is > 0)
            _izlenenDakika = _sureDakika.Value;
    }

    /// <summary>
    /// Durum Tamamlandı ise %100; değilse süre &gt; 0 ise IzlenenDakika / SureDakika * 100 (1 ondalık).
    /// Süre dolmadan 99.95 gibi değerlerin %100'e yuvarlanmasını önler.
    /// </summary>
    public override double IlerlemeYuzdesiHesapla()
    {
        if (Durum == IzlemeDurumu.Tamamlandi)
            return 100;
        if (SureDakika is null or <= 0)
            return 0;

        double yuzde = Math.Round(100.0 * IzlenenDakika / SureDakika.Value, 1);
        return IzlenenDakika < SureDakika.Value && yuzde >= 100 ? 99.9 : yuzde;
    }

    /// <summary>Film için ilerleme değeri: izlenen dakika (tam sayı).</summary>
    protected override void IlerlemeDegeriAta(double deger)
    {
        if (deger != Math.Floor(deger))
            throw new DogrulamaHatasi(nameof(IzlenenDakika), "İzlenen dakika tam sayı olmalıdır.");

        int dakika = (int)deger;
        IzlenenDakika = dakika; // Negatiflik, süresiz giriş ve süreyi aşma kontrolleri property'de.

        // Film önceden Tamamlandı iken daha küçük bir dakika verilirse,
        // IlerlemeGuncelle'nin IlerlemeYuzdesiHesapla çağrısı eski Tamamlandı yüzünden 100 döndürmesin.
        if (Durum == IzlemeDurumu.Tamamlandi && (SureDakika is null or <= 0 || dakika < SureDakika.Value))
            Durum = dakika > 0 ? IzlemeDurumu.DevamEdiyor : IzlemeDurumu.Izlenecek;
    }

    public override string KaldigiYerOzeti()
    {
        if (SureDakika is > 0)
        {
            if (Durum == IzlemeDurumu.Tamamlandi || IzlenenDakika >= SureDakika.Value)
                return "İzlendi";
            if (IzlenenDakika <= 0)
                return "Başlanmadı";
            return $"{IzlenenDakika} dk / {SureDakika.Value} dk";
        }

        return Durum == IzlemeDurumu.Tamamlandi ? "İzlendi" : "İzlenmedi";
    }

    public override string SureOzeti()
    {
        return SureDakika is > 0 ? $"{SureDakika.Value} dk" : "-";
    }
}

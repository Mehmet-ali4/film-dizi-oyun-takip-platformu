namespace FilmDiziOyunTakip.Business.DisKaynaklar;

/// <summary>
/// Bir içeriğin harici kaynaktaki ayrıntılı bilgileri (KALITIM: AramaSonucu'ndan türer).
/// Film için süre, dizi için sezon/bölüm, oyun için tahmini oynanış saati taşır.
/// </summary>
public class DisIcerikDetayi : AramaSonucu
{
    public int? SureDakika { get; set; }
    public int? SezonSayisi { get; set; }
    public int? ToplamBolum { get; set; }
    public double? HedefSaat { get; set; }
}

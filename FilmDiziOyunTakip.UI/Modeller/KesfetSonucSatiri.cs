using FilmDiziOyunTakip.Business.DisKaynaklar;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Modeller;

/// <summary>
/// Keşfet sekmesindeki GridControl için düzleştirilmiş arama sonucu satırı.
/// Asıl AramaSonucu nesnesini taşır; "Kütüphaneye Ekle" işlemi doğrudan onu servise verir.
/// </summary>
public sealed class KesfetSonucSatiri
{
    public AramaSonucu Kaynak { get; init; } = null!;
    public string Baslik { get; init; } = string.Empty;
    public string TipMetni { get; init; } = string.Empty;
    public string YilMetni { get; init; } = "-";
    public string KisaOzet { get; init; } = "-";

    public static KesfetSonucSatiri Olustur(AramaSonucu sonuc)
    {
        string ozet = string.IsNullOrWhiteSpace(sonuc.Ozet) ? "-" : sonuc.Ozet.Trim();
        if (ozet.Length > 140)
            ozet = ozet[..137].TrimEnd() + "...";

        return new KesfetSonucSatiri
        {
            Kaynak = sonuc,
            Baslik = sonuc.Baslik,
            TipMetni = GorunumYardimcisi.TipMetni(sonuc.IcerikTipi),
            YilMetni = sonuc.Yil?.ToString() ?? "-",
            KisaOzet = ozet
        };
    }
}

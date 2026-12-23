using FilmDiziOyunTakip.Business.DisKaynaklar;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Modeller;

/// <summary>
/// Keşfet sekmesindeki GridControl için düzleştirilmiş arama/liste sonucu satırı.
/// Asıl AramaSonucu nesnesini taşır; "Kütüphaneye Ekle" işlemi doğrudan onu servise verir.
/// </summary>
public sealed class KesfetSonucSatiri
{
    public AramaSonucu Kaynak { get; init; } = null!;
    public string DisId { get; init; } = string.Empty;
    public string Baslik { get; init; } = string.Empty;
    public IcerikTipi TipDegeri { get; init; }
    public string TipMetni { get; init; } = string.Empty;
    public string YilMetni { get; init; } = "-";
    public string KisaOzet { get; init; } = "-";
    public double? Puan { get; init; }
    public string? PuanKaynagi { get; init; }
    public string PuanMetni { get; init; } = "-";
    public string? PosterUrl { get; init; }
    public bool Kutuphanede { get; set; }

    public static KesfetSonucSatiri Olustur(AramaSonucu sonuc, bool kutuphanede = false)
    {
        string ozet = string.IsNullOrWhiteSpace(sonuc.Ozet) ? "-" : sonuc.Ozet.Trim();
        if (ozet.Length > 140)
            ozet = ozet[..137].TrimEnd() + "...";

        return new KesfetSonucSatiri
        {
            Kaynak = sonuc,
            DisId = sonuc.DisId,
            Baslik = sonuc.Baslik,
            TipDegeri = sonuc.IcerikTipi,
            TipMetni = GorunumYardimcisi.TipMetni(sonuc.IcerikTipi),
            YilMetni = sonuc.Yil?.ToString() ?? "-",
            KisaOzet = ozet,
            Puan = sonuc.Puan,
            PuanKaynagi = sonuc.PuanKaynagi,
            PuanMetni = PuanBicimle(sonuc.Puan, sonuc.PuanKaynagi),
            PosterUrl = sonuc.PosterUrl,
            Kutuphanede = kutuphanede
        };
    }

    public static string PuanBicimle(double? puan, string? kaynak)
    {
        if (puan is null)
            return "-";

        return string.Equals(kaynak, "RAWG", StringComparison.OrdinalIgnoreCase)
            ? $"{puan.Value:0.0}/5"
            : $"{puan.Value:0.0}";
    }
}

using System.Text;
using FilmDiziOyunTakip.Business.DisKaynaklar;

namespace FilmDiziOyunTakip.UI.Modeller;

/// <summary>
/// Salt okunur TMDB topluluk yorumları için gösterim biçimlendirme yardımcıları.
/// UI testlerinde doğrudan, pencere açmadan doğrulanabilir.
/// </summary>
public static class ToplulukYorumSatiri
{
    public const int VarsayilanOnizlemeUzunlugu = 300;
    public const int KesfetOzetUzunlugu = 120;

    /// <summary>
    /// Uzun yorum metnini kelime sınırından kırparak kısaltır.
    /// </summary>
    public static (string Metin, bool Kirpildi) MetniKisalt(
        string metin,
        int maksUzunluk = VarsayilanOnizlemeUzunlugu)
    {
        if (string.IsNullOrWhiteSpace(metin))
            return (string.Empty, false);

        string temiz = metin.Trim();
        if (maksUzunluk <= 0 || temiz.Length <= maksUzunluk)
            return (temiz, false);

        int kesim = temiz.LastIndexOf(' ', maksUzunluk);
        if (kesim < maksUzunluk / 2)
            kesim = maksUzunluk;

        return ($"{temiz[..kesim].TrimEnd()}...", true);
    }

    public static string PuanMetniOlustur(double? puan) =>
        puan is double p ? $"★ {p:0.#}/10" : string.Empty;

    public static string TarihMetniOlustur(DateTime? tarih) =>
        tarih is DateTime t ? t.ToString("dd.MM.yyyy") : "-";

    /// <summary>
    /// Keşfet detay paneli için ilk N yorumun kısa, salt okunur özet metnini üretir.
    /// </summary>
    public static string KesfetOzetiOlustur(IReadOnlyList<ToplulukYorumu> yorumlar, int adet = 3)
    {
        if (yorumlar.Count == 0)
            return "Bu içerik için henüz topluluk yorumu bulunmuyor.";

        var sb = new StringBuilder();
        int sinir = Math.Min(yorumlar.Count, Math.Max(1, adet));

        for (int i = 0; i < sinir; i++)
        {
            var y = yorumlar[i];
            if (sb.Length > 0)
                sb.AppendLine().AppendLine();

            string puan = PuanMetniOlustur(y.Puan);
            sb.Append(y.Yazar);
            if (!string.IsNullOrEmpty(puan))
                sb.Append(" • ").Append(puan);
            sb.AppendLine();

            string tekSatir = y.Metin.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
            var (kisa, _) = MetniKisalt(tekSatir, KesfetOzetUzunlugu);
            sb.Append(kisa);
        }

        return sb.ToString();
    }
}

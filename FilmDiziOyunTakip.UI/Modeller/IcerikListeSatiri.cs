using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI.Modeller;

/// <summary>
/// GridControl'e bağlanan düz görünüm modeli (ViewModel / DTO).
/// Doğrudan entity sınıfını bağlamak yerine bunu kullanmak, navigation property'lerin
/// gridde karmaşık sütun olarak çıkmasını önler ve Türkçe gösterim kurallarını UI'da tutar.
/// </summary>
public sealed class IcerikListeSatiri
{
    public int Id { get; init; }
    public string Baslik { get; init; } = string.Empty;
    public IcerikTipi TipDegeri { get; init; }
    public string TipMetni { get; init; } = string.Empty;
    public string YilMetni { get; init; } = "-";
    public IzlemeDurumu DurumDegeri { get; init; }
    public string DurumMetni { get; init; } = string.Empty;
    public string KaldigiYerMetni { get; init; } = "-";
    public string SureMetni { get; init; } = "-";
    public int IlerlemeYuzdesi { get; init; }
    public double? OrtalamaPuan { get; init; }
    public string OrtalamaPuanMetni { get; init; } = "-";
    public string PlatformlarMetni { get; init; } = "-";
    public string? DisKaynakId { get; init; }
    public string? PosterYolu { get; init; }

    /// <summary>
    /// Polymorphism: tip kontrolü (if/switch) yerine entity'nin KaldigiYerOzeti override'ını çağırır.
    /// </summary>
    public static string KaldigiYerMetniOlustur(Icerik icerik) => icerik.KaldigiYerOzeti();

    /// <summary>
    /// Polymorphism: tip kontrolü (if/switch) yerine entity'nin SureOzeti override'ını çağırır.
    /// </summary>
    public static string SureMetniOlustur(Icerik icerik) => icerik.SureOzeti();

    /// <summary>
    /// Icerik'in çok biçimli metotlarını (Tip, IlerlemeYuzdesiHesapla, OrtalamaPuanHesapla,
    /// KaldigiYerOzeti, SureOzeti) çağırarak tek bir satır modeli üretir.
    /// Yüzde gösterimi MidpointRounding.AwayFromZero ile tam sayıya yuvarlanır (ör. 45/126 -> %36).
    /// </summary>
    public static IcerikListeSatiri Olustur(Icerik icerik)
    {
        double yuzde = icerik.IlerlemeYuzdesiHesapla();
        double? puan = icerik.OrtalamaPuanHesapla();
        var platformAdlari = icerik.IcerikPlatformlar
            .Select(ip => ip.Platform.Ad)
            .OrderBy(ad => ad)
            .ToList();

        return new IcerikListeSatiri
        {
            Id = icerik.Id,
            Baslik = icerik.Baslik,
            TipDegeri = icerik.Tip,
            TipMetni = GorunumYardimcisi.TipMetni(icerik.Tip),
            YilMetni = icerik.YayinYili?.ToString() ?? "-",
            DurumDegeri = icerik.Durum,
            DurumMetni = GorunumYardimcisi.DurumMetni(icerik.Durum, icerik.Tip),
            KaldigiYerMetni = icerik.KaldigiYerOzeti(),
            SureMetni = icerik.SureOzeti(),
            IlerlemeYuzdesi = (int)Math.Clamp(Math.Round(yuzde, MidpointRounding.AwayFromZero), 0, 100),
            OrtalamaPuan = puan,
            OrtalamaPuanMetni = puan is null ? "-" : puan.Value.ToString("0.0"),
            PlatformlarMetni = platformAdlari.Count == 0 ? "-" : string.Join(", ", platformAdlari),
            DisKaynakId = icerik.DisKaynakId,
            PosterYolu = icerik.PosterYolu
        };
    }
}

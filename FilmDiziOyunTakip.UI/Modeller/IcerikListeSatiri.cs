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
    public string TipMetni { get; init; } = string.Empty;
    public string YilMetni { get; init; } = "-";
    public IzlemeDurumu DurumDegeri { get; init; }
    public string DurumMetni { get; init; } = string.Empty;
    public int IlerlemeYuzdesi { get; init; }
    public string OrtalamaPuanMetni { get; init; } = "-";
    public string PlatformlarMetni { get; init; } = "-";

    /// <summary>
    /// Icerik'in çok biçimli metotlarını (Tip, IlerlemeYuzdesiHesapla, OrtalamaPuanHesapla)
    /// çağırarak tek bir satır modeli üretir.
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
            TipMetni = GorunumYardimcisi.TipMetni(icerik.Tip),
            YilMetni = icerik.YayinYili?.ToString() ?? "-",
            DurumDegeri = icerik.Durum,
            DurumMetni = GorunumYardimcisi.DurumMetni(icerik.Durum),
            IlerlemeYuzdesi = (int)Math.Clamp(Math.Round(yuzde), 0, 100),
            OrtalamaPuanMetni = puan is null ? "-" : puan.Value.ToString("0.0"),
            PlatformlarMetni = platformAdlari.Count == 0 ? "-" : string.Join(", ", platformAdlari)
        };
    }
}

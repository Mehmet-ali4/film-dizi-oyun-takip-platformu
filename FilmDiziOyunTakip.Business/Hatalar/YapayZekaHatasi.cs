using System.Net;

namespace FilmDiziOyunTakip.Business.Hatalar;

/// <summary>
/// Yapay zeka sağlayıcısı (Gemini, Claude) istekleri veya JSON yanıt ayrıştırma
/// sırasında oluşan hatalar. ServisHatasi'ndan türer.
/// Güvenlik gereği mesajda API anahtarı ASLA yer almaz.
/// </summary>
public class YapayZekaHatasi : ServisHatasi
{
    public HttpStatusCode? DurumKodu { get; }

    public YapayZekaHatasi(string mesaj, HttpStatusCode? durumKodu = null, Exception? icHata = null)
        : base(mesaj, icHata)
    {
        DurumKodu = durumKodu;
    }
}

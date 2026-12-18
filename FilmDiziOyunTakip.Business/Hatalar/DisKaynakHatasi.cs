using System.Net;

namespace FilmDiziOyunTakip.Business.Hatalar;

/// <summary>
/// Harici içerik servisleri (TMDB, RAWG) çağrılarında oluşan hatalar.
/// ServisHatasi'ndan türer; böylece UI tek bir catch (ServisHatasi) ile yakalayabilir.
/// Güvenlik gereği mesajda API anahtarı veya token ASLA yer almaz.
/// </summary>
public class DisKaynakHatasi : ServisHatasi
{
    public HttpStatusCode? DurumKodu { get; }

    public DisKaynakHatasi(string mesaj, HttpStatusCode? durumKodu = null, Exception? icHata = null)
        : base(mesaj, icHata)
    {
        DurumKodu = durumKodu;
    }
}

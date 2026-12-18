namespace FilmDiziOyunTakip.Data.Ayarlar;

/// <summary>
/// appsettings.json içindeki eksik, boş veya örnek ("BURAYA_...") değerler için
/// fırlatılan özel hata. Data katmanı Business'a bağımlı olamayacağı için burada
/// tanımlanır; Business katmanı bu hatayı ServisHatasi türevlerine sararak UI'a iletir.
/// </summary>
public class AyarHatasi : Exception
{
    /// <summary>Hatalı ayarın yapılandırma yolu (örn. "Tmdb:ReadAccessToken").</summary>
    public string AyarAdi { get; }

    public AyarHatasi(string ayarAdi, string mesaj) : base(mesaj)
    {
        AyarAdi = ayarAdi;
    }
}

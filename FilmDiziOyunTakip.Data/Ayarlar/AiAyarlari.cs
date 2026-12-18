namespace FilmDiziOyunTakip.Data.Ayarlar;

/// <summary>
/// Yapay zeka sağlayıcısı için appsettings.json'dan okunan ayarlar.
/// Yanlışlıkla loglanırsa API anahtarı sızmasın diye ToString() maskelenmiştir.
/// </summary>
public sealed class AiAyarlari
{
    public AiAyarlari(string saglayici, string apiKey, string model)
    {
        Saglayici = saglayici;
        ApiKey = apiKey;
        Model = model;
    }

    public string Saglayici { get; }
    public string ApiKey { get; }
    public string Model { get; }

    public override string ToString() =>
        $"AiAyarlari (Saglayici={Saglayici}, Model={Model}, ApiKey=***)";
}

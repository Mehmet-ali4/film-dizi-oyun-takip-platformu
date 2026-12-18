using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace FilmDiziOyunTakip.Data.Ayarlar;

/// <summary>
/// appsettings.json dosyasını bulup Microsoft.Extensions.Configuration ile okur.
/// Kodun hiçbir yerinde anahtar/token/bağlantı dizesi sabit yazılmaz; hepsi buradan gelir.
/// UI katmanı da TMDB/RAWG/AI anahtarlarını ileride bu sınıfla okuyacak.
/// </summary>
public static class AyarYukleyici
{
    public const string AyarDosyasiAdi = "appsettings.json";
    public const string BaglantiDizesiAdi = "Varsayilan";

    public const string TmdbTokenAnahtari = "Tmdb:ReadAccessToken";
    public const string RawgApiKeyAnahtari = "Rawg:ApiKey";
    public const string AiSaglayiciAnahtari = "Ai:Saglayici";
    public const string AiApiKeyAnahtari = "Ai:ApiKey";
    public const string AiModelAnahtari = "Ai:Model";

    private const string OrnekDegerOnEki = "BURAYA_";

    /// <summary>
    /// Kullanıcı verisinin (veritabanı) durduğu klasör:
    /// %LOCALAPPDATA%\FilmDiziOyunTakip  (örn. C:\Users\ali\AppData\Local\FilmDiziOyunTakip)
    /// bin\ yerine burası seçildi çünkü: Debug/Release ve "dotnet ef" aynı dosyayı kullanır,
    /// Rebuild/bin silme veriyi götürmez, Program Files'a kurulumda yazma izni sorunu olmaz.
    /// </summary>
    public static string VeriKlasoru { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FilmDiziOyunTakip");

    /// <summary>appsettings.json dosyasını okur ve ayarları döner.</summary>
    public static IConfiguration Yukle()
    {
        return new ConfigurationBuilder()
            .SetBasePath(AyarKlasorunuBul())
            .AddJsonFile(AyarDosyasiAdi, optional: false, reloadOnChange: false)
            .Build();
    }

    /// <summary>
    /// "ConnectionStrings:Varsayilan" değerini okur ve veritabanı yolunu çözer.
    /// Veritabanı yolunun çözüldüğü TEK yer burasıdır:
    /// - Yol göreliyse (örn. "kutuphane.db") VeriKlasoru'na göre mutlak yola çevrilir.
    /// - Mutlak yol verilmişse (örn. "Data Source=D:\\Veri\\kutuphane.db") olduğu gibi kullanılır.
    /// Böylece çalışan uygulama da "dotnet ef" komutları da her zaman aynı dosyayı kullanır.
    /// </summary>
    public static string BaglantiDizesiGetir(IConfiguration ayarlar)
    {
        string? baglantiDizesi = ayarlar.GetConnectionString(BaglantiDizesiAdi);
        if (string.IsNullOrWhiteSpace(baglantiDizesi))
            throw new InvalidOperationException(
                $"{AyarDosyasiAdi} içinde 'ConnectionStrings:{BaglantiDizesiAdi}' bulunamadı.");

        var builder = new SqliteConnectionStringBuilder(baglantiDizesi);
        bool bellekteMi = builder.DataSource == ":memory:"; // Bellek içi veritabanının dosya yolu yoktur.
        if (!bellekteMi && !Path.IsPathRooted(builder.DataSource))
            builder.DataSource = Path.Combine(VeriKlasoru, builder.DataSource);

        return builder.ToString();
    }

    /// <summary>TMDB Read Access Token değerini doğrular ve döner.</summary>
    public static string TmdbTokenGetir(IConfiguration ayarlar) =>
        ZorunluDegerDogrula(ayarlar[TmdbTokenAnahtari], TmdbTokenAnahtari);

    /// <summary>RAWG API anahtarını doğrular ve döner.</summary>
    public static string RawgAnahtariGetir(IConfiguration ayarlar) =>
        ZorunluDegerDogrula(ayarlar[RawgApiKeyAnahtari], RawgApiKeyAnahtari);

    /// <summary>Yapay zeka sağlayıcı adını ("Gemini" / "Claude") doğrular ve döner.</summary>
    public static string AiSaglayiciGetir(IConfiguration ayarlar) =>
        ZorunluDegerDogrula(ayarlar[AiSaglayiciAnahtari], AiSaglayiciAnahtari);

    /// <summary>Yapay zeka API anahtarını doğrular ve döner.</summary>
    public static string AiAnahtariGetir(IConfiguration ayarlar) =>
        ZorunluDegerDogrula(ayarlar[AiApiKeyAnahtari], AiApiKeyAnahtari);

    /// <summary>Yapay zeka model adını doğrular ve döner (model adı koda sabit yazılmaz).</summary>
    public static string AiModelGetir(IConfiguration ayarlar) =>
        ZorunluDegerDogrula(ayarlar[AiModelAnahtari], AiModelAnahtari);

    /// <summary>Yapay zeka sağlayıcısı, API anahtarı ve model adını birlikte okuyup doğrular.</summary>
    public static AiAyarlari AiAyarlariGetir(IConfiguration ayarlar)
    {
        return new AiAyarlari(
            AiSaglayiciGetir(ayarlar),
            AiAnahtariGetir(ayarlar),
            AiModelGetir(ayarlar));
    }

    /// <summary>
    /// Bir ayar değerinin boş olmadığını ve örnek ("BURAYA_...") metin olarak
    /// bırakılmadığını doğrular. Güvenlik gereği ham değer hata mesajına ASLA yazılmaz.
    /// </summary>
    public static string ZorunluDegerDogrula(string? deger, string anahtarYolu)
    {
        if (string.IsNullOrWhiteSpace(deger))
            throw new AyarHatasi(
                anahtarYolu,
                $"{AyarDosyasiAdi} içinde '{anahtarYolu}' ayarı eksik veya boş bırakılmış.");

        string temiz = deger.Trim();
        if (temiz.StartsWith(OrnekDegerOnEki, StringComparison.OrdinalIgnoreCase))
            throw new AyarHatasi(
                anahtarYolu,
                $"{AyarDosyasiAdi} içindeki '{anahtarYolu}' ayarı örnek değerde bırakılmış. Lütfen geçerli değerinizi girin.");

        return temiz;
    }

    /// <summary>
    /// appsettings.json'u arar: önce programın çalıştığı klasör (bin\...),
    /// bulunamazsa çalışma dizininden başlayarak üst klasörler
    /// (EF Core migration komutları çözüm kökündeki dosyayı böyle bulur).
    /// </summary>
    private static string AyarKlasorunuBul()
    {
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, AyarDosyasiAdi)))
            return AppContext.BaseDirectory;

        DirectoryInfo? klasor = new(Directory.GetCurrentDirectory());
        while (klasor is not null)
        {
            if (File.Exists(Path.Combine(klasor.FullName, AyarDosyasiAdi)))
                return klasor.FullName;
            klasor = klasor.Parent;
        }

        throw new FileNotFoundException(
            $"{AyarDosyasiAdi} bulunamadı. Çözüm kökündeki appsettings.example.json dosyasını " +
            $"{AyarDosyasiAdi} olarak kopyalayıp kendi anahtarlarınızı girin.");
    }
}

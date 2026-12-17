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

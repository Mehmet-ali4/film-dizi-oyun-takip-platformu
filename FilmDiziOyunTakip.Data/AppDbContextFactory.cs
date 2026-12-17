using FilmDiziOyunTakip.Data.Ayarlar;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FilmDiziOyunTakip.Data;

/// <summary>
/// AppDbContext üretir.
/// - EF Core araçları ("dotnet ef migrations add", "database update") tasarım zamanında
///   IDesignTimeDbContextFactory arayüzü sayesinde bu sınıfı kullanır.
/// - Uygulama çalışırken de Olustur() çağrılarak aynı ayarlarla context elde edilir.
/// Bağlantı dizesi her iki durumda da appsettings.json'dan okunur.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    /// <summary>appsettings.json'daki bağlantı dizesiyle context oluşturur.</summary>
    public static AppDbContext Olustur()
    {
        var ayarlar = AyarYukleyici.Yukle();
        return Olustur(AyarYukleyici.BaglantiDizesiGetir(ayarlar));
    }

    /// <summary>
    /// Verilen bağlantı dizesiyle context oluşturur (örn. testlerde geçici bir veritabanı için).
    /// SQLite eksik klasörü kendisi oluşturmadığı için klasör burada hazırlanır.
    /// </summary>
    public static AppDbContext Olustur(string baglantiDizesi)
    {
        string dosyaYolu = new SqliteConnectionStringBuilder(baglantiDizesi).DataSource;
        string? klasor = Path.GetDirectoryName(dosyaYolu);
        if (!string.IsNullOrEmpty(klasor))
            Directory.CreateDirectory(klasor);

        var secenekler = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(baglantiDizesi)
            .Options;

        return new AppDbContext(secenekler);
    }

    public AppDbContext CreateDbContext(string[] args) => Olustur();
}

using FilmDiziOyunTakip.Data.Ayarlar;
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
    public static AppDbContext Olustur()
    {
        var ayarlar = AyarYukleyici.Yukle();
        string baglantiDizesi = AyarYukleyici.BaglantiDizesiGetir(ayarlar);

        var secenekler = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(baglantiDizesi)
            .Options;

        return new AppDbContext(secenekler);
    }

    public AppDbContext CreateDbContext(string[] args) => Olustur();
}

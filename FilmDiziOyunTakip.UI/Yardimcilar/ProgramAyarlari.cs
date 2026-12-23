using System.IO;
using FilmDiziOyunTakip.Data.Ayarlar;
using Microsoft.Extensions.Configuration;

namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>Başlangıçta okunan yapılandırma ve veritabanı bağlantı bilgisini taşır.</summary>
public sealed record BaslatmaAyarlari(
    IConfiguration Ayarlar,
    string BaglantiDizesi,
    bool AyarDosyasiBulundu);

/// <summary>
/// Masaüstü uygulaması için çalışma dizininden bağımsız ayar yükleyici.
/// Her zaman exe'nin bulunduğu klasöre (AppContext.BaseDirectory) bakar;
/// appsettings.json yoksa uygulama çökmez, varsayılan SQLite yoluyla devam eder.
/// </summary>
public static class ProgramAyarlari
{
    public const string VarsayilanBaglantiDizesi = "Data Source=kutuphane.db";
    public const string EksikAyarBilgiMesaji =
        "appsettings.example.json dosyasını appsettings.json olarak kopyalayıp anahtarlarınızı girin. " +
        "Anahtarsız da Kütüphane ve İstatistik çalışır.";

    public static BaslatmaAyarlari Yukle(string? tabanKlasor = null)
    {
        string klasor = string.IsNullOrWhiteSpace(tabanKlasor) ? AppContext.BaseDirectory : tabanKlasor;
        string dosyaYolu = Path.Combine(klasor, AyarYukleyici.AyarDosyasiAdi);

        if (File.Exists(dosyaYolu))
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(klasor)
                .AddJsonFile(AyarYukleyici.AyarDosyasiAdi, optional: false, reloadOnChange: false)
                .Build();

            // Dosya var ama ConnectionStrings:Varsayilan eksikse yine de güvenli varsayılanı kullan.
            string? hamBaglanti = config.GetConnectionString(AyarYukleyici.BaglantiDizesiAdi);
            if (string.IsNullOrWhiteSpace(hamBaglanti))
            {
                config = new ConfigurationBuilder()
                    .AddConfiguration(config)
                    .AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        [$"ConnectionStrings:{AyarYukleyici.BaglantiDizesiAdi}"] = VarsayilanBaglantiDizesi
                    })
                    .Build();
            }

            string baglanti = AyarYukleyici.BaglantiDizesiGetir(config);
            return new BaslatmaAyarlari(config, baglanti, AyarDosyasiBulundu: true);
        }

        // appsettings.json yoksa bellek içi varsayılan bağlantı dizesiyle açıl (Keşfet/AI çağrılınca uyarı verir).
        var varsayilanConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{AyarYukleyici.BaglantiDizesiAdi}"] = VarsayilanBaglantiDizesi
            })
            .Build();

        string varsayilanBaglanti = AyarYukleyici.BaglantiDizesiGetir(varsayilanConfig);
        return new BaslatmaAyarlari(varsayilanConfig, varsayilanBaglanti, AyarDosyasiBulundu: false);
    }
}

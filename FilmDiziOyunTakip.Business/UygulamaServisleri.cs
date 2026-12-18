using FilmDiziOyunTakip.Business.DisKaynaklar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Business.YapayZeka;
using FilmDiziOyunTakip.Data;
using FilmDiziOyunTakip.Data.Ayarlar;
using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Varliklar;
using Microsoft.Extensions.Configuration;

namespace FilmDiziOyunTakip.Business;

/// <summary>
/// Composition Root (birleştirme noktası): ayarlardan okuyup veritabanı oturumunu,
/// tek bir paylaşılan HttpClient örneğini, repository'leri, servisleri, dış kaynak
/// istemcilerini ve yapay zeka servisini tek yerde oluşturur.
/// UI projesinde Program.Main içinden tek satırla kullanılabilir:
///     using var servisler = UygulamaServisleri.Olustur();
/// </summary>
public sealed class UygulamaServisleri : IDisposable
{
    private readonly bool _httpClientSahibi;
    private bool _temizlendi;

    private UygulamaServisleri(
        IConfiguration ayarlar,
        AppDbContext dbContext,
        HttpClient httpClient,
        bool httpClientSahibi)
    {
        Ayarlar = ayarlar;
        DbContext = dbContext;
        HttpClient = httpClient;
        _httpClientSahibi = httpClientSahibi;

        // Repository'ler
        IcerikRepository = new IcerikRepository(dbContext);
        TurRepository = new EfRepository<Tur>(dbContext);
        PlatformRepository = new EfRepository<Platform>(dbContext);
        IncelemeRepository = new EfRepository<Inceleme>(dbContext);
        ListeRepository = new EfRepository<Liste>(dbContext);
        ListeIcerikRepository = new EfRepository<ListeIcerik>(dbContext);

        // Çekirdek iş servisleri
        IcerikServisi = new IcerikServisi(IcerikRepository, TurRepository, PlatformRepository);
        IncelemeServisi = new IncelemeServisi(IncelemeRepository, IcerikRepository);
        ListeServisi = new ListeServisi(ListeRepository, ListeIcerikRepository, IcerikRepository);
        IstatistikServisi = new IstatistikServisi(IcerikRepository);

        // Harici kaynak istemcileri (anahtarlar istek anında okunur; eksikse açılış çökmez)
        TmdbIstemcisi = new TmdbIstemcisi(httpClient, ayarlar);
        RawgIstemcisi = new RawgIstemcisi(httpClient, ayarlar);
        DisKaynakServisi = new DisKaynakServisi(
            IcerikServisi, TurRepository, PlatformRepository, TmdbIstemcisi, RawgIstemcisi);

        // Yapay zeka servisi (Ai:Saglayici ayarına göre Gemini veya Claude; ilk çağrıda çözülür)
        YapayZekaServisi = YapayZekaServisSecici.OlusturGecikmeli(
            ayarlar, httpClient, IcerikServisi, TurRepository, PlatformRepository);
    }

    public IConfiguration Ayarlar { get; }
    public AppDbContext DbContext { get; }
    public HttpClient HttpClient { get; }

    public IIcerikRepository IcerikRepository { get; }
    public IRepository<Tur> TurRepository { get; }
    public IRepository<Platform> PlatformRepository { get; }
    public IRepository<Inceleme> IncelemeRepository { get; }
    public IRepository<Liste> ListeRepository { get; }
    public IRepository<ListeIcerik> ListeIcerikRepository { get; }

    public IIcerikServisi IcerikServisi { get; }
    public IIncelemeServisi IncelemeServisi { get; }
    public IListeServisi ListeServisi { get; }
    public IIstatistikServisi IstatistikServisi { get; }

    public IDisKaynakIstemcisi TmdbIstemcisi { get; }
    public IDisKaynakIstemcisi RawgIstemcisi { get; }
    public IDisKaynakServisi DisKaynakServisi { get; }

    public IYapayZekaServisi YapayZekaServisi { get; }

    /// <summary>appsettings.json'dan ayarları yükleyip tüm servisleri hazırlar.</summary>
    public static UygulamaServisleri Olustur(bool veritabaniniHazirla = true)
    {
        var ayarlar = AyarYukleyici.Yukle();
        string baglantiDizesi = AyarYukleyici.BaglantiDizesiGetir(ayarlar);
        var dbContext = AppDbContextFactory.Olustur(baglantiDizesi);

        if (veritabaniniHazirla)
            VeritabaniHazirlayici.VeritabaniHazirla(dbContext);

        return new UygulamaServisleri(ayarlar, dbContext, new HttpClient(), httpClientSahibi: true);
    }

    /// <summary>Testler veya özel ayar/HttpClient ile kurulum için overload.</summary>
    public static UygulamaServisleri Olustur(
        IConfiguration ayarlar,
        AppDbContext dbContext,
        HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(ayarlar);
        ArgumentNullException.ThrowIfNull(dbContext);

        bool sahipMi = httpClient is null;
        return new UygulamaServisleri(ayarlar, dbContext, httpClient ?? new HttpClient(), sahipMi);
    }

    public void Dispose()
    {
        if (_temizlendi)
            return;

        _temizlendi = true;
        DbContext.Dispose();
        if (_httpClientSahibi)
            HttpClient.Dispose();
    }
}

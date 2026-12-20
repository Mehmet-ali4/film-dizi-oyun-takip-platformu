using FilmDiziOyunTakip.Business.DisKaynaklar;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>
/// TMDB/RAWG sonuçlarını uygulama varlıklarına (Film/Dizi/Oyun) dönüştürüp
/// mevcut IcerikServisi üzerinden kütüphaneye ekler.
/// </summary>
public class DisKaynakServisi : ServisTabani, IDisKaynakServisi
{
    public static readonly TimeSpan PlatformOnbellekSuresi = TimeSpan.FromDays(7);

    private readonly IIcerikServisi _icerikServisi;
    private readonly IRepository<Tur> _turRepository;
    private readonly IRepository<Platform> _platformRepository;
    private readonly IDisKaynakIstemcisi _tmdbIstemcisi;
    private readonly IDisKaynakIstemcisi _rawgIstemcisi;

    public DisKaynakServisi(
        IIcerikServisi icerikServisi,
        IRepository<Tur> turRepository,
        IRepository<Platform> platformRepository,
        IDisKaynakIstemcisi tmdbIstemcisi,
        IDisKaynakIstemcisi rawgIstemcisi)
    {
        _icerikServisi = icerikServisi;
        _turRepository = turRepository;
        _platformRepository = platformRepository;
        _tmdbIstemcisi = tmdbIstemcisi;
        _rawgIstemcisi = rawgIstemcisi;
    }

    public Task<List<AramaSonucu>> FilmDiziAraAsync(string sorgu) =>
        CalistirAsync(() => _tmdbIstemcisi.AraAsync(sorgu));

    public Task<List<AramaSonucu>> OyunAraAsync(string sorgu) =>
        CalistirAsync(() => _rawgIstemcisi.AraAsync(sorgu));

    public Task<List<PlatformBilgisi>> PlatformlariGetirAsync(AramaSonucu secim) => CalistirAsync(async () =>
    {
        ArgumentNullException.ThrowIfNull(secim);
        if (string.IsNullOrWhiteSpace(secim.DisId))
            throw new IsKuraliHatasi("Platform bilgisi sorgulanacak içeriğin dış kaynak kimliği boş olamaz.");

        var istemci = IstemciSec(secim.IcerikTipi);
        string disId = DisIdNormalizeEt(secim.IcerikTipi, secim.DisId);
        return await istemci.PlatformlariGetirAsync(disId);
    });

    public Task<Icerik> KutuphaneyeAktarAsync(AramaSonucu secim) => CalistirAsync(async () =>
    {
        ArgumentNullException.ThrowIfNull(secim);
        if (string.IsNullOrWhiteSpace(secim.DisId))
            throw new IsKuraliHatasi("Aktarılacak içeriğin dış kaynak kimliği boş olamaz.");

        var istemci = IstemciSec(secim.IcerikTipi);

        // Ağ çağrılarını veritabanına yazmadan ÖNCE yap; bağlantı hatası olursa yarım kayıt kalmasın.
        var detay = await istemci.DetayGetirAsync(secim.DisId);
        var disPlatformlar = await istemci.PlatformlariGetirAsync(detay.DisId);

        var icerik = IcerikOlustur(detay);
        await _icerikServisi.EkleAsync(icerik); // Tekrar varsa mevcut IsKuraliHatasi burada fırlar.

        // Tür eşlemesi: veritabanında bulunmayan türler atlanır.
        var dbTurler = await _turRepository.TumunuGetirAsync();
        var tumDisTurAdlari = detay.Turler.Count > 0 ? detay.Turler : secim.Turler;
        foreach (var tur in TurEsleyici.Eslestir(tumDisTurAdlari, dbTurler))
        {
            await _icerikServisi.TurAtaAsync(icerik.Id, tur.Id);
        }

        // Platform eşlemesi: veritabanında bulunmayan platformlar atlanır (uydurulmaz).
        await PlatformlariKaydetAsync(icerik, disPlatformlar, mevcutFiyatiKoru: false);

        return await _icerikServisi.GetirAsync(icerik.Id);
    });

    public bool PlatformYenilemeGerekliMi(Icerik icerik)
    {
        ArgumentNullException.ThrowIfNull(icerik);

        // Elle eklenmiş (dış kaynak kimliği olmayan) içeriklerde yenileme yapılmaz.
        if (string.IsNullOrWhiteSpace(icerik.DisKaynakId))
            return false;

        if (icerik.IcerikPlatformlar.Count == 0)
            return true;

        DateTime enEskiGuncelleme = icerik.IcerikPlatformlar.Min(ip => ip.SonGuncelleme);
        return (DateTime.Now - enEskiGuncelleme) > PlatformOnbellekSuresi;
    }

    public Task<bool> GerekirsePlatformlariYenileAsync(int icerikId) => CalistirAsync(async () =>
    {
        var icerik = await _icerikServisi.GetirAsync(icerikId);
        if (!PlatformYenilemeGerekliMi(icerik))
            return false;

        await PlatformlariYenileIcAsync(icerik);
        return true;
    });

    public Task PlatformlariZorlaYenileAsync(int icerikId) => CalistirAsync(async () =>
    {
        var icerik = await _icerikServisi.GetirAsync(icerikId);
        if (string.IsNullOrWhiteSpace(icerik.DisKaynakId))
            throw new IsKuraliHatasi("Bu içerik bir dış kaynağa bağlı değil; platform bilgisi yenilenemez.");

        await PlatformlariYenileIcAsync(icerik);
    });

    private async Task PlatformlariYenileIcAsync(Icerik icerik)
    {
        var istemci = IstemciSec(icerik.Tip);
        string disId = DisIdNormalizeEt(icerik.Tip, icerik.DisKaynakId!);

        // Çevrimdışı güvenlik: önce ağdan veri alınır; hata çıkarsa mevcut DB kayıtlarına dokunulmaz.
        var disPlatformlar = await istemci.PlatformlariGetirAsync(disId);
        await PlatformlariKaydetAsync(icerik, disPlatformlar, mevcutFiyatiKoru: true);
    }

    private async Task PlatformlariKaydetAsync(
        Icerik icerik,
        List<PlatformBilgisi> disPlatformlar,
        bool mevcutFiyatiKoru)
    {
        var dbPlatformlar = await _platformRepository.TumunuGetirAsync();

        // Aynı veritabanı platformuna birden çok dış kayıt eşlenebilir (örn. PS4 ve PS5 -> PlayStation).
        // İlk dolu bağlantıyı koruyarak PlatformId bazında tekilleştiriyoruz.
        var eslesenler = new Dictionary<int, string?>();
        foreach (var bilgi in disPlatformlar)
        {
            var platform = PlatformEsleyici.Eslestir(bilgi.PlatformAdi, dbPlatformlar);
            if (platform is null)
                continue;

            if (!eslesenler.TryGetValue(platform.Id, out string? mevcutBaglanti)
                || (string.IsNullOrWhiteSpace(mevcutBaglanti) && !string.IsNullOrWhiteSpace(bilgi.Baglanti)))
            {
                eslesenler[platform.Id] = bilgi.Baglanti;
            }
        }

        foreach (var (platformId, baglanti) in eslesenler)
        {
            decimal? fiyat = null;
            if (mevcutFiyatiKoru)
            {
                fiyat = icerik.IcerikPlatformlar
                    .FirstOrDefault(ip => ip.PlatformId == platformId)
                    ?.Fiyat;
            }

            await _icerikServisi.PlatformAtaAsync(icerik.Id, platformId, fiyat, baglanti);
        }
    }

    private IDisKaynakIstemcisi IstemciSec(IcerikTipi tip) => tip switch
    {
        IcerikTipi.Film or IcerikTipi.Dizi => _tmdbIstemcisi,
        IcerikTipi.Oyun => _rawgIstemcisi,
        _ => throw new IsKuraliHatasi("Desteklenmeyen içerik tipi.")
    };

    private static string DisIdNormalizeEt(IcerikTipi tip, string disId)
    {
        string temiz = disId.Trim();
        if (temiz.Contains(':'))
            return temiz;

        // Önceki sürümden düz sayısal kimlikle eklenmiş kayıtlar için uyumluluk.
        return tip switch
        {
            IcerikTipi.Film => $"movie:{temiz}",
            IcerikTipi.Dizi => $"tv:{temiz}",
            IcerikTipi.Oyun => $"rawg:{temiz}",
            _ => temiz
        };
    }

    private static Icerik IcerikOlustur(DisIcerikDetayi detay)
    {
        string baslik = MetniKirp(detay.Baslik, 200)!;
        string? aciklama = MetniKirp(detay.Ozet, 2000);
        string? posterYolu = MetniKirp(detay.PosterUrl, 500);
        int? yayinYili = GecerliYil(detay.Yil);

        Icerik icerik = detay.IcerikTipi switch
        {
            IcerikTipi.Film => new Film(baslik)
            {
                SureDakika = detay.SureDakika > 0 ? detay.SureDakika : null
            },
            IcerikTipi.Dizi => new Dizi(baslik, detay.ToplamBolum > 0 ? detay.ToplamBolum.Value : 0)
            {
                SezonSayisi = detay.SezonSayisi > 0 ? detay.SezonSayisi : null
            },
            IcerikTipi.Oyun => new Oyun(baslik)
            {
                HedefSaat = detay.HedefSaat > 0 ? detay.HedefSaat.Value : 0
            },
            _ => throw new IsKuraliHatasi("Desteklenmeyen içerik tipi.")
        };

        icerik.Aciklama = aciklama;
        icerik.YayinYili = yayinYili;
        icerik.PosterYolu = posterYolu;
        icerik.DisKaynakId = MetniKirp(detay.DisId, 50);
        return icerik;
    }

    private static string? MetniKirp(string? metin, int maksUzunluk)
    {
        if (string.IsNullOrWhiteSpace(metin))
            return null;

        string temiz = metin.Trim();
        return temiz.Length <= maksUzunluk ? temiz : temiz[..maksUzunluk];
    }

    private static int? GecerliYil(int? yil)
    {
        if (yil is null)
            return null;

        return yil >= 1888 && yil <= DateTime.Now.Year + 10 ? yil : null;
    }
}

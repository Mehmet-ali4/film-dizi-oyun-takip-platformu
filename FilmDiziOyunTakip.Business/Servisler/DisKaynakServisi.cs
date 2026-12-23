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
    public static readonly TimeSpan KesfetOnbellekSuresi = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan YorumOnbellekSuresi = TimeSpan.FromMinutes(10);

    private readonly IIcerikServisi _icerikServisi;
    private readonly IRepository<Tur> _turRepository;
    private readonly IRepository<Platform> _platformRepository;
    private readonly IDisKaynakIstemcisi _tmdbIstemcisi;
    private readonly IDisKaynakIstemcisi _rawgIstemcisi;
    private readonly object _onbellekKilit = new();
    private readonly Dictionary<KesfetKategorisi, (DateTime Zaman, List<AramaSonucu> Liste)> _kesfetOnbellek = [];
    private readonly Dictionary<string, (DateTime Zaman, List<ToplulukYorumu> Liste)> _yorumOnbellek =
        new(StringComparer.OrdinalIgnoreCase);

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

    public Task<List<AramaSonucu>> KesfetListesiGetirAsync(KesfetKategorisi kategori, bool zorlaYenile = false) =>
        CalistirAsync(async () =>
        {
            if (!zorlaYenile)
            {
                lock (_onbellekKilit)
                {
                    if (_kesfetOnbellek.TryGetValue(kategori, out var kayit)
                        && (DateTime.UtcNow - kayit.Zaman) < KesfetOnbellekSuresi)
                    {
                        return new List<AramaSonucu>(kayit.Liste);
                    }
                }
            }

            List<AramaSonucu> liste;
            if (kategori is KesfetKategorisi.Filmler or KesfetKategorisi.Diziler)
            {
                liste = await _tmdbIstemcisi.ListeGetirAsync(kategori);
            }
            else if (kategori == KesfetKategorisi.Oyunlar)
            {
                liste = await _rawgIstemcisi.ListeGetirAsync(kategori);
            }
            else
            {
                // Karma kategorilerde iki kaynaktan biri eksik anahtar / ağ hatası verse bile
                // diğer kaynağın sonuçlarını göstermeye devam et.
                List<AramaSonucu> tmdb = [];
                List<AramaSonucu> rawg = [];
                Exception? tmdbHata = null;
                Exception? rawgHata = null;

                try { tmdb = await _tmdbIstemcisi.ListeGetirAsync(kategori); }
                catch (Exception ex) { tmdbHata = ex; }

                try { rawg = await _rawgIstemcisi.ListeGetirAsync(kategori); }
                catch (Exception ex) { rawgHata = ex; }

                if (tmdbHata is not null && rawgHata is not null)
                    throw tmdbHata;

                liste = KaristirVeTekillestir(tmdb, rawg);
            }

            lock (_onbellekKilit)
            {
                _kesfetOnbellek[kategori] = (DateTime.UtcNow, liste);
            }

            return new List<AramaSonucu>(liste);
        });

    private static List<AramaSonucu> KaristirVeTekillestir(List<AramaSonucu> birinci, List<AramaSonucu> ikinci)
    {
        var sonuc = new List<AramaSonucu>();
        var gorulen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int max = Math.Max(birinci.Count, ikinci.Count);

        for (int i = 0; i < max; i++)
        {
            if (i < birinci.Count && gorulen.Add(birinci[i].DisId))
                sonuc.Add(birinci[i]);
            if (i < ikinci.Count && gorulen.Add(ikinci[i].DisId))
                sonuc.Add(ikinci[i]);
        }

        return sonuc;
    }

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

    /// <summary>
    /// Verilen DisKaynakId ve içerik tipinden standart TMDB kimliğini ("movie:123" veya "tv:70523") çıkarır.
    /// Oyun, boş veya geçersiz biçimde null döner.
    /// </summary>
    public static string? TmdbKimligiCozumle(string? disKaynakId, IcerikTipi tip)
    {
        if (tip == IcerikTipi.Oyun || string.IsNullOrWhiteSpace(disKaynakId))
            return null;

        string temiz = disKaynakId.Trim();
        int ayirici = temiz.IndexOf(':');
        if (ayirici < 0)
        {
            if (!int.TryParse(temiz, out int duzId) || duzId <= 0)
                return null;

            return tip switch
            {
                IcerikTipi.Film => $"movie:{duzId}",
                IcerikTipi.Dizi => $"tv:{duzId}",
                _ => null
            };
        }

        if (ayirici == 0 || ayirici >= temiz.Length - 1)
            return null;

        string onek = temiz[..ayirici].ToLowerInvariant() switch
        {
            "movie" or "film" => "movie",
            "tv" or "dizi" => "tv",
            _ => string.Empty
        };

        if (onek.Length == 0)
            return null;

        string idMetni = temiz[(ayirici + 1)..].Trim();
        if (!int.TryParse(idMetni, out int sayisalId) || sayisalId <= 0)
            return null;

        return $"{onek}:{sayisalId}";
    }

    public Task<List<ToplulukYorumu>> ToplulukYorumlariniGetirAsync(
        string? disKaynakId,
        IcerikTipi tip,
        bool zorlaYenile = false) => CalistirAsync(async () =>
    {
        string? tmdbId = TmdbKimligiCozumle(disKaynakId, tip);
        if (tmdbId is null)
            return [];

        if (!zorlaYenile)
        {
            lock (_onbellekKilit)
            {
                if (_yorumOnbellek.TryGetValue(tmdbId, out var kayit)
                    && (DateTime.UtcNow - kayit.Zaman) < YorumOnbellekSuresi)
                {
                    return new List<ToplulukYorumu>(kayit.Liste);
                }
            }
        }

        // Yorumlar yalnızca bellekte 10 dk önbelleğe alınır; veritabanına ASLA yazılmaz.
        var yorumlar = await _tmdbIstemcisi.YorumlariGetirAsync(tmdbId);

        lock (_onbellekKilit)
        {
            _yorumOnbellek[tmdbId] = (DateTime.UtcNow, yorumlar);
        }

        return new List<ToplulukYorumu>(yorumlar);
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

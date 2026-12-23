using System.Net;
using System.Text.Json;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Business.Servisler;
using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.YapayZeka;

/// <summary>
/// Gemini ve Claude stratejilerinin ortak tabanı (KALITIM + TEMPLATE METHOD).
/// Öneri üretme, doğal dil filtreleme ve veritabanından arama akışı burada ortaktır;
/// yalnızca sağlayıcıya özel HTTP isteğini MetinUretAsync alt sınıflara bırakır.
/// </summary>
public abstract class YapayZekaServisiTabani : ServisTabani, IYapayZekaServisi
{
    /// <summary>AI modelleri (özellikle düşünme destekli modeller) yavaş yanıt verebildiği için 60 sn.</summary>
    public static readonly TimeSpan VarsayilanZamanAsimi = TimeSpan.FromSeconds(60);
    public const int MaksZamanAsimiTekrari = 1;
    public const string BosKutuphaneMesaji = "Önce kütüphanenize birkaç içerik ekleyin.";

    private static readonly TimeSpan[] YenidenDenemeBeklemeleri =
    [
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(4)
    ];

    protected readonly HttpClient Http;
    private readonly IIcerikServisi _icerikServisi;
    private readonly IRepository<Tur> _turRepository;
    private readonly IRepository<Platform> _platformRepository;
    private readonly TimeSpan _zamanAsimi;

    protected YapayZekaServisiTabani(
        HttpClient httpClient,
        IIcerikServisi icerikServisi,
        IRepository<Tur> turRepository,
        IRepository<Platform> platformRepository,
        TimeSpan? zamanAsimi = null)
    {
        Http = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _icerikServisi = icerikServisi ?? throw new ArgumentNullException(nameof(icerikServisi));
        _turRepository = turRepository ?? throw new ArgumentNullException(nameof(turRepository));
        _platformRepository = platformRepository ?? throw new ArgumentNullException(nameof(platformRepository));
        _zamanAsimi = zamanAsimi ?? VarsayilanZamanAsimi;
    }

    public Task<List<OneriSonucu>> OneriAlAsync(int adet = 5) => CalistirAsync(async () =>
    {
        if (adet is < 1 or > 20)
            throw new IsKuraliHatasi("Öneri adedi 1 ile 20 arasında olmalıdır.");

        var icerikler = await _icerikServisi.ListeleAsync();
        if (icerikler.Count == 0)
            throw new IsKuraliHatasi(BosKutuphaneMesaji);

        string sistemTalimati = PromptSablonlari.OneriSistemTalimati(adet);
        string kutuphaneOzeti = PromptSablonlari.KutuphaneOzetiOlustur(icerikler);

        string hamYanit = await MetinUretAsync(sistemTalimati, kutuphaneOzeti);
        return AiCiktiAyristirici.OnerileriAyristir(hamYanit);
    });

    public Task<AramaFiltresi> DogalDilFiltresiCozumleAsync(string kullaniciSorgusu) => CalistirAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(kullaniciSorgusu))
            throw new IsKuraliHatasi("Arama cümlesi boş olamaz.");

        var turler = await _turRepository.TumunuGetirAsync();
        var platformlar = await _platformRepository.TumunuGetirAsync();

        string sistemTalimati = PromptSablonlari.DogalDilAramaSistemTalimati(
            turler.Select(t => t.Ad),
            platformlar.Select(p => p.Ad));

        string hamYanit = await MetinUretAsync(sistemTalimati, kullaniciSorgusu.Trim());
        return AiCiktiAyristirici.AramaFiltresiAyristir(hamYanit, turler, platformlar);
    });

    public async Task<List<Icerik>> DogalDilIleAraAsync(string kullaniciSorgusu)
    {
        var detay = await DogalDilIleDetayliAraAsync(kullaniciSorgusu);
        return detay.Sonuclar;
    }

    public Task<DogalDilAramaSonucu> DogalDilIleDetayliAraAsync(string kullaniciSorgusu) => CalistirAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(kullaniciSorgusu))
            throw new IsKuraliHatasi("Arama cümlesi boş olamaz.");

        var tumIcerikler = await _icerikServisi.ListeleAsync();
        if (tumIcerikler.Count == 0)
            throw new IsKuraliHatasi(BosKutuphaneMesaji);

        var filtre = await DogalDilFiltresiCozumleAsync(kullaniciSorgusu);

        int? turId = null;
        if (!string.IsNullOrWhiteSpace(filtre.TurAdi))
        {
            var eslesen = await _turRepository.BulAsync(t => t.Ad == filtre.TurAdi);
            turId = eslesen.FirstOrDefault()?.Id;
        }

        int? platformId = null;
        if (!string.IsNullOrWhiteSpace(filtre.PlatformAdi))
        {
            var eslesen = await _platformRepository.BulAsync(p => p.Ad == filtre.PlatformAdi);
            platformId = eslesen.FirstOrDefault()?.Id;
        }

        // Sonuç her zaman kendi veritabanımızdan gelir; AI yalnızca filtreyi çözer.
        var adaylar = await _icerikServisi.FiltreleAsync(filtre.Durum, filtre.Tip, turId, platformId);
        return new DogalDilAramaSonucu
        {
            Filtre = filtre,
            Sonuclar = EkFiltreleriUygula(adaylar, filtre)
        };
    });

    /// <summary>Sağlayıcıya özel HTTP çağrısını yapar ve üretilen metni döner.</summary>
    protected abstract Task<string> MetinUretAsync(string sistemTalimati, string kullaniciMesaji);

    /// <summary>
    /// İsteği gönderir; HTTP 429 ve 503 için artan beklemeyle (1, 2, 4 sn) en fazla 3 kez,
    /// zaman aşımında en fazla 1 kez yeniden dener.
    /// Her denemede yeni HttpRequestMessage üretildiği için fabrika metodu alır.
    /// </summary>
    protected async Task<JsonDocument> JsonGonderAsync(Func<HttpRequestMessage> istekOlusturucu, string saglayiciAdi)
    {
        int zamanAsimiDenemesi = 0;

        for (int deneme = 0; ; deneme++)
        {
            using var istek = istekOlusturucu();
            using var cts = new CancellationTokenSource(_zamanAsimi);
            HttpResponseMessage yanit;

            try
            {
                yanit = await Http.SendAsync(istek, cts.Token);
            }
            catch (OperationCanceledException)
            {
                if (zamanAsimiDenemesi < MaksZamanAsimiTekrari)
                {
                    zamanAsimiDenemesi++;
                    continue;
                }
                throw new YapayZekaHatasi($"{saglayiciAdi} isteği zaman aşımına uğradı. İnternet bağlantınızı kontrol edin.");
            }
            catch (TimeoutException)
            {
                if (zamanAsimiDenemesi < MaksZamanAsimiTekrari)
                {
                    zamanAsimiDenemesi++;
                    continue;
                }
                throw new YapayZekaHatasi($"{saglayiciAdi} isteği zaman aşımına uğradı. İnternet bağlantınızı kontrol edin.");
            }
            catch (HttpRequestException)
            {
                throw new YapayZekaHatasi($"{saglayiciAdi} servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.");
            }

            using (yanit)
            {
                if (!yanit.IsSuccessStatusCode)
                {
                    bool yenidenDenenebilir = yanit.StatusCode is HttpStatusCode.ServiceUnavailable or (HttpStatusCode)429;
                    if (yenidenDenenebilir && deneme < YenidenDenemeBeklemeleri.Length)
                    {
                        await Task.Delay(YenidenDenemeBeklemeleri[deneme]);
                        continue;
                    }

                    string mesaj = yanit.StatusCode switch
                    {
                        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                            $"{saglayiciAdi} kimlik doğrulaması başarısız. Lütfen appsettings.json içindeki AI anahtarınızı kontrol edin.",
                        HttpStatusCode.NotFound =>
                            $"{saglayiciAdi} modeli veya uç noktası bulunamadı. Lütfen appsettings.json içindeki 'Ai:Model' ayarını kontrol edin.",
                        (HttpStatusCode)429 =>
                            $"{saglayiciAdi} istek sınırı aşıldı. Lütfen biraz bekleyip tekrar deneyin. Servis şu an yoğun, birkaç dakika sonra tekrar deneyin.",
                        HttpStatusCode.ServiceUnavailable =>
                            $"{saglayiciAdi} servisi hatası (HTTP 503). Servis şu an yoğun, birkaç dakika sonra tekrar deneyin.",
                        _ =>
                            $"{saglayiciAdi} servisi hatası (HTTP {(int)yanit.StatusCode})."
                    };

                    throw new YapayZekaHatasi(mesaj, yanit.StatusCode);
                }

                string govde;
                try
                {
                    govde = await yanit.Content.ReadAsStringAsync(cts.Token);
                }
                catch (OperationCanceledException)
                {
                    if (zamanAsimiDenemesi < MaksZamanAsimiTekrari)
                    {
                        zamanAsimiDenemesi++;
                        continue;
                    }
                    throw new YapayZekaHatasi($"{saglayiciAdi} yanıtı okunurken zaman aşımına uğradı.");
                }
                catch (HttpRequestException)
                {
                    throw new YapayZekaHatasi($"{saglayiciAdi} yanıtı alınırken bağlantı kesildi.");
                }

                try
                {
                    var dokuman = JsonDocument.Parse(govde);
                    if (dokuman.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        dokuman.Dispose();
                        throw new YapayZekaHatasi($"{saglayiciAdi} servisinden geçersiz (bozuk JSON) yanıt geldi.");
                    }

                    return dokuman;
                }
                catch (JsonException)
                {
                    throw new YapayZekaHatasi($"{saglayiciAdi} servisinden geçersiz (bozuk JSON) yanıt geldi.");
                }
            }
        }
    }

    private static List<Icerik> EkFiltreleriUygula(List<Icerik> adaylar, AramaFiltresi filtre)
    {
        IEnumerable<Icerik> sorgu = adaylar;

        if (filtre.MinPuan is not null)
        {
            sorgu = sorgu.Where(i =>
            {
                double? ort = i.OrtalamaPuanHesapla();
                return ort is not null && ort >= filtre.MinPuan;
            });
        }

        if (filtre.BaslangicYili is not null)
            sorgu = sorgu.Where(i => i.YayinYili >= filtre.BaslangicYili);

        if (filtre.BitisYili is not null)
            sorgu = sorgu.Where(i => i.YayinYili <= filtre.BitisYili);

        // Süre filtresi yalnızca filmlere uygulanır; "kısa dizi" aramasında diziler elenmez.
        if (filtre.MaksSureDakika is not null)
            sorgu = sorgu.Where(i => i is not Film f || f.SureDakika is null || f.SureDakika <= filtre.MaksSureDakika);

        // Bölüm filtresi yalnızca dizilere uygulanır.
        if (filtre.MaksBolumSayisi is not null)
            sorgu = sorgu.Where(i => i is not Dizi d || d.ToplamBolum == 0 || d.ToplamBolum <= filtre.MaksBolumSayisi);

        if (!string.IsNullOrWhiteSpace(filtre.AnahtarKelime))
        {
            string aranan = filtre.AnahtarKelime.Trim();
            sorgu = sorgu.Where(i =>
                i.Baslik.Contains(aranan, StringComparison.OrdinalIgnoreCase)
                || (i.Aciklama?.Contains(aranan, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        return sorgu.ToList();
    }
}

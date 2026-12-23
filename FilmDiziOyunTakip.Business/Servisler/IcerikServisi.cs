using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>
/// İçerik iş kuralları. Veritabanına doğrudan dokunmaz; repository'ler üzerinden çalışır.
/// Bağımlılıklar constructor'dan arayüz olarak alınır (CONSTRUCTOR INJECTION):
/// servis hangi somut repository'nin geldiğini bilmez, test için sahtesi verilebilir.
/// </summary>
public class IcerikServisi : ServisTabani, IIcerikServisi
{
    private readonly IIcerikRepository _icerikRepository;
    private readonly IRepository<Tur> _turRepository;
    private readonly IRepository<Platform> _platformRepository;

    public IcerikServisi(
        IIcerikRepository icerikRepository,
        IRepository<Tur> turRepository,
        IRepository<Platform> platformRepository)
    {
        _icerikRepository = icerikRepository;
        _turRepository = turRepository;
        _platformRepository = platformRepository;
    }

    public Task<Icerik> EkleAsync(Icerik icerik) => CalistirAsync(async () =>
    {
        ArgumentNullException.ThrowIfNull(icerik);

        if (await _icerikRepository.TekrarVarMiAsync(icerik))
            throw new IsKuraliHatasi($"\"{icerik.Baslik}\" zaten kütüphanenizde kayıtlı.");

        await _icerikRepository.EkleAsync(icerik);
        await _icerikRepository.KaydetAsync();
        return icerik;
    });

    public Task GuncelleAsync(Icerik icerik) => CalistirAsync(async () =>
    {
        ArgumentNullException.ThrowIfNull(icerik);
        if (!await _icerikRepository.VarMiAsync(icerik.Id))
            throw new IsKuraliHatasi("Güncellenecek içerik bulunamadı.");

        if (await _icerikRepository.TekrarVarMiAsync(icerik))
            throw new IsKuraliHatasi($"\"{icerik.Baslik}\" adlı başka bir içerik zaten kayıtlı.");

        _icerikRepository.Guncelle(icerik);
        await _icerikRepository.KaydetAsync();
    });

    public Task SilAsync(int icerikId) => CalistirAsync(async () =>
    {
        var icerik = Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "Silinecek içerik bulunamadı.");

        // İlişkili inceleme, ilerleme kaydı, tür/platform/liste bağlantıları
        // Fluent API'deki Cascade kuralı sayesinde birlikte silinir.
        _icerikRepository.Sil(icerik);
        await _icerikRepository.KaydetAsync();
    });

    public Task<Icerik> GetirAsync(int icerikId) => CalistirAsync(async () =>
        Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "İçerik bulunamadı."));

    public Task<List<Icerik>> ListeleAsync() =>
        CalistirAsync(() => _icerikRepository.TumunuGetirAsync());

    public Task<List<Icerik>> AraAsync(string metin) => CalistirAsync(async () =>
    {
        // Boş arama: filtre yok, tümünü göster.
        if (string.IsNullOrWhiteSpace(metin))
            return await _icerikRepository.TumunuGetirAsync();

        return await _icerikRepository.AraAsync(metin);
    });

    public Task<List<Icerik>> FiltreleAsync(
        IzlemeDurumu? durum = null,
        IcerikTipi? tip = null,
        int? turId = null,
        int? platformId = null) =>
        CalistirAsync(() => _icerikRepository.FiltreleAsync(durum, tip, turId, platformId));

    public Task<IlerlemeKaydi> IlerlemeGuncelleAsync(int icerikId, double deger, string? not = null) =>
        CalistirAsync(async () =>
        {
            var icerik = Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "İçerik bulunamadı.");

            // Asıl iş varlığın kendisinde (Template Method); servis sadece yükler ve kaydeder.
            // Geçersiz değerde DogrulamaHatasi -> CalistirAsync onu IsKuraliHatasi'na çevirir.
            var kayit = icerik.IlerlemeGuncelle(deger, not);
            await _icerikRepository.KaydetAsync();
            return kayit;
        });

    public Task<IlerlemeKaydi> TamamlanmaDurumuGuncelleAsync(int icerikId, bool tamamlandi, string? not = null) =>
        CalistirAsync(async () =>
        {
            var icerik = Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "İçerik bulunamadı.");
            var kayit = icerik.TamamlanmaDurumuGuncelle(tamamlandi, not);
            await _icerikRepository.KaydetAsync();
            return kayit;
        });

    public Task PlatformAtaAsync(int icerikId, int platformId, decimal? fiyat = null, string? baglanti = null) =>
        CalistirAsync(async () =>
        {
            var icerik = Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "İçerik bulunamadı.");
            Bulunmali(await _platformRepository.IdIleGetirAsync(platformId), "Platform bulunamadı.");

            string? temizBaglanti = string.IsNullOrWhiteSpace(baglanti) ? null : baglanti.Trim();
            var mevcut = icerik.IcerikPlatformlar.FirstOrDefault(ip => ip.PlatformId == platformId);

            if (mevcut is null)
            {
                // Önce nesne tam kurulur (negatif fiyatta burada DogrulamaHatasi), sonra eklenir;
                // böylece hata olursa context'te yarım kalmış kayıt olmaz.
                var yeni = new IcerikPlatform
                {
                    PlatformId = platformId,
                    Fiyat = fiyat,
                    Baglanti = temizBaglanti,
                    SonGuncelleme = DateTime.Now
                };
                icerik.IcerikPlatformlar.Add(yeni);
            }
            else
            {
                // Zaten atanmışsa sadece bilgiler güncellenir.
                mevcut.Fiyat = fiyat;
                mevcut.Baglanti = temizBaglanti;
                mevcut.SonGuncelleme = DateTime.Now;
            }

            await _icerikRepository.KaydetAsync();
        });

    public Task PlatformKaldirAsync(int icerikId, int platformId) => CalistirAsync(async () =>
    {
        var icerik = Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "İçerik bulunamadı.");
        var atama = Bulunmali(
            icerik.IcerikPlatformlar.FirstOrDefault(ip => ip.PlatformId == platformId),
            "Bu içerik seçilen platforma atanmamış.");

        // Koleksiyondan çıkarılan ara tablo kaydını EF Core silinecek olarak işaretler.
        icerik.IcerikPlatformlar.Remove(atama);
        await _icerikRepository.KaydetAsync();
    });

    public Task TurAtaAsync(int icerikId, int turId) => CalistirAsync(async () =>
    {
        var icerik = Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "İçerik bulunamadı.");
        var tur = Bulunmali(await _turRepository.IdIleGetirAsync(turId), "Tür bulunamadı.");

        if (icerik.IcerikTurler.Any(it => it.TurId == turId))
            throw new IsKuraliHatasi($"\"{icerik.Baslik}\" zaten \"{tur.Ad}\" türünde.");

        icerik.IcerikTurler.Add(new IcerikTur { TurId = turId });
        await _icerikRepository.KaydetAsync();
    });

    public Task TurKaldirAsync(int icerikId, int turId) => CalistirAsync(async () =>
    {
        var icerik = Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "İçerik bulunamadı.");
        var atama = Bulunmali(
            icerik.IcerikTurler.FirstOrDefault(it => it.TurId == turId),
            "Bu içerik seçilen türde değil.");

        icerik.IcerikTurler.Remove(atama);
        await _icerikRepository.KaydetAsync();
    });

    public Task<List<Tur>> TurleriListeleAsync() => CalistirAsync(async () =>
    {
        var turler = await _turRepository.TumunuGetirAsync();
        return turler.OrderBy(t => t.Ad).ToList();
    });

    public Task<List<Platform>> PlatformlariListeleAsync() => CalistirAsync(async () =>
    {
        var platformlar = await _platformRepository.TumunuGetirAsync();
        return platformlar.OrderBy(p => p.Id).ToList();
    });
}

using FilmDiziOyunTakip.Data.Repositories;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>Puan ve inceleme iş kuralları.</summary>
public class IncelemeServisi : ServisTabani, IIncelemeServisi
{
    private readonly IRepository<Inceleme> _incelemeRepository;
    private readonly IIcerikRepository _icerikRepository;

    public IncelemeServisi(IRepository<Inceleme> incelemeRepository, IIcerikRepository icerikRepository)
    {
        _incelemeRepository = incelemeRepository;
        _icerikRepository = icerikRepository;
    }

    public Task<Inceleme> EkleAsync(int icerikId, int puan, string? metin = null) => CalistirAsync(async () =>
    {
        Bulunmali(await _icerikRepository.IdIleGetirAsync(icerikId), "İncelenecek içerik bulunamadı.");

        // Puan 1-10 dışındaysa Inceleme'nin yapıcısı DogrulamaHatasi fırlatır.
        var inceleme = new Inceleme(puan, MetniTemizle(metin)) { IcerikId = icerikId };

        await _incelemeRepository.EkleAsync(inceleme);
        await _incelemeRepository.KaydetAsync();
        return inceleme;
    });

    public Task GuncelleAsync(int incelemeId, int puan, string? metin = null) => CalistirAsync(async () =>
    {
        var inceleme = Bulunmali(await _incelemeRepository.IdIleGetirAsync(incelemeId), "Güncellenecek inceleme bulunamadı.");

        inceleme.Puan = puan; // Geçersizse DogrulamaHatasi; hiçbir alan değişmeden çıkılır.
        inceleme.Metin = MetniTemizle(metin);
        inceleme.Tarih = DateTime.Now;

        await _incelemeRepository.KaydetAsync();
    });

    public Task SilAsync(int incelemeId) => CalistirAsync(async () =>
    {
        var inceleme = Bulunmali(await _incelemeRepository.IdIleGetirAsync(incelemeId), "Silinecek inceleme bulunamadı.");

        _incelemeRepository.Sil(inceleme);
        await _incelemeRepository.KaydetAsync();
    });

    public Task<List<Inceleme>> IcerigeGoreListeleAsync(int icerikId) => CalistirAsync(async () =>
    {
        var incelemeler = await _incelemeRepository.BulAsync(i => i.IcerikId == icerikId);
        return incelemeler.OrderByDescending(i => i.Tarih).ToList();
    });

    private static string? MetniTemizle(string? metin) =>
        string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();
}

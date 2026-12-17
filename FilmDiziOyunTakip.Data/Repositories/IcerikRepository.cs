using System.Linq.Expressions;
using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace FilmDiziOyunTakip.Data.Repositories;

/// <summary>
/// İçerik repository'si: EfRepository&lt;Icerik&gt;'ten türer (KALITIM), genel CRUD'u
/// yeniden yazmaz; sadece içeriğe özgü kısımları ekler veya override eder.
/// </summary>
public class IcerikRepository : EfRepository<Icerik>, IIcerikRepository
{
    public IcerikRepository(AppDbContext context) : base(context)
    {
    }

    /// <summary>
    /// İlişkili verileriyle birlikte içerik sorgusu (türler, platformlar, incelemeler,
    /// ilerleme kayıtları). Ortalama puan ve rapor özeti incelemeler yüklü olmadan
    /// doğru hesaplanamayacağı için bütün okumalar bu sorgudan geçer.
    /// AsSplitQuery: birden çok koleksiyon Include edildiğinde tek dev JOIN yerine
    /// koleksiyon başına ayrı sorgu atar (satır patlamasını önler).
    /// </summary>
    private IQueryable<Icerik> DetayliSorgu()
    {
        return Kume
            .Include(i => i.IcerikTurler).ThenInclude(it => it.Tur)
            .Include(i => i.IcerikPlatformlar).ThenInclude(ip => ip.Platform)
            .Include(i => i.Incelemeler)
            .Include(i => i.IlerlemeKayitlari)
            .AsSplitQuery();
    }

    // POLYMORPHISM: Temel sınıftaki virtual metotlar override edilerek
    // içerik okumalarının hep ilişkili verilerle gelmesi sağlanır.
    public override async Task<Icerik?> IdIleGetirAsync(int id)
    {
        return await DetayliSorgu().FirstOrDefaultAsync(i => i.Id == id);
    }

    public override async Task<List<Icerik>> TumunuGetirAsync()
    {
        return await DetayliSorgu().OrderBy(i => i.Baslik).ToListAsync();
    }

    public override async Task<List<Icerik>> BulAsync(Expression<Func<Icerik, bool>> kosul)
    {
        return await DetayliSorgu().Where(kosul).OrderBy(i => i.Baslik).ToListAsync();
    }

    public async Task<List<Icerik>> FiltreleAsync(
        IzlemeDurumu? durum = null,
        IcerikTipi? tip = null,
        int? turId = null,
        int? platformId = null)
    {
        // Sorgu adım adım kurulur; veritabanına sadece en sondaki ToListAsync gider.
        IQueryable<Icerik> sorgu = DetayliSorgu();

        if (durum is not null)
            sorgu = sorgu.Where(i => i.Durum == durum);

        if (tip is not null)
            sorgu = sorgu.Where(i => EF.Property<IcerikTipi>(i, AppDbContext.AyiriciSutun) == tip);

        if (turId is not null)
            sorgu = sorgu.Where(i => i.IcerikTurler.Any(it => it.TurId == turId));

        if (platformId is not null)
            sorgu = sorgu.Where(i => i.IcerikPlatformlar.Any(ip => ip.PlatformId == platformId));

        return await sorgu.OrderBy(i => i.Baslik).ToListAsync();
    }

    public async Task<List<Icerik>> AraAsync(string metin)
    {
        // SQLite LIKE, ASCII harflerde büyük/küçük harf duyarsızdır.
        // (Türkçe İ/ı gibi harflerde duyarlıdır; bu SQLite'ın bilinen bir sınırı.)
        string desen = $"%{metin.Trim()}%";
        return await DetayliSorgu()
            .Where(i => EF.Functions.Like(i.Baslik, desen)
                     || (i.Aciklama != null && EF.Functions.Like(i.Aciklama, desen)))
            .OrderBy(i => i.Baslik)
            .ToListAsync();
    }

    public async Task<List<Icerik>> ListedekileriGetirAsync(int listeId)
    {
        // Ara tablo üzerinden: listeye eklenme tarihine göre sıralı içerikler.
        var icerikIdleri = await Context.ListeIcerikler
            .Where(li => li.ListeId == listeId)
            .OrderBy(li => li.EklenmeTarihi)
            .Select(li => li.IcerikId)
            .ToListAsync();

        if (icerikIdleri.Count == 0)
            return [];

        var icerikler = await DetayliSorgu()
            .Where(i => icerikIdleri.Contains(i.Id))
            .ToListAsync();

        return icerikler.OrderBy(i => icerikIdleri.IndexOf(i.Id)).ToList();
    }

    public async Task<bool> VarMiAsync(int id)
    {
        return await Kume.AnyAsync(i => i.Id == id);
    }

    public async Task<bool> TekrarVarMiAsync(Icerik icerik)
    {
        int id = icerik.Id;
        IcerikTipi tip = icerik.Tip;

        var ayniTiptekiler = Kume.Where(i =>
            i.Id != id && EF.Property<IcerikTipi>(i, AppDbContext.AyiriciSutun) == tip);

        if (!string.IsNullOrWhiteSpace(icerik.DisKaynakId))
        {
            string disId = icerik.DisKaynakId;
            return await ayniTiptekiler.AnyAsync(i => i.DisKaynakId == disId);
        }

        // ToLowerInvariant: Türkçe kültürde "I".ToLower() = "ı" olur ve SQLite'ın
        // lower() fonksiyonuyla (sadece ASCII) eşleşmez; kültürden bağımsız çeviriyoruz.
        string baslik = icerik.Baslik.ToLowerInvariant();
        int? yil = icerik.YayinYili;
        return await ayniTiptekiler.AnyAsync(i => i.Baslik.ToLower() == baslik && i.YayinYili == yil);
    }
}

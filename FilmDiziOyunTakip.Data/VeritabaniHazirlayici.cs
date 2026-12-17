using Microsoft.EntityFrameworkCore;

namespace FilmDiziOyunTakip.Data;

/// <summary>
/// Uygulama açılışında veritabanını kullanıma hazırlar.
/// UI'daki Program.Main içinden, ilk form açılmadan önce bir kez çağrılması yeterli:
///     VeritabaniHazirlayici.VeritabaniHazirla();
/// </summary>
public static class VeritabaniHazirlayici
{
    /// <summary>appsettings.json'daki veritabanını hazırlar.</summary>
    public static void VeritabaniHazirla()
    {
        using var db = AppDbContextFactory.Olustur();
        VeritabaniHazirla(db);
    }

    /// <summary>
    /// 1) Bekleyen migration'ları uygular (dosya yoksa oluşturur, şema eskiyse günceller).
    /// 2) Seed data'yı garanti eder: Migration HasData kayıtlarını zaten ekler; ama bir kayıt
    ///    sonradan silinmişse burada yeniden eklenir.
    /// WinForms Main metodu senkron olduğu için bu metot da senkrondur.
    /// </summary>
    public static void VeritabaniHazirla(AppDbContext db)
    {
        db.Database.Migrate();

        foreach (var platform in BaslangicVerisi.Platformlar())
        {
            // Id veya Ad eşleşiyorsa kayıt var demektir (Ad'da unique index var).
            if (!db.Platformlar.Any(p => p.Id == platform.Id || p.Ad == platform.Ad))
                db.Platformlar.Add(platform);
        }

        foreach (var tur in BaslangicVerisi.Turler())
        {
            if (!db.Turler.Any(t => t.Id == tur.Id || t.Ad == tur.Ad))
                db.Turler.Add(tur);
        }

        db.SaveChanges();
    }
}

using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.Data;

/// <summary>
/// Sabit başlangıç verileri (seed data) TEK bir yerde tutulur. İki yerde kullanılır:
/// 1) AppDbContext.HasData -> migration ile veritabanına eklenir.
/// 2) VeritabaniHazirlayici -> açılışta eksik kayıt varsa tamamlanır.
/// Her çağrıda yeni nesne döner; aynı nesnenin iki context'te izlenmesi sorun çıkarır.
/// </summary>
public static class BaslangicVerisi
{
    public static Platform[] Platformlar() =>
    [
        new Platform("Netflix", PlatformTipi.YayinServisi) { Id = 1 },
        new Platform("Prime Video", PlatformTipi.YayinServisi) { Id = 2 },
        new Platform("Disney+", PlatformTipi.YayinServisi) { Id = 3 },
        new Platform("HBO Max", PlatformTipi.YayinServisi) { Id = 4 },
        new Platform("Steam", PlatformTipi.OyunMagazasi) { Id = 5 },
        new Platform("Epic Games", PlatformTipi.OyunMagazasi) { Id = 6 },
        new Platform("PlayStation", PlatformTipi.Konsol) { Id = 7 },
        new Platform("Xbox", PlatformTipi.Konsol) { Id = 8 },
    ];

    public static Tur[] Turler() =>
    [
        new Tur("Aksiyon") { Id = 1 },
        new Tur("Komedi") { Id = 2 },
        new Tur("Dram") { Id = 3 },
        new Tur("Bilim Kurgu") { Id = 4 },
        new Tur("Korku") { Id = 5 },
        new Tur("Macera") { Id = 6 },
        new Tur("Animasyon") { Id = 7 },
        new Tur("Belgesel") { Id = 8 },
        new Tur("RPG") { Id = 9 },
        new Tur("Strateji") { Id = 10 },
    ];
}

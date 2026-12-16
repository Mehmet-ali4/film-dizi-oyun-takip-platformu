using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace FilmDiziOyunTakip.Data;

/// <summary>
/// Uygulamanın veritabanı oturumu. Tablolar, ilişkiler ve kısıtlar
/// Fluent API ile burada (OnModelCreating) tanımlanır; böylece Entities katmanı
/// EF Core'a bağımlı kalmaz, sade C# sınıfları olarak durur.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Icerik> Icerikler => Set<Icerik>();
    public DbSet<Film> Filmler => Set<Film>();
    public DbSet<Dizi> Diziler => Set<Dizi>();
    public DbSet<Oyun> Oyunlar => Set<Oyun>();
    public DbSet<Tur> Turler => Set<Tur>();
    public DbSet<IcerikTur> IcerikTurler => Set<IcerikTur>();
    public DbSet<Platform> Platformlar => Set<Platform>();
    public DbSet<IcerikPlatform> IcerikPlatformlar => Set<IcerikPlatform>();
    public DbSet<Inceleme> Incelemeler => Set<Inceleme>();
    public DbSet<Liste> Listeler => Set<Liste>();
    public DbSet<ListeIcerik> ListeIcerikler => Set<ListeIcerik>();
    public DbSet<IlerlemeKaydi> IlerlemeKayitlari => Set<IlerlemeKaydi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        IcerikYapilandir(modelBuilder);
        TurYapilandir(modelBuilder);
        PlatformYapilandir(modelBuilder);
        IncelemeYapilandir(modelBuilder);
        ListeYapilandir(modelBuilder);
        IlerlemeKaydiYapilandir(modelBuilder);

        BaslangicVerisiEkle(modelBuilder);
    }

    private static void IcerikYapilandir(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Icerik>(e =>
        {
            // Veritabanı seviyesinde ikinci güvenlik katmanı: izlenen bölüm toplamı aşamaz.
            e.ToTable("Icerik", t => t.HasCheckConstraint(
                "CK_Icerik_IzlenenBolum",
                "\"IzlenenBolum\" IS NULL OR \"IzlenenBolum\" <= \"ToplamBolum\""));

            e.HasKey(i => i.Id);

            // TPH (Table-Per-Hierarchy): Film, Dizi ve Oyun tek "Icerik" tablosunda tutulur.
            // Satırın hangi sınıfa ait olduğunu "IcerikTipi" sütunu (enum) belirler.
            e.HasDiscriminator<IcerikTipi>("IcerikTipi")
                .HasValue<Film>(IcerikTipi.Film)
                .HasValue<Dizi>(IcerikTipi.Dizi)
                .HasValue<Oyun>(IcerikTipi.Oyun);

            // Tip, alt sınıfların override ettiği hesaplanan bir property; sütun olmasın.
            e.Ignore(i => i.Tip);

            e.Property(i => i.Baslik).IsRequired().HasMaxLength(200);
            e.Property(i => i.Aciklama).HasMaxLength(2000);
            e.Property(i => i.DisKaynakId).HasMaxLength(50);
            e.Property(i => i.PosterYolu).HasMaxLength(500);

            e.HasIndex(i => i.Baslik);
            e.HasIndex(i => i.DisKaynakId);
        });
    }

    private static void TurYapilandir(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tur>(e =>
        {
            e.ToTable("Tur");
            e.HasKey(t => t.Id);
            e.Property(t => t.Ad).IsRequired().HasMaxLength(50);
            e.HasIndex(t => t.Ad).IsUnique(); // Aynı tür iki kez eklenemez.
        });

        // Icerik <-> Tur çoka çok: ara tablo IcerikTur, bileşik anahtar (IcerikId, TurId).
        modelBuilder.Entity<IcerikTur>(e =>
        {
            e.ToTable("IcerikTur");
            e.HasKey(it => new { it.IcerikId, it.TurId });

            e.HasOne(it => it.Icerik)
                .WithMany(i => i.IcerikTurler)
                .HasForeignKey(it => it.IcerikId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(it => it.Tur)
                .WithMany(t => t.IcerikTurler)
                .HasForeignKey(it => it.TurId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void PlatformYapilandir(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Platform>(e =>
        {
            e.ToTable("Platform");
            e.HasKey(p => p.Id);
            e.Property(p => p.Ad).IsRequired().HasMaxLength(50);
            e.HasIndex(p => p.Ad).IsUnique();
        });

        // Icerik <-> Platform çoka çok: ara tablo ek bilgi (fiyat, bağlantı) taşır.
        modelBuilder.Entity<IcerikPlatform>(e =>
        {
            e.ToTable("IcerikPlatform");
            e.HasKey(ip => new { ip.IcerikId, ip.PlatformId });

            e.Property(ip => ip.Fiyat).HasPrecision(10, 2);
            e.Property(ip => ip.Baglanti).HasMaxLength(500);
            e.Property(ip => ip.SonGuncelleme).IsRequired();

            e.HasOne(ip => ip.Icerik)
                .WithMany(i => i.IcerikPlatformlar)
                .HasForeignKey(ip => ip.IcerikId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(ip => ip.Platform)
                .WithMany(p => p.IcerikPlatformlar)
                .HasForeignKey(ip => ip.PlatformId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void IncelemeYapilandir(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Inceleme>(e =>
        {
            e.ToTable("Inceleme", t => t.HasCheckConstraint(
                "CK_Inceleme_Puan",
                $"\"Puan\" BETWEEN {Inceleme.EnDusukPuan} AND {Inceleme.EnYuksekPuan}"));

            e.HasKey(i => i.Id);
            e.Property(i => i.Metin).HasMaxLength(4000);

            // Bir içeriğin birden çok incelemesi olabilir (bire çok).
            // İçerik silinince incelemeleri de silinir.
            e.HasOne(i => i.Icerik)
                .WithMany(ic => ic.Incelemeler)
                .HasForeignKey(i => i.IcerikId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ListeYapilandir(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Liste>(e =>
        {
            e.ToTable("Liste");
            e.HasKey(l => l.Id);
            e.Property(l => l.Ad).IsRequired().HasMaxLength(100);
            e.Property(l => l.Aciklama).HasMaxLength(500);
        });

        // Liste <-> Icerik çoka çok: bir içerik birden çok listede olabilir.
        modelBuilder.Entity<ListeIcerik>(e =>
        {
            e.ToTable("ListeIcerik");
            e.HasKey(li => new { li.ListeId, li.IcerikId });

            e.HasOne(li => li.Liste)
                .WithMany(l => l.ListeIcerikler)
                .HasForeignKey(li => li.ListeId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(li => li.Icerik)
                .WithMany(i => i.ListeIcerikler)
                .HasForeignKey(li => li.IcerikId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void IlerlemeKaydiYapilandir(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IlerlemeKaydi>(e =>
        {
            e.ToTable("IlerlemeKaydi", t => t.HasCheckConstraint(
                "CK_IlerlemeKaydi_Yuzde",
                "\"Yuzde\" BETWEEN 0 AND 100"));

            e.HasKey(k => k.Id);
            e.Property(k => k.Not).HasMaxLength(500);

            e.HasOne(k => k.Icerik)
                .WithMany(i => i.IlerlemeKayitlari)
                .HasForeignKey(k => k.IcerikId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    /// <summary>
    /// Seed data: ilk migration ile birlikte veritabanına eklenen sabit kayıtlar.
    /// Id'ler elle verilir çünkü EF Core sonraki migration'larda bu kayıtları
    /// Id üzerinden takip eder.
    /// </summary>
    private static void BaslangicVerisiEkle(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Platform>().HasData(
            new Platform("Netflix", PlatformTipi.YayinServisi) { Id = 1 },
            new Platform("Prime Video", PlatformTipi.YayinServisi) { Id = 2 },
            new Platform("Disney+", PlatformTipi.YayinServisi) { Id = 3 },
            new Platform("HBO Max", PlatformTipi.YayinServisi) { Id = 4 },
            new Platform("Steam", PlatformTipi.OyunMagazasi) { Id = 5 },
            new Platform("Epic Games", PlatformTipi.OyunMagazasi) { Id = 6 },
            new Platform("PlayStation", PlatformTipi.Konsol) { Id = 7 },
            new Platform("Xbox", PlatformTipi.Konsol) { Id = 8 });

        modelBuilder.Entity<Tur>().HasData(
            new Tur("Aksiyon") { Id = 1 },
            new Tur("Komedi") { Id = 2 },
            new Tur("Dram") { Id = 3 },
            new Tur("Bilim Kurgu") { Id = 4 },
            new Tur("Korku") { Id = 5 },
            new Tur("Macera") { Id = 6 },
            new Tur("Animasyon") { Id = 7 },
            new Tur("Belgesel") { Id = 8 },
            new Tur("RPG") { Id = 9 },
            new Tur("Strateji") { Id = 10 });
    }
}

# Film, Dizi ve Oyun Takip ve Keşif Platformu

Film, dizi ve oyunları tek yerde takip etmeyi, puanlamayı, platformlarını görmeyi ve yapay zeka ile öneri almayı sağlayan masaüstü uygulaması.

> Nesne Tabanlı Programlama dersi dönem projesi.

## Teknolojiler

- C# / .NET 10, Windows Forms (arayüz: DevExpress WinForms — sonraki aşama)
- SQLite + Entity Framework Core 10 (Code First + Migrations)
- Microsoft.Extensions.Configuration (ayar okuma)
- Harici servisler (sonraki aşama): TMDB, RAWG, Gemini/Claude

## Proje Yapısı

| Proje | Görevi |
|---|---|
| `FilmDiziOyunTakip.Entities` | Varlık sınıfları, enum'lar, interface'ler, özel exception |
| `FilmDiziOyunTakip.Data` | `AppDbContext`, migration'lar, ayar okuma, `IRepository<T>` |
| `FilmDiziOyunTakip.Business` | İş kuralları, servisler, AI/TMDB/RAWG istemcileri (iskelet) |
| `FilmDiziOyunTakip.UI` | Windows Forms arayüzü (iskelet) |

## Kurulum

1. Depoyu klonla ve çözümü (`FilmDiziOyunTakip.slnx`) Visual Studio 2026 ile aç.
2. **`appsettings.example.json` dosyasını `appsettings.json` olarak kopyala ve kendi anahtarlarını gir.**
   `appsettings.json` git'e girmez (`.gitignore`), anahtarlarını asla commit'leme.
3. EF Core aracını geri yükle ve veritabanını oluştur:

   ```powershell
   dotnet tool restore
   dotnet ef database update --project FilmDiziOyunTakip.Data
   ```

# CinePlay Track — Film, Dizi ve Oyun Takip ve Keşif Platformu

Film, dizi ve oyunları tek yerde takip etmeyi, dakika/bölüm/saat bazlı ilerleme kaydetmeyi, puan ve inceleme yazmayı, Türkiye platformlarını görmeyi, özel listeler ve istatistikler oluşturmayı ve yapay zeka ile öneri almayı sağlayan Windows masaüstü uygulaması.

> Nesne Tabanlı Programlama dersi dönem projesi.

## Teknolojiler

- C# / .NET 10, Windows Forms (`PerMonitorV2` DPI)
- DevExpress WinForms 26.1.5 (`WXI` tema: Koyu, Açık, Orijinal)
- SQLite + Entity Framework Core 10 (Code First + Migrations)
- `Microsoft.Extensions.Configuration` (gizli anahtar ve ayar yönetimi)
- `HttpClient` + `System.Text.Json` (TMDB, RAWG, Gemini / Claude REST API'leri)

## Proje Yapısı

| Proje | Görevi |
|---|---|
| `FilmDiziOyunTakip.Entities` | Varlık sınıfları (`Icerik`, `Film`, `Dizi`, `Oyun`), enum'lar, interface'ler, özel exception (`DogrulamaHatasi`) |
| `FilmDiziOyunTakip.Data` | `AppDbContext`, EF Core migration'ları, `AyarYukleyici`, `VeritabaniHazirlayici`, repository'ler (`EfRepository<T>`, `IcerikRepository`) |
| `FilmDiziOyunTakip.Business` | İş kuralları, servisler, hata hiyerarşisi, TMDB/RAWG istemcileri, Gemini/Claude stratejileri, `UygulamaServisleri` |
| `FilmDiziOyunTakip.UI` | Windows Forms + DevExpress arayüzü (`CinePlay Track.exe`), tema sistemi, poster önbelleği, tek örnek kontrolü |

## Ekran Görüntüleri

> *(Ekran görüntüleri buraya eklenecek: Kütüphane, Keşfet, İstatistik, Yapay Zeka.)*

## Uygulamayı Çalıştırma

### a) Visual Studio ile Çalıştırma (F5)

1. Depoyu klonla ve `FilmDiziOyunTakip.slnx` çözümünü Visual Studio 2026 ile aç.
2. Başlangıç projesi olarak `FilmDiziOyunTakip.UI` projesini seç.
3. **F5** tuşuna bas; uygulama açılışta bekleyen migration'ları otomatik uygular ve temel tür/platform verilerini ekler.

### b) Bağımsız Exe Üretme (`yayinla.ps1`)

Proje kök klasöründe PowerShell açıp çalıştır:

```powershell
# Anahtarsız temiz paket (paylaşılabilir, içinde appsettings.json bulunmaz)
.\yayinla.ps1

# Kendi bilgisayarında kullanmak için gerçek appsettings.json dosyasını da kopyalayarak
.\yayinla.ps1 -AnahtarlariKopyala
```

Çıktı repo kökündeki `publish\` klasörüne (.NET 10, `win-x64`, self-contained, klasör olarak) üretilir. `publish\` klasörü `.gitignore` ile git dışında tutulur.

### c) Exe veya Masaüstü Kısayoluyla Açma

- Doğrudan `publish\CinePlay Track.exe` dosyasına çift tıklayabilirsin.
- Masaüstü kısayolu oluşturmak için:

  ```powershell
  .\kisayol-olustur.ps1
  ```

  Bu betik Masaüstü'ne `logo.ico` simgeli **"CinePlay Track"** kısayolunu oluşturur. Uygulama açıkken ikinci kez başlatılırsa yeni kopya açılmaz, açık pencere öne getirilir.

### d) API Anahtarlarını Girme

1. `appsettings.example.json` dosyasını `appsettings.json` olarak kopyala (Visual Studio için repo köküne; yayınlanmış exe için `publish\` klasörüne).
2. `appsettings.json` git'e girmez; gerçek anahtarlarını asla commit'leme veya paylaşma.
3. İlgili servislerden aldığın anahtarları doldur:
   - **TMDB (Film/Dizi + Türkiye platformları):** https://www.themoviedb.org/settings/api (`Tmdb:ReadAccessToken`)
   - **RAWG (Oyun + mağaza/platformlar):** https://rawg.io/apidocs (`Rawg:ApiKey`)
   - **Gemini (Yapay zeka öneri & doğal dil arama):** https://aistudio.google.com/app/apikey (`Ai:ApiKey`, `Ai:Model`)

> `appsettings.json` yoksa da uygulama çökmez: açılışta bir kez bilgi mesajı verir; **Kütüphane** ve **İstatistik** sekmeleri anahtarsız çalışır.

### e) Veritabanı Konumu

Veritabanı otomatik olarak kullanıcı klasöründe oluşturulur:

```text
%LOCALAPPDATA%\FilmDiziOyunTakip\kutuphane.db
```

Debug, Release, yayınlanmış exe ve `dotnet ef` komutları aynı veritabanını kullanır; `bin\` veya `publish\` silinse bile veriler korunur.

Arayüz tema tercihi ve poster önbelleği de aynı klasörde tutulur (`arayuz.json` ve `posterler\`).

### f) DevExpress Deneme Sürümü Notu

Kurulu DevExpress WinForms 26.1.5 deneme lisansıyla derlendiğinde derlemede `DX1000` uyarısı ve uygulama açılışında deneme sürümü bilgilendirme penceresi görünebilir. Lisanslı bir DevExpress aboneliği tanımlandığında bu uyarı kalkar.

## Kaynak ve Atıflar

- This product uses the TMDB API but is not endorsed or certified by TMDB.
- Oyun verileri RAWG.io'dan alınır.
- Platform verileri TMDB (JustWatch) ve RAWG'den alınır.

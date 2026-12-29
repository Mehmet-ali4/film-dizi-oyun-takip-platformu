# CinePlay Track

**Film, dizi ve oyun takip ve keşif platformu** · Nesne Tabanlı Programlama dönem projesi

CinePlay Track, bir filmin kaçıncı dakikasında, dizinin hangi bölümünde kaldığınızı ve bir oyuna kaç saat ayırdığınızı tek bir Windows uygulamasında gösterir. İçerikleri elle ekleyebilir, özel listeler oluşturabilir, inceleme yazabilir ve kütüphanenize göre öneri alabilirsiniz.

**İlk kullanım için API anahtarı gerekmez.** Kütüphane ve İstatistik yerel verilerle çalışır. Keşfet, çevrim içi platform ve yorum sorguları ile yapay zekâ özellikleri için ilgili servisi yapılandırın.

## Özellikler

| Ekran | Yapabilecekleriniz |
| --- | --- |
| **Kütüphane** | İçerik ekleyin, düzenleyin, silin ve başlık, durum, tip, tür veya platforma göre arayın. Sağ tık menüsünden ilerlemeyi güncelleyin, listeye ekleyin veya platform bilgilerini yenileyin. |
| **İncelemeler** | 1–10 arasında puan verin ve kişisel incelemelerinizi yönetin. TMDB topluluk yorumları ayrı gösterilir ve kişisel ortalamayı etkilemez. |
| **Keşfet** | TMDB'de film ve dizi, RAWG'de oyun arayın. Popüler ve yaklaşan içerikleri inceleyin. Seçtiğiniz yapımı kütüphaneye aktarın. |
| **İstatistik** | Toplam içerik, tamamlananlar, ortalama puan ve aktif takip kartlarını inceleyin. Tür, durum, platform ve tamamlanma yılı dağılımlarını görün. |
| **Yapay Zeka** | Kütüphanenizden hareketle öneri alın. “En fazla 90 dakikalık komedi filmleri” gibi bir cümleyi filtreye dönüştürüp kendi kayıtlarınızda arayın. |

Üst çubuktan **Koyu**, **Açık** ve **Orijinal** temalar arasında geçiş yapabilirsiniz. Tema tercihi sonraki açılışta hatırlanır.

## Kurulum ve çalıştırma

Windows'ta Visual Studio 2026, **.NET masaüstü geliştirme** iş yükü, .NET 10 SDK ve projenin kullandığı DevExpress WinForms 26.1.5 paketlerine erişim gerekir. Projeyi [GitHub'dan](https://github.com/Mehmet-ali4/film-dizi-oyun-takip-platformu) indirin veya klonlayın. Aşağıdaki PowerShell komutlarını `FilmDiziOyunTakip.slnx` dosyasının bulunduğu klasörde çalıştırın.

### Visual Studio ile F5

1. `FilmDiziOyunTakip.slnx` çözümünü açın ve NuGet paketlerinin geri yüklenmesini bekleyin.
2. Çözüm Gezgini'nde `FilmDiziOyunTakip.UI` projesini başlangıç projesi olarak ayarlayın.
3. Çevrim içi özellikleri kullanacaksanız aşağıdaki ayarları derlemeden önce yapın.
4. **F5** tuşuna basın. Uygulama açılırken bekleyen EF Core migration'ları uygulanır. İlk kurulumda temel tür ve platform kayıtları oluşturulur.

Ayar dosyası yoksa açılışta bilgi mesajı görünür. Yerel özellikleri denemek için Kütüphane'de **Ctrl+N** ile bir içerik ekleyin, ardından **Ctrl+U** ile ilerlemeyi kaydedin.

### TMDB, RAWG ve Gemini ayarları

Kök dizinde henüz bir `appsettings.json` yoksa örnek dosyadan oluşturun. Aşağıdaki komut mevcut ayarlarınızın üzerine yazmaz.

```powershell
if (-not (Test-Path -LiteralPath .\appsettings.json)) {
    Copy-Item -LiteralPath .\appsettings.example.json -Destination .\appsettings.json
}
```

Yalnızca yerel `appsettings.json` dosyasında kullanmak istediğiniz servisin alanlarını doldurun. Tablodaki iki nokta, JSON içindeki bölüm ile alanı ayırır.

| Servis | Nereden alınır? | Ayar alanı |
| --- | --- | --- |
| TMDB | [TMDB hesap ayarları](https://www.themoviedb.org/settings/api) sayfasındaki **API Read Access Token** | `Tmdb:ReadAccessToken` |
| RAWG | [RAWG API](https://rawg.io/apidocs) sayfasındaki geliştirici anahtarı | `Rawg:ApiKey` |
| Gemini | [Google AI Studio](https://aistudio.google.com/app/apikey) üzerinden alınan anahtar ve hesabınızda kullanılabilen model | `Ai:ApiKey`, `Ai:Saglayici` ve `Ai:Model` |

Gemini için sağlayıcıyı `Gemini` olarak bırakın. Model bulunamazsa `Ai:Model` alanını kontrol edin. Visual Studio ile çalışırken değişiklikten sonra yeniden derleyin. Uygulama ayarları açılışta çalıştırılabilir dosyanın yanından okur.

**Gizlilik.** Gerçek ayar dosyasını ve özel ayarları içeren çıktı klasörlerini paylaşmayın. Öneri istendiğinde içerik başlıklarını ve yüksek puanlı kayıtları içeren bir özet, doğal dille aramada ise sorgunuz ve filtre seçenekleri seçili yapay zekâ servisine gönderilir. Arama sonuçları yerel veritabanından alınır.

### Masaüstü uygulaması ve kısayol

**Dikkat.** `yayinla.ps1` her çalıştığında mevcut `publish\` klasörünü silip yeniden oluşturur. Yalnızca bu klasörde tuttuğunuz kişisel dosyaları önceden koruyun. Aşağıdaki iki yayın komutundan ihtiyacınıza uygun olanı seçin.

Özel ayarlar olmadan yayınlamak için

```powershell
.\yayinla.ps1
```

Kendi bilgisayarınızda, kökteki yerel ayarları da çıktıya kopyalamak için

```powershell
.\yayinla.ps1 -AnahtarlariKopyala
```

Betik Release yapılandırmasında `win-x64` için .NET çalışma zamanını içeren bir klasör üretir. Dosyaları bir arada tutun. Varsayılan yayın örnek ayar dosyasını içerir. Çevrim içi özellikleri sonradan etkinleştirmek için örneğin bir kopyasını exe'nin yanında `appsettings.json` adıyla düzenleyebilirsiniz.

Yayın başarıyla tamamlandıktan sonra `publish\CinePlay Track.exe` dosyasını açın veya masaüstü kısayolunu oluşturun.

```powershell
.\kisayol-olustur.ps1
```

Kısayol doğrudan bu exe'yi hedefler ve varsa `publish\Resources\logo.ico` simgesini kullanır. Depoyu taşırsanız kısayolu yeniden oluşturun. Uygulama zaten açıksa ikinci başlatma mevcut pencereyi öne getirir.

**DevExpress denemesi.** Deneme lisansıyla derleme sırasında `DX1000` ve `DX1001` uyarıları görülebilir. Deneme süresi dolduğunda açılış uyarısını kapatarak uygulamadaki işlemlere devam edebilirsiniz. Derleyici, deneme sürümüyle oluşturulan çıktıların yeniden dağıtımına izin verilmediğini bildirir.

### Yerel veriler

Varsayılan veri klasörü `%LOCALAPPDATA%\FilmDiziOyunTakip\` altındadır. Kütüphane `kutuphane.db` dosyasında, tema tercihi `arayuz.json` dosyasında, posterler `posterler\` klasöründe saklanır. Varsayılan ayarlarda Visual Studio ve yayımlanan uygulama aynı kütüphaneyi kullanır. Yeniden yayınlama bu verileri silmez.

## Teknolojiler ve mimari

- C# ve .NET 10, Windows Forms, PerMonitorV2, DevExpress WinForms 26.1.5 ve WXI temaları
- SQLite, Entity Framework Core 10.0.16, Code First ve Migrations
- Microsoft.Extensions.Configuration.Json, HttpClient ve System.Text.Json
- TMDB, RAWG ve Gemini servisleri. Yapay zekâ katmanında ayrıca Claude sağlayıcısı bulunur.

| Proje | Sorumluluk |
| --- | --- |
| [Entities](FilmDiziOyunTakip.Entities/) | Soyut `Icerik` sınıfı, `Film`, `Dizi` ve `Oyun` alt sınıfları, doğrulama kuralları ve ilerleme hesapları |
| [Data](FilmDiziOyunTakip.Data/) | `AppDbContext`, SQLite eşlemeleri, migration'lar, ayar yükleme ve `EfRepository<T>` |
| [Business](FilmDiziOyunTakip.Business/) | İçerik, inceleme, liste ve istatistik servisleri, dış kaynak istemcileri ve yapay zekâ sağlayıcıları |
| [UI](FilmDiziOyunTakip.UI/) | `AnaForm`, görünümler, diyaloglar, tema yönetimi, tek örnek denetimi ve poster önbelleği |

`Film`, `Dizi` ve `Oyun` kayıtları tek `Icerik` tablosunda tutulur. `IcerikTipi` sütunu ilgili sınıfı belirler. İçerikler türlere, platformlara ve listelere üç ara tabloyla bağlanır. İncelemeler ve ilerleme kayıtları içeriğe bağlı ayrı tablolardadır.

## Kütüphane kısayolları

| Kısayol | İşlem |
| --- | --- |
| Ctrl+N | İçerik ekle |
| F2 | Seçili içeriği düzenle |
| Ctrl+U | İlerlemeyi güncelle |
| Ctrl+I | İncelemeleri aç |
| F5 | Listeyi yenile |
| Delete | Seçili içeriği sil |

## Ekran görüntüleri

### Kütüphane

![Koyu temada film, dizi ve oyunların ilerleme durumları, puanları ve platformları](docs/ekran-goruntuleri/kutuphane.png)

### Keşfet

![Keşfet ekranında Trend Olanlar listesi, seçili dizinin puanı, yayın platformları ve topluluk yorumları](docs/ekran-goruntuleri/kesfet.png)

### İstatistik

![Kütüphane özeti ve tür, durum, platform ve tamamlanma yılına göre dağılım grafikleri](docs/ekran-goruntuleri/istatistik.png)

### Yapay Zeka

![Yapay Zeka ekranında beş kişisel öneri ve “mr. robot” aramasıyla kütüphanede bulunan Mr. Robot dizisi](docs/ekran-goruntuleri/yapay-zeka.png)

## Veri kaynakları ve atıflar

- This product uses the TMDB API but is not endorsed or certified by TMDB.
- Oyun verileri RAWG.io'dan alınır.
- Film ve dizi platform bilgileri TMDB üzerinden JustWatch'tan, oyun mağazası ve platform bilgileri RAWG'den alınır.

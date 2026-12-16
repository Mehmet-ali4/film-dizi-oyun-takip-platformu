using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>
/// Film, Dizi ve Oyun'un ortak atası (KALITIM + SOYUTLAMA).
/// "abstract" olduğu için tek başına "new Icerik()" yapılamaz; her içerik mutlaka
/// Film, Dizi veya Oyun'dur. Ortak alanlar burada bir kez yazılır, alt sınıflar
/// yalnızca kendilerine özgü kısımları ekler.
/// Veritabanında üç alt sınıf tek bir "Icerik" tablosunda tutulur (TPH).
/// </summary>
public abstract class Icerik
{
    // KAPSÜLLEME: Değerler private alanlarda tutulur, dışarıdan yalnızca
    // doğrulama yapan property'ler üzerinden değiştirilebilir.
    // (EF Core veritabanından okurken bu alanlara doğrudan yazar; yani
    // doğrulama sadece bizim kodumuz değer atarken çalışır.)
    private string _baslik = string.Empty;
    private int? _yayinYili;

    /// <summary>EF Core'un nesneyi veritabanından oluşturabilmesi için.</summary>
    protected Icerik()
    {
    }

    /// <summary>Başlıksız içerik oluşturulamasın diye başlık zorunlu parametre.</summary>
    protected Icerik(string baslik)
    {
        Baslik = baslik;
    }

    public int Id { get; set; }

    public string Baslik
    {
        get => _baslik;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Baslik), "Başlık boş olamaz.");
            _baslik = value.Trim();
        }
    }

    public string? Aciklama { get; set; }

    public int? YayinYili
    {
        get => _yayinYili;
        set
        {
            // İlk film 1888'de çekildi; ileriye dönük duyurular için +10 yıl pay bırakıldı.
            if (value is not null && (value < 1888 || value > DateTime.Now.Year + 10))
                throw new DogrulamaHatasi(nameof(YayinYili), "Yayın yılı geçerli bir yıl olmalıdır.");
            _yayinYili = value;
        }
    }

    public IzlemeDurumu Durum { get; set; } = IzlemeDurumu.Izlenecek;

    public DateTime EklenmeTarihi { get; private set; } = DateTime.Now;

    /// <summary>TMDB (film/dizi) veya RAWG (oyun) tarafındaki kimlik. Elle eklenen içerikte boş.</summary>
    public string? DisKaynakId { get; set; }

    /// <summary>Poster dosya yolu veya URL'si. Görselin kendisi veritabanına gömülmez.</summary>
    public string? PosterYolu { get; set; }

    /// <summary>
    /// Her alt sınıf kendi tipini söyler (ÇOK BİÇİMLİLİK). Veritabanına yazılmaz,
    /// sadece kod içinde "if (icerik is Film)" yerine okunabilirlik için var.
    /// </summary>
    public abstract IcerikTipi Tip { get; }

    // İlişkiler (navigation property'ler)
    public ICollection<IcerikTur> IcerikTurler { get; private set; } = new List<IcerikTur>();
    public ICollection<IcerikPlatform> IcerikPlatformlar { get; private set; } = new List<IcerikPlatform>();
    public ICollection<Inceleme> Incelemeler { get; private set; } = new List<Inceleme>();
    public ICollection<ListeIcerik> ListeIcerikler { get; private set; } = new List<ListeIcerik>();
    public ICollection<IlerlemeKaydi> IlerlemeKayitlari { get; private set; } = new List<IlerlemeKaydi>();

    /// <summary>
    /// İlerlemeyi 0-100 arası yüzde olarak hesaplar.
    /// "abstract": Icerik ilerlemenin NASIL hesaplanacağını bilemez; film, dizi ve
    /// oyun bunu farklı yapar. Her alt sınıf "override" ile kendi kuralını yazar
    /// (ÇOK BİÇİMLİLİK / POLYMORPHISM).
    /// </summary>
    public abstract double IlerlemeYuzdesiHesapla();
}

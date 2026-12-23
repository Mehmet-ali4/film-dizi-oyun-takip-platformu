using FilmDiziOyunTakip.Entities.Enums;
using FilmDiziOyunTakip.Entities.Exceptions;
using FilmDiziOyunTakip.Entities.Interfaces;

namespace FilmDiziOyunTakip.Entities.Varliklar;

/// <summary>
/// Film, Dizi ve Oyun'un ortak atası (KALITIM + SOYUTLAMA).
/// "abstract" olduğu için tek başına "new Icerik()" yapılamaz; her içerik mutlaka
/// Film, Dizi veya Oyun'dur. Ortak alanlar burada bir kez yazılır, alt sınıflar
/// yalnızca kendilerine özgü kısımları ekler.
/// Veritabanında üç alt sınıf tek bir "Icerik" tablosunda tutulur (TPH).
/// IPuanlanabilir ve IRaporlanabilir burada bir kez uygulanır; Film, Dizi ve Oyun
/// bu yetenekleri kalıtımla otomatik kazanır.
/// </summary>
public abstract class Icerik : IPuanlanabilir, IRaporlanabilir
{
    // KAPSÜLLEME: Değerler private alanlarda tutulur, dışarıdan yalnızca
    // doğrulama yapan property'ler üzerinden değiştirilebilir.
    // (EF Core veritabanından okurken bu alanlara doğrudan yazar; yani
    // doğrulama sadece bizim kodumuz değer atarken çalışır.)
    private string _baslik = string.Empty;
    private int? _yayinYili;
    private IzlemeDurumu _durum = IzlemeDurumu.Izlenecek;
    private DateTime? _tamamlanmaTarihi;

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

    public IzlemeDurumu Durum
    {
        get => _durum;
        set
        {
            if (!Enum.IsDefined(value))
                throw new DogrulamaHatasi(nameof(Durum), "Geçersiz izleme durumu.");
            if (value == _durum)
                return;

            _durum = value;
            // Tamamlandı'ya geçince tamamlanma tarihi otomatik dolar, çıkınca temizlenir.
            _tamamlanmaTarihi = value == IzlemeDurumu.Tamamlandi ? DateTime.Now : null;
            DurumDegisti(value);
        }
    }

    /// <summary>Alt sınıfların durum değişimine tepki vermesi için sanal kanca (ör. Film'de IzlenenDakika senkronu).</summary>
    protected virtual void DurumDegisti(IzlemeDurumu yeniDurum)
    {
    }

    /// <summary>
    /// İçeriğin tamamlandığı tarih ("yıllara göre tamamlanan" istatistiği için).
    /// Durum Tamamlandı olunca otomatik dolar. Geçmişte bitirilmiş bir içerik eklenirken
    /// elle de verilebilir; ama sadece Durum Tamamlandı ise ve gelecek tarih olmamak şartıyla.
    /// </summary>
    public DateTime? TamamlanmaTarihi
    {
        get => _tamamlanmaTarihi;
        set
        {
            if (value is not null && Durum != IzlemeDurumu.Tamamlandi)
                throw new DogrulamaHatasi(nameof(TamamlanmaTarihi), "Tamamlanma tarihi sadece tamamlanmış içeriklere verilebilir.");
            if (value > DateTime.Now)
                throw new DogrulamaHatasi(nameof(TamamlanmaTarihi), "Tamamlanma tarihi gelecekte olamaz.");
            _tamamlanmaTarihi = value;
        }
    }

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

    /// <summary>
    /// İçeriğin kaldığı yeri özetleyen kısa Türkçe metin (ÇOK BİÇİMLİLİK).
    /// UI katmanında tip kontrolü (if/switch) yazmak yerine doğrudan bu metot çağrılır.
    /// </summary>
    public abstract string KaldigiYerOzeti();

    /// <summary>
    /// İçeriğin toplam süre/bölüm/hedef saat özetini döner (ÇOK BİÇİMLİLİK).
    /// </summary>
    public abstract string SureOzeti();

    /// <summary>
    /// İlerlemeyi günceller. TEMPLATE METHOD deseni: Algoritmanın iskeleti burada sabittir
    /// (değeri ata -> durumu ayarla -> ilerleme kaydı ekle), sadece "değeri ata" adımını
    /// her alt sınıf kendine göre yapar (film: izlenen dakika, dizi: bölüm, oyun: saat).
    /// </summary>
    /// <returns>Eklenen ilerleme kaydı (anlık görüntü).</returns>
    public IlerlemeKaydi IlerlemeGuncelle(double deger, string? not = null)
    {
        IlerlemeDegeriAta(deger); // Geçersizse DogrulamaHatasi fırlatır, hiçbir şey değişmez.

        // Durum otomatik ayarlanır; kullanıcı bıraktığı içeriğin durumuna dokunulmaz.
        if (Durum != IzlemeDurumu.Birakildi)
        {
            if (IlerlemeYuzdesiHesapla() >= 100)
                Durum = IzlemeDurumu.Tamamlandi;
            else if (deger > 0)
                Durum = IzlemeDurumu.DevamEdiyor;
            else
                Durum = IzlemeDurumu.Izlenecek;
        }

        var kayit = new IlerlemeKaydi(IlerlemeYuzdesiHesapla(), not);
        IlerlemeKayitlari.Add(kayit);
        return kayit;
    }

    /// <summary>
    /// Süresi bilinmeyen film gibi sayısal ilerleme girilemeyen durumlarda doğrudan
    /// tamamlandı / izlenecek bilgisini günceller ve ilerleme kaydı ekler.
    /// </summary>
    public IlerlemeKaydi TamamlanmaDurumuGuncelle(bool tamamlandi, string? not = null)
    {
        if (Durum != IzlemeDurumu.Birakildi)
            Durum = tamamlandi ? IzlemeDurumu.Tamamlandi : IzlemeDurumu.Izlenecek;

        var kayit = new IlerlemeKaydi(IlerlemeYuzdesiHesapla(), not);
        IlerlemeKayitlari.Add(kayit);
        return kayit;
    }

    /// <summary>
    /// İlerleme değerinin alt sınıfa özgü anlamını uygular. "protected abstract":
    /// dışarıdan doğrudan çağrılamaz, sadece IlerlemeGuncelle üzerinden kullanılır.
    /// </summary>
    protected abstract void IlerlemeDegeriAta(double deger);

    /// <summary>
    /// IPuanlanabilir uygulaması: incelemelerdeki puanların ortalaması (1 ondalık).
    /// Not: Incelemeler koleksiyonu yüklü olmalıdır (IcerikRepository hep yükler).
    /// </summary>
    public double? OrtalamaPuanHesapla()
    {
        if (Incelemeler.Count == 0)
            return null;

        return Math.Round(Incelemeler.Average(i => i.Puan), 1);
    }

    /// <summary>
    /// IRaporlanabilir uygulaması: tek satırlık özet. Tip ve ilerleme yüzdesi alt sınıfa
    /// göre değişir; bu metot onları bilmeden çağırır (ÇOK BİÇİMLİLİK).
    /// </summary>
    public string RaporOzetiOlustur()
    {
        double? puan = OrtalamaPuanHesapla();
        string puanMetni = puan is null ? "-" : puan.Value.ToString("0.0");

        return $"{Baslik} | {Tip} | {Durum} | İlerleme: %{IlerlemeYuzdesiHesapla():0.#} | Ortalama puan: {puanMetni}";
    }
}

namespace FilmDiziOyunTakip.Data.Repositories;

/// <summary>
/// Generic repository sözleşmesi: her varlık için tekrar eden CRUD işlemlerini
/// tek bir arayüzde toplar. Business katmanı veritabanını değil bu arayüzü tanır
/// (soyutlama). Uygulaması (EfRepository&lt;T&gt;) sonraki aşamada yazılacak.
/// </summary>
/// <typeparam name="T">Varlık tipi (Icerik, Tur, Platform...)</typeparam>
public interface IRepository<T> where T : class
{
    Task<T?> IdIleGetirAsync(int id);
    Task<List<T>> TumunuGetirAsync();
    Task EkleAsync(T varlik);
    void Guncelle(T varlik);
    void Sil(T varlik);

    /// <summary>Bekleyen değişiklikleri veritabanına yazar; etkilenen satır sayısını döner.</summary>
    Task<int> KaydetAsync();
}

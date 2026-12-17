using System.Linq.Expressions;

namespace FilmDiziOyunTakip.Data.Repositories;

/// <summary>
/// Generic repository sözleşmesi: her varlık için tekrar eden CRUD işlemlerini
/// tek bir arayüzde toplar. Business katmanı veritabanını değil bu arayüzü tanır
/// (soyutlama). Genel uygulaması: EfRepository&lt;T&gt;.
/// </summary>
/// <typeparam name="T">Varlık tipi (Icerik, Tur, Platform...)</typeparam>
public interface IRepository<T> where T : class
{
    Task<T?> IdIleGetirAsync(int id);
    Task<List<T>> TumunuGetirAsync();

    /// <summary>Koşula uyan kayıtları getirir. Örn: BulAsync(t => t.Ad == "RPG").</summary>
    Task<List<T>> BulAsync(Expression<Func<T, bool>> kosul);

    Task EkleAsync(T varlik);
    void Guncelle(T varlik);
    void Sil(T varlik);

    /// <summary>Bekleyen değişiklikleri veritabanına yazar; etkilenen satır sayısını döner.</summary>
    Task<int> KaydetAsync();
}

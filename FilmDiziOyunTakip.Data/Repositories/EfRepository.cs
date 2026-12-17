using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace FilmDiziOyunTakip.Data.Repositories;

/// <summary>
/// IRepository&lt;T&gt;'nin EF Core ile genel (generic) uygulaması.
/// Tek bir sınıf, Tur, Platform, Liste, Inceleme gibi tüm varlıklar için çalışır
/// (kod tekrarını önler). Metotlar "virtual": özel ihtiyacı olan repository
/// (örn. IcerikRepository) bunları override ederek davranışı değiştirebilir.
/// </summary>
public class EfRepository<T> : IRepository<T> where T : class
{
    // protected: alt sınıflar (IcerikRepository) kullanabilsin, dışarısı göremesin.
    protected readonly AppDbContext Context;
    protected readonly DbSet<T> Kume;

    public EfRepository(AppDbContext context)
    {
        Context = context;
        Kume = context.Set<T>();
    }

    public virtual async Task<T?> IdIleGetirAsync(int id)
    {
        return await Kume.FindAsync(id);
    }

    public virtual async Task<List<T>> TumunuGetirAsync()
    {
        return await Kume.ToListAsync();
    }

    public virtual async Task<List<T>> BulAsync(Expression<Func<T, bool>> kosul)
    {
        return await Kume.Where(kosul).ToListAsync();
    }

    public virtual async Task EkleAsync(T varlik)
    {
        await Kume.AddAsync(varlik);
    }

    public virtual void Guncelle(T varlik)
    {
        // Zaten context tarafından izleniyorsa ChangeTracker değişen alanları biliyor;
        // Kume.Update() çağırmak ilişkili nesneleri (Tur, Platform...) gereksiz yere Modified yapar.
        if (Context.Entry(varlik).State == EntityState.Detached)
            Kume.Update(varlik);
    }

    public virtual void Sil(T varlik)
    {
        Kume.Remove(varlik);
    }

    public virtual async Task<int> KaydetAsync()
    {
        try
        {
            return await Context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Kayıt başarısız olursa bekleyen değişiklikler geri alınır; aksi halde hatalı
            // kayıt context'te kalır ve sonraki her KaydetAsync aynı hatayla düşer.
            BekleyenDegisiklikleriGeriAl();
            throw;
        }
    }

    private void BekleyenDegisiklikleriGeriAl()
    {
        foreach (var kayit in Context.ChangeTracker.Entries().ToList())
        {
            switch (kayit.State)
            {
                case EntityState.Added:
                    kayit.State = EntityState.Detached;
                    break;
                case EntityState.Modified:
                    kayit.CurrentValues.SetValues(kayit.OriginalValues);
                    kayit.State = EntityState.Unchanged;
                    break;
                case EntityState.Deleted:
                    kayit.State = EntityState.Unchanged;
                    break;
            }
        }
    }
}

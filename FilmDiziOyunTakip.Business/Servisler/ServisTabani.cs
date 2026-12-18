using System.Data.Common;
using FilmDiziOyunTakip.Business.Hatalar;
using FilmDiziOyunTakip.Data.Ayarlar;
using FilmDiziOyunTakip.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace FilmDiziOyunTakip.Business.Servisler;

/// <summary>
/// Tüm servislerin ortak atası (KALITIM ile kod tekrarını önleme).
/// Hata çevirme işi tek yerde yapılır: her servis metodu işini CalistirAsync içinde
/// yürütür, buradan dışarıya sadece ServisHatasi türevleri çıkar.
/// </summary>
public abstract class ServisTabani
{
    protected static async Task<T> CalistirAsync<T>(Func<Task<T>> islem)
    {
        try
        {
            return await islem();
        }
        catch (ServisHatasi)
        {
            throw; // Zaten anlamlı mesajlı; olduğu gibi iletilir.
        }
        catch (DogrulamaHatasi ex)
        {
            // Varlıktaki doğrulama mesajı ("Puan 1 ile 10 arasında olmalıdır.") zaten Türkçe.
            throw new IsKuraliHatasi(ex.Message, ex);
        }
        catch (AyarHatasi ex)
        {
            // Eksik veya placeholder ayar hataları kullanıcıya anlaşılır mesajla iletilir.
            throw new IsKuraliHatasi(ex.Message, ex);
        }
        catch (DbUpdateException ex)
        {
            throw new VeriErisimHatasi(
                "Değişiklikler veritabanına kaydedilemedi. Kayıt veritabanı kurallarına uymuyor " +
                "veya başka bir kayıtla çakışıyor olabilir.", ex);
        }
        catch (DbException ex)
        {
            // SqliteException dahil, ADO.NET seviyesindeki tüm veritabanı hataları.
            throw new VeriErisimHatasi(
                "Veritabanına erişilemedi. Dosya başka bir program tarafından kullanılıyor olabilir.", ex);
        }
    }

    /// <summary>Geri dönüş değeri olmayan işlemler için.</summary>
    protected static Task CalistirAsync(Func<Task> islem)
    {
        return CalistirAsync(async () =>
        {
            await islem();
            return true;
        });
    }

    /// <summary>Kayıt bulunamazsa anlamlı mesajla IsKuraliHatasi fırlatır.</summary>
    protected static T Bulunmali<T>(T? kayit, string mesaj) where T : class
    {
        return kayit ?? throw new IsKuraliHatasi(mesaj);
    }
}

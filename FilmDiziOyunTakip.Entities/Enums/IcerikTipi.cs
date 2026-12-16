namespace FilmDiziOyunTakip.Entities.Enums;

/// <summary>
/// İçeriğin türü. Veritabanında TPH (Table-Per-Hierarchy) ayırıcı (discriminator)
/// sütunu olarak da kullanılır: Icerik tablosundaki her satırın Film mi, Dizi mi,
/// Oyun mu olduğunu bu değer belirler.
/// </summary>
public enum IcerikTipi
{
    Film = 0,
    Dizi = 1,
    Oyun = 2
}

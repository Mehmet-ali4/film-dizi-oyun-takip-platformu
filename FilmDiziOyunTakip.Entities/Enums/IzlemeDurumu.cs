namespace FilmDiziOyunTakip.Entities.Enums;

/// <summary>
/// Kullanıcının bir içerikle ilgili takip durumu.
/// Film/dizi için "izleme", oyun için "oynama" anlamında kullanılır.
/// </summary>
public enum IzlemeDurumu
{
    Izlenecek = 0,    // İzlenecek / alınacak (istek listesi)
    DevamEdiyor = 1,  // İzleniyor / oynanıyor
    Tamamlandi = 2,
    Birakildi = 3
}

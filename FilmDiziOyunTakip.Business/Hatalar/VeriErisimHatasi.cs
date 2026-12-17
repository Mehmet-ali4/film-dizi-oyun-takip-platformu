namespace FilmDiziOyunTakip.Business.Hatalar;

/// <summary>
/// Veritabanı erişim hatası (dosya kilitli, kısıt ihlali, bağlantı sorunu vb.).
/// Teknik ayrıntı InnerException'da saklanır; Message kullanıcıya gösterilecek Türkçe metindir.
/// </summary>
public class VeriErisimHatasi : ServisHatasi
{
    public VeriErisimHatasi(string mesaj, Exception? icHata = null) : base(mesaj, icHata)
    {
    }
}

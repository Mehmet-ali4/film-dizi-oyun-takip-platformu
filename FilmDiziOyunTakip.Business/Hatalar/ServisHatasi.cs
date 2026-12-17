namespace FilmDiziOyunTakip.Business.Hatalar;

/// <summary>
/// Servis katmanının fırlattığı tüm hataların ortak atası.
/// "abstract": tek başına fırlatılmaz; ya IsKuraliHatasi ya VeriErisimHatasi fırlatılır.
/// UI tarafında tek bir "catch (ServisHatasi ex)" ile hepsi yakalanıp
/// ex.Message doğrudan kullanıcıya gösterilebilir (mesajlar Türkçe ve anlaşılır).
/// </summary>
public abstract class ServisHatasi : Exception
{
    protected ServisHatasi(string mesaj, Exception? icHata = null) : base(mesaj, icHata)
    {
    }
}

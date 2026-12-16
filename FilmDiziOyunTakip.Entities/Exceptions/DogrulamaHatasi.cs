namespace FilmDiziOyunTakip.Entities.Exceptions;

/// <summary>
/// Varlıklardaki iş kuralı / veri doğrulama ihlallerinde fırlatılan özel exception.
/// Genel bir Exception yerine kendi tipimizi kullanmak, UI katmanının yalnızca
/// doğrulama hatalarını yakalayıp kullanıcıya anlaşılır mesaj göstermesini sağlar.
/// </summary>
public class DogrulamaHatasi : Exception
{
    /// <summary>Hatanın oluştuğu alanın (property) adı. Örn: "Puan".</summary>
    public string? AlanAdi { get; }

    public DogrulamaHatasi(string mesaj) : base(mesaj)
    {
    }

    public DogrulamaHatasi(string alanAdi, string mesaj) : base(mesaj)
    {
        AlanAdi = alanAdi;
    }
}

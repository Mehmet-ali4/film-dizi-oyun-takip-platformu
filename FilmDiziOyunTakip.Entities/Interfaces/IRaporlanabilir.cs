namespace FilmDiziOyunTakip.Entities.Interfaces;

/// <summary>
/// İstatistik / rapor ekranlarında özet bilgi üretebilen nesneler için sözleşme.
/// (Uygulaması sonraki aşamada yapılacak.)
/// </summary>
public interface IRaporlanabilir
{
    /// <summary>Nesne hakkında okunabilir kısa bir rapor metni üretir.</summary>
    string RaporOzetiOlustur();
}

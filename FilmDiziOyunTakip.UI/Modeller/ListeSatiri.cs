namespace FilmDiziOyunTakip.UI.Modeller;

/// <summary>Özel listeler grid'ine bağlanan satır modeli (ad ve içerik sayısı).</summary>
public sealed class ListeSatiri
{
    public int Id { get; init; }
    public string Ad { get; init; } = string.Empty;
    public int IcerikSayisi { get; init; }
}

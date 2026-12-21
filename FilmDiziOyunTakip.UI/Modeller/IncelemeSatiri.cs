using FilmDiziOyunTakip.Entities.Varliklar;

namespace FilmDiziOyunTakip.UI.Modeller;

/// <summary>İnceleme yönetimi grid'ine bağlanan düz satır modeli.</summary>
public sealed class IncelemeSatiri
{
    public Inceleme Kaynak { get; init; } = null!;
    public int Id { get; init; }
    public int Puan { get; init; }
    public string Yorum { get; init; } = "-";
    public string TarihMetni { get; init; } = string.Empty;

    public static IncelemeSatiri Olustur(Inceleme inceleme) => new()
    {
        Kaynak = inceleme,
        Id = inceleme.Id,
        Puan = inceleme.Puan,
        Yorum = string.IsNullOrWhiteSpace(inceleme.Metin) ? "-" : inceleme.Metin.Trim(),
        TarihMetni = inceleme.Tarih.ToString("dd.MM.yyyy HH:mm")
    };
}

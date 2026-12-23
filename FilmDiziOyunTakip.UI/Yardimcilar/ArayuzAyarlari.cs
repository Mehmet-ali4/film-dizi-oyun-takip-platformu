using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>
/// Arayüz tercihlerini (şimdilik seçili tema) %LOCALAPPDATA%\FilmDiziOyunTakip\arayuz.json
/// dosyasında saklar. appsettings.json dosyasına ASLA yazmaz.
/// Dosya yoksa veya bozuksa çökmez, varsayılan "Koyu" temayla açılır.
/// </summary>
public sealed class ArayuzAyarlari
{
    private static readonly JsonSerializerOptions JsonSecenekleri = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string VarsayilanDosyaYolu => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FilmDiziOyunTakip",
        "arayuz.json");

    public TemaSecimi Tema { get; set; } = TemaSecimi.Koyu;

    /// <summary>Ayar dosyasını okur; dosya yoksa, boşsa veya bozuksa Koyu tema döner.</summary>
    public static ArayuzAyarlari Yukle(string? dosyaYolu = null)
    {
        string yol = string.IsNullOrWhiteSpace(dosyaYolu) ? VarsayilanDosyaYolu : dosyaYolu;
        try
        {
            if (!File.Exists(yol))
                return new ArayuzAyarlari { Tema = TemaSecimi.Koyu };

            string json = File.ReadAllText(yol);
            if (string.IsNullOrWhiteSpace(json))
                return new ArayuzAyarlari { Tema = TemaSecimi.Koyu };

            var ayar = JsonSerializer.Deserialize<ArayuzAyarlari>(json, JsonSecenekleri);
            if (ayar is null || !Enum.IsDefined(ayar.Tema))
                return new ArayuzAyarlari { Tema = TemaSecimi.Koyu };

            return ayar;
        }
        catch
        {
            // Bozuk JSON veya disk erişim hatası uygulamayı çökertmemeli.
            return new ArayuzAyarlari { Tema = TemaSecimi.Koyu };
        }
    }

    /// <summary>Ayar dosyasını diske yazar; klasör yoksa oluşturur.</summary>
    public void Kaydet(string? dosyaYolu = null)
    {
        string yol = string.IsNullOrWhiteSpace(dosyaYolu) ? VarsayilanDosyaYolu : dosyaYolu;
        string? klasor = Path.GetDirectoryName(yol);
        if (!string.IsNullOrWhiteSpace(klasor))
            Directory.CreateDirectory(klasor);

        string json = JsonSerializer.Serialize(this, JsonSecenekleri);
        File.WriteAllText(yol, json);
    }

    public static void TemaKaydet(TemaSecimi tema, string? dosyaYolu = null)
    {
        new ArayuzAyarlari { Tema = tema }.Kaydet(dosyaYolu);
    }
}

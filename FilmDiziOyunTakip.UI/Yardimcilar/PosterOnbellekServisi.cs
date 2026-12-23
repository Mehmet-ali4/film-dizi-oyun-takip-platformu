using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using FilmDiziOyunTakip.Entities.Enums;

namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>
/// Poster görsellerini %LOCALAPPDATA%\FilmDiziOyunTakip\posterler\ altında önbelleğe alan servis.
/// Aynı poster tekrar indirilmez; ağ hatası/çevrimdışı durumda uygulama çökmez ve null döner.
/// </summary>
public sealed class PosterOnbellekServisi
{
    private static readonly HttpClient VarsayilanHttp = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly ConcurrentDictionary<string, Task<string?>> DevamEdenIndirmeler = new();
    private static readonly ConcurrentDictionary<string, Image> BellekKucukResimleri = new();
    private static readonly ConcurrentDictionary<string, Image> YerTutucular = new();

    public static PosterOnbellekServisi Varsayilan { get; } = new();

    private readonly string _onbellekKlasoru;
    private readonly HttpClient _httpClient;

    public PosterOnbellekServisi(string? onbellekKlasoru = null, HttpClient? httpClient = null)
    {
        _onbellekKlasoru = string.IsNullOrWhiteSpace(onbellekKlasoru)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FilmDiziOyunTakip",
                "posterler")
            : onbellekKlasoru;

        _httpClient = httpClient ?? VarsayilanHttp;
    }

    public string OnbellekKlasoru => _onbellekKlasoru;

    /// <summary>
    /// Anahtar ve URL'den deterministik bir önbellek dosya yolu üretir.
    /// Aynı içerik/kaynak kimliği her zaman aynı dosya adına eşlenir.
    /// </summary>
    public string DosyaYoluHesapla(string anahtar, string url)
    {
        string temizAnahtar = string.IsNullOrWhiteSpace(anahtar) ? url : anahtar;
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(temizAnahtar));
        string kisaHash = Convert.ToHexString(hash)[..24].ToLowerInvariant();
        string uzanti = UzantiBelirle(url);
        return Path.Combine(_onbellekKlasoru, $"{kisaHash}{uzanti}");
    }

    /// <summary>
    /// Poster dosyasını önbellekten döner; yoksa URL'den asenkron indirip diske kaydeder.
    /// Yerel dosya yolu verildiyse doğrudan doğrular. Hata durumunda null döner.
    /// </summary>
    public async Task<string?> DosyaGetirVeyaIndirAsync(
        string? anahtar,
        string? posterYolu,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(posterYolu))
            return null;

        string temizYol = posterYolu.Trim();

        // Yerel dosya yoluysa doğrudan kullan.
        if (!UrlMi(temizYol))
            return File.Exists(temizYol) ? temizYol : null;

        string hedefYol = DosyaYoluHesapla(anahtar ?? temizYol, temizYol);
        if (GecerliDosyaVarMi(hedefYol))
            return hedefYol;

        // Aynı dosyanın paralel olarak birden çok kez indirilmesini önle.
        var indirmeGorevi = DevamEdenIndirmeler.GetOrAdd(
            hedefYol,
            _ => IndirVeKaydetAsync(temizYol, hedefYol, cancellationToken));

        try
        {
            return await indirmeGorevi.ConfigureAwait(false);
        }
        finally
        {
            DevamEdenIndirmeler.TryRemove(hedefYol, out _);
        }
    }

    /// <summary>
    /// Poster küçük resmini (bellek önbellekli) döner; yoksa indirip ölçeklendirir.
    /// </summary>
    public async Task<Image?> KucukResimGetirAsync(
        string? anahtar,
        string? posterYolu,
        int genislik = 36,
        int yukseklik = 48,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(posterYolu))
            return null;

        string bellekAnahtari = $"{anahtar ?? posterYolu}|{genislik}x{yukseklik}";
        if (BellekKucukResimleri.TryGetValue(bellekAnahtari, out var hazir))
            return hazir;

        string? dosyaYolu = await DosyaGetirVeyaIndirAsync(anahtar, posterYolu, cancellationToken).ConfigureAwait(false);
        if (dosyaYolu is null)
            return null;

        var resim = KucukResimOlustur(dosyaYolu, genislik, yukseklik);
        if (resim is null)
            return null;

        return BellekKucukResimleri.GetOrAdd(bellekAnahtari, resim);
    }

    /// <summary>
    /// Poster henüz bellek önbelleğindeyse bekletmeden anında döner (Grid çizimi için).
    /// </summary>
    public Image? BellektenKucukResimAl(string? anahtar, string? posterYolu, int genislik = 36, int yukseklik = 48)
    {
        if (string.IsNullOrWhiteSpace(posterYolu))
            return null;

        string bellekAnahtari = $"{anahtar ?? posterYolu}|{genislik}x{yukseklik}";
        return BellekKucukResimleri.TryGetValue(bellekAnahtari, out var hazir) ? hazir : null;
    }

    /// <summary>
    /// Poster yoksa veya internet kapalıysa içerik tipine göre tema uyumlu sade yer tutucu döner.
    /// </summary>
    public static Image YerTutucuGetir(IcerikTipi tip, TemaRenkleri palet, int genislik = 36, int yukseklik = 48)
    {
        string anahtar = $"{palet.Tema}|{tip}|{genislik}x{yukseklik}";
        return YerTutucular.GetOrAdd(anahtar, _ =>
        {
            var bmp = new Bitmap(genislik, yukseklik);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(palet.SeciliSatirArkaPlan);

            using var kenar = new Pen(palet.KenarRengi, 1f);
            g.DrawRectangle(kenar, 0, 0, genislik - 1, yukseklik - 1);

            string simge = tip switch
            {
                IcerikTipi.Film => "F",
                IcerikTipi.Dizi => "D",
                IcerikTipi.Oyun => "O",
                _ => "?"
            };

            Color renk = tip switch
            {
                IcerikTipi.Film => palet.Vurgu,
                IcerikTipi.Dizi => palet.VurguIkincil,
                IcerikTipi.Oyun => palet.Basari,
                _ => palet.IkincilYazi
            };

            using var font = new Font("Segoe UI", Math.Max(9f, genislik * 0.32f), FontStyle.Bold);
            using var firca = new SolidBrush(renk);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(simge, font, firca, new RectangleF(0, 0, genislik, yukseklik), format);
            return bmp;
        });
    }

    private async Task<string?> IndirVeKaydetAsync(string url, string hedefYol, CancellationToken cancellationToken)
    {
        string geciciYol = $"{hedefYol}.{Guid.NewGuid():N}.tmp";
        try
        {
            using var yanit = await _httpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
            if (!yanit.IsSuccessStatusCode)
                return null;

            byte[] veri = await yanit.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            if (veri.Length == 0)
                return null;

            Directory.CreateDirectory(_onbellekKlasoru);
            await File.WriteAllBytesAsync(geciciYol, veri, cancellationToken).ConfigureAwait(false);
            File.Move(geciciYol, hedefYol, overwrite: true);
            return hedefYol;
        }
        catch
        {
            // İnternet yok / zaman aşımı / disk hatası arayüzü çökertmez.
            try
            {
                if (File.Exists(geciciYol))
                    File.Delete(geciciYol);
            }
            catch { }

            return null;
        }
    }

    private static Image? KucukResimOlustur(string dosyaYolu, int genislik, int yukseklik)
    {
        try
        {
            byte[] baytlar = File.ReadAllBytes(dosyaYolu);
            using var ms = new MemoryStream(baytlar);
            using var kaynak = Image.FromStream(ms);

            var hedef = new Bitmap(genislik, yukseklik);
            using var g = Graphics.FromImage(hedef);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Orantıyı koruyarak kırpma (cover)
            double oranX = (double)genislik / kaynak.Width;
            double oranY = (double)yukseklik / kaynak.Height;
            double oran = Math.Max(oranX, oranY);
            int cizilenW = (int)Math.Round(kaynak.Width * oran);
            int cizilenH = (int)Math.Round(kaynak.Height * oran);
            int offsetX = (genislik - cizilenW) / 2;
            int offsetY = (yukseklik - cizilenH) / 2;

            g.DrawImage(kaynak, offsetX, offsetY, cizilenW, cizilenH);
            return hedef;
        }
        catch
        {
            return null;
        }
    }

    public static bool UrlMi(string yol) =>
        yol.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
        || yol.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

    private static bool GecerliDosyaVarMi(string yol)
    {
        try
        {
            return File.Exists(yol) && new FileInfo(yol).Length > 0;
        }
        catch
        {
            return false;
        }
    }

    private static string UzantiBelirle(string url)
    {
        try
        {
            string yol = Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri.AbsolutePath : url;
            string ext = Path.GetExtension(yol).ToLowerInvariant();
            return ext is ".jpg" or ".jpeg" or ".png" or ".webp" or ".bmp" ? ext : ".img";
        }
        catch
        {
            return ".img";
        }
    }
}

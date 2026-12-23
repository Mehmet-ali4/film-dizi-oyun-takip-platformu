using DevExpress.LookAndFeel;

namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>
/// Aktif temayı DevExpress 26.1.5 skin/paletleriyle eşleştirip anında uygulayan yönetici.
/// TemaDegisti olayı (Observer) sayesinde tüm açık ekranlar yeniden başlatma olmadan güncellenir.
/// </summary>
public static class TemaYoneticisi
{
    public static TemaSecimi AktifTema { get; private set; } = TemaSecimi.Koyu;
    public static TemaRenkleri AktifPalet { get; private set; } = TemaRenkleri.KoyuPalet;

    public static event Action<TemaRenkleri>? TemaDegisti;

    /// <summary>
    /// Temayı uygular. Kullanılan tüm SkinStyle / SkinSvgPalette sabitleri
    /// kurulu DevExpress 26.1.5 derlemesinden doğrulanmıştır.
    /// </summary>
    public static void Uygula(TemaSecimi tema, bool kaydet = true)
    {
        if (!Enum.IsDefined(tema))
            tema = TemaSecimi.Koyu;

        AktifTema = tema;
        AktifPalet = TemaRenkleri.Olustur(tema);

        switch (tema)
        {
            case TemaSecimi.Koyu:
                UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Darkness);
                break;
            case TemaSecimi.Acik:
                UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Clearness);
                break;
            case TemaSecimi.Orijinal:
            default:
                // Önemli: Koyu (WXI.Darkness) temasından Orijinal'e dönerken SkinStyle.WXI tek başına
                // SVG paletini sıfırlamaz; koyu kalmaması için açıkça WXI.Default verilir.
                UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Default);
                break;
        }

        if (kaydet)
        {
            try
            {
                ArayuzAyarlari.TemaKaydet(tema);
            }
            catch
            {
                // Tema tercihi yazılamasa bile uygulamanın çalışması kesilmemeli.
            }
        }

        TemaDegisti?.Invoke(AktifPalet);
    }

    public static string TemaAdi(TemaSecimi tema) => tema switch
    {
        TemaSecimi.Koyu => "Koyu",
        TemaSecimi.Acik => "Açık",
        TemaSecimi.Orijinal => "Orijinal",
        _ => "Koyu"
    };
}

using FilmDiziOyunTakip.Entities.Enums;

namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>Kullanıcının seçebileceği üç arayüz teması.</summary>
public enum TemaSecimi
{
    Koyu = 0,
    Acik = 1,
    Orijinal = 2
}

/// <summary>
/// Tüm ekranların ve grafiklerin tek renk kaynağı (kapsülleme).
/// Ekranlarda rastgele sabit renk yazılmaz; her kontrol aktif paletten renk alır.
/// </summary>
public sealed class TemaRenkleri
{
    public required TemaSecimi Tema { get; init; }
    public required string Ad { get; init; }
    public required bool KoyuMu { get; init; }

    public required Color ArkaPlan { get; init; }
    public required Color UstBarArkaPlan { get; init; }
    public required Color KartYuzeyi { get; init; }
    public required Color KenarRengi { get; init; }
    public required Color AnaYazi { get; init; }
    public required Color IkincilYazi { get; init; }

    public required Color Vurgu { get; init; }
    public required Color VurguIkincil { get; init; }
    public required Color Basari { get; init; }
    public required Color Uyari { get; init; }
    public required Color Hata { get; init; }
    public required Color Notr { get; init; }
    public required Color AltinYildiz { get; init; }

    public required Color SeciliSatirArkaPlan { get; init; }
    public required Color ZebraSatirArkaPlan { get; init; }
    public required Color IlerlemeIzi { get; init; }
    public required Color VurguUzeriYazi { get; init; }
    public required Color[] GrafikPaleti { get; init; }

    /// <summary>Durum etiketi / rozeti için tema uyumlu (arka plan, yazı) çifti döner.</summary>
    public (Color ArkaPlan, Color Yazi) DurumRenkleri(IzlemeDurumu durum)
    {
        if (Tema == TemaSecimi.Orijinal)
        {
            return durum switch
            {
                IzlemeDurumu.Tamamlandi => (Color.FromArgb(220, 245, 226), Color.FromArgb(22, 101, 52)),
                IzlemeDurumu.DevamEdiyor => (Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175)),
                IzlemeDurumu.Izlenecek => (Color.FromArgb(254, 249, 195), Color.FromArgb(133, 77, 14)),
                IzlemeDurumu.Birakildi => (Color.FromArgb(241, 245, 249), Color.FromArgb(71, 85, 105)),
                _ => (Color.Empty, Color.Empty)
            };
        }

        if (KoyuMu)
        {
            return durum switch
            {
                IzlemeDurumu.Tamamlandi => (Color.FromArgb(24, 62, 47), Color.FromArgb(110, 231, 162)),
                IzlemeDurumu.DevamEdiyor => (Color.FromArgb(34, 46, 84), Color.FromArgb(147, 197, 253)),
                IzlemeDurumu.Izlenecek => (Color.FromArgb(68, 56, 26), Color.FromArgb(253, 224, 71)),
                IzlemeDurumu.Birakildi => (Color.FromArgb(71, 33, 40), Color.FromArgb(252, 165, 165)),
                _ => (KartYuzeyi, AnaYazi)
            };
        }

        return durum switch
        {
            IzlemeDurumu.Tamamlandi => (Color.FromArgb(220, 245, 228), Color.FromArgb(22, 101, 52)),
            IzlemeDurumu.DevamEdiyor => (Color.FromArgb(224, 231, 255), Color.FromArgb(67, 56, 202)),
            IzlemeDurumu.Izlenecek => (Color.FromArgb(254, 243, 199), Color.FromArgb(133, 77, 14)),
            IzlemeDurumu.Birakildi => (Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28)),
            _ => (KartYuzeyi, AnaYazi)
        };
    }

    public Color DurumRengi(IzlemeDurumu durum) => durum switch
    {
        IzlemeDurumu.Tamamlandi => Basari,
        IzlemeDurumu.DevamEdiyor => VurguIkincil,
        IzlemeDurumu.Izlenecek => Uyari,
        IzlemeDurumu.Birakildi => Hata,
        _ => Notr
    };

    /// <summary>
    /// W3C WCAG 2.1 göreli parlaklık formülüyle iki renk arasındaki kontrast oranını hesaplar (1..21).
    /// Normal metin için hedeflenen okunabilirlik eşiği 4.5:1'dir.
    /// </summary>
    public static double KontrastOrani(Color renk1, Color renk2)
    {
        double l1 = GoreliParlaklik(renk1);
        double l2 = GoreliParlaklik(renk2);
        double acik = Math.Max(l1, l2);
        double koyu = Math.Min(l1, l2);
        return (acik + 0.05) / (koyu + 0.05);
    }

    private static double GoreliParlaklik(Color c)
    {
        static double Kanal(byte b)
        {
            double s = b / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Kanal(c.R) + 0.7152 * Kanal(c.G) + 0.0722 * Kanal(c.B);
    }

    /// <summary>Seçilen temaya karşılık gelen hazır renk paleti.</summary>
    public static TemaRenkleri Olustur(TemaSecimi tema) => tema switch
    {
        TemaSecimi.Koyu => KoyuPalet,
        TemaSecimi.Acik => AcikPalet,
        TemaSecimi.Orijinal => OrijinalPalet,
        _ => KoyuPalet
    };

    public static readonly TemaRenkleri KoyuPalet = new()
    {
        Tema = TemaSecimi.Koyu,
        Ad = "Koyu",
        KoyuMu = true,
        ArkaPlan = Color.FromArgb(16, 21, 34),
        UstBarArkaPlan = Color.FromArgb(20, 26, 43),
        KartYuzeyi = Color.FromArgb(25, 32, 51),
        KenarRengi = Color.FromArgb(42, 53, 80),
        AnaYazi = Color.FromArgb(232, 236, 244),
        IkincilYazi = Color.FromArgb(149, 163, 188),
        Vurgu = Color.FromArgb(109, 94, 248),
        VurguIkincil = Color.FromArgb(56, 189, 248),
        Basari = Color.FromArgb(34, 197, 94),
        Uyari = Color.FromArgb(250, 204, 21),
        Hata = Color.FromArgb(239, 68, 68),
        Notr = Color.FromArgb(100, 116, 139),
        AltinYildiz = Color.FromArgb(250, 204, 21),
        SeciliSatirArkaPlan = Color.FromArgb(38, 49, 82),
        ZebraSatirArkaPlan = Color.FromArgb(22, 28, 46),
        IlerlemeIzi = Color.FromArgb(48, 60, 88),
        VurguUzeriYazi = Color.FromArgb(255, 255, 255),
        GrafikPaleti =
        [
            Color.FromArgb(56, 189, 248),
            Color.FromArgb(109, 94, 248),
            Color.FromArgb(34, 197, 94),
            Color.FromArgb(250, 204, 21),
            Color.FromArgb(244, 114, 182),
            Color.FromArgb(45, 212, 191),
            Color.FromArgb(251, 146, 60),
            Color.FromArgb(148, 163, 184)
        ]
    };

    public static readonly TemaRenkleri AcikPalet = new()
    {
        Tema = TemaSecimi.Acik,
        Ad = "Açık",
        KoyuMu = false,
        ArkaPlan = Color.FromArgb(243, 245, 250),
        UstBarArkaPlan = Color.FromArgb(255, 255, 255),
        KartYuzeyi = Color.FromArgb(255, 255, 255),
        KenarRengi = Color.FromArgb(218, 224, 236),
        AnaYazi = Color.FromArgb(23, 32, 51),
        IkincilYazi = Color.FromArgb(91, 107, 134),
        Vurgu = Color.FromArgb(91, 76, 230),
        VurguIkincil = Color.FromArgb(14, 165, 233),
        Basari = Color.FromArgb(22, 163, 74),
        Uyari = Color.FromArgb(202, 138, 4),
        Hata = Color.FromArgb(220, 38, 38),
        Notr = Color.FromArgb(100, 116, 139),
        AltinYildiz = Color.FromArgb(217, 119, 6),
        SeciliSatirArkaPlan = Color.FromArgb(232, 237, 255),
        ZebraSatirArkaPlan = Color.FromArgb(248, 250, 253),
        IlerlemeIzi = Color.FromArgb(215, 223, 238),
        VurguUzeriYazi = Color.FromArgb(255, 255, 255),
        GrafikPaleti =
        [
            Color.FromArgb(91, 76, 230),
            Color.FromArgb(14, 165, 233),
            Color.FromArgb(22, 163, 74),
            Color.FromArgb(217, 119, 6),
            Color.FromArgb(219, 39, 119),
            Color.FromArgb(13, 148, 136),
            Color.FromArgb(234, 88, 12),
            Color.FromArgb(100, 116, 139)
        ]
    };

    public static readonly TemaRenkleri OrijinalPalet = new()
    {
        Tema = TemaSecimi.Orijinal,
        Ad = "Orijinal",
        KoyuMu = false,
        ArkaPlan = Color.FromArgb(245, 246, 248),
        UstBarArkaPlan = Color.FromArgb(255, 255, 255),
        KartYuzeyi = Color.FromArgb(255, 255, 255),
        KenarRengi = Color.FromArgb(224, 226, 230),
        AnaYazi = Color.FromArgb(30, 30, 30),
        IkincilYazi = Color.FromArgb(105, 110, 120),
        Vurgu = Color.FromArgb(0, 103, 192),
        VurguIkincil = Color.FromArgb(46, 134, 222),
        Basari = Color.FromArgb(22, 101, 52),
        Uyari = Color.FromArgb(133, 77, 14),
        Hata = Color.FromArgb(185, 28, 28),
        Notr = Color.FromArgb(100, 116, 139),
        AltinYildiz = Color.FromArgb(202, 138, 4),
        SeciliSatirArkaPlan = Color.FromArgb(219, 234, 254),
        ZebraSatirArkaPlan = Color.FromArgb(250, 251, 252),
        IlerlemeIzi = Color.FromArgb(214, 219, 226),
        VurguUzeriYazi = Color.FromArgb(255, 255, 255),
        GrafikPaleti =
        [
            Color.FromArgb(0, 103, 192),
            Color.FromArgb(46, 134, 222),
            Color.FromArgb(22, 163, 74),
            Color.FromArgb(217, 119, 6),
            Color.FromArgb(147, 51, 234),
            Color.FromArgb(13, 148, 136),
            Color.FromArgb(225, 29, 72),
            Color.FromArgb(100, 116, 139)
        ]
    };
}

using DevExpress.XtraEditors;
using FilmDiziOyunTakip.Business;
using FilmDiziOyunTakip.Data;
using FilmDiziOyunTakip.UI.Formlar;
using FilmDiziOyunTakip.UI.Yardimcilar;

namespace FilmDiziOyunTakip.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        // Tek örnek kontrolü: ikinci kez başlatılırsa açık pencere öne getirilir ve çıkılır.
        using var tekOrnek = new TekOrnekYoneticisi();
        if (!tekOrnek.IlkOrnekMi)
        {
            TekOrnekYoneticisi.MevcutPencereyiOneGetir("CinePlay Track");
            return;
        }

        ApplicationConfiguration.Initialize();

        // Kaydedilmiş arayüz temasını yükle (dosya yoksa veya bozuksa varsayılan Koyu).
        var arayuzAyarlari = ArayuzAyarlari.Yukle();
        TemaYoneticisi.Uygula(arayuzAyarlari.Tema, kaydet: false);

        UygulamaServisleri? servisler;
        AppDbContext? dbContext = null;
        try
        {
            // appsettings.json exe'nin yanından okunur; yoksa çökmeden bilgi verip devam eder.
            var baslatma = ProgramAyarlari.Yukle();
            if (!baslatma.AyarDosyasiBulundu)
            {
                XtraMessageBox.Show(
                    ProgramAyarlari.EksikAyarBilgiMesaji,
                    "Bilgi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            dbContext = AppDbContextFactory.Olustur(baslatma.BaglantiDizesi);
            VeritabaniHazirlayici.VeritabaniHazirla(dbContext);
            servisler = UygulamaServisleri.Olustur(baslatma.Ayarlar, dbContext);
        }
        catch (Exception ex)
        {
            dbContext?.Dispose();
            XtraMessageBox.Show(
                $"Uygulama başlatılırken veritabanı veya ayar hatası oluştu:\n{ex.Message}",
                "Başlatma Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        // Uygulama kapanırken AppDbContext ve paylaşılan HttpClient temizlenir.
        using (servisler)
        {
            Application.Run(new AnaForm(servisler));
        }
    }
}

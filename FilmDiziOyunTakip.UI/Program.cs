using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using FilmDiziOyunTakip.Business;
using FilmDiziOyunTakip.Data;
using FilmDiziOyunTakip.UI.Formlar;

namespace FilmDiziOyunTakip.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Tüm uygulama için tek ve sade açık tema (WXI).
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

        UygulamaServisleri? servisler;
        try
        {
            // Açılışta bekleyen migration'ları uygular ve temel tür/platform verilerini garanti eder.
            VeritabaniHazirlayici.VeritabaniHazirla();
            servisler = UygulamaServisleri.Olustur(veritabaniniHazirla: false);
        }
        catch (Exception ex)
        {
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

using System.Runtime.InteropServices;
using System.Text;

namespace FilmDiziOyunTakip.UI.Yardimcilar;

/// <summary>
/// Named Mutex ile uygulamanın aynı anda yalnızca tek bir kopyasının çalışmasını sağlar.
/// İkinci kez başlatıldığında açık (veya küçültülmüş) ana pencereyi öne getirir.
/// </summary>
public sealed class TekOrnekYoneticisi : IDisposable
{
    public const string VarsayilanMutexAdi = @"Local\CinePlayTrack_TekOrnek_9B2F4A71-8E3D-4C12-A6B5-3F1D8E90C4A2";
    private const int SwRestore = 9;

    private readonly Mutex _mutex;
    private bool _temizlendi;

    public TekOrnekYoneticisi(string? mutexAdi = null)
    {
        string ad = string.IsNullOrWhiteSpace(mutexAdi) ? VarsayilanMutexAdi : mutexAdi;
        _mutex = new Mutex(initiallyOwned: true, ad, out bool yeniOlusturuldu);
        IlkOrnekMi = yeniOlusturuldu;
    }

    public bool IlkOrnekMi { get; }

    /// <summary>
    /// Açık olan ana pencereyi başlık ön ekinden bulur, küçültülmüşse geri yükler ve öne getirir.
    /// </summary>
    public static bool MevcutPencereyiOneGetir(string pencereBaslikOnEki = "CinePlay Track")
    {
        IntPtr bulunan = IntPtr.Zero;

        EnumWindows((hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd))
                return true;

            int uzunluk = GetWindowTextLength(hwnd);
            if (uzunluk <= 0)
                return true;

            var sb = new StringBuilder(uzunluk + 1);
            _ = GetWindowText(hwnd, sb, sb.Capacity);
            if (sb.ToString().StartsWith(pencereBaslikOnEki, StringComparison.OrdinalIgnoreCase))
            {
                bulunan = hwnd;
                return false;
            }

            return true;
        }, IntPtr.Zero);

        if (bulunan == IntPtr.Zero)
            return false;

        if (IsIconic(bulunan))
            ShowWindow(bulunan, SwRestore);

        return SetForegroundWindow(bulunan);
    }

    public void Dispose()
    {
        if (_temizlendi)
            return;

        _temizlendi = true;
        if (IlkOrnekMi)
        {
            try { _mutex.ReleaseMutex(); }
            catch (ApplicationException) { }
        }
        _mutex.Dispose();
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}

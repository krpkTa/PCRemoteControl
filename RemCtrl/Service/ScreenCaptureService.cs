using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public class ScreenCaptureService
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDesktopWindow();

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindowDC(IntPtr hWnd);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, uint dwRop);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("user32.dll")]
    private static extern bool ReleaseDC(IntPtr hWnd, IntPtr hDc);

    private const int SRCCOPY = 0x00CC0020;

    public byte[] CaptureScreen()
    {
        IntPtr hdcSrc = IntPtr.Zero;
        IntPtr hdcDest = IntPtr.Zero;
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr hOld = IntPtr.Zero;

        try
        {
            Debug.WriteLine($"[SCREEN CAPTURE] Starting screen capture...");

            hdcSrc = GetWindowDC(GetDesktopWindow());
            if (hdcSrc == IntPtr.Zero)
            {
                Debug.WriteLine($"[SCREEN CAPTURE] ✗ Failed to get desktop window DC");
                return null;
            }

            hdcDest = CreateCompatibleDC(hdcSrc);
            if (hdcDest == IntPtr.Zero)
            {
                Debug.WriteLine($"[SCREEN CAPTURE] ✗ Failed to create compatible DC");
                return null;
            }

            if (!GetWindowRect(GetDesktopWindow(), out RECT rect))
            {
                Debug.WriteLine($"[SCREEN CAPTURE] ✗ Failed to get window rect");
                return null;
            }

            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;

            Debug.WriteLine($"[SCREEN CAPTURE] Screen size: {width}x{height}");

            hBitmap = CreateCompatibleBitmap(hdcSrc, width, height);
            if (hBitmap == IntPtr.Zero)
            {
                Debug.WriteLine($"[SCREEN CAPTURE] ✗ Failed to create compatible bitmap");
                return null;
            }

            hOld = SelectObject(hdcDest, hBitmap);
            if (hOld == IntPtr.Zero)
            {
                Debug.WriteLine($"[SCREEN CAPTURE] ✗ Failed to select object into DC");
                return null;
            }

            if (!BitBlt(hdcDest, 0, 0, width, height, hdcSrc, 0, 0, SRCCOPY))
            {
                Debug.WriteLine($"[SCREEN CAPTURE] ✗ BitBlt failed");
                return null;
            }

            // Конвертируем bitmap в byte[] - используем PNG вместо JPEG
            using (var image = System.Drawing.Image.FromHbitmap(hBitmap))
            using (var ms = new MemoryStream())
            {
                // Сохраняем как PNG вместо JPEG
                image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                byte[] result = ms.ToArray();
                Debug.WriteLine($"[SCREEN CAPTURE] ✓ Screen captured as PNG: {result.Length} bytes");
                return result;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SCREEN CAPTURE] ✗ Screen capture error: {ex.Message}");
            return null;
        }
        finally
        {
            if (hOld != IntPtr.Zero) SelectObject(hdcDest, hOld);
            if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
            if (hdcDest != IntPtr.Zero) DeleteDC(hdcDest);
            if (hdcSrc != IntPtr.Zero) ReleaseDC(GetDesktopWindow(), hdcSrc);
        }
    }
    private ImageCodecInfo GetEncoder(System.Drawing.Imaging.ImageFormat format)
    {
        return ImageCodecInfo.GetImageDecoders()
            .FirstOrDefault(codec => codec.FormatID == format.Guid);
    }
}
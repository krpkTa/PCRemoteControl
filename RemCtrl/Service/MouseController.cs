using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Drawing;

namespace RemCtrl.Service
{
    public static class MouseController
    {
        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        private static extern bool DrawIcon(IntPtr hDC, int x, int y, IntPtr hIcon);

        [DllImport("user32.dll")]
        private static extern IntPtr LoadCursor(IntPtr hInstance, uint lpCursorName);

        [DllImport("user32.dll")]
        private static extern bool SetSystemCursor(IntPtr hCursor, uint id);

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        // Константы
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_WHEEL = 0x0800;
        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;

        private const uint OCR_NORMAL = 32512;
        private const uint SPI_SETCURSORS = 0x0057;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        private static IntPtr _originalCursor = IntPtr.Zero;
        private static bool _cursorBackupCreated = false;

        // Метод 1: Использование относительного перемещения (чаще показывает курсор)
        public static void MoveCursorRelative(int deltaX, int deltaY)
        {
            try
            {
                mouse_event(MOUSEEVENTF_MOVE, (uint)deltaX, (uint)deltaY, 0, UIntPtr.Zero);
                Debug.WriteLine($"[MOUSE] Moved cursor relatively: Δ({deltaX}, {deltaY})");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error in relative move: {ex.Message}");
                // Fallback to absolute positioning
                MoveCursorAbsolute(deltaX, deltaY);
            }
        }

        // Метод 2: Абсолютное позиционирование с нормализацией
        public static void MoveCursorAbsolute(int x, int y)
        {
            try
            {
                // Нормализуем координаты для mouse_event с флагом ABSOLUTE
                int normalizedX = (x * 65536) / ScreenInfo.GetScreenWidth();
                int normalizedY = (y * 65536) / ScreenInfo.GetScreenHeight();

                mouse_event(MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_MOVE,
                          (uint)normalizedX, (uint)normalizedY, 0, UIntPtr.Zero);

                Debug.WriteLine($"[MOUSE] Moved cursor to: {x}, {y} (normalized: {normalizedX}, {normalizedY})");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error in absolute move: {ex.Message}");
                // Final fallback
                SetCursorPos(x, y);
            }
        }

        // Метод 3: Комбинированный подход (рекомендуется)
        public static void MoveCursor(int x, int y)
        {
            try
            {
                // Сначала пробуем абсолютное позиционирование
                if (!SetCursorPos(x, y))
                {
                    // Если не сработало, используем mouse_event
                    MoveCursorAbsolute(x, y);
                }

                // Принудительно обновляем курсор
                ForceCursorUpdate();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error in combined move: {ex.Message}");
            }
        }

        // Метод для принудительного обновления курсора
        private static void ForceCursorUpdate()
        {
            try
            {
                // Получаем текущую позицию курсора
                GetCursorPos(out POINT currentPos);

                // Немного двигаем курсор и возвращаем обратно
                SetCursorPos(currentPos.X + 1, currentPos.Y);
                SetCursorPos(currentPos.X, currentPos.Y);

                // Имитируем минимальное движение мыши
                mouse_event(MOUSEEVENTF_MOVE, 0, 0, 0, UIntPtr.Zero);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error forcing cursor update: {ex.Message}");
            }
        }

        // Метод для восстановления курсора
        public static void RestoreCursor()
        {
            try
            {
                if (_cursorBackupCreated && _originalCursor != IntPtr.Zero)
                {
                    SystemParametersInfo(SPI_SETCURSORS, 0, _originalCursor, SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
                    Debug.WriteLine("[MOUSE] Cursor restored");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error restoring cursor: {ex.Message}");
            }
        }

        // Остальные методы остаются без изменений
        public static void LeftClick()
        {
            try
            {
                mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                Debug.WriteLine($"[MOUSE] Left click executed");

                // Обновляем курсор после клика
                ForceCursorUpdate();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error executing left click: {ex.Message}");
            }
        }

        public static void RightClick()
        {
            try
            {
                mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, UIntPtr.Zero);
                mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, UIntPtr.Zero);
                Debug.WriteLine($"[MOUSE] Right click executed");

                // Обновляем курсор после клика
                ForceCursorUpdate();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error executing right click: {ex.Message}");
            }
        }

        public static void DoubleClick()
        {
            try
            {
                mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                System.Threading.Thread.Sleep(100);
                mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                Debug.WriteLine($"[MOUSE] Double click executed");

                // Обновляем курсор после клика
                ForceCursorUpdate();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error executing double click: {ex.Message}");
            }
        }

        public static void Scroll(int scrollAmount)
        {
            try
            {
                mouse_event(MOUSEEVENTF_WHEEL, 0, 0, (uint)scrollAmount, UIntPtr.Zero);
                Debug.WriteLine($"[MOUSE] Scrolled: {scrollAmount}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error scrolling: {ex.Message}");
            }
        }

        public static POINT GetCursorPosition()
        {
            GetCursorPos(out POINT point);
            return point;
        }
    }
}
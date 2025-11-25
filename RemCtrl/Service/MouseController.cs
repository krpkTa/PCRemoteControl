using System;
using System.Runtime.InteropServices;
using System.Diagnostics;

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

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_WHEEL = 0x0800;
        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;

        public static void MoveCursorRelative(int deltaX, int deltaY)
        {
            try
            {
                GetCursorPos(out POINT currentPos);

                int adjustedDeltaX = (int)(deltaX * 1.5);
                int adjustedDeltaY = (int)(deltaY * 1.5);

                adjustedDeltaX = Math.Clamp(adjustedDeltaX, -50, 50);
                adjustedDeltaY = Math.Clamp(adjustedDeltaY, -50, 50);

                int newX = currentPos.X + adjustedDeltaX;
                int newY = currentPos.Y + adjustedDeltaY;

                int screenWidth = ScreenInfo.GetScreenWidth();
                int screenHeight = ScreenInfo.GetScreenHeight();

                newX = Math.Clamp(newX, 0, screenWidth - 1);
                newY = Math.Clamp(newY, 0, screenHeight - 1);

                if (SetCursorPos(newX, newY))
                {
                    Debug.WriteLine($"[MOUSE] Moved from ({currentPos.X}, {currentPos.Y}) to ({newX}, {newY}) Δ({adjustedDeltaX}, {adjustedDeltaY})");
                }
                else
                {
                    mouse_event(MOUSEEVENTF_MOVE, (uint)adjustedDeltaX, (uint)adjustedDeltaY, 0, UIntPtr.Zero);
                    Debug.WriteLine($"[MOUSE] Moved relatively via mouse_event: Δ({adjustedDeltaX}, {adjustedDeltaY})");
                }

                ForceCursorUpdate();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error in relative move: {ex.Message}");
            }
        }

        public static void MoveCursorAbsolute(int x, int y)
        {
            try
            {
                int screenWidth = ScreenInfo.GetScreenWidth();
                int screenHeight = ScreenInfo.GetScreenHeight();

                x = Math.Clamp(x, 0, screenWidth - 1);
                y = Math.Clamp(y, 0, screenHeight - 1);

                if (SetCursorPos(x, y))
                {
                    Debug.WriteLine($"[MOUSE] Moved cursor to: {x}, {y}");
                }
                else
                {
                    int normalizedX = (x * 65536) / screenWidth;
                    int normalizedY = (y * 65536) / screenHeight;

                    mouse_event(MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_MOVE,
                              (uint)normalizedX, (uint)normalizedY, 0, UIntPtr.Zero);
                    Debug.WriteLine($"[MOUSE] Moved cursor via mouse_event: {x}, {y}");
                }

                ForceCursorUpdate();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error in absolute move: {ex.Message}");
            }
        }

        private static void ForceCursorUpdate()
        {
            try
            {
                mouse_event(MOUSEEVENTF_MOVE, 0, 0, 0, UIntPtr.Zero);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error forcing cursor update: {ex.Message}");
            }
        }

        public static POINT GetCurrentPosition()
        {
            GetCursorPos(out POINT point);
            return point;
        }

        public static void LeftClick()
        {
            try
            {
                mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                System.Threading.Thread.Sleep(50);
                mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                Debug.WriteLine($"[MOUSE] Left click executed");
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
                System.Threading.Thread.Sleep(50);
                mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, UIntPtr.Zero);
                Debug.WriteLine($"[MOUSE] Right click executed");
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
    }
}
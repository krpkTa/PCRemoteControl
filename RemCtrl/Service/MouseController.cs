using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace RemCtrl.Service
{
    public class MouseController
    {
        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, int dwExtraInfo);

        [DllImport ("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion U;
            public static int Size => Marshal.SizeOf(typeof(INPUT));
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)]
            public MOUSEINPUT mi;
        }
        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT 
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;

        private const uint INPUT_MOUSE = 0;
        private const uint MOUSEEVENTF_WHEEL = 0x0801;
        private const uint MOUSEEVENTF_HWHEEL = 0x01000;

        private static readonly object _lock = new object();

        public enum MouseButton
        {
            Left,
            Right,
            Middle,
        }

        public static void SetCursorPosition(int x, int y)
        {
            try
            {
                lock (_lock)
                {
                    SetCursorPos(x, y);
                    Debug.WriteLine($"[MOUSE] Cursor position set to: {x}, {y}");
                }
            }
            catch (Exception ex) 
            {
                Debug.WriteLine($"[MOUSE] Error setting cursor position: {ex.Message}");
            }
        }

        public static POINT GetCursorPosition()
        {
            GetCursorPos(out POINT point);
            return point;
        }

        public static void MouseClick(MouseButton button, int x, int y)
        {
            try
            {
                lock (_lock)
                {
                    SetCursorPos(x, y);

                    uint downFlag = 0;
                    uint upFlag = 0;

                    switch (button)
                    {
                        case MouseButton.Left:
                            downFlag = MOUSEEVENTF_LEFTDOWN;
                            upFlag = MOUSEEVENTF_LEFTUP;
                            break;
                        case MouseButton.Right:
                            downFlag = MOUSEEVENTF_RIGHTDOWN;
                            upFlag = MOUSEEVENTF_RIGHTUP;
                            break;
                        case MouseButton.Middle:
                            downFlag = MOUSEEVENTF_MIDDLEDOWN;
                            upFlag = MOUSEEVENTF_MIDDLEUP;
                            break;
                    }

                    mouse_event(downFlag, 0, 0, 0, 0);
                    Thread.Sleep(10);
                    mouse_event(upFlag, 0, 0, 0, 0);

                    Debug.WriteLine($"[MOUSE] {button} click at: {x}, {y}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error performing mouse click: {ex.Message}");
            }
        }

        public static void MouseDoubleClick(MouseButton button, int x, int y)
        {
            try
            {
                lock (_lock)
                {
                    SetCursorPos(x, y);

                    uint downFlag = 0;
                    uint upFlag = 0;

                    switch (button)
                    {
                        case MouseButton.Left:
                            downFlag = MOUSEEVENTF_LEFTDOWN;
                            upFlag = MOUSEEVENTF_LEFTUP;
                            break;
                        case MouseButton.Right:
                            downFlag = MOUSEEVENTF_RIGHTDOWN;
                            upFlag = MOUSEEVENTF_RIGHTUP;
                            break;
                        case MouseButton.Middle:
                            downFlag = MOUSEEVENTF_MIDDLEDOWN;
                            upFlag = MOUSEEVENTF_MIDDLEUP;
                            break;
                    }

                    // Первый клик
                    mouse_event(downFlag, 0, 0, 0, 0);
                    Thread.Sleep(10);
                    mouse_event(upFlag, 0, 0, 0, 0);

                    // Второй клик с небольшой задержкой
                    Thread.Sleep(100);
                    mouse_event(downFlag, 0, 0, 0, 0);
                    Thread.Sleep(10);
                    mouse_event(upFlag, 0, 0, 0, 0);

                    Debug.WriteLine($"[MOUSE] {button} double click at: {x}, {y}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error performing mouse double click: {ex.Message}");
            }
        }

        public static void MouseDown(MouseButton button, int x, int y)
        {
            try
            {
                lock (_lock)
                {
                    SetCursorPos(x, y);

                    uint downFlag = 0;
                    switch (button)
                    {
                        case MouseButton.Left:
                            downFlag = MOUSEEVENTF_LEFTDOWN;
                            break;
                        case MouseButton.Right:
                            downFlag = MOUSEEVENTF_RIGHTDOWN;
                            break;
                        case MouseButton.Middle:
                            downFlag = MOUSEEVENTF_MIDDLEDOWN;
                            break;
                    }

                    mouse_event(downFlag, 0, 0, 0, 0);
                    Debug.WriteLine($"[MOUSE] {button} down at: {x}, {y}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error performing mouse down: {ex.Message}");
            }
        }

        public static void MouseUp(MouseButton button, int x, int y)
        {
            try
            {
                lock (_lock)
                {
                    SetCursorPos(x, y);

                    uint upFlag = 0;
                    switch (button)
                    {
                        case MouseButton.Left:
                            upFlag = MOUSEEVENTF_LEFTUP;
                            break;
                        case MouseButton.Right:
                            upFlag = MOUSEEVENTF_RIGHTUP;
                            break;
                        case MouseButton.Middle:
                            upFlag = MOUSEEVENTF_MIDDLEUP;
                            break;
                    }

                    mouse_event(upFlag, 0, 0, 0, 0);
                    Debug.WriteLine($"[MOUSE] {button} up at: {x}, {y}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error performing mouse up: {ex.Message}");
            }
        }

        public static void MouseWheel(int delta, int x, int y)
        {
            try
            {
                lock (_lock)
                {
                    SetCursorPos(x, y);

                    var inputs = new INPUT[1];
                    inputs[0] = new INPUT
                    {
                        type = INPUT_MOUSE,
                        U = new InputUnion
                        {
                            mi = new MOUSEINPUT
                            {
                                dx = 0,
                                dy = 0,
                                mouseData = (uint)delta,
                                dwFlags = MOUSEEVENTF_WHEEL,
                                time = 0,
                                dwExtraInfo = IntPtr.Zero
                            }
                        }
                    };

                    SendInput(1, inputs, INPUT.Size);
                    Debug.WriteLine($"[MOUSE] Wheel scroll: {delta} at {x}, {y}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error performing mouse wheel: {ex.Message}");
            }
        }

        public static void MouseMoveRelative(int deltaX, int deltaY)
        {
            try
            {
                lock (_lock)
                {
                    mouse_event(MOUSEEVENTF_MOVE, (uint)deltaX, (uint)deltaY, 0, 0);
                    Debug.WriteLine($"[MOUSE] Relative move: {deltaX}, {deltaY}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] Error performing relative mouse move: {ex.Message}");
            }
        }
    }
}

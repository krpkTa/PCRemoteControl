using System;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace RemCtrl.Controllers
{
    public static class KeyboardController
    {
        // Virtual Key Codes
        public enum VirtualKeyCodes : ushort
        {
            VK_BACK = 0x08,
            VK_TAB = 0x09,
            VK_RETURN = 0x0D,
            VK_SHIFT = 0x10,
            VK_CONTROL = 0x11,
            VK_MENU = 0x12, // ALT key
            VK_PAUSE = 0x13,
            VK_CAPITAL = 0x14,
            VK_ESCAPE = 0x1B,
            VK_SPACE = 0x20,
            VK_PRIOR = 0x21, // PAGE UP
            VK_NEXT = 0x22,  // PAGE DOWN
            VK_END = 0x23,
            VK_HOME = 0x24,
            VK_LEFT = 0x25,
            VK_UP = 0x26,
            VK_RIGHT = 0x27,
            VK_DOWN = 0x28,
            VK_SELECT = 0x29,
            VK_PRINT = 0x2A,
            VK_EXECUTE = 0x2B,
            VK_SNAPSHOT = 0x2C, // PRINT SCREEN
            VK_INSERT = 0x2D,
            VK_DELETE = 0x2E,
            VK_HELP = 0x2F,
            VK_0 = 0x30,
            VK_1 = 0x31,
            VK_2 = 0x32,
            VK_3 = 0x33,
            VK_4 = 0x34,
            VK_5 = 0x35,
            VK_6 = 0x36,
            VK_7 = 0x37,
            VK_8 = 0x38,
            VK_9 = 0x39,
            VK_A = 0x41,
            VK_B = 0x42,
            VK_C = 0x43,
            VK_D = 0x44,
            VK_E = 0x45,
            VK_F = 0x46,
            VK_G = 0x47,
            VK_H = 0x48,
            VK_I = 0x49,
            VK_J = 0x4A,
            VK_K = 0x4B,
            VK_L = 0x4C,
            VK_M = 0x4D,
            VK_N = 0x4E,
            VK_O = 0x4F,
            VK_P = 0x50,
            VK_Q = 0x51,
            VK_R = 0x52,
            VK_S = 0x53,
            VK_T = 0x54,
            VK_U = 0x55,
            VK_V = 0x56,
            VK_W = 0x57,
            VK_X = 0x58,
            VK_Y = 0x59,
            VK_Z = 0x5A,
            VK_LWIN = 0x5B,
            VK_RWIN = 0x5C,
            VK_APPS = 0x5D, // Applications key
            VK_NUMPAD0 = 0x60,
            VK_NUMPAD1 = 0x61,
            VK_NUMPAD2 = 0x62,
            VK_NUMPAD3 = 0x63,
            VK_NUMPAD4 = 0x64,
            VK_NUMPAD5 = 0x65,
            VK_NUMPAD6 = 0x66,
            VK_NUMPAD7 = 0x67,
            VK_NUMPAD8 = 0x68,
            VK_NUMPAD9 = 0x69,
            VK_MULTIPLY = 0x6A,
            VK_ADD = 0x6B,
            VK_SEPARATOR = 0x6C,
            VK_SUBTRACT = 0x6D,
            VK_DECIMAL = 0x6E,
            VK_DIVIDE = 0x6F,
            VK_F1 = 0x70,
            VK_F2 = 0x71,
            VK_F3 = 0x72,
            VK_F4 = 0x73,
            VK_F5 = 0x74,
            VK_F6 = 0x75,
            VK_F7 = 0x76,
            VK_F8 = 0x77,
            VK_F9 = 0x78,
            VK_F10 = 0x79,
            VK_F11 = 0x7A,
            VK_F12 = 0x7B,
            VK_F13 = 0x7C,
            VK_F14 = 0x7D,
            VK_F15 = 0x7E,
            VK_F16 = 0x7F,
            VK_F17 = 0x80,
            VK_F18 = 0x81,
            VK_F19 = 0x82,
            VK_F20 = 0x83,
            VK_F21 = 0x84,
            VK_F22 = 0x85,
            VK_F23 = 0x86,
            VK_F24 = 0x87,
            VK_NUMLOCK = 0x90,
            VK_SCROLL = 0x91,
            // OEM Specific
            VK_OEM_1 = 0xBA,      // ';:' for US
            VK_OEM_PLUS = 0xBB,   // '+' any country
            VK_OEM_COMMA = 0xBC,  // ',' any country
            VK_OEM_MINUS = 0xBD,  // '-' any country
            VK_OEM_PERIOD = 0xBE, // '.' any country
            VK_OEM_2 = 0xBF,      // '/?' for US
            VK_OEM_3 = 0xC0,      // '`~' for US
            VK_OEM_4 = 0xDB,      // '[{' for US
            VK_OEM_5 = 0xDC,      // '\|' for US
            VK_OEM_6 = 0xDD,      // ']}' for US
            VK_OEM_7 = 0xDE,      // ''"' for US
        }

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        // Clipboard functions
        [DllImport("user32.dll")]
        private static extern bool OpenClipboard(IntPtr hWndNewOwner);

        [DllImport("user32.dll")]
        private static extern bool EmptyClipboard();

        [DllImport("user32.dll")]
        private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

        [DllImport("user32.dll")]
        private static extern bool CloseClipboard();

        [DllImport("kernel32.dll")]
        private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GlobalLock(IntPtr hMem);

        [DllImport("kernel32.dll")]
        private static extern bool GlobalUnlock(IntPtr hMem);

        [DllImport("kernel32.dll")]
        private static extern UIntPtr lstrcpy(IntPtr lpString1, string lpString2);

        private const uint KEYEVENTF_KEYDOWN = 0x0000;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;

        // Clipboard constants
        private const uint CF_TEXT = 1;
        private const uint GMEM_MOVEABLE = 0x0002;
        private const uint GMEM_ZEROINIT = 0x0040;

        public static void PressKey(VirtualKeyCodes keyCode)
        {
            byte key = (byte)keyCode;
            keybd_event(key, (byte)MapVirtualKey(key, 0), KEYEVENTF_KEYDOWN, UIntPtr.Zero);
            keybd_event(key, (byte)MapVirtualKey(key, 0), KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static void KeyDown(VirtualKeyCodes keyCode)
        {
            byte key = (byte)keyCode;
            keybd_event(key, (byte)MapVirtualKey(key, 0), KEYEVENTF_KEYDOWN, UIntPtr.Zero);
        }

        public static void KeyUp(VirtualKeyCodes keyCode)
        {
            byte key = (byte)keyCode;
            keybd_event(key, (byte)MapVirtualKey(key, 0), KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static void SendText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            try
            {
                // Используем посимвольную отправку через виртуальные коды
                // Это самый надежный способ контролировать регистр
                SendTextCharacterByCharacter(text);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Character-by-character method failed: {ex.Message}");

                // Fallback: используем буфер обмена
                try
                {
                    if (SetClipboardText(text))
                    {
                        // Simulate Ctrl+V to paste the text
                        KeyDown(VirtualKeyCodes.VK_CONTROL);
                        PressKey(VirtualKeyCodes.VK_V);
                        KeyUp(VirtualKeyCodes.VK_CONTROL);

                        // Small delay to ensure paste completes
                        System.Threading.Thread.Sleep(100);
                    }
                }
                catch (Exception clipEx)
                {
                    Debug.WriteLine($"Clipboard method also failed: {clipEx.Message}");
                }
            }
        }

        private static void SendTextCharacterByCharacter(string text)
        {
            foreach (char c in text)
            {
                try
                {
                    SendCharacter(c);
                    // Небольшая задержка между символами для стабильности
                    System.Threading.Thread.Sleep(10);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to send character '{c}': {ex.Message}");
                }
            }
        }

        private static void SendCharacter(char c)
        {
            // Для букв определяем, нужен ли Shift
            if (char.IsLetter(c))
            {
                bool isUpper = char.IsUpper(c);
                char baseChar = char.ToLower(c); // Базовый символ в нижнем регистре

                if (isUpper)
                {
                    KeyDown(VirtualKeyCodes.VK_SHIFT);
                }

                // Отправляем виртуальный код для базового символа (в нижнем регистре)
                VirtualKeyCodes keyCode = CharToVirtualKey(baseChar);
                PressKey(keyCode);

                if (isUpper)
                {
                    KeyUp(VirtualKeyCodes.VK_SHIFT);
                }
            }
            else
            {
                // Для не-буквенных символов используем старую логику
                bool needShift = CharRequiresShift(c);

                if (needShift)
                {
                    KeyDown(VirtualKeyCodes.VK_SHIFT);
                }

                VirtualKeyCodes keyCode = CharToVirtualKey(c);
                PressKey(keyCode);

                if (needShift)
                {
                    KeyUp(VirtualKeyCodes.VK_SHIFT);
                }
            }
        }

        private static bool CharRequiresShift(char c)
        {
            // Проверяем, требует ли символ нажатия Shift
            return c switch
            {
                '!' or '@' or '#' or '$' or '%' or '^' or '&' or '*' or '(' or ')' or '_' or '+'
                or '{' or '}' or '|' or ':' or '"' or '<' or '>' or '?' or '~' => true,
                _ => char.IsUpper(c) // Для букв Shift нужен только для заглавных
            };
        }

        private static VirtualKeyCodes CharToVirtualKey(char c)
        {
            // Буквы - теперь работаем с нижним регистром
            if (char.IsLetter(c))
            {
                char lowerChar = char.ToLower(c);
                return (VirtualKeyCodes)((int)VirtualKeyCodes.VK_A + (lowerChar - 'a'));
            }

            // Остальная логика без изменений
            if (char.IsDigit(c))
            {
                return (VirtualKeyCodes)((int)VirtualKeyCodes.VK_0 + (c - '0'));
            }

            return c switch
            {
                ' ' => VirtualKeyCodes.VK_SPACE,
                '.' => VirtualKeyCodes.VK_OEM_PERIOD,
                ',' => VirtualKeyCodes.VK_OEM_COMMA,
                ';' => VirtualKeyCodes.VK_OEM_1,
                '=' => VirtualKeyCodes.VK_OEM_PLUS,
                '-' => VirtualKeyCodes.VK_OEM_MINUS,
                '[' => VirtualKeyCodes.VK_OEM_4,
                ']' => VirtualKeyCodes.VK_OEM_6,
                '\\' => VirtualKeyCodes.VK_OEM_5,
                '/' => VirtualKeyCodes.VK_OEM_2,
                '`' => VirtualKeyCodes.VK_OEM_3,
                '\'' => VirtualKeyCodes.VK_OEM_7,
                '+' => VirtualKeyCodes.VK_OEM_PLUS,
                '<' => VirtualKeyCodes.VK_OEM_COMMA,
                '>' => VirtualKeyCodes.VK_OEM_PERIOD,
                ':' => VirtualKeyCodes.VK_OEM_1,
                '"' => VirtualKeyCodes.VK_OEM_7,
                '{' => VirtualKeyCodes.VK_OEM_4,
                '}' => VirtualKeyCodes.VK_OEM_6,
                '|' => VirtualKeyCodes.VK_OEM_5,
                '?' => VirtualKeyCodes.VK_OEM_2,
                '~' => VirtualKeyCodes.VK_OEM_3,
                '!' => VirtualKeyCodes.VK_1,
                '@' => VirtualKeyCodes.VK_2,
                '#' => VirtualKeyCodes.VK_3,
                '$' => VirtualKeyCodes.VK_4,
                '%' => VirtualKeyCodes.VK_5,
                '^' => VirtualKeyCodes.VK_6,
                '&' => VirtualKeyCodes.VK_7,
                '*' => VirtualKeyCodes.VK_8,
                '(' => VirtualKeyCodes.VK_9,
                ')' => VirtualKeyCodes.VK_0,
                '_' => VirtualKeyCodes.VK_OEM_MINUS,
                '\n' => VirtualKeyCodes.VK_RETURN,
                '\t' => VirtualKeyCodes.VK_TAB,
                '\b' => VirtualKeyCodes.VK_BACK,
                _ => VirtualKeyCodes.VK_SPACE
            };
        }

        private static bool SetClipboardText(string text)
        {
            try
            {
                if (!OpenClipboard(IntPtr.Zero))
                    return false;

                EmptyClipboard();

                IntPtr hGlobal = GlobalAlloc(GMEM_MOVEABLE | GMEM_ZEROINIT, (UIntPtr)((text.Length + 1) * 2));
                if (hGlobal == IntPtr.Zero)
                {
                    CloseClipboard();
                    return false;
                }

                IntPtr lpGlobal = GlobalLock(hGlobal);
                lstrcpy(lpGlobal, text);
                GlobalUnlock(hGlobal);

                SetClipboardData(CF_TEXT, hGlobal);
                CloseClipboard();

                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void SendShortcut(VirtualKeyCodes modifier, VirtualKeyCodes key)
        {
            KeyDown(modifier);
            PressKey(key);
            KeyUp(modifier);
        }

        // Common shortcuts
        public static void Copy() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_C);
        public static void Paste() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_V);
        public static void Cut() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_X);
        public static void SelectAll() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_A);
        public static void Save() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_S);
        public static void Undo() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_Z);
        public static void Redo() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_Y);
        public static void New() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_N);
        public static void Open() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_O);
        public static void Find() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_F);
        public static void Print() => SendShortcut(VirtualKeyCodes.VK_CONTROL, VirtualKeyCodes.VK_P);
    }
}
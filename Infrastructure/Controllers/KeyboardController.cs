using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text;

namespace RemCtrl.Controllers
{
    public static class KeyboardController
    {
        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [DllImport("user32.dll")]
        private static extern short VkKeyScan(char ch);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        private const int INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYDOWN = 0x0000;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion u;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)]
            public KEYBDINPUT ki;
            [FieldOffset(0)]
            public MOUSEINPUT mi;
            [FieldOffset(0)]
            public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }
        
        private static readonly Dictionary<string, byte> _keyCodes = new Dictionary<string, byte>
        {
            { "A", 0x41 }, { "B", 0x42 }, { "C", 0x43 }, { "D", 0x44 }, { "E", 0x45 }, { "F", 0x46 }, { "G", 0x47 },
            { "H", 0x48 }, { "I", 0x49 }, { "J", 0x4A }, { "K", 0x4B }, { "L", 0x4C }, { "M", 0x4D }, { "N", 0x4E },
            { "O", 0x4F }, { "P", 0x50 }, { "Q", 0x51 }, { "R", 0x52 }, { "S", 0x53 }, { "T", 0x54 }, { "U", 0x55 },
            { "V", 0x56 }, { "W", 0x57 }, { "X", 0x58 }, { "Y", 0x59 }, { "Z", 0x5A },
            
            { "0", 0x30 }, { "1", 0x31 }, { "2", 0x32 }, { "3", 0x33 }, { "4", 0x34 }, { "5", 0x35 }, { "6", 0x36 },
            { "7", 0x37 }, { "8", 0x38 }, { "9", 0x39 },
            
            { "F1", 0x70 }, { "F2", 0x71 }, { "F3", 0x72 }, { "F4", 0x73 }, { "F5", 0x74 }, { "F6", 0x75 },
            { "F7", 0x76 }, { "F8", 0x77 }, { "F9", 0x78 }, { "F10", 0x79 }, { "F11", 0x7A }, { "F12", 0x7B },
            
            { "ENTER", 0x0D }, { "ESCAPE", 0x1B }, { "SPACE", 0x20 }, { "TAB", 0x09 }, { "BACKSPACE", 0x08 },
            { "DELETE", 0x2E }, { "INSERT", 0x2D }, { "HOME", 0x24 }, { "END", 0x23 }, { "PAGEUP", 0x21 }, { "PAGEDOWN", 0x22 },
            { "LEFT", 0x25 }, { "UP", 0x26 }, { "RIGHT", 0x27 }, { "DOWN", 0x28 },
            
            { "SHIFT", 0x10 }, { "CONTROL", 0x11 }, { "ALT", 0x12 },
            { "LSHIFT", 0xA0 }, { "RSHIFT", 0xA1 }, { "LCONTROL", 0xA2 }, { "RCONTROL", 0xA3 }, { "LALT", 0xA4 }, { "RALT", 0xA5 },
            { "LWIN", 0x5B }, { "RWIN", 0x5C }, { "APPS", 0x5D },
            
            { "CAPSLOCK", 0x14 }, { "NUMLOCK", 0x90 }, { "SCROLLLOCK", 0x91 },
            { "PRINTSCREEN", 0x2C }, { "PAUSE", 0x13 },
            { "ADD", 0x6B }, { "SUBTRACT", 0x6D }, { "MULTIPLY", 0x6A }, { "DIVIDE", 0x6F },
            { "DECIMAL", 0x6E },
            
            { "NUMPAD0", 0x60 }, { "NUMPAD1", 0x61 }, { "NUMPAD2", 0x62 }, { "NUMPAD3", 0x63 },
            { "NUMPAD4", 0x64 }, { "NUMPAD5", 0x65 }, { "NUMPAD6", 0x66 }, { "NUMPAD7", 0x67 },
            { "NUMPAD8", 0x68 }, { "NUMPAD9", 0x69 },
            
            { "COMMA", 0xBC }, { "PERIOD", 0xBE }, { "SLASH", 0xBF }, { "SEMICOLON", 0xBA },
            { "QUOTE", 0xDE }, { "LBRACKET", 0xDB }, { "RBRACKET", 0xDD }, { "BACKSLASH", 0xDC },
            { "MINUS", 0xBD }, { "EQUALS", 0xBB }, { "GRAVE", 0xC0 }
        };

        public static void PressKey(string key)
        {
            if (_keyCodes.TryGetValue(key.ToUpper(), out byte keyCode))
            {
                keybd_event(keyCode, 0, KEYEVENTF_KEYDOWN, UIntPtr.Zero);
                keybd_event(keyCode, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
        }

        public static void KeyDown(string key)
        {
            if (_keyCodes.TryGetValue(key.ToUpper(), out byte keyCode))
            {
                keybd_event(keyCode, 0, KEYEVENTF_KEYDOWN, UIntPtr.Zero);
            }
        }

        public static void KeyUp(string key)
        {
            if (_keyCodes.TryGetValue(key.ToUpper(), out byte keyCode))
            {
                keybd_event(keyCode, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
        }

        public static void PressKeyCombination(params string[] keys)
        {
            foreach (var key in keys)
            {
                KeyDown(key);
            }
            
            foreach (var key in keys.Reverse())
            {
                KeyUp(key);
            }
        }

        public static void TypeText(string text)
        {
            foreach (char c in text)
            {
                if (c == '\n' || c == '\r')
                {
                    PressKey("ENTER");
                }
                else if (c == '\t')
                {
                    PressKey("TAB");
                }
                else if (c == '\b')
                {
                    PressKey("BACKSPACE");
                }
                else if (c == ' ')
                {
                    PressKey("SPACE");
                }
                else
                {
                    short vkKeyScanResult = VkKeyScan(c);
                    if (vkKeyScanResult != -1)
                    {
                        byte virtualKeyCode = (byte)(vkKeyScanResult & 0xFF);
                        byte shiftState = (byte)((vkKeyScanResult >> 8) & 0xFF);

                        if ((shiftState & 1) != 0)
                        {
                            KeyDown("SHIFT");
                        }

                        keybd_event(virtualKeyCode, 0, KEYEVENTF_KEYDOWN, UIntPtr.Zero);
                        keybd_event(virtualKeyCode, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);

                        if ((shiftState & 1) != 0)
                        {
                            KeyUp("SHIFT");
                        }
                    }
                    else
                    {
                        TypeCharacterAlt(c);
                    }
                }
            }
        }

        private static void TypeCharacterAlt(char character)
        {
            INPUT[] inputs = new INPUT[2];

            inputs[0] = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = 0,
                        wScan = character,
                        dwFlags = KEYEVENTF_UNICODE,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            inputs[1] = new INPUT
            {
                type = INPUT_KEYBOARD,
                u = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = 0,
                        wScan = character,
                        dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            };

            SendInput(2, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static bool IsKeyPressed(string key)
        {
            if (_keyCodes.TryGetValue(key.ToUpper(), out byte keyCode))
            {
                var state = GetAsyncKeyState(keyCode);
                return (state & 0x8000) != 0;
            }
            return false;
        }

        public static void TypeTextAlt(string text)
        {
            INPUT[] inputs = new INPUT[text.Length * 2];

            for (int i = 0; i < text.Length; i++)
            {
                inputs[i * 2] = new INPUT
                {
                    type = INPUT_KEYBOARD,
                    u = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wVk = 0,
                            wScan = text[i],
                            dwFlags = KEYEVENTF_UNICODE,
                            time = 0,
                            dwExtraInfo = IntPtr.Zero
                        }
                    }
                };

                inputs[i * 2 + 1] = new INPUT
                {
                    type = INPUT_KEYBOARD,
                    u = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wVk = 0,
                            wScan = text[i],
                            dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP,
                            time = 0,
                            dwExtraInfo = IntPtr.Zero
                        }
                    }
                };
            }

            SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void TypeCharacterWithModifiers(char character)
        {
            bool needShift = char.IsUpper(character) || IsShiftCharacter(character);

            if (needShift)
            {
                KeyDown("SHIFT");
            }

            short vkKeyScanResult = VkKeyScan(char.ToLower(character));
            if (vkKeyScanResult != -1)
            {
                byte virtualKeyCode = (byte)(vkKeyScanResult & 0xFF);

                keybd_event(virtualKeyCode, 0, KEYEVENTF_KEYDOWN, UIntPtr.Zero);
                keybd_event(virtualKeyCode, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }

            if (needShift)
            {
                KeyUp("SHIFT");
            }
        }

        private static bool IsShiftCharacter(char c)
        {
            string shiftCharacters = "~!@#$%^&*()_+{}|:\"<>?";
            return shiftCharacters.Contains(c);
        }

        public static void TypeTextWithCase(string text)
        {
            foreach (char c in text)
            {
                if (c == '\n' || c == '\r')
                {
                    PressKey("ENTER");
                }
                else if (c == '\t')
                {
                    PressKey("TAB");
                }
                else if (c == '\b')
                {
                    PressKey("BACKSPACE");
                }
                else if (c == ' ')
                {
                    PressKey("SPACE");
                }
                else
                {
                    TypeCharacterWithModifiers(c);
                }

                Thread.Sleep(5);
            }
        }
        public static void Copy()
        {
            PressKeyCombination("CONTROL", "C");
        }

        public static void Paste()
        {
            PressKeyCombination("CONTROL", "V");
        }

        public static void Cut()
        {
            PressKeyCombination("CONTROL", "X");
        }

        public static void SelectAll()
        {
            PressKeyCombination("CONTROL", "A");
        }

        public static void Undo()
        {
            PressKeyCombination("CONTROL", "Z");
        }

        public static void Redo()
        {
            PressKeyCombination("CONTROL", "Y");
        }

        public static void Save()
        {
            PressKeyCombination("CONTROL", "S");
        }

        public static void Open()
        {
            PressKeyCombination("CONTROL", "O");
        }

        public static void Print()
        {
            PressKeyCombination("CONTROL", "P");
        }

        public static void CloseWindow()
        {
            PressKeyCombination("ALT", "F4");
        }

        public static void SwitchApplication()
        {
            PressKeyCombination("ALT", "TAB");
        }

        public static void ShowDesktop()
        {
            PressKeyCombination("LWIN", "D");
        }

        public static void OpenRunDialog()
        {
            PressKeyCombination("LWIN", "R");
        }

        public static void LockComputer()
        {
            PressKeyCombination("LWIN", "L");
        }
    }
}
using RemCtrl.Service;
using System.Diagnostics;

namespace RemCtrl.Pages
{
    public partial class VirtualKeysPage : ContentPage
    {
        private bool _isShiftPressed = false;
        private bool _isCapsLock = false;
        private bool _isCtrlPressed = false;
        private bool _isAltPressed = false;
        private bool _isWinPressed = false;

        // Цвета для подсветки
        private readonly Color _activeColor = Color.FromArgb("#0EA5E9"); // AccentCyan
        private readonly Color _inactiveColor = Color.FromArgb("#8B5CF6"); // SecondaryPurple

        public VirtualKeysPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            if (!Client.IsConnected)
            {
                DisplayAlert("Disconnected", "Not connected to PC", "OK");
            }

            // Инициализируем подсветку кнопок
            UpdateModifierAppearance();
        }

        private async void OnKeyPressed(object sender, EventArgs e)
        {
            if (!Client.IsConnected)
            {
                await DisplayAlert("Error", "Not connected to PC", "OK");
                return;
            }

            var button = sender as Button;
            if (button == null) return;

            string key = button.Text;
            await SendKeyCommand(key);
        }

        private async void OnQuickActionClicked(object sender, EventArgs e)
        {
            if (!Client.IsConnected)
            {
                await DisplayAlert("Error", "Not connected to PC", "OK");
                return;
            }

            var button = sender as Button;
            if (button == null) return;

            string action = button.Text;
            //await ExecuteQuickAction(action);
        }

        //private async Task ExecuteQuickAction(string action)
        //{
        //    try
        //    {
        //        switch (action)
        //        {
        //            case "Ctrl+C":
        //                // Временно подсвечиваем Ctrl
        //                _isCtrlPressed = true;
        //                UpdateModifierAppearance();
        //                KeyboardController.Copy();
        //                await Task.Delay(300);
        //                _isCtrlPressed = false;
        //                UpdateModifierAppearance();
        //                break;
        //            case "Ctrl+V":
        //                _isCtrlPressed = true;
        //                UpdateModifierAppearance();
        //                KeyboardController.Paste();
        //                await Task.Delay(300);
        //                _isCtrlPressed = false;
        //                UpdateModifierAppearance();
        //                break;
        //            case "Ctrl+Z":
        //                _isCtrlPressed = true;
        //                UpdateModifierAppearance();
        //                KeyboardController.Undo();
        //                await Task.Delay(300);
        //                _isCtrlPressed = false;
        //                UpdateModifierAppearance();
        //                break;
        //            case "Alt+F4":
        //                _isAltPressed = true;
        //                UpdateModifierAppearance();
        //                await Client.SendCommand("KEYBOARD_ALT_DOWN");
        //                await Client.SendCommand("KEYBOARD_F4");
        //                await Client.SendCommand("KEYBOARD_ALT_UP");
        //                await Task.Delay(300);
        //                _isAltPressed = false;
        //                UpdateModifierAppearance();
        //                break;
        //        }

        //        await DisplayAlert("Success", $"Action {action} executed", "OK");
        //    }
        //    catch (Exception ex)
        //    {
        //        await DisplayAlert("Error", $"Failed to execute action: {ex.Message}", "OK");
        //    }
        //}

        private async Task SendKeyCommand(string key)
        {
            try
            {
                string command = MapKeyToCommand(key);
                if (!string.IsNullOrEmpty(command))
                {
                    await Client.SendCommand(command);
                    UpdateModifierStates(command);

                    // Обновляем текстовое поле для визуальной обратной связи
                    UpdateTextInput(key, command);

                    // Обновляем внешний вид кнопок модификаторов
                    UpdateModifierAppearance();
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to send key: {ex.Message}", "OK");
            }
        }

        private void UpdateTextInput(string key, string command)
        {
            try
            {
                if (command.StartsWith("KEYBOARD_TEXT:"))
                {
                    string text = command.Substring("KEYBOARD_TEXT:".Length);
                    textInput.Text += GetActualCharacter(text);
                }
                else if (command == "KEYBOARD_BACKSPACE" && textInput.Text.Length > 0)
                {
                    textInput.Text = textInput.Text[..^1];
                }
                else if (command == "KEYBOARD_SPACE")
                {
                    textInput.Text += " ";
                }
                else if (command == "KEYBOARD_ENTER")
                {
                    textInput.Text += "\n";
                }
                else if (command == "KEYBOARD_TAB")
                {
                    textInput.Text += "\t";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error updating text input: {ex.Message}");
            }
        }

        private string GetActualCharacter(string key)
        {
            if (key.Length != 1) return key;

            // Учитываем состояние Shift и CapsLock для правильного регистра
            bool shouldUpperCase = _isCapsLock ^ _isShiftPressed; // XOR: CapsLock и Shift отменяют друг друга

            if (char.IsLetter(key[0]))
            {
                return shouldUpperCase ? key.ToUpper() : key.ToLower();
            }

            // Обработка символов с Shift
            if (_isShiftPressed)
            {
                return key switch
                {
                    "1" => "!",
                    "2" => "@",
                    "3" => "#",
                    "4" => "$",
                    "5" => "%",
                    "6" => "^",
                    "7" => "&",
                    "8" => "*",
                    "9" => "(",
                    "0" => ")",
                    "-" => "_",
                    "=" => "+",
                    "[" => "{",
                    "]" => "}",
                    "\\" => "|",
                    ";" => ":",
                    "'" => "\"",
                    "," => "<",
                    "." => ">",
                    "/" => "?",
                    "`" => "~",
                    _ => key
                };
            }

            return key;
        }

        private string MapKeyToCommand(string key)
        {
            string cleanKey = key.Trim();

            return cleanKey.ToUpper() switch
            {
                // Function keys
                "ESC" => "KEYBOARD_ESCAPE",
                "F1" => "KEYBOARD_F1",
                "F2" => "KEYBOARD_F2",
                "F3" => "KEYBOARD_F3",
                "F4" => "KEYBOARD_F4",
                "F5" => "KEYBOARD_F5",
                "F6" => "KEYBOARD_F6",
                "F7" => "KEYBOARD_F7",
                "F8" => "KEYBOARD_F8",
                "F9" => "KEYBOARD_F9",
                "F10" => "KEYBOARD_F10",
                "F11" => "KEYBOARD_F11",
                "F12" => "KEYBOARD_F12",

                // Special keys
                "TAB" => "KEYBOARD_TAB",
                "CAPS" => "KEYBOARD_CAPSLOCK",
                "SHIFT" => _isShiftPressed ? "KEYBOARD_SHIFT_UP" : "KEYBOARD_SHIFT_DOWN",
                "CTRL" => _isCtrlPressed ? "KEYBOARD_CTRL_UP" : "KEYBOARD_CTRL_DOWN",
                "WIN" => _isWinPressed ? "KEYBOARD_WIN_UP" : "KEYBOARD_WIN_DOWN",
                "ALT" => _isAltPressed ? "KEYBOARD_ALT_UP" : "KEYBOARD_ALT_DOWN",
                "MENU" => "KEYBOARD_MENU",
                "ENTER" => "KEYBOARD_ENTER",
                "SPACE" => "KEYBOARD_SPACE",
                "⌫" => "KEYBOARD_BACKSPACE",
                "DELETE" or "DEL" => "KEYBOARD_DELETE",
                "INSERT" or "INS" => "KEYBOARD_INSERT",
                "HOME" => "KEYBOARD_HOME",
                "END" => "KEYBOARD_END",
                "PGUP" => "KEYBOARD_PAGEUP",
                "PGDN" => "KEYBOARD_PAGEDOWN",
                "PRINT" => "KEYBOARD_PRINTSCREEN",
                "SCROLL" => "KEYBOARD_SCROLLLOCK",
                "PAUSE" => "KEYBOARD_PAUSE",
                "NUM" => "KEYBOARD_NUMLOCK",

                // Arrow keys
                "↑" => "KEYBOARD_UP",
                "↓" => "KEYBOARD_DOWN",
                "←" => "KEYBOARD_LEFT",
                "→" => "KEYBOARD_RIGHT",

                // Character keys - отправляем исходный символ, а регистр обрабатывается на сервере
                _ when cleanKey.Length == 1 => $"KEYBOARD_TEXT:{cleanKey}",

                _ => null
            };
        }

        private async void OnSendTextClicked(object sender, EventArgs e)
        {
            if (!Client.IsConnected)
            {
                await DisplayAlert("Error", "Not connected to PC", "OK");
                return;
            }

            if (!string.IsNullOrWhiteSpace(textInput.Text))
            {
                await Client.SendCommand($"KEYBOARD_TEXT:{textInput.Text}");
                await DisplayAlert("Success", "Text sent to PC", "OK");
                textInput.Text = string.Empty;
            }
            else
            {
                await DisplayAlert("Warning", "Please enter some text first", "OK");
            }
        }

        private void OnClearTextClicked(object sender, EventArgs e)
        {
            textInput.Text = string.Empty;
        }

        private void UpdateModifierStates(string command)
        {
            switch (command)
            {
                case "KEYBOARD_SHIFT_DOWN":
                    _isShiftPressed = true;
                    break;
                case "KEYBOARD_SHIFT_UP":
                    _isShiftPressed = false;
                    break;
                case "KEYBOARD_CTRL_DOWN":
                    _isCtrlPressed = true;
                    break;
                case "KEYBOARD_CTRL_UP":
                    _isCtrlPressed = false;
                    break;
                case "KEYBOARD_ALT_DOWN":
                    _isAltPressed = true;
                    break;
                case "KEYBOARD_ALT_UP":
                    _isAltPressed = false;
                    break;
                case "KEYBOARD_WIN_DOWN":
                    _isWinPressed = true;
                    break;
                case "KEYBOARD_WIN_UP":
                    _isWinPressed = false;
                    break;
                case "KEYBOARD_CAPSLOCK":
                    _isCapsLock = !_isCapsLock;
                    // Визуальная обратная связь для CapsLock
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        DisplayAlert("CapsLock", _isCapsLock ? "CapsLock is ON" : "CapsLock is OFF", "OK");
                    });
                    break;
            }
        }

        // Метод для обновления внешнего вида кнопок модификаторов
        private void UpdateModifierAppearance()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    // Обновляем кнопки Shift
                    if (btnShiftLeft != null)
                        btnShiftLeft.BackgroundColor = _isShiftPressed ? _activeColor : _inactiveColor;
                    if (btnShiftRight != null)
                        btnShiftRight.BackgroundColor = _isShiftPressed ? _activeColor : _inactiveColor;

                    // Обновляем кнопки Ctrl
                    if (btnCtrlLeft != null)
                        btnCtrlLeft.BackgroundColor = _isCtrlPressed ? _activeColor : _inactiveColor;
                    if (btnCtrlRight != null)
                        btnCtrlRight.BackgroundColor = _isCtrlPressed ? _activeColor : _inactiveColor;

                    // Обновляем кнопки Alt
                    if (btnAltLeft != null)
                        btnAltLeft.BackgroundColor = _isAltPressed ? _activeColor : _inactiveColor;
                    if (btnAltRight != null)
                        btnAltRight.BackgroundColor = _isAltPressed ? _activeColor : _inactiveColor;

                    // Обновляем кнопки Win
                    if (btnWinLeft != null)
                        btnWinLeft.BackgroundColor = _isWinPressed ? _activeColor : _inactiveColor;
                    if (btnWinRight != null)
                        btnWinRight.BackgroundColor = _isWinPressed ? _activeColor : _inactiveColor;

                    // Обновляем кнопку CapsLock
                    if (btnCaps != null)
                        btnCaps.BackgroundColor = _isCapsLock ? _activeColor : _inactiveColor;

                    // Обновляем текст кнопки CapsLock для индикации состояния
                    if (btnCaps != null)
                        btnCaps.Text = _isCapsLock ? "CAPS ON" : "Caps";
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error updating modifier appearance: {ex.Message}");
                }
            });
        }

        // Добавляем кнопку Fn в XAML и обрабатываем здесь
        private async void OnFnPressed(object sender, EventArgs e)
        {
            // Fn обычно используется в комбинации с другими клавишами
            // В этой реализации Fn будет временно менять функциональность F-клавиш
            await DisplayAlert("Fn Key", "Fn key pressed. Use with F-keys for special functions.", "OK");
        }
    }
}
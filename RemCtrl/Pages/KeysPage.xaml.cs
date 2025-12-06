using RemCtrl.Service;

namespace RemCtrl.Pages;

public partial class KeysPage : ContentPage
{
    private bool _shiftPressed = false;
    private bool _ctrlPressed = false;
    private bool _altPressed = false;
    private bool _capsLock = false;

    // Для отображения текущего состояния Caps Lock (должен синхронизироваться с сервером)
    private bool _serverCapsState = false;

    public KeysPage()
    {
        InitializeComponent();
        UpdateModifierButtons();
    }

    // Основной обработчик для буквенных и цифровых клавиш
    private async void OnKeyButtonClicked(object sender, EventArgs e)
    {
        if (sender is Button button)
        {
            string key = button.CommandParameter as string;
            if (!string.IsNullOrEmpty(key))
            {
                await SendCharacterWithModifiers(key);
            }
        }
    }

    // Метод для отправки символа с учетом модификаторов
    private async Task SendCharacterWithModifiers(string key)
    {
        // Для буквенных клавиш
        if (key.Length == 1 && char.IsLetter(key[0]))
        {
            await HandleLetterKey(key);
        }
        // Для цифровых клавиш
        else if (key.Length == 1 && char.IsDigit(key[0]))
        {
            await HandleDigitKey(key);
        }
        else
        {
            // Для других клавиш
            await Client.SendKeyPress(key);
        }
    }

    // Обработка буквенных клавиш
    private async Task HandleLetterKey(string key)
    {
        char character = key[0];

        // Правильная логика Caps Lock и Shift:
        // - Если Caps Lock выключен: Shift делает заглавную, без Shift - строчную
        // - Если Caps Lock включен: Shift делает строчную, без Shift - заглавную

        bool sendUppercase;

        if (_capsLock)
        {
            // Caps Lock включен: инвертируем действие Shift
            sendUppercase = !_shiftPressed; // без Shift = заглавная, с Shift = строчная
        }
        else
        {
            // Caps Lock выключен: обычная логика
            sendUppercase = _shiftPressed; // с Shift = заглавная, без Shift = строчная
        }

        // Получаем нужный символ
        character = sendUppercase ? char.ToUpper(character) : char.ToLower(character);

        // Отправляем на сервер
        await SendCharacterToServer(character);

        // Если Shift был временным (не режим удержания), сбрасываем его
        ResetTemporaryShift();
    }

    // Обработка цифровых клавиш
    private async Task HandleDigitKey(string key)
    {
        // Для цифр Shift обычно вводит символы (! @ # $ % и т.д.)
        // Но это зависит от раскладки. Пока просто отправляем цифру

        // Если Shift нажат, попробуем отправить соответствующий символ
        if (_shiftPressed)
        {
            // Маппинг цифр на символы при Shift (английская раскладка)
            var shiftMap = new Dictionary<string, string>
            {
                { "1", "!" }, { "2", "@" }, { "3", "#" }, { "4", "$" },
                { "5", "%" }, { "6", "^" }, { "7", "&" }, { "8", "*" },
                { "9", "(" }, { "0", ")" }
            };

            if (shiftMap.TryGetValue(key, out string symbol))
            {
                // Отправляем комбинацию Shift + цифра
                await Client.SendKeyCombination($"SHIFT+{key}");
            }
            else
            {
                await Client.SendKeyPress(key);
            }

            ResetTemporaryShift();
        }
        else
        {
            await Client.SendKeyPress(key);
        }
    }

    // Отправка символа на сервер (с учетом регистра)
    private async Task SendCharacterToServer(char character)
    {
        // Для заглавных букв отправляем Shift + буква
        if (char.IsUpper(character))
        {
            string letter = character.ToString().ToUpper();
            await Client.SendKeyCombination($"SHIFT+{letter}");
        }
        else
        {
            // Для строчных букв отправляем просто букву
            // (сервер должен обработать Caps Lock сам)
            string letter = character.ToString().ToUpper();
            await Client.SendKeyPress(letter);
        }
    }

    // Сброс временного Shift
    private void ResetTemporaryShift()
    {
        // Сбрасываем Shift только если он не в режиме удержания
        // В текущей реализации мы сбрасываем всегда после нажатия
        _shiftPressed = false;
        UpdateShiftButton();
    }

    // Альтернативный подход: использовать прямой ввод текста
    private async Task SendCharacterAsText(char character)
    {
        // Просто отправляем символ как текст
        await Client.SendText(character.ToString());
    }

    // Обработчики для текстового поля
    private async void OnTextEntryCompleted(object sender, EventArgs e)
    {
        await SendTextToServer();
    }

    private async void OnSendTextClicked(object sender, EventArgs e)
    {
        await SendTextToServer();
    }

    private async Task SendTextToServer()
    {
        if (!string.IsNullOrWhiteSpace(InputEntry.Text))
        {
            await Client.SendText(InputEntry.Text);
            await DisplayAlert("Успех", "Текст отправлен на компьютер", "OK");
            InputEntry.Text = string.Empty;
        }
        else
        {
            await DisplayAlert("Ошибка", "Введите текст для отправки", "OK");
        }
    }

    private void OnClearTextClicked(object sender, EventArgs e)
    {
        InputEntry.Text = string.Empty;
    }

    // Обработчики специальных клавиш
    private async void OnBackspaceClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("BACKSPACE");
    }

    private async void OnEnterClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("ENTER");
    }

    private async void OnEscapeClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("ESCAPE");
    }

    private async void OnTabClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("TAB");
    }

    private async void OnSpaceClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("SPACE");
    }

    private async void OnWindowsClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("LWIN");
    }

    private async void OnAltTabClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("ALT+TAB");
    }

    private async void OnCtrlAltDeleteClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Подтверждение",
            "Отправить Ctrl+Alt+Delete на удаленный компьютер?", "Да", "Нет");

        if (confirm)
        {
            await Client.SendKeyCombination("CONTROL+ALT+DELETE");
        }
    }

    // Обработчики стрелок
    private async void OnArrowUpClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("UP");
    }

    private async void OnArrowDownClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("DOWN");
    }

    private async void OnArrowLeftClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("LEFT");
    }

    private async void OnArrowRightClicked(object sender, EventArgs e)
    {
        await Client.SendKeyPress("RIGHT");
    }

    // Обработчики модификаторов
    private void OnShiftClicked(object sender, EventArgs e)
    {
        _shiftPressed = !_shiftPressed;
        UpdateShiftButton();
    }

    private void OnCtrlClicked(object sender, EventArgs e)
    {
        _ctrlPressed = !_ctrlPressed;
        UpdateCtrlButton();
    }

    private void OnAltClicked(object sender, EventArgs e)
    {
        _altPressed = !_altPressed;
        UpdateAltButton();
    }

    // Обработчик Caps Lock (нужно добавить кнопку в XAML)
    private async void OnCapsClicked(object sender, EventArgs e)
    {
        _capsLock = !_capsLock;
        UpdateCapsButton();

        // Отправляем команду Caps Lock на сервер
        await Client.SendKeyPress("CAPSLOCK");
    }

    private void UpdateShiftButton()
    {
        ShiftButton.BackgroundColor = _shiftPressed ? Color.FromArgb("#4CAF50") : Color.FromArgb("#2196F3");
        ShiftButton.TextColor = Colors.White;
    }

    private void UpdateCtrlButton()
    {
        CtrlButton.BackgroundColor = _ctrlPressed ? Color.FromArgb("#4CAF50") : Color.FromArgb("#FF9800");
        CtrlButton.TextColor = Colors.White;
    }

    private void UpdateAltButton()
    {
        AltButton.BackgroundColor = _altPressed ? Color.FromArgb("#4CAF50") : Color.FromArgb("#9C27B0");
        AltButton.TextColor = Colors.White;
    }

    private void UpdateCapsButton()
    {
        // Найти кнопку Caps в XAML (добавьте x:Name="CapsButton")
        if (CapsButton != null)
        {
            CapsButton.BackgroundColor = _capsLock ? Color.FromArgb("#4CAF50") : Color.FromArgb("#2196F3");
            CapsButton.TextColor = Colors.White;
        }
    }

    private void UpdateModifierButtons()
    {
        UpdateShiftButton();
        UpdateCtrlButton();
        UpdateAltButton();
        UpdateCapsButton();
    }

    // Обработчики быстрых комбинаций
    private async void OnCtrlCClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("CONTROL+C");
    }

    private async void OnCtrlVClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("CONTROL+V");
    }

    private async void OnCtrlXClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("CONTROL+X");
    }

    private async void OnCtrlZClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("CONTROL+Z");
    }

    private async void OnCtrlAClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("CONTROL+A");
    }

    private async void OnCtrlSClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("CONTROL+S");
    }

    private async void OnAltF4Clicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Подтверждение",
            "Отправить Alt+F4 на удаленный компьютер?", "Да", "Нет");

        if (confirm)
        {
            await Client.SendKeyCombination("ALT+F4");
        }
    }

    private async void OnWinDClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("LWIN+D");
    }

    private async void OnWinRClicked(object sender, EventArgs e)
    {
        await Client.SendKeyCombination("LWIN+R");
    }

    // Сброс всех модификаторов при уходе со страницы
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        ResetModifiers();
    }

    private void ResetModifiers()
    {
        _shiftPressed = false;
        _ctrlPressed = false;
        _altPressed = false;
        UpdateModifierButtons();
    }

    private async void CursorModeButton_Clicked(object sender, EventArgs e)
    {
        var cursorModePage = new CursorModePage();
        await Navigation.PushAsync(cursorModePage);

    }
}
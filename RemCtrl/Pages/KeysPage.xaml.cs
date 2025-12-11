using RemCtrl.Service;

namespace RemCtrl.Pages;

public partial class KeysPage : ContentPage
{
    private bool _shiftPressed = false;
    private bool _ctrlPressed = false;
    private bool _altPressed = false;
    private bool _capsLock = false;

    public KeysPage()
    {
        InitializeComponent();
        UpdateModifierButtons();
    }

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

    private async Task SendCharacterWithModifiers(string key)
    {
        if (key.Length == 1 && char.IsLetter(key[0]))
        {
            await HandleLetterKey(key);
        }
        
        else if (key.Length == 1 && char.IsDigit(key[0]))
        {
            await HandleDigitKey(key);
        }
        else
        {
            await Client.SendKeyPress(key);
        }
    }

    private async Task HandleLetterKey(string key)
    {
        char character = key[0];

        bool sendUppercase;

        if (_capsLock)
        {
            sendUppercase = !_shiftPressed;
        }
        else
        {
            sendUppercase = _shiftPressed;
        }

        character = sendUppercase ? char.ToUpper(character) : char.ToLower(character);

        await SendCharacterToServer(character);

        ResetTemporaryShift();
    }

    private async Task HandleDigitKey(string key)
    {
        if (_shiftPressed)
        {
            var shiftMap = new Dictionary<string, string>
            {
                { "1", "!" }, { "2", "@" }, { "3", "#" }, { "4", "$" },
                { "5", "%" }, { "6", "^" }, { "7", "&" }, { "8", "*" },
                { "9", "(" }, { "0", ")" }
            };

            if (shiftMap.TryGetValue(key, out string symbol))
            {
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

    private async Task SendCharacterToServer(char character)
    {
        if (char.IsUpper(character))
        {
            string letter = character.ToString().ToUpper();
            await Client.SendKeyCombination($"SHIFT+{letter}");
        }
        else
        {
            string letter = character.ToString().ToUpper();
            await Client.SendKeyPress(letter);
        }
    }

    private void ResetTemporaryShift()
    {
        _shiftPressed = false;
        UpdateShiftButton();
    }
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

    private async void OnCapsClicked(object sender, EventArgs e)
    {
        _capsLock = !_capsLock;
        UpdateCapsButton();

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
            CapsButton.BackgroundColor = _capsLock ? Color.FromArgb("#4CAF50") : Color.FromArgb("#2196F3");
            CapsButton.TextColor = Colors.White;        
    }

    private void UpdateModifierButtons()
    {
        UpdateShiftButton();
        UpdateCtrlButton();
        UpdateAltButton();
        UpdateCapsButton();
    }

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
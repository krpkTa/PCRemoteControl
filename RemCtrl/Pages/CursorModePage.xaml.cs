using Microsoft.Maui.Controls.Shapes;
using RemCtrl.Service;
using System.Diagnostics;

namespace RemCtrl.Pages;

public partial class CursorModePage : ContentPage
{
    private IDispatcherTimer _cursorUpdateTimer;
    private Point _lastPanPosition;

    public CursorModePage()
    {
        InitializeComponent();
        SetupEventHandlers();
        UpdateConnectionState();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Client.ConnectionStateChanged += OnConnectionStateChanged;
        Client.StatusChanged += OnStatusChanged;
        UpdateConnectionState();

        // ✅ ЗАПУСКАЕМ ТАЙМЕР ОБНОВЛЕНИЯ КУРСОРА
        StartCursorUpdateTimer();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Client.ConnectionStateChanged -= OnConnectionStateChanged;
        Client.StatusChanged -= OnStatusChanged;

        // ✅ ОСТАНАВЛИВАЕМ ТАЙМЕР
        StopCursorUpdateTimer();
    }

    private void SetupEventHandlers()
    {
        // ✅ ДОБАВЛЯЕМ ЖЕСТЫ ДЛЯ TOUCH AREA
        var tapGesture = new TapGestureRecognizer();
        tapGesture.Tapped += OnTouchAreaTapped;
        TouchArea.GestureRecognizers.Add(tapGesture);

        var panGesture = new PanGestureRecognizer();
        panGesture.PanUpdated += OnPanUpdated;
        TouchArea.GestureRecognizers.Add(panGesture);

        var doubleTapGesture = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        doubleTapGesture.Tapped += OnDoubleTapped;
        TouchArea.GestureRecognizers.Add(doubleTapGesture);

        // ✅ ПРИВЯЗЫВАЕМ ОБРАБОТЧИКИ ДЛЯ КНОПОК
        if (DoubleClickBtn != null)
            DoubleClickBtn.Clicked += OnDoubleClickClicked;

        if (ScrollUpBtn != null)
            ScrollUpBtn.Clicked += OnScrollUpClicked;

        if (ScrollDownBtn != null)
            ScrollDownBtn.Clicked += OnScrollDownClicked;
    }

    // ✅ ПРАВИЛЬНАЯ РЕАЛИЗАЦИЯ ТАЙМЕРА
    private void StartCursorUpdateTimer()
    {
        try
        {
            _cursorUpdateTimer = Dispatcher.CreateTimer();
            _cursorUpdateTimer.Interval = TimeSpan.FromSeconds(2); // Каждые 2 секунды
            _cursorUpdateTimer.Tick += OnCursorUpdateTimerTick;
            _cursorUpdateTimer.Start();
            Debug.WriteLine("Cursor update timer started");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to start cursor timer: {ex.Message}");
        }
    }

    private async void OnCursorUpdateTimerTick(object sender, EventArgs e)
    {
        if (Client.IsConnected)
        {
            try
            {
                await Client.SendCommand("MOUSE_FORCE_UPDATE");
                Debug.WriteLine("Cursor force update sent");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Cursor update error: {ex.Message}");
            }
        }
    }

    private void StopCursorUpdateTimer()
    {
        try
        {
            _cursorUpdateTimer?.Stop();
            _cursorUpdateTimer = null;
            Debug.WriteLine("Cursor update timer stopped");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error stopping cursor timer: {ex.Message}");
        }
    }

    private void OnConnectionStateChanged(bool isConnected)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            UpdateConnectionState();

            // ✅ АВТОМАТИЧЕСКИ УПРАВЛЯЕМ ТАЙМЕРОМ ПРИ ИЗМЕНЕНИИ ПОДКЛЮЧЕНИЯ
            if (isConnected)
            {
                StartCursorUpdateTimer();
            }
            else
            {
                StopCursorUpdateTimer();
            }
        });
    }

    private void OnStatusChanged(string status)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (StatusLabel != null)
                StatusLabel.Text = status;
        });
    }

    private void UpdateConnectionState()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            bool isConnected = Client.IsConnected;

            if (StatusLabel != null)
            {
                StatusLabel.Text = isConnected ? "Connected" : "Disconnected";
                StatusLabel.TextColor = isConnected ? Colors.Green : Colors.Red;
            }

            SetControlsEnabled(isConnected);

            if (TouchArea != null)
            {
                TouchArea.BackgroundColor = isConnected ?
                    Color.FromArgb("#2d2d2d") :
                    Color.FromArgb("#1a1a1a");
            }

            Debug.WriteLine($"CursorModePage: Connection state updated - {(isConnected ? "Connected" : "Disconnected")}");
        });
    }

    private void SetControlsEnabled(bool isEnabled)
    {
        if (LeftClickBtn != null)
            LeftClickBtn.IsEnabled = isEnabled;

        if (RightClickBtn != null)
            RightClickBtn.IsEnabled = isEnabled;

        if (DoubleClickBtn != null)
            DoubleClickBtn.IsEnabled = isEnabled;

        if (ScrollUpBtn != null)
            ScrollUpBtn.IsEnabled = isEnabled;

        if (ScrollDownBtn != null)
            ScrollDownBtn.IsEnabled = isEnabled;

        if (TouchArea != null)
            TouchArea.IsEnabled = isEnabled;

        if (InstructionsLabel != null)
        {
            InstructionsLabel.TextColor = isEnabled ? Color.FromArgb("#888") : Color.FromArgb("#444");
        }
    }

    private async void OnLeftClickClicked(object sender, EventArgs e)
    {
        if (Client.IsConnected)
        {
            try
            {
                await Client.SendCommand("MOUSE_LEFT_CLICK");
                Debug.WriteLine("Left click command sent");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to send click: {ex.Message}", "OK");
            }
        }
        else
        {
            await DisplayAlert("Error", "Not connected to server", "OK");
            UpdateConnectionState();
        }
    }

    private async void OnRightClickClicked(object sender, EventArgs e)
    {
        if (Client.IsConnected)
        {
            try
            {
                await Client.SendCommand("MOUSE_RIGHT_CLICK");
                Debug.WriteLine("Right click command sent");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to send right click: {ex.Message}", "OK");
            }
        }
        else
        {
            await DisplayAlert("Error", "Not connected to server", "OK");
            UpdateConnectionState();
        }
    }

    private async void OnDoubleClickClicked(object sender, EventArgs e)
    {
        if (Client.IsConnected)
        {
            try
            {
                await Client.SendCommand("MOUSE_DOUBLE_CLICK");
                Debug.WriteLine("Double click command sent");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to send double click: {ex.Message}", "OK");
            }
        }
        else
        {
            await DisplayAlert("Error", "Not connected to server", "OK");
        }
    }

    private async void OnScrollUpClicked(object sender, EventArgs e)
    {
        if (Client.IsConnected)
        {
            try
            {
                await Client.SendCommand("MOUSE_SCROLL:120");
                Debug.WriteLine("Scroll up command sent");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to scroll up: {ex.Message}", "OK");
            }
        }
        else
        {
            await DisplayAlert("Error", "Not connected to server", "OK");
        }
    }

    private async void OnScrollDownClicked(object sender, EventArgs e)
    {
        if (Client.IsConnected)
        {
            try
            {
                await Client.SendCommand("MOUSE_SCROLL:-120");
                Debug.WriteLine("Scroll down command sent");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to scroll down: {ex.Message}", "OK");
            }
        }
        else
        {
            await DisplayAlert("Error", "Not connected to server", "OK");
        }
    }

    private void OnTouchAreaTapped(object sender, EventArgs e)
    {
        if (!Client.IsConnected) return;

        _ = Client.SendCommand("MOUSE_LEFT_CLICK");
        Debug.WriteLine("Touch area tapped - left click");
    }

    private void OnDoubleTapped(object sender, EventArgs e)
    {
        if (!Client.IsConnected) return;

        _ = Client.SendCommand("MOUSE_DOUBLE_CLICK");
        Debug.WriteLine("Touch area double tapped - double click");
    }

    private void OnPanUpdated(object sender, PanUpdatedEventArgs e)
    {
        if (!Client.IsConnected)
        {
            UpdateConnectionState();
            return;
        }

        try
        {
            switch (e.StatusType)
            {
                case GestureStatus.Started:
                    _lastPanPosition = new Point(0, 0);
                    Debug.WriteLine("Pan started");
                    break;

                case GestureStatus.Running:
                    double deltaX = e.TotalX - _lastPanPosition.X;
                    double deltaY = e.TotalY - _lastPanPosition.Y;

                    if (Math.Abs(deltaX) > 1 || Math.Abs(deltaY) > 1)
                    {
                        _ = Client.SendCommand($"MOUSE_MOVE:{(int)e.TotalX},{(int)e.TotalY}");

                        if (CursorIndicator != null && CursorIndicator.IsVisible)
                        {
                            CursorIndicator.TranslationX = e.TotalX;
                            CursorIndicator.TranslationY = e.TotalY;
                        }
                    }

                    _lastPanPosition = new Point(e.TotalX, e.TotalY);
                    break;

                case GestureStatus.Completed:
                    Debug.WriteLine("Pan completed");
                    break;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Pan gesture error: {ex.Message}");
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}
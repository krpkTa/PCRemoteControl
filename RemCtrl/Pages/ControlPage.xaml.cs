using FFImageLoading; // Добавьте эту директиву
using FFImageLoading.Maui;
using RemCtrl.Service;
using System.Diagnostics;
using System.Timers;

namespace RemCtrl.Pages
{
    public partial class ControlPage : ContentPage
    {
        private int _frameCount = 0;
        private DateTime _lastFpsUpdate = DateTime.Now;
        private System.Timers.Timer _fpsTimer;
        private bool _isScreenSharing = false;
        private DateTime _lastFrameTime = DateTime.MinValue;
        private Point _lastPanPosition;
        private bool _isPanning = false;
        private AudioControlsManager _audioManager;

        public ControlPage()
        {
            InitializeComponent();
            InitializeFpsTimer();
            InitializeAudioControls();
            UpdateConnectionStatus();
            ConfigureFFImageLoading();
        }

        private void InitializeAudioControls()
        {
            _audioManager = new AudioControlsManager(
       SoundToggleButton,
       NextAudioButton,
       VolumeUpButton,
       VolumeDownButton,
       PlayPauseButton
   );

            // Подписываемся на события клиента для получения ответов от сервера
            Client.MessageReceived += OnClientMessageReceived;
        }
        private void OnClientMessageReceived(string message)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                // Обрабатываем аудио-ответы от сервера
                if (message.StartsWith("AUDIO_"))
                {
                    _audioManager?.HandleServerResponse(message);
                }

                // Также можно добавить обработку других сообщений если нужно
                Debug.WriteLine($"Audio response: {message}");
            });
        }

        private void ConfigureFFImageLoading()
        {
            try
            {
                // Новый API для настройки FFImageLoading
                var config = new FFImageLoading.Config.Configuration
                {
                    MaxMemoryCacheSize = 256 * 1024 * 1024, // 256MB кэш
                    FadeAnimationDuration = 0, // Отключаем анимацию
                    FadeAnimationForCachedImages = false,
                    ClearMemoryCacheOnOutOfMemory = true,
                    ExecuteCallbacksOnUIThread = true
                };

                ImageService.Instance.Initialize(config);

                Debug.WriteLine("FFImageLoading configured successfully");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"FFImageLoading configuration error: {ex.Message}");
            }
        }

        private void InitializeFpsTimer()
        {
            _fpsTimer = new System.Timers.Timer(1000);
            _fpsTimer.Elapsed += UpdateFps;
            _fpsTimer.Start();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            SubscribeToEvents();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            UnsubscribeFromEvents();
            StopScreenSharing();
            _fpsTimer?.Stop();
            ClearImageResources();
            Client.MessageReceived -= OnClientMessageReceived;
            _audioManager?.Dispose();
        }

        private void SubscribeToEvents()
        {
            Client.ScreenDataReceived += OnScreenDataReceived;
            Client.StatusChanged += OnStatusChanged;
            Client.MessageReceived += OnMessageReceived;
            Client.ConnectionStateChanged += OnConnectionStateChanged;
        }

        private void UnsubscribeFromEvents()
        {
            Client.ScreenDataReceived -= OnScreenDataReceived;
            Client.StatusChanged -= OnStatusChanged;
            Client.MessageReceived -= OnMessageReceived;
            Client.ConnectionStateChanged -= OnConnectionStateChanged;
        }
        
        private const int TARGET_FRAME_INTERVAL_MS = 33; // ~30 FPS
        private readonly SemaphoreSlim _frameProcessingLock = new SemaphoreSlim(1, 1);

        private async void OnScreenDataReceived(byte[] imageData)
        {
            try
            {
                // Быстрая проверка валидности JPEG
                if (imageData == null || imageData.Length < 2 ||
                    imageData[0] != 0xFF || imageData[1] != 0xD8)
                    return;

                var now = DateTime.UtcNow;
                var timeSinceLastFrame = (now - _lastFrameTime).TotalMilliseconds;

                // Если кадр пришел слишком рано, пропускаем его
                if (timeSinceLastFrame < TARGET_FRAME_INTERVAL_MS)
                    return;

                // Пытаемся захватить семафор без блокировки UI
                if (!_frameProcessingLock.Wait(0))
                    return;

                try
                {
                    _lastFrameTime = now;

                    // Используем Task.Run для обработки в фоне, затем UI обновление
                    await Task.Run(async () =>
                    {
                        try
                        {
                            // Декодируем изображение в фоновом потоке
                            using var stream = new MemoryStream(imageData);
                            var imageSource = ImageSource.FromStream(() => new MemoryStream(imageData));

                            // Обновляем UI в главном потоке
                            await MainThread.InvokeOnMainThreadAsync(() =>
                            {
                                try
                                {
                                    // Прямое обновление без анимаций
                                    ScreenImage.Source = imageSource;
                                    _frameCount++;

                                    // Обновляем FPS каждые 30 кадров
                                    if (_frameCount % 30 == 0)
                                        Debug.WriteLine($"Frame {_frameCount} processed");
                                }
                                catch (Exception uiEx)
                                {
                                    Debug.WriteLine($"UI update error: {uiEx.Message}");
                                }
                            });
                        }
                        catch (Exception processingEx)
                        {
                            Debug.WriteLine($"Frame processing error: {processingEx.Message}");
                        }
                    });
                }
                finally
                {
                    _frameProcessingLock.Release();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"OnScreenDataReceived error: {ex.Message}");
            }
        }

        private void ProcessImageData(byte[] imageData)
        {
            try
            {
                _frameCount++;

                if (!IsValidImageData(imageData))
                {
                    return;
                }

                UpdateImageWithFFImageLoading(imageData);

                if (_frameCount % 30 == 0)
                    Debug.WriteLine($"Screen image updated: {_frameCount} frames");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Image processing error: {ex.Message}");
            }
        }

        private bool IsValidImageData(byte[] imageData)
        {
            if (imageData == null || imageData.Length < 100)
                return false;

            return imageData.Length >= 8 &&
                   imageData[0] == 0x89 && imageData[1] == 0x50 &&
                   imageData[2] == 0x4E && imageData[3] == 0x47 &&
                   imageData[4] == 0x0D && imageData[5] == 0x0A &&
                   imageData[6] == 0x1A && imageData[7] == 0x0A;
        }

        private void UpdateImageWithFFImageLoading(byte[] imageData)
        {
            try
            {
                // Используем более простой подход - напрямую через MemoryStream
                // FFImageLoading автоматически обработает кэширование
                ScreenImage.Source = ImageSource.FromStream(() => new MemoryStream(imageData));

                // Убедимся, что изображение видимо
                ScreenImage.IsVisible = true;
                ScreenImage.Opacity = 1;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateImageWithFFImageLoading error: {ex.Message}");

                // Fallback: попробуем альтернативный метод
                TryAlternativeImageUpdate(imageData);
            }
        }

        private async void TryAlternativeImageUpdate(byte[] imageData)
        {
            try
            {
                // Альтернативный метод через временный файл
                var tempFilePath = Path.Combine(FileSystem.CacheDirectory, $"screen_{Guid.NewGuid()}.png");
                await File.WriteAllBytesAsync(tempFilePath, imageData);

                ScreenImage.Source = tempFilePath;

                // Очистим временный файл через некоторое время
                _ = Task.Delay(5000).ContinueWith(t =>
                {
                    try { File.Delete(tempFilePath); } catch { }
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Alternative image update also failed: {ex.Message}");
            }
        }

        private void CleanupTempFiles()
        {
            try
            {
                Task.Run(() =>
                {
                    var cacheDir = FileSystem.CacheDirectory;
                    var files = Directory.GetFiles(cacheDir, "screen_*.png");

                    // Оставляем только последние 10 файлов
                    if (files.Length > 10)
                    {
                        var filesToDelete = files.OrderBy(f => File.GetCreationTime(f))
                                               .Take(files.Length - 10);

                        foreach (var file in filesToDelete)
                        {
                            try { File.Delete(file); }
                            catch { }
                        }
                    }
                });
            }
            catch { }
        }

        private void OnStatusChanged(string status)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StatusLabel.Text = status;
            });
        }

        private void OnMessageReceived(string message)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Debug.WriteLine($"Server message: {message}");

                if (message == "SERVER_READY")
                {
                    StatusLabel.Text = "Server ready";
                }
                else if (message.Contains("SCREEN_SHARE_STARTED"))
                {
                    _isScreenSharing = true;
                    StatusLabel.Text = "Screen sharing active";
                    ScreenImage.IsVisible = true;
                }
                else if (message.Contains("SCREEN_SHARE_STOPPED"))
                {
                    _isScreenSharing = false;
                    StatusLabel.Text = "Screen sharing stopped";
                    ClearImageResources();
                }
                else if (message == "PONG")
                {
                    StatusLabel.Text = "Ping successful";
                }
            });
        }

        private void OnConnectionStateChanged(bool isConnected)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                UpdateConnectionStatus();

                if (!isConnected)
                {
                    ClearImageResources();
                    Navigation.PopAsync();
                }
            });
        }

        private void UpdateConnectionStatus()
        {
            ConnectionIndicator.IsVisible = Client.IsConnected;

            if (!Client.IsConnected)
            {
                StatusLabel.Text = "Disconnected";
                _isScreenSharing = false;
                ClearImageResources();
            }
        }

        private void ClearImageResources()
        {
            try
            {
                ScreenImage.Source = null;

                // Очищаем кэш FFImageLoading
                ImageService.Instance.InvalidateMemoryCache();

                // Очищаем временные файлы
                CleanupTempFiles();

                // Принудительная сборка мусора если нужно
                if (System.Environment.WorkingSet > 100 * 1024 * 1024)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error clearing image resources: {ex.Message}");
            }
        }

        private void UpdateFps(object sender, ElapsedEventArgs e)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var now = DateTime.Now;
                var elapsed = (now - _lastFpsUpdate).TotalSeconds;

                if (elapsed > 0)
                {
                    var fps = _frameCount / elapsed;
                    FpsLabel.Text = $"FPS: {fps:F1}";

                    _frameCount = 0;
                    _lastFpsUpdate = now;
                }
            });
        }

        private async void OnStartButtonClicked(object sender, EventArgs e)
        {
            if (!Client.IsConnected)
            {
                await DisplayAlert("Error", "Not connected to server", "OK");
                return;
            }

            try
            {
                StartButton.IsEnabled = false;
                StopButton.IsEnabled = true;
                ScreenImage.IsVisible = true;

                await Client.StartScreenShare();
                StatusLabel.Text = "Starting screen share...";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to start screen share: {ex.Message}", "OK");                
                StartButton.IsEnabled = true;
                StopButton.IsEnabled = false;
            }
        }

        private async void OnStopButtonClicked(object sender, EventArgs e)
        {
            await StopScreenSharing();
        }

        private async Task StopScreenSharing()
        {
            _isScreenSharing = false;
            await Client.StopScreenShare();
            StatusLabel.Text = "Screen sharing stopped";
            StopButton.IsEnabled = false;
            StartButton.IsEnabled = true;
            ClearImageResources();
        }

        private async void OnDisconnectButtonClicked(object sender, EventArgs e)
        {
            try
            {
                await StopScreenSharing();
                Client.Disconnect();
                await Navigation.PopAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Disconnect error: {ex.Message}");
                await DisplayAlert("Error", $"Failed to disconnect: {ex.Message}", "OK");
            }
        }

        private async void OnImageTapped(object sender, TappedEventArgs e)
        {
            if (!_isScreenSharing) return;

            try
            {
                var image = (CachedImage)sender;
                var tapPosition = e.GetPosition(image);

                if (tapPosition.HasValue)
                {
                    // Преобразуем координаты касания в относительные координаты (0-1)
                    var relX = (float)(tapPosition.Value.X / image.Width);
                    var relY = (float)(tapPosition.Value.Y / image.Height);

                    // Ограничиваем координаты диапазоном 0-1
                    relX = Math.Max(0, Math.Min(1, relX));
                    relY = Math.Max(0, Math.Min(1, relY));

                    await Client.SendCommand($"MOUSE_CLICK:LEFT:{relX:F2}:{relY:F2}");
                    Debug.WriteLine($"Sent left click: {relX:F2}, {relY:F2}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Tap error: {ex.Message}");
            }
        }

        private async void OnImageDoubleTapped(object sender, TappedEventArgs e)
        {
            if (!_isScreenSharing) return;

            try
            {
                var image = (CachedImage)sender;
                var tapPosition = e.GetPosition(image);

                if (tapPosition.HasValue)
                {
                    var relX = (float)(tapPosition.Value.X / image.Width);
                    var relY = (float)(tapPosition.Value.Y / image.Height);

                    relX = Math.Max(0, Math.Min(1, relX));
                    relY = Math.Max(0, Math.Min(1, relY));

                    await Client.SendCommand($"MOUSE_CLICK:RIGHT:{relX:F2}:{relY:F2}");
                    Debug.WriteLine($"Sent right click: {relX:F2}, {relY:F2}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Double tap error: {ex.Message}");
            }
        }
        // Обработчики для аудио-кнопок
        private async void OnSoundToggleClicked(object sender, EventArgs e)
        {
            try
            {
                if (!Client.IsConnected)
                {
                    await DisplayAlert("Error", "Not connected to server", "OK");
                    return;
                }

                // Менеджер уже обработает логику и отправит команду
                // Этот метод нужен только для привязки в XAML
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Sound toggle error: {ex.Message}");
                await DisplayAlert("Error", $"Failed to toggle sound: {ex.Message}", "OK");
            }
        }

        private async void OnNextAudioClicked(object sender, EventArgs e)
        {
            try
            {
                if (!Client.IsConnected)
                {
                    await DisplayAlert("Error", "Not connected to server", "OK");
                    return;
                }

                // Менеджер уже обработает логику и отправит команду
                // Этот метод нужен только для привязки в XAML
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Next audio error: {ex.Message}");
                await DisplayAlert("Error", $"Failed to switch audio: {ex.Message}", "OK");
            }
        }

        private async void OnVolumeUpClicked(object sender, EventArgs e)
        {
            try
            {
                if (!Client.IsConnected)
                {
                    await DisplayAlert("Error", "Not connected to server", "OK");
                    return;
                }

                // Менеджер уже обработает логику и отправит команду
                // Этот метод нужен только для привязки в XAML
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Volume up error: {ex.Message}");
                await DisplayAlert("Error", $"Failed to increase volume: {ex.Message}", "OK");
            }
        }

        private async void OnVolumeDownClicked(object sender, EventArgs e)
        {
            try
            {
                if (!Client.IsConnected)
                {
                    await DisplayAlert("Error", "Not connected to server", "OK");
                    return;
                }

                // Менеджер уже обработает логику и отправит команду
                // Этот метод нужен только для привязки в XAML
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Volume down error: {ex.Message}");
                await DisplayAlert("Error", $"Failed to decrease volume: {ex.Message}", "OK");
            }
        }

        private async void OnPlayPauseClicked(object sender, EventArgs e)
        {
            try
            {
                if (!Client.IsConnected)
                {
                    await DisplayAlert("Error", "Not connected to server", "OK");
                    return;
                }

                // Менеджер уже обработает логику и отправит команду
                // Этот метод нужен только для привязки в XAML
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Play/Pause error: {ex.Message}");
                await DisplayAlert("Error", $"Failed to toggle play/pause: {ex.Message}", "OK");
            }
        }

        private async void OnMuteClicked(object sender, EventArgs e)
        {
            try
            {
                if (!Client.IsConnected)
                {
                    await DisplayAlert("Error", "Not connected to server", "OK");
                    return;
                }

                // Менеджер уже обработает логику и отправит команду
                // Этот метод нужен только для привязки в XAML
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Mute error: {ex.Message}");
                await DisplayAlert("Error", $"Failed to toggle mute: {ex.Message}", "OK");
            }
        }
        private async void OnCursorControlClicked(object sender, EventArgs e)
        {
            if (!Client.IsConnected)
            {
                await DisplayAlert("Not Connected", "Please connect to server first", "OK");
                return;
            }

            try
            {
                // Останавливаем screen sharing перед переходом
                if (_isScreenSharing)
                {
                    await Client.StopScreenShare();
                    _isScreenSharing = false;

                    // Обновляем состояние UI
                    StopButton.IsEnabled = false;
                    StartButton.IsEnabled = true;
                }

                // Переходим на страницу управления курсором
                var cursorPage = new CursorModePage();
                await Navigation.PushAsync(cursorPage);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to open cursor control: {ex.Message}", "OK");
                Debug.WriteLine($"Cursor control navigation error: {ex.Message}");
            }
        }
        private async void OnImagePanned(object sender, PanUpdatedEventArgs e)
        {
            if (!_isScreenSharing) return;

            try
            {
                var image = (CachedImage)sender;

                switch (e.StatusType)
                {
                    case GestureStatus.Started:
                        _isPanning = true;
                        _lastPanPosition = new Point(e.TotalX, e.TotalY);
                        break;

                    case GestureStatus.Running:
                        if (_isPanning)
                        {
                            // Отправляем относительное перемещение
                            var deltaX = e.TotalX - _lastPanPosition.X;
                            var deltaY = e.TotalY - _lastPanPosition.Y;

                            await Client.SendCommand($"MOUSE_MOVE_RELATIVE:{(int)deltaX}:{(int)deltaY}");

                            _lastPanPosition = new Point(e.TotalX, e.TotalY);
                        }
                        break;

                    case GestureStatus.Completed:
                    case GestureStatus.Canceled:
                        _isPanning = false;
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Pan gesture error: {ex.Message}");
            }
        }
        private async void OnSystemInfoClicked(object sender, EventArgs e)
        {
            var systemInfoPage = new SystemInfoPage();
            await Navigation.PushAsync(systemInfoPage);
        }
    }
}
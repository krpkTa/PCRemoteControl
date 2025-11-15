using RemCtrl.Service;
using System.Diagnostics;
using System.Timers;
using FFImageLoading.Maui;
using FFImageLoading; // Добавьте эту директиву

namespace RemCtrl.Pages
{
    public partial class ControlPage : ContentPage
    {
        private int _frameCount = 0;
        private DateTime _lastFpsUpdate = DateTime.Now;
        private System.Timers.Timer _fpsTimer;
        private bool _isScreenSharing = false;
        private SemaphoreSlim _imageProcessingSemaphore = new SemaphoreSlim(1, 1);
        private bool _isImageUpdating = false;
        private DateTime _lastFrameTime = DateTime.MinValue;
        private const int MIN_FRAME_INTERVAL_MS = 50;

        public ControlPage()
        {
            InitializeComponent();
            InitializeFpsTimer();
            UpdateConnectionStatus();
            ConfigureFFImageLoading();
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

        private async void OnScreenDataReceived(byte[] imageData)
        {
            var now = DateTime.Now;
            if ((now - _lastFrameTime).TotalMilliseconds < MIN_FRAME_INTERVAL_MS)
            {
                return;
            }

            if (_isImageUpdating || !_imageProcessingSemaphore.Wait(0))
            {
                return;
            }

            try
            {
                _isImageUpdating = true;
                _lastFrameTime = now;

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    ProcessImageData(imageData);
                });
            }
            finally
            {
                _isImageUpdating = false;
                _imageProcessingSemaphore.Release();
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
                LoadingIndicator.IsVisible = false;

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
                    LoadingIndicator.IsVisible = true;
                    ScreenImage.IsVisible = true;
                }
                else if (message.Contains("SCREEN_SHARE_STOPPED"))
                {
                    _isScreenSharing = false;
                    StatusLabel.Text = "Screen sharing stopped";
                    LoadingIndicator.IsVisible = false;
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
                LoadingIndicator.IsVisible = false;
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
                LoadingIndicator.IsVisible = true;
                StartButton.IsEnabled = false;
                StopButton.IsEnabled = true;
                ScreenImage.IsVisible = true;

                await Client.StartScreenShare();
                StatusLabel.Text = "Starting screen share...";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to start screen share: {ex.Message}", "OK");
                LoadingIndicator.IsVisible = false;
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
            LoadingIndicator.IsVisible = false;
            ClearImageResources();
        }

        private async void OnDisconnectButtonClicked(object sender, EventArgs e)
        {
            await StopScreenSharing();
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
                    var x = tapPosition.Value.X / image.Width;
                    var y = tapPosition.Value.Y / image.Height;

                    await Client.SendCommand($"MOUSE_CLICK:LEFT:{x:F2}:{y:F2}");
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
                    var x = tapPosition.Value.X / image.Width;
                    var y = tapPosition.Value.Y / image.Height;

                    await Client.SendCommand($"MOUSE_CLICK:RIGHT:{x:F2}:{y:F2}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Double tap error: {ex.Message}");
            }
        }
    }
}
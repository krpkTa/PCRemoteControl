using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace RemCtrl.Pages;

public partial class QRScannerPage : ContentPage
{
    private CameraBarcodeReaderView cameraView;
    public event Action<string> OnQrCodeScanned;
    private bool _isProcessing = false;
    private bool _isClosing = false;
    public QRScannerPage()
    {
        InitializeComponent();
        SetupCamera();
    }

    private void SetupCamera()
    {
        cameraView = new CameraBarcodeReaderView
        {
            Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormat.QrCode,
                AutoRotate = true,
                Multiple = false,
                TryHarder = true
            },
            IsDetecting = true,
            IsTorchOn = false
        };

        cameraView.BarcodesDetected += OnBarcodeDetected;
        mainGrid.Children.Insert(0, cameraView);
    }

    private async void OnBarcodeDetected(object sender, BarcodeDetectionEventArgs e)
    {
        // Если уже обрабатываем или закрываем - выходим
        if (_isProcessing || _isClosing) return;

        if (e.Results?.Any() ?? false)
        {
            var firstResult = e.Results.First();
            _isProcessing = true;

            try
            {
                // Останавливаем сканирование
                if (cameraView != null)
                {
                    cameraView.IsDetecting = false;
                    cameraView.BarcodesDetected -= OnBarcodeDetected;
                }

                var qrResult = firstResult.Value;

                // Обновляем UI в главном потоке
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (statusLabel != null)
                    {
                        statusLabel.Text = $"Scanned: {qrResult}";
                        statusLabel.IsVisible = true;
                    }
                });

                // Ждем немного для стабильности UI
                await Task.Delay(300);

                // Вызываем событие (вызовется в MainPage)
                OnQrCodeScanned?.Invoke(qrResult);

                // Закрываем страницу
                await ClosePageAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in OnBarcodeDetected: {ex.Message}");
                await ClosePageAsync();
            }
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await ClosePageAsync();
    }

    private async Task ClosePageAsync()
    {
        if (_isClosing) return;

        _isClosing = true;

        try
        {
            if (cameraView != null)
            {
                cameraView.IsDetecting = false;
                cameraView.BarcodesDetected -= OnBarcodeDetected;
            }

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                if (Navigation != null && Navigation.ModalStack.Count > 0)
                {
                    var topPage = Navigation.ModalStack.Last();
                    if (topPage == this)
                    {
                        await Navigation.PopModalAsync();
                    }
                }
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error closing page: {ex.Message}");
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _isClosing = true;
        if (cameraView != null)
        {
            cameraView.IsDetecting = false;
            cameraView.BarcodesDetected -= OnBarcodeDetected;
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _isClosing = false;
        _isProcessing = false;
        if (cameraView != null && !cameraView.IsDetecting)
        {
            cameraView.IsDetecting = true;
        }
    }
}
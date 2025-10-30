using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace RemCtrl.Pages;

public partial class QRScannerPage : ContentPage
{
    private CameraBarcodeReaderView cameraView;
    public event Action<string> OnQrCodeScanned;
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
            Options = new BarcodeReaderOptions // No need for ZXing.Net.Maui. prefix
            {
                Formats = BarcodeFormat.QrCode, // Use "BarcodeFormats", plural
                AutoRotate = true,
                Multiple = false,
                TryHarder = true
            },
            IsDetecting = true,
            IsTorchOn = false
        };

        // Correct event name is "BarcodesDetected"
        cameraView.BarcodesDetected += OnBarcodeDetected;
        mainGrid.Children.Insert(0, cameraView);
    }

    private void OnBarcodeDetected(object sender, BarcodeDetectionEventArgs e)
    {
        if (_isClosing) return;
        if (e.Results?.Any() ?? false)
        {
            var firstResult = e.Results.First();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (_isClosing) return;

                var qrResult = firstResult.Value;

                // Show status
                if (statusLabel != null)
                {
                    statusLabel.Text = $"Scanned: {qrResult}";
                    statusLabel.IsVisible = true;
                }

                // Stop detection
                if (cameraView != null)
                    cameraView.IsDetecting = false;

                // Return result and close page
                OnQrCodeScanned?.Invoke(qrResult);

                // Close after short delay to show feedback
                if (Application.Current != null && Application.Current.Dispatcher != null)
                {
                    Application.Current.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(500), () =>
                    {
                        MainThread.BeginInvokeOnMainThread(async () =>
                        {
                            await Navigation.PopModalAsync();
                        });
                    });
                }
            });
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await ClosePageAsync();
    }

    private async Task ClosePageAsync()
    {
        if (_isClosing) return; // ѕредотвращаем двойное закрытие

        _isClosing = true;

        try
        {
            // ќстанавливаем камеру
            if (cameraView != null)
            {
                cameraView.IsDetecting = false;
                cameraView.BarcodesDetected -= OnBarcodeDetected;
            }

            // ѕровер€ем, есть ли модальные страницы в стеке
            if (Navigation.ModalStack.Count > 0 && Navigation.ModalStack.Last() == this)
            {
                await Navigation.PopModalAsync();
            }
            else
            {
                // ≈сли страница уже не в стеке, просто возвращаемс€
                Console.WriteLine("Page is already not in modal stack");
            }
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
        if (cameraView != null)
        {
            cameraView.IsDetecting = true;
        }
    }
}
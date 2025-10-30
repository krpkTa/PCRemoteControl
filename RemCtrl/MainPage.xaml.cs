using Microsoft.Maui.Controls;
using RemCtrl.Pages;

namespace RemCtrl
{
    public partial class MainPage : ContentPage
    {

        public MainPage()
        {
            InitializeComponent();
        }
        private async void OnScanQrButtonClicked(object sender, EventArgs e)
        {
            try
            {
                // Проверяем разрешение на использование камеры
                var status = await Permissions.CheckStatusAsync<Permissions.Camera>();

                if (status != PermissionStatus.Granted)
                {
                    status = await Permissions.RequestAsync<Permissions.Camera>();
                }

                if (status != PermissionStatus.Granted)
                {
                    await DisplayAlert("Permission Required",
                        "Camera permission is required to scan QR codes", "OK");
                    return;
                }

                // Создаем и открываем страницу сканирования
                var qrScannerPage = new QRScannerPage();

                qrScannerPage.OnQrCodeScanned += (qrResult) =>
                {
                    // Обрабатываем результат сканирования
                    ProcessQrResult(qrResult);
                };

                await Navigation.PushModalAsync(qrScannerPage);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to open QR scanner: {ex.Message}", "OK");
            }
        }

        private void ProcessQrResult(string qrResult)
        {
            // Парсим результат QR-кода
            if (TryParseConnectionString(qrResult, out string ipAddress))
            {
                // Устанавливаем IP в поле ввода
                ipEntry.Text = ipAddress;

                // Можно автоматически подключиться
                // ConnectToComputer(ipAddress);
            }
            else
            {
                // Если не удалось распарсить, используем как есть
                ipEntry.Text = qrResult;
            }
        }

        private bool TryParseConnectionString(string qrResult, out string ipAddress)
        {
            ipAddress = null;

            try
            {
                // Пытаемся распарсить как URL
                if (Uri.TryCreate(qrResult, UriKind.Absolute, out Uri uri))
                {
                    ipAddress = uri.Host;
                    return true;
                }

                // Пытаемся распарсить как IP-адрес
                if (System.Net.IPAddress.TryParse(qrResult, out _))
                {
                    ipAddress = qrResult;
                    return true;
                }

                // Дополнительные форматы, которые вы можете поддерживать
                if (qrResult.StartsWith("rectrl://"))
                {
                    var cleanResult = qrResult.Replace("rectrl://", "");
                    if (System.Net.IPAddress.TryParse(cleanResult, out _))
                    {
                        ipAddress = cleanResult;
                        return true;
                    }
                }
            }
            catch
            {
                // В случае ошибки просто возвращаем false
            }

            return false;
        }

        private void OnConnectClicked(object sender, EventArgs e)
        {
            var ipAddress = ipEntry.Text;
            if (string.IsNullOrWhiteSpace(ipAddress))
            {
                DisplayAlert("Error", "Please enter IP address or scan QR code", "OK");
                return;
            }

            ConnectToComputer(ipAddress);
        }

        private async void ConnectToComputer(string ipAddress)
        {
            try
            {
                // Показываем индикатор загрузки
                connectButton.IsEnabled = false;
                connectButton.Text = "CONNECTING...";

                // TODO: Ваша логика подключения к компьютеру
                await Task.Delay(1000); // Заглушка

                // Переходим на экран управления
                //await Navigation.PushAsync(new ControlPage(ipAddress));
            }
            catch (Exception ex)
            {
                await DisplayAlert("Connection Failed",
                    $"Failed to connect to {ipAddress}: {ex.Message}", "OK");
            }
            finally
            {
                connectButton.IsEnabled = true;
                connectButton.Text = "CONNECT";
            }
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Сбрасываем состояние кнопки при возвращении на страницу
            connectButton.IsEnabled = true;
            connectButton.Text = "CONNECT";
        }
    }
}

using Microsoft.Maui.Controls;
using RemCtrl.Pages;
using RemCtrl.Service;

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
            if (TryParseConnectionString(qrResult, out string ipAddress))
            {
                ipEntry.Text = ipAddress;

                ConnectToComputer(ipAddress);
            }
            else
            {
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

                // Создаем тестовое подключение для проверки доступности сервера
                bool isServerAvailable = await TestServerConnection(ipAddress);

                if (!isServerAvailable)
                {
                    await DisplayAlert("Connection Failed",
                        $"Cannot connect to {ipAddress}. Make sure:\n\n• PC is running ReCTRL server\n• Devices are on same network\n• Firewall allows connections on port 8080", "OK");
                    return;
                }

                // Устанавливаем реальное подключение через Client сервис
                bool connectionSuccess = await Client.ConnectToServer(ipAddress); // Предполагаемый метод подключения

                if (!connectionSuccess)
                {
                    await DisplayAlert("Connection Failed",
                        $"Failed to establish connection with {ipAddress}", "OK");
                    return;
                }

                // Переходим на страницу управления
                await Navigation.PushAsync(new ControlPage());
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
                info.Text = "Connect";
            }
        }

        private async Task<bool> TestServerConnection(string ipAddress)
        {
            try
            {
                using var client = new System.Net.Sockets.TcpClient();
                var connectTask = client.ConnectAsync(ipAddress, 8080);
                var timeoutTask = Task.Delay(3000); // 3 секунды таймаут

                var completedTask = await Task.WhenAny(connectTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    return false; // Таймаут
                }

                await connectTask; // Проверяем исключения
                return client.Connected;
            }
            catch
            {
                return false;
            }
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Сбрасываем состояние кнопки при возвращении на страницу
            connectButton.IsEnabled = true;
            connectButton.Text = "CONNECT";
        }

        private async void testKeys_Clicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new KeysPage());
        }
    }
}

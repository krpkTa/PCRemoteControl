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

                var qrScannerPage = new QRScannerPage();

                var tcs = new TaskCompletionSource<string>();

                qrScannerPage.OnQrCodeScanned += (qrResult) =>
                {
                    tcs.TrySetResult(qrResult);
                };

                await Navigation.PushModalAsync(qrScannerPage);

                var result = await tcs.Task;
                ProcessQrResult(result);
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
                if (Uri.TryCreate(qrResult, UriKind.Absolute, out Uri uri))
                {
                    ipAddress = uri.Host;
                    return true;
                }

                if (System.Net.IPAddress.TryParse(qrResult, out _))
                {
                    ipAddress = qrResult;
                    return true;
                }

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
                connectButton.IsEnabled = false;
                connectButton.Text = "CONNECTING...";

                bool isServerAvailable = await TestServerConnection(ipAddress);

                if (!isServerAvailable)
                {
                    await DisplayAlert("Connection Failed",
                        $"Cannot connect to {ipAddress}. Make sure:\n\n• PC is running ReCTRL server\n• Devices are on same network\n• Firewall allows connections on port 8080", "OK");
                    return;
                }

                bool connectionSuccess = await Client.ConnectToServer(ipAddress);

                if (!connectionSuccess)
                {
                    await DisplayAlert("Connection Failed",
                        $"Failed to establish connection with {ipAddress}", "OK");
                    return;
                }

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
                var timeoutTask = Task.Delay(3000);

                var completedTask = await Task.WhenAny(connectTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    return false;
                }

                await connectTask;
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

            connectButton.IsEnabled = true;
            connectButton.Text = "CONNECT";
        }

        private async void testKeys_Clicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new KeysPage());
        }
    }
}

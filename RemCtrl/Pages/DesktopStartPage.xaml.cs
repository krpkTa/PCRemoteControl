namespace RemCtrl.Pages;
using Microsoft.Maui.Controls;
using QRCoder;
using RemCtrl.Service;
using System;
using System.Diagnostics;

public partial class DesktopStartPage : ContentPage
{
	public DesktopStartPage()
	{
		InitializeComponent();

        Server.StatusChanged += OnServerStatusChanged;
        Server.ClientConnected += OnClientConnected;
        Server.ClientDisconnected += OnClientDisconnected;
        Server.CommandReceived += OnCommandReceived;

        GenerateQrCode();
        StartServer();
	}

    private void GenerateQrCode()
    {
        try
        {
            string ipAddress = NetworkService.GetLocalIPAdress();
            ipAddressLabel.Text = ipAddress;

            using (var qrGenerator = new QRCodeGenerator())
            using (var qrCodeData = qrGenerator.CreateQrCode(ipAddress, QRCodeGenerator.ECCLevel.Q))
            using (var qrCode = new PngByteQRCode(qrCodeData))
            {
                byte[] qrCodeBytes = qrCode.GetGraphic(20);

                qrCodeImage.Source = ImageSource.FromStream(() => new MemoryStream(qrCodeBytes));
            }

            serverStatusLabel.Text = $"Ready for connections on {ipAddress}:8080";
            qrFallbackLabel.IsVisible = false;
            qrCodeImage.IsVisible = true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"QR Code Error: {ex.Message}");
            qrFallbackLabel.IsVisible = true;
            qrCodeImage.IsVisible = false;
            DisplayAlert("Error", $"Could not generate QR code: {ex.Message}", "OK");
        }
    }
    private void OnServerStatusChanged(string status)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            serverStatusLabel.Text = status;
            
        });
    }

    private void OnClientConnected(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            serverStatusLabel.Text = "📱 Phone connected!";
            clientsFrame.IsVisible = true;
            
        });
    }

    private void OnClientDisconnected(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            serverStatusLabel.Text = "Waiting for connection...";
            clientsFrame.IsVisible = false;
            
        });
    }

    private void OnCommandReceived(string command)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            
        });
    }

    private async void StartServer()
    {
        try
        {
            
            // Запускаем сервер в фоновом потоке
            await Task.Run(() =>
            {
                Server.StartServer();
            });

            Debug.WriteLine("Server started successfully");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Failed to start server: {ex.Message}", "OK");
          
        }
    }

    private void OnRefreshIpClicked(object sender, EventArgs e)
    {
        refreshIpButton.RotateTo(360, 500, Easing.SpringOut);
        refreshIpButton.Rotation = 0;
        GenerateQrCode();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Останавливаем сервер при закрытии страницы
        Server.StopServer();

        // Отписываемся от событий
        Server.StatusChanged -= OnServerStatusChanged;
        Server.ClientConnected -= OnClientConnected;
        Server.ClientDisconnected -= OnClientDisconnected;
        Server.CommandReceived -= OnCommandReceived;
    }
}

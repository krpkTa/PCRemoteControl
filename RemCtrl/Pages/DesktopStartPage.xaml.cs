namespace RemCtrl.Pages;
using Microsoft.Maui.Controls;
using RemCtrl.Service;
using System;
using QRCoder;

public partial class DesktopStartPage : ContentPage
{
	public DesktopStartPage()
	{
		InitializeComponent();
		GenerateQrCode();
	}

    private void GenerateQrCode()
    {
        try
        {
            string ipAddress = NetworkService.GetLocalIPAdress();
            ipAddressLabel.Text = ipAddress;

            // Генерируем QR-код с помощью QRCoder
            using (var qrGenerator = new QRCodeGenerator())
            using (var qrCodeData = qrGenerator.CreateQrCode(ipAddress, QRCodeGenerator.ECCLevel.Q))
            using (var qrCode = new PngByteQRCode(qrCodeData))
            {
                // Получаем QR-код как массив байтов PNG
                byte[] qrCodeBytes = qrCode.GetGraphic(20);

                // Конвертируем в ImageSource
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

    private void OnRefreshIpClicked(object sender, EventArgs e)
    {
        refreshIpButton.RotateTo(360, 500, Easing.SpringOut);
        refreshIpButton.Rotation = 0;
        GenerateQrCode();
    }
}

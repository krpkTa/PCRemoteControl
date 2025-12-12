using RemCtrl.Pages;

namespace RemCtrl
{
    public partial class App : Microsoft.Maui.Controls.Application
    {
        public App()
        {
            InitializeComponent();

            if (DeviceInfo.Platform == DevicePlatform.WinUI ||
                DeviceInfo.Platform == DevicePlatform.MacCatalyst)
            {
                MainPage = new NavigationPage(new DesktopStartPage());
            }
            else
            {
                MainPage = new NavigationPage(new MainPage());
            }
        }

    }
}
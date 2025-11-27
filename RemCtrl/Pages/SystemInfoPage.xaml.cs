using RemCtrl.Models;
using RemCtrl.Service;
using System.Diagnostics;

namespace RemCtrl.Pages
{
    public partial class SystemInfoPage : ContentPage
    {
        public SystemInfoPage()
        {
            InitializeComponent();

            // Подписываемся на события получения системной информации
            Client.SystemInfoReceived += OnSystemInfoReceived;
            Client.CpuInfoReceived += OnCpuInfoReceived;
            Client.RamInfoReceived += OnRamInfoReceived;
            Client.GpuInfoReceived += OnGpuInfoReceived;
            Client.MotherboardInfoReceived += OnMotherboardInfoReceived;
            Client.StorageInfoReceived += OnStorageInfoReceived;
            Client.ConnectionStateChanged += OnConnectionStateChanged;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            if (Client.IsConnected)
            {
                _ = LoadSystemInfo();
            }
            else
            {
                ShowDisconnectedState();
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();

            // Отписываемся от событий
            Client.SystemInfoReceived -= OnSystemInfoReceived;
            Client.CpuInfoReceived -= OnCpuInfoReceived;
            Client.RamInfoReceived -= OnRamInfoReceived;
            Client.GpuInfoReceived -= OnGpuInfoReceived;
            Client.MotherboardInfoReceived -= OnMotherboardInfoReceived;
            Client.StorageInfoReceived -= OnStorageInfoReceived;
            Client.ConnectionStateChanged -= OnConnectionStateChanged;
        }

        private async Task LoadSystemInfo()
        {
            try
            {
                // Показываем состояние загрузки
                systemName.Text = "Loading system information...";

                // Запрашиваем всю системную информацию
                await Client.RequestAllSystemInfo();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load system information: {ex.Message}", "OK");
            }
        }

        private void OnSystemInfoReceived(SystemInfo systemInfo)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try
                {
                    // Обновляем основную информацию о системе
                    systemName.Text = $"{systemInfo.SystemName} ({systemInfo.UserName})";

                    // Обновляем информацию о процессоре
                    if (systemInfo.CPU != null)
                    {
                        cpuInfo.Text = $"{systemInfo.CPU.Name}\n" +
                                     $"{systemInfo.CPU.Cores} cores, {systemInfo.CPU.numerOfLogicalProcessor} threads\n" +
                                     $"{systemInfo.CPU.MaxClockSpeed} MHz";
                    }

                    // Обновляем информацию о памяти
                    if (systemInfo.RAM != null)
                    {
                        ramSize.Text = $"{systemInfo.RAM.TotalMemory} GB\n" +
                                     $"{systemInfo.RAM.Speed} MHz\n" +
                                     $"{systemInfo.RAM.Manufacturer}";
                    }

                    // Обновляем информацию о материнской плате
                    if (systemInfo.Motherboard != null)
                    {
                        motherboardModel.Text = $"{systemInfo.Motherboard.Manufacturer}\n" +
                                             $"{systemInfo.Motherboard.Model}";
                    }

                    // Обновляем информацию о видеокарте
                    if (systemInfo.GPU != null)
                    {
                        gpuInfo.Text = $"{systemInfo.GPU.Name}\n" +
                                     $"{systemInfo.GPU.MemorySize} MB VRAM\n" +
                                     $"{systemInfo.GPU.Driver}";
                    }

                    // Обновляем информацию о хранилище
                    if (systemInfo.Storage != null)
                    {
                        this.storageInfo.Text = $"{systemInfo.Storage.Name}\n" +
                                          $"{systemInfo.Storage.Size} GB\n" +
                                          $"{systemInfo.Storage.Interface}\n";
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error updating UI with system info: {ex.Message}");
                }
            });
        }

        private void OnCpuInfoReceived(CPUInfo cpuInfo)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                this.cpuInfo.Text = $"{cpuInfo.Name}\n" +
                                  $"{cpuInfo.Cores} cores, {cpuInfo.numerOfLogicalProcessor} threads\n" +
                                  $"{cpuInfo.MaxClockSpeed} MHz";
            });
        }

        private void OnRamInfoReceived(RAMInfo ramInfo)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                ramSize.Text = $"{ramInfo.TotalMemory} GB\n" +
                             $"{ramInfo.Speed} MHz\n" +
                             $"{ramInfo.Manufacturer}";
            });
        }

        private void OnGpuInfoReceived(GPUInfo gpuInfo)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                this.gpuInfo.Text = $"{gpuInfo.Name}\n" +
                                  $"{gpuInfo.MemorySize} MB VRAM\n" +
                                  $"{gpuInfo.Driver}";
            });
        }

        private void OnMotherboardInfoReceived(MotherboardInfo motherboardInfo)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                this.motherboardModel.Text = $"{motherboardInfo.Manufacturer}\n" +
                                          $"{motherboardInfo.Model}";
            });
        }

        private void OnStorageInfoReceived(StorageInfo storageInfo)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                this.storageInfo.Text = $"{storageInfo.Name}\n" +
                                          $"{storageInfo.Size} GB\n" +
                                          $"{storageInfo.Interface}\n";
            });
        }

        private void OnConnectionStateChanged(bool isConnected)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (!isConnected)
                {
                    ShowDisconnectedState();
                }
            });
        }

        private void ShowDisconnectedState()
        {
            systemName.Text = "Disconnected from PC";
            cpuInfo.Text = "Not available";
            ramSize.Text = "Not available";
            motherboardModel.Text = "Not available";
            gpuInfo.Text = "Not available";
        }

        // Обработчик для кнопки обновления (если она есть в XAML)
        private async void OnRefreshClicked(object sender, EventArgs e)
        {
            if (Client.IsConnected)
            {
                await LoadSystemInfo();
            }
            else
            {
                await DisplayAlert("Error", "Not connected to PC", "OK");
            }
        }
    }
}
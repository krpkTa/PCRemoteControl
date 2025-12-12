using RemCtrl.Models;
using RemCtrl.Service;
using System.Diagnostics;

namespace RemCtrl.Pages
{
    public partial class SystemInfoPage : ContentPage
    {
        private bool _isInitialized = false;

        public SystemInfoPage()
        {
            try
            {
                InitializeComponent();
                _isInitialized = true;

                if (systemName == null || cpuInfo == null || ramSize == null)
                {
                    throw new InvalidOperationException("XAML элементы не найдены. Проверьте SystemInfoPage.xaml");
                }

                Client.SystemInfoReceived += OnSystemInfoReceived;
                Client.CpuInfoReceived += OnCpuInfoReceived;
                Client.RamInfoReceived += OnRamInfoReceived;
                Client.GpuInfoReceived += OnGpuInfoReceived;
                Client.MotherboardInfoReceived += OnMotherboardInfoReceived;
                Client.StorageInfoReceived += OnStorageInfoReceived;
                Client.ConnectionStateChanged += OnConnectionStateChanged;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка инициализации SystemInfoPage: {ex.Message}");
                throw;
            }
        }

        protected override void OnAppearing()
        {
            if (!_isInitialized)
                return;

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
                systemName.Text = "Loading system information...";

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
                    systemName.Text = $"{systemInfo.SystemName} ({systemInfo.UserName})";

                    if (systemInfo.CPU != null)
                    {
                        cpuInfo.Text = $"{systemInfo.CPU.Name}\n" +
                                     $"{systemInfo.CPU.Cores} cores, {systemInfo.CPU.numerOfLogicalProcessor} threads\n" +
                                     $"{systemInfo.CPU.MaxClockSpeed} MHz";
                    }
                    
                    if (systemInfo.RAM != null)
                    {
                        ramSize.Text = $"{systemInfo.RAM.TotalMemory} GB\n" +
                                     $"{systemInfo.RAM.Speed} MHz\n" +
                                     $"{systemInfo.RAM.Manufacturer}";
                    }

                    if (systemInfo.Motherboard != null)
                    {
                        motherboardModel.Text = $"{systemInfo.Motherboard.Manufacturer}\n" +
                                             $"{systemInfo.Motherboard.Model}";
                    }

                    if (systemInfo.GPU != null)
                    {
                        gpuInfo.Text = $"{systemInfo.GPU.Name}\n" +
                                     $"{systemInfo.GPU.MemorySize} MB VRAM\n" +
                                     $"{systemInfo.GPU.Driver}";
                    }

                    if (systemInfo.Storage != null)
                    {
                        storageInfo.Text = $"{systemInfo.Storage.Name}\n" +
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
    }
}
using RemCtrl.Models;
using System;
using System.Management;
using System.Collections.Generic;
using System.Linq;

namespace RemCtrl.Service
{
    public class HardwareInfoService
    {
        public CPUInfo _cpuInfo;
        private GPUInfo _gpuInfo;
        private MotherboardInfo _motherboardInfo;
        private RAMInfo _ramInfo;
        private StorageInfo _storageInfo;

        public CPUInfo GetProcessorInfo()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        _cpuInfo = new CPUInfo
                        {
                            Name = obj["Name"]?.ToString()?.Trim() ?? "Unknown",
                            Manufacturer = obj["Manufacturer"]?.ToString() ?? "Unknown",
                            Cores = Convert.ToInt32(obj["NumberOfCores"]),
                            numerOfLogicalProcessor = Convert.ToInt32(obj["NumberOfLogicalProcessors"]),
                            MaxClockSpeed = Convert.ToDouble(obj["MaxClockSpeed"]),
                            Architecture = Convert.ToInt32(obj["Architecture"])
                        };
                        return _cpuInfo;
                    }
                }
            }
            catch (Exception ex)
            {
                // Логирование ошибки
                System.Diagnostics.Debug.WriteLine($"Error getting CPU info: {ex.Message}");
            }

            return new CPUInfo { Name = "Unknown", Manufacturer = "Unknown" };
        }

        public GPUInfo GetGraphicsInfo()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string name = obj["Name"]?.ToString() ?? "Unknown";
                        // Пропускаем базовые видеоадаптеры
                        if (!name.Contains("Base Video") && !string.IsNullOrEmpty(name))
                        {
                            _gpuInfo = new GPUInfo
                            {
                                Name = name,
                                MemorySize = Convert.ToInt32(Convert.ToUInt64(obj["AdapterRAM"]) / (1024 * 1024)),
                                Driver = obj["DriverVersion"]?.ToString() ?? "Unknown"
                            };
                            return _gpuInfo;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting GPU info: {ex.Message}");
            }

            return new GPUInfo { Name = "Unknown", MemorySize = 0, Driver = "Unknown" };
        }

        public List<GPUInfo> GetAllGraphicsInfo()
        {
            var gpus = new List<GPUInfo>();
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string name = obj["Name"]?.ToString() ?? "Unknown";
                        if (!name.Contains("Base Video") && !string.IsNullOrEmpty(name))
                        {
                            gpus.Add(new GPUInfo
                            {
                                Name = name,
                                MemorySize = Convert.ToInt32(Convert.ToUInt64(obj["AdapterRAM"]) / (1024 * 1024)),
                                Driver = obj["DriverVersion"]?.ToString() ?? "Unknown"
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting all GPU info: {ex.Message}");
            }

            return gpus;
        }

        public MotherboardInfo GetMotherboardInfo()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_BaseBoard"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        _motherboardInfo = new MotherboardInfo
                        {
                            Manufacturer = obj["Manufacturer"]?.ToString() ?? "Unknown",
                            Model = obj["Product"]?.ToString() ?? "Unknown"
                        };
                        return _motherboardInfo;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting motherboard info: {ex.Message}");
            }

            return new MotherboardInfo { Manufacturer = "Unknown", Model = "Unknown" };
        }

        public RAMInfo GetMemoryInfo()
        {
            try
            {
                ulong totalMemory = 0;
                double speed = 0;
                string manufacturer = "Unknown";

                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory"))
                {
                    var memoryModules = searcher.Get().Cast<ManagementObject>().ToList();

                    foreach (ManagementObject obj in memoryModules)
                    {
                        totalMemory += Convert.ToUInt64(obj["Capacity"]);

                        if (speed == 0)
                        {
                            speed = Convert.ToDouble(obj["Speed"] ?? 0);
                            manufacturer = obj["Manufacturer"]?.ToString() ?? "Unknown";
                        }
                    }

                    _ramInfo = new RAMInfo
                    {
                        TotalMemory = totalMemory / (1024 * 1024 * 1024),
                        Speed = speed,
                        Manufacturer = manufacturer
                    };
                    return _ramInfo;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting RAM info: {ex.Message}");
            }

            return new RAMInfo { TotalMemory = 0, Speed = 0, Manufacturer = "Unknown" };
        }

        public StorageInfo GetStorageInfo()
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        _storageInfo = new StorageInfo
                        {
                            Name = obj["Model"]?.ToString()?.Trim() ?? "Unknown",
                            Type = obj["MediaType"]?.ToString() ?? "Unknown",
                            Size = Convert.ToInt32(Convert.ToUInt64(obj["Size"]) / (1024 * 1024 * 1024)),
                            Interface = obj["InterfaceType"]?.ToString() ?? "Unknown"
                        };
                        return _storageInfo;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting storage info: {ex.Message}");
            }

            return new StorageInfo { Name = "Unknown", Type = "Unknown", Size = 0, Interface = "Unknown" };
        }

        public List<StorageInfo> GetAllStorageInfo()
        {
            var storageList = new List<StorageInfo>();
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        storageList.Add(new StorageInfo
                        {
                            Name = obj["Model"]?.ToString()?.Trim() ?? "Unknown",
                            Type = obj["MediaType"]?.ToString() ?? "Unknown",
                            Size = Convert.ToInt32(Convert.ToUInt64(obj["Size"]) / (1024 * 1024 * 1024)),
                            Interface = obj["InterfaceType"]?.ToString() ?? "Unknown"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting all storage info: {ex.Message}");
            }

            return storageList;
        }

        public void RefreshAllInfo()
        {
            GetProcessorInfo();
            GetGraphicsInfo();
            GetMotherboardInfo();
            GetMemoryInfo();
            GetStorageInfo();
        }
    }
}
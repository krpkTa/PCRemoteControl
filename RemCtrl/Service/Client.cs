using RemCtrl.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace RemCtrl.Service
{
    public class Client
    {
        private static TcpClient _tcpClient;
        private static NetworkStream _networkStream;
        private static bool _isConnected = false;
        private static CancellationTokenSource _cancellationTokenSource;

        public static event Action<string> StatusChanged;
        public static event Action<string> MessageReceived;
        public static event Action<bool> ConnectionStateChanged;
        public static event Action<byte[]> ScreenDataReceived;

        public static event Action<SystemInfo> SystemInfoReceived;
        public static event Action<CPUInfo> CpuInfoReceived;
        public static event Action<RAMInfo> RamInfoReceived;
        public static event Action<GPUInfo> GpuInfoReceived;
        public static event Action<MotherboardInfo> MotherboardInfoReceived;
        public static event Action<StorageInfo> StorageInfoReceived;

        public static bool IsConnected => _isConnected && _tcpClient?.Connected == true;

        public static async Task<bool> ConnectToServer(string serverIp, int port = 8080)
        {
            try
            {
                _cancellationTokenSource = new CancellationTokenSource();
                _tcpClient = new TcpClient();

                StatusChanged?.Invoke($"Connecting to {serverIp}:{port}...");
                Debug.WriteLine($"Connecting to {serverIp}:{port}...");

                // Устанавливаем таймаут подключения
                var connectTask = _tcpClient.ConnectAsync(serverIp, port);
                var timeoutTask = Task.Delay(10000); // 10 секунд

                var completedTask = await Task.WhenAny(connectTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    _tcpClient?.Close();
                    throw new TimeoutException("Connection timeout after 10 seconds");
                }

                await connectTask; // Проверяем исключения

                _networkStream = _tcpClient.GetStream();
                _isConnected = true;

                ConnectionStateChanged?.Invoke(true);
                StatusChanged?.Invoke("Connected to PC");
                Debug.WriteLine("Connected to server");

                // Запускаем прослушивание в отдельном потоке
                _ = Task.Run(() => ListenForServerMessages(_cancellationTokenSource.Token));

                return true;
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke($"Connection failed: {ex.Message}");
                Debug.WriteLine($"Connection failed: {ex.Message}");
                Disconnect();
                return false;
            }
        }
        public static async Task SendKeyChar(string character)
        {
            await SendCommand($"KEYBOARD_CHAR:{character}");
        }

        public static async Task SendKeyDown(string key)
        {
            await SendCommand($"KEYBOARD_KEYDOWN:{key}");
        }

        public static async Task SendKeyUp(string key)
        {
            await SendCommand($"KEYBOARD_KEYUP:{key}");
        }
        public static async Task SendCommand(string command)
        {
            if (!IsConnected || _networkStream?.CanWrite != true)
            {
                StatusChanged?.Invoke("Not connected to server");
                return;
            }

            try
            {
                byte[] data = Encoding.UTF8.GetBytes(command);
                await _networkStream.WriteAsync(data, 0, data.Length);
                await _networkStream.FlushAsync();
                Debug.WriteLine($"Sent command: {command}");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke($"Send error: {ex.Message}");
                Debug.WriteLine($"Send error: {ex.Message}");
                Disconnect();
            }
        }

        public static async Task RequestScreen()
        {
            await SendCommand("GET_SCREEN");
        }

        public static async Task SendPing()
        {
            await SendCommand("PING");
        }

        private static bool _isScreenSharingMode = false;

        private static async Task ListenForServerMessages(CancellationToken cancellationToken)
        {
            try
            {
                while (IsConnected && !cancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        if (_networkStream.DataAvailable)
                        {
                            if (_isScreenSharingMode)
                            {
                                // В режиме screen sharing читаем только бинарные данные
                                await ReadScreenData(cancellationToken);
                            }
                            else
                            {
                                // Читаем текстовые сообщения
                                string textMessage = await TryReadTextMessage(cancellationToken);
                                if (!string.IsNullOrEmpty(textMessage))
                                {
                                    MessageReceived?.Invoke(textMessage);
                                    Debug.WriteLine($"Received text message: {textMessage}");

                                    // Обрабатываем команды переключения режимов
                                    if (textMessage == "SCREEN_SHARE_STARTED")
                                    {
                                        _isScreenSharingMode = true;
                                        Debug.WriteLine("Switched to screen sharing mode");
                                    }
                                    else if (textMessage == "SCREEN_SHARE_STOPPED")
                                    {
                                        _isScreenSharingMode = false;
                                        Debug.WriteLine("Switched to normal mode");
                                    }

                                    ProcessSystemInfoMessage(textMessage);
                                }
                            }
                        }
                        else
                        {
                            await Task.Delay(10, cancellationToken);
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        Debug.WriteLine($"Message processing error: {ex.Message}");
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine("Listening cancelled");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke($"Connection error: {ex.Message}");
                Debug.WriteLine($"Connection error: {ex.Message}");
            }
            finally
            {
                _isScreenSharingMode = false;
                Disconnect();
            }
        }

        private static void ProcessSystemInfoMessage(string message)
        {
            try
            {
                if (message.StartsWith("SYSTEM_INFO_ALL:"))
                {
                    string json = message.Substring("SYSTEM_INFO_ALL:".Length);
                    var systemInfo = JsonSerializer.Deserialize<SystemInfo>(json, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });
                    SystemInfoReceived?.Invoke(systemInfo);
                    Debug.WriteLine("Received complete system info");
                }
                else if (message.StartsWith("SYSTEM_INFO_CPU:"))
                {
                    string json = message.Substring("SYSTEM_INFO_CPU:".Length);
                    var cpuInfo = JsonSerializer.Deserialize<CPUInfo>(json, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });
                    CpuInfoReceived?.Invoke(cpuInfo);
                    Debug.WriteLine("Received CPU info");
                }
                else if (message.StartsWith("SYSTEM_INFO_RAM:"))
                {
                    string json = message.Substring("SYSTEM_INFO_RAM:".Length);
                    var ramInfo = JsonSerializer.Deserialize<RAMInfo>(json, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });
                    RamInfoReceived?.Invoke(ramInfo);
                    Debug.WriteLine("Received RAM info");
                }
                else if (message.StartsWith("SYSTEM_INFO_GPU:"))
                {
                    string json = message.Substring("SYSTEM_INFO_GPU:".Length);
                    var gpuInfo = JsonSerializer.Deserialize<GPUInfo>(json, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });
                    GpuInfoReceived?.Invoke(gpuInfo);
                    Debug.WriteLine("Received GPU info");
                }
                else if (message.StartsWith("SYSTEM_INFO_MOTHERBOARD:"))
                {
                    string json = message.Substring("SYSTEM_INFO_MOTHERBOARD:".Length);
                    var motherboardInfo = JsonSerializer.Deserialize<MotherboardInfo>(json, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });
                    MotherboardInfoReceived?.Invoke(motherboardInfo);
                    Debug.WriteLine("Received motherboard info");
                }
                else if (message.StartsWith("SYSTEM_INFO_STORAGE:"))
                {
                    string json = message.Substring("SYSTEM_INFO_STORAGE:".Length);
                    var storageInfo = JsonSerializer.Deserialize<StorageInfo>(json, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });
                    StorageInfoReceived?.Invoke(storageInfo);
                    Debug.WriteLine("Received storage info");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error processing system info message: {ex.Message}");
            }
        }

        public static async Task RequestAllSystemInfo()
        {
            await SendCommand("SYSTEM_INFO_GET_ALL");
        }

        public static async Task RequestCpuInfo()
        {
            await SendCommand("SYSTEM_INFO_GET_CPU");
        }

        public static async Task RequestRamInfo()
        {
            await SendCommand("SYSTEM_INFO_GET_RAM");
        }

        public static async Task RequestGpuInfo()
        {
            await SendCommand("SYSTEM_INFO_GET_GPU");
        }

        public static async Task RequestMotherboardInfo()
        {
            await SendCommand("SYSTEM_INFO_GET_MOTHERBOARD");
        }

        public static async Task RequestStorageInfo()
        {
            await SendCommand("SYSTEM_INFO_GET_STORAGE");
        }

        public static async Task RefreshSystemInfo()
        {
            await SendCommand("SYSTEM_INFO_REFRESH");
        }

        public static async Task StartScreenShare()
        {
            _isScreenSharingMode = true;
            await SendCommand("START_SCREEN_SHARE");
        }

        public static async Task StopScreenShare()
        {
            _isScreenSharingMode = false;
            await SendCommand("STOP_SCREEN_SHARE");
        }

        public static void Disconnect()
        {
            _isScreenSharingMode = false;
            _isConnected = false;
            _cancellationTokenSource?.Cancel();

            try
            {
                _networkStream?.Close();
                _tcpClient?.Close();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Disconnect error: {ex.Message}");
            }

            ConnectionStateChanged?.Invoke(false);
            StatusChanged?.Invoke("Disconnected from PC");
            Debug.WriteLine("Disconnected from server");
        }
        private static async Task<string> TryReadTextMessage(CancellationToken cancellationToken)
        {
            try
            {
                if (!_networkStream.DataAvailable) return null;

                byte[] buffer = new byte[1024];
                int bytesRead = await _networkStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);

                if (bytesRead == 0)
                {
                    Debug.WriteLine("Server disconnected during text read");
                    return null;
                }

                string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                return message;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Text message read error: {ex.Message}");
                return null;
            }
        }

        private static async Task ReadScreenData(CancellationToken cancellationToken)
        {
            try
            {
                // Читаем размер данных (4 байта) с таймаутом
                byte[] sizeBuffer = new byte[4];
                int sizeBytesRead = await ReadWithTimeout(_networkStream, sizeBuffer, 4, 5000, cancellationToken);

                if (sizeBytesRead != 4)
                {
                    Debug.WriteLine("Failed to read screen data size");
                    return;
                }

                int dataSize = BitConverter.ToInt32(sizeBuffer, 0);

                if (dataSize <= 0 || dataSize > 10 * 1024 * 1024) // 10MB максимум
                {
                    Debug.WriteLine($"Invalid screen data size: {dataSize}");
                    return;
                }

                Debug.WriteLine($"Reading screen data: {dataSize} bytes");

                // Читаем данные экрана с таймаутом
                byte[] screenData = new byte[dataSize];
                int dataBytesRead = await ReadWithTimeout(_networkStream, screenData, dataSize, 10000, cancellationToken);

                if (dataBytesRead == dataSize)
                {
                    ScreenDataReceived?.Invoke(screenData);
                    Debug.WriteLine($"Successfully received screen data: {dataSize} bytes");
                }
                else
                {
                    Debug.WriteLine($"Incomplete screen data: {dataBytesRead}/{dataSize} bytes");
                }
            }
            catch (TimeoutException)
            {
                Debug.WriteLine("Screen data read timeout");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Screen data read error: {ex.Message}");
            }
        }

        // Вспомогательный метод для чтения с таймаутом
        private static async Task<int> ReadWithTimeout(NetworkStream stream, byte[] buffer, int count, int timeoutMs, CancellationToken cancellationToken)
        {
            var readTask = ReadExactlyAsync(stream, buffer, count, cancellationToken);
            var timeoutTask = Task.Delay(timeoutMs, cancellationToken);

            var completedTask = await Task.WhenAny(readTask, timeoutTask);

            if (completedTask == timeoutTask)
            {
                throw new TimeoutException($"Read operation timed out after {timeoutMs}ms");
            }

            return await readTask;
        }

        // Вспомогательный метод для чтения точного количества байт
        private static async Task<int> ReadExactlyAsync(NetworkStream stream, byte[] buffer, int count, CancellationToken cancellationToken)
        {
            int totalRead = 0;
            while (totalRead < count && !cancellationToken.IsCancellationRequested)
            {
                int bytesRead = await stream.ReadAsync(buffer, totalRead, count - totalRead, cancellationToken);
                if (bytesRead == 0)
                {
                    break; // Соединение закрыто
                }
                totalRead += bytesRead;
            }
            return totalRead;
        }

        public static async Task SendKeyPress(string key)
        {
            await SendCommand($"KEYBOARD_PRESS:{key}");
        }

        public static async Task SendText(string text)
        {
            await SendCommand($"KEYBOARD_TYPE:{text}");
        }

        public static async Task SendKeyCombination(string combination)
        {
            await SendCommand($"KEYBOARD_COMBINATION:{combination}");
        }

        public static async Task SendBackspace()
        {
            await SendCommand("KEYBOARD_BACKSPACE");
        }

        public static async Task SendEnter()
        {
            await SendCommand("KEYBOARD_ENTER");
        }

        public static async Task SendEscape()
        {
            await SendCommand("KEYBOARD_ESCAPE");
        }

        public static async Task SendTab()
        {
            await SendCommand("KEYBOARD_TAB");
        }

        public static async Task SendWindowsKey()
        {
            await SendCommand("KEYBOARD_WINDOWS");
        }

        public static async Task SendAltTab()
        {
            await SendCommand("KEYBOARD_ALT_TAB");
        }

        public static async Task SendCtrlAltDelete()
        {
            await SendCommand("KEYBOARD_CTRL_ALT_DELETE");
        }

        // Дополнительные удобные методы
        public static async Task SendCtrlC()
        {
            await SendKeyCombination("CONTROL+C");
        }

        public static async Task SendCtrlV()
        {
            await SendKeyCombination("CONTROL+V");
        }

        public static async Task SendCtrlX()
        {
            await SendKeyCombination("CONTROL+X");
        }

        public static async Task SendCtrlZ()
        {
            await SendKeyCombination("CONTROL+Z");
        }

        public static async Task SendCtrlA()
        {
            await SendKeyCombination("CONTROL+A");
        }

        public static async Task SendCtrlS()
        {
            await SendKeyCombination("CONTROL+S");
        }

        public static async Task SendAltF4()
        {
            await SendKeyCombination("ALT+F4");
        }

    }
}
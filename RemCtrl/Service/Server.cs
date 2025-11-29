using RemCtrl.Controllers;
using RemCtrl.Models;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace RemCtrl.Service
{
    public class Server
    {
        private static TcpListener _listener;
        private static TcpClient _connectedClient;
        private static NetworkStream _stream;
        private static bool _isRunning;
        private const int PORT = 8080;

        private static ScreenCaptureService _screenCapture;
        private static CancellationTokenSource _screenCaptureCancellation;
        private static bool _isScreenSharing = false;

        private static HardwareInfoService _hardwareInfoService = new HardwareInfoService();

        public static event Action<string> StatusChanged;
        public static event Action<string> CommandReceived;
        public static event Action<string> ClientConnected;
        public static event Action<string> ClientDisconnected;

        public static async Task StartServer()
        {
            try
            {
                Debug.WriteLine($"[SERVER] Initializing server on port {PORT}...");

                _listener = new TcpListener(IPAddress.Any, PORT);
                _listener.Start();
                _isRunning = true;

                _screenCapture = new ScreenCaptureService();
                _screenCaptureCancellation = new CancellationTokenSource();

                // Инициализируем системную информацию при старте сервера
                _hardwareInfoService.RefreshAllInfo();

                Debug.WriteLine($"[SERVER] ✓ Server successfully started on port {PORT}");
                Debug.WriteLine($"[SERVER] System information initialized");

                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        Debug.WriteLine($"[SERVER]   - {ip}");
                    }
                }

                Debug.WriteLine($"[SERVER] Starting to listen for client connections...");
                _ = Task.Run(ListenForClients);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SERVER] ✗ Failed to start server: {ex.Message}");
                Debug.WriteLine($"[SERVER] Stack trace: {ex.StackTrace}");
            }
        }

        public static void StopServer()
        {
            Debug.WriteLine($"[SERVER] Stopping server...");
            _isRunning = false;
            _screenCaptureCancellation?.Cancel();
            _stream?.Close();
            _connectedClient?.Close();
            _listener?.Stop();
            Debug.WriteLine($"[SERVER] ✓ Server stopped");
        }

        static async Task ListenForClients()
        {
            Debug.WriteLine($"[LISTENER] Listener thread started");

            while (_isRunning)
            {
                try
                {
                    Debug.WriteLine($"[LISTENER] Waiting for client connection on port {PORT}...");

                    _connectedClient = await _listener.AcceptTcpClientAsync();
                    _stream = _connectedClient.GetStream();

                    var clientEndPoint = _connectedClient.Client.RemoteEndPoint as IPEndPoint;
                    Debug.WriteLine($"[LISTENER] ✓ New client connected from {clientEndPoint?.Address}:{clientEndPoint?.Port}");

                    Debug.WriteLine($"[LISTENER] Sending SERVER_READY to client...");
                    await SendMessageToClient("SERVER_READY");

                    Debug.WriteLine($"[LISTENER] Starting command listener for client...");
                    _ = Task.Run(ListenForCommands);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[LISTENER] ✗ Connection error: {ex.Message}");
                    if (ex.InnerException != null)
                    {
                        Debug.WriteLine($"[LISTENER] Inner exception: {ex.InnerException.Message}");
                    }
                    await Task.Delay(2000);
                }
            }

            Debug.WriteLine($"[LISTENER] Listener thread stopped");
        }

        static async Task ListenForCommands()
        {
            byte[] buffer = new byte[1024];
            Debug.WriteLine($"[COMMAND LISTENER] Command listener started");

            try
            {
                while (_connectedClient?.Connected == true && _isRunning)
                {
                    try
                    {
                        Debug.WriteLine($"[COMMAND LISTENER] Waiting for command data...");
                        int bytesRead = await _stream.ReadAsync(buffer, 0, buffer.Length);

                        if (bytesRead == 0)
                        {
                            Debug.WriteLine($"[COMMAND LISTENER] Client disconnected (0 bytes read)");
                            break;
                        }

                        string command = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        Debug.WriteLine($"[COMMAND LISTENER] ✓ Received {bytesRead} bytes: '{command}'");

                        Debug.WriteLine($"[COMMAND LISTENER] Executing command...");
                        await ExecuteCommand(command);
                    }
                    catch (IOException ioEx)
                    {
                        Debug.WriteLine($"[COMMAND LISTENER] ✗ IO Error reading command: {ioEx.Message}");
                        break;
                    }
                    catch (ObjectDisposedException)
                    {
                        Debug.WriteLine($"[COMMAND LISTENER] Stream was disposed, stopping listener");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[COMMAND LISTENER] ✗ Command processing error: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"[COMMAND LISTENER] Inner exception: {ex.InnerException.Message}");
                }
            }
            finally
            {
                Debug.WriteLine($"[COMMAND LISTENER] Cleaning up command listener...");
                StopScreenSharing();

                try
                {
                    _stream?.Close();
                    _connectedClient?.Close();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[COMMAND LISTENER] Error during cleanup: {ex.Message}");
                }

                _connectedClient = null;
                _stream = null;
                Debug.WriteLine($"[COMMAND LISTENER] Command listener stopped");
            }
        }

        private static async Task ExecuteCommand(string command)
        {
            string cleanCommand = command.Trim();
            Debug.WriteLine($"[COMMAND EXECUTOR] Processing command: '{cleanCommand}'");

            try
            {
                if (cleanCommand.StartsWith("MOUSE_", StringComparison.OrdinalIgnoreCase))
                {
                    await ExecuteMouseCommand(command);
                    return;
                }

                if (cleanCommand.StartsWith("AUDIO_", StringComparison.OrdinalIgnoreCase))
                {
                    await ExecuteAudioCommand(command);
                    return;
                }

                if (cleanCommand.StartsWith("SYSTEM_INFO_", StringComparison.OrdinalIgnoreCase))
                {
                    await ExecuteSystemInfoCommand(command);
                    return;
                }

                if (cleanCommand.StartsWith("KEYBOARD_", StringComparison.OrdinalIgnoreCase))
                {
                    await ExecuteKeyboardCommand(command);
                    return;
                }

                switch (cleanCommand.ToUpper())
                {
                    case "GET_SCREEN":
                        Debug.WriteLine($"[COMMAND EXECUTOR] Executing GET_SCREEN command");
                        await CaptureAndSendScreen();
                        break;

                    case "START_SCREEN_SHARE":
                        Debug.WriteLine($"[COMMAND EXECUTOR] Executing START_SCREEN_SHARE command");
                        StartScreenSharing();
                        await SendMessageToClient("SCREEN_SHARE_STARTED");
                        Debug.WriteLine($"[COMMAND EXECUTOR] ✓ Screen share started and client notified");
                        break;

                    case "STOP_SCREEN_SHARE":
                        Debug.WriteLine($"[COMMAND EXECUTOR] Executing STOP_SCREEN_SHARE command");
                        StopScreenSharing();
                        await SendMessageToClient("SCREEN_SHARE_STOPPED");
                        Debug.WriteLine($"[COMMAND EXECUTOR] ✓ Screen share stopped and client notified");
                        break;

                    case "PING":
                        Debug.WriteLine($"[COMMAND EXECUTOR] Executing PING command");
                        await SendMessageToClient("PONG");
                        Debug.WriteLine($"[COMMAND EXECUTOR] ✓ PONG sent to client");
                        break;

                    default:
                        Debug.WriteLine($"[COMMAND EXECUTOR] ✗ Unknown command: '{cleanCommand}'");
                        await SendMessageToClient($"UNKNOWN_COMMAND:{cleanCommand}");
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[COMMAND EXECUTOR] ✗ Error executing command '{cleanCommand}': {ex.Message}");
                await SendMessageToClient($"COMMAND_ERROR:{ex.Message}");
            }
        }

        private static async Task ExecuteAudioCommand(string command)
        {
            try
            {
                var parts = command.Split(':');
                if (parts.Length < 1) return;

                var audioCommand = parts[0];
                var parameter = parts.Length > 1 ? parts[1] : null;

                Debug.WriteLine($"[AUDIO] Executing audio command: {audioCommand} with parameter: {parameter}");

                if (audioCommand.Equals("AUDIO_SOUND_TOGGLE", StringComparison.OrdinalIgnoreCase))
                {
                    if (bool.TryParse(parameter, out bool soundState))
                    {
                        AudioController.SetSoundState(soundState);
                        await SendMessageToClient($"AUDIO_SOUND_TOGGLED:{soundState}");
                    }
                }
                else if (audioCommand.Equals("AUDIO_NEXT", StringComparison.OrdinalIgnoreCase))
                {
                    AudioController.PlayNext();
                    await SendMessageToClient("AUDIO_NEXT_EXECUTED");
                }
                else if (audioCommand.Equals("AUDIO_VOLUME_SET", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(parameter, out int volume))
                    {
                        AudioController.SetVolume(volume);
                        await SendMessageToClient($"AUDIO_VOLUME_SET:{volume}");
                    }
                }
                else if (audioCommand.Equals("AUDIO_VOLUME_UP", StringComparison.OrdinalIgnoreCase))
                {
                    AudioController.VolumeUp();
                    var newVolumeUp = AudioController.GetCurrentVolume();
                    await SendMessageToClient($"AUDIO_VOLUME_CHANGED:{newVolumeUp}");
                }
                else if (audioCommand.Equals("AUDIO_VOLUME_DOWN", StringComparison.OrdinalIgnoreCase))
                {
                    AudioController.VolumeDown();
                    var newVolumeDown = AudioController.GetCurrentVolume();
                    await SendMessageToClient($"AUDIO_VOLUME_CHANGED:{newVolumeDown}");
                }
                else if (audioCommand.Equals("AUDIO_PLAY_PAUSE", StringComparison.OrdinalIgnoreCase))
                {
                    if (bool.TryParse(parameter, out bool playState))
                    {
                        AudioController.SetPlayState(playState);
                        await SendMessageToClient($"AUDIO_PLAY_STATE:{playState}");
                    }
                }
                else if (audioCommand.Equals("AUDIO_MUTE_TOGGLE", StringComparison.OrdinalIgnoreCase))
                {
                    if (bool.TryParse(parameter, out bool muteState))
                    {
                        AudioController.SetMuteState(muteState);
                        await SendMessageToClient($"AUDIO_MUTE_STATE:{muteState}");
                    }
                }
                else
                {
                    Debug.WriteLine($"[AUDIO] Unknown audio command: {audioCommand}");
                    await SendMessageToClient($"UNKNOWN_AUDIO_COMMAND:{audioCommand}");
                }

                Debug.WriteLine($"[AUDIO] ✓ Audio command executed: {command}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AUDIO] ✗ Error executing audio command '{command}': {ex.Message}");
                await SendMessageToClient($"AUDIO_COMMAND_ERROR:{ex.Message}");
            }
        }

        private static async Task ExecuteMouseCommand(string command)
        {
            try
            {
                Debug.WriteLine($"[MOUSE] Executing mouse command: {command}");

                var parts = command.Split(':');
                if (parts.Length < 1) return;

                var mouseCommand = parts[0];

                if (mouseCommand.Equals("MOUSE_MOVE_RELATIVE", StringComparison.OrdinalIgnoreCase))
                {
                    if (parts.Length >= 2)
                    {
                        var coords = parts[1].Split(',');
                        if (coords.Length == 2 &&
                            int.TryParse(coords[0], out int deltaX) &&
                            int.TryParse(coords[1], out int deltaY))
                        {
                            MouseController.MoveCursorRelative(deltaX, deltaY);
                            await SendMessageToClient("MOUSE_MOVED_RELATIVE");
                        }
                    }
                }
                else if (mouseCommand.Equals("MOUSE_MOVE_ABSOLUTE", StringComparison.OrdinalIgnoreCase))
                {
                    if (parts.Length >= 2)
                    {
                        var coords = parts[1].Split(',');
                        if (coords.Length == 2 &&
                            int.TryParse(coords[0], out int x) &&
                            int.TryParse(coords[1], out int y))
                        {
                            MouseController.MoveCursorAbsolute(x, y);
                            await SendMessageToClient("MOUSE_MOVED_ABSOLUTE");
                        }
                    }
                }
                else if (mouseCommand.Equals("MOUSE_FORCE_UPDATE", StringComparison.OrdinalIgnoreCase))
                {
                    var pos = MouseController.GetCurrentPosition();
                    MouseController.MoveCursorAbsolute(pos.X, pos.Y);
                    await SendMessageToClient("CURSOR_UPDATED");
                }
                else if (mouseCommand.Equals("MOUSE_LEFT_CLICK", StringComparison.OrdinalIgnoreCase))
                {
                    MouseController.LeftClick();
                    await SendMessageToClient("LEFT_CLICK_EXECUTED");
                }
                else if (mouseCommand.Equals("MOUSE_RIGHT_CLICK", StringComparison.OrdinalIgnoreCase))
                {
                    MouseController.RightClick();
                    await SendMessageToClient("RIGHT_CLICK_EXECUTED");
                }
                else if (mouseCommand.Equals("MOUSE_DOUBLE_CLICK", StringComparison.OrdinalIgnoreCase))
                {
                    MouseController.DoubleClick();
                    await SendMessageToClient("DOUBLE_CLICK_EXECUTED");
                }
                else if (mouseCommand.Equals("MOUSE_SCROLL", StringComparison.OrdinalIgnoreCase))
                {
                    if (parts.Length >= 2 && int.TryParse(parts[1], out int scrollAmount))
                    {
                        MouseController.Scroll(scrollAmount);
                        await SendMessageToClient($"SCROLL_EXECUTED:{scrollAmount}");
                    }
                }
                else
                {
                    Debug.WriteLine($"[MOUSE] Unknown mouse command: {mouseCommand}");
                    await SendMessageToClient($"UNKNOWN_MOUSE_COMMAND:{mouseCommand}");
                }

                Debug.WriteLine($"[MOUSE] ✓ Mouse command executed: {command}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MOUSE] ✗ Error executing mouse command '{command}': {ex.Message}");
                await SendMessageToClient($"MOUSE_COMMAND_ERROR:{ex.Message}");
            }
        }

        private static async Task CaptureAndSendScreen()
        {
            Debug.WriteLine($"[SCREEN CAPTURE] Starting screen capture...");

            try
            {
                var screenData = _screenCapture.CaptureScreen();
                if (screenData != null && screenData.Length > 0)
                {
                    Debug.WriteLine($"[SCREEN CAPTURE] ✓ Screen captured: {screenData.Length} bytes");
                    await SendScreenData(screenData);
                    await SendMessageToClient("SCREEN_SENT");
                    Debug.WriteLine($"[SCREEN CAPTURE] ✓ Screen data sent to client");
                }
                else
                {
                    Debug.WriteLine($"[SCREEN CAPTURE] ✗ Screen capture returned null or empty data");
                    await SendMessageToClient("SCREEN_CAPTURE_FAILED");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SCREEN CAPTURE] ✗ Screen capture error: {ex.Message}");
                await SendMessageToClient($"SCREEN_ERROR:{ex.Message}");
            }
        }

        private static async void StartScreenSharing()
        {
            if (_isScreenSharing) return;

            _isScreenSharing = true;
            _screenCaptureCancellation = new CancellationTokenSource();

            _ = Task.Run(async () =>
            {
                const int targetFps = 25;
                const int frameDelay = 1000 / targetFps;
                var stopwatch = new Stopwatch();
                int frameCount = 0;

                Debug.WriteLine($"[SCREEN SHARE] Starting screen sharing at {targetFps} FPS");

                while (_isScreenSharing &&
                       !_screenCaptureCancellation.Token.IsCancellationRequested &&
                       _connectedClient?.Connected == true)
                {
                    stopwatch.Restart();
                    frameCount++;

                    try
                    {
                        var screenData = _screenCapture.CaptureScreen();
                        if (screenData != null && screenData.Length > 0)
                        {
                            _ = SendScreenData(screenData);

                            if (frameCount % 30 == 0)
                                Debug.WriteLine($"[SCREEN SHARE] Frame #{frameCount} sent: {screenData.Length} bytes");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[SCREEN SHARE] Error: {ex.Message}");
                        break;
                    }

                    var elapsed = stopwatch.ElapsedMilliseconds;
                    if (elapsed < frameDelay)
                    {
                        await Task.Delay((int)(frameDelay - elapsed));
                    }
                }

                _isScreenSharing = false;
                Debug.WriteLine($"[SCREEN SHARE] Screen sharing stopped after {frameCount} frames");
            }, _screenCaptureCancellation.Token);
        }

        private static async Task<bool> SendScreenData(byte[] screenData)
        {
            if (_stream?.CanWrite != true || _connectedClient?.Connected != true)
            {
                Debug.WriteLine($"[SCREEN DATA] Cannot send screen data: stream not available or client disconnected");
                return false;
            }

            try
            {
                byte[] dataSize = BitConverter.GetBytes(screenData.Length);
                byte[] buffer = new byte[dataSize.Length + screenData.Length];

                Buffer.BlockCopy(dataSize, 0, buffer, 0, dataSize.Length);
                Buffer.BlockCopy(screenData, 0, buffer, dataSize.Length, screenData.Length);

                var writeTask = _stream.WriteAsync(buffer, 0, buffer.Length, _screenCaptureCancellation.Token);
                var timeoutTask = Task.Delay(5000);

                var completedTask = await Task.WhenAny(writeTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    Debug.WriteLine($"[SCREEN DATA] ✗ Send timeout after 5 seconds");
                    return false;
                }

                await writeTask;
                await _stream.FlushAsync();

                Debug.WriteLine($"[SCREEN DATA] ✓ Sent screen data: {screenData.Length} bytes");
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SCREEN DATA] ✗ Failed to send screen data: {ex.Message}");
                return false;
            }
        }

        private static void StopScreenSharing()
        {
            Debug.WriteLine($"[SCREEN SHARE] Stopping screen sharing...");
            _isScreenSharing = false;
            _screenCaptureCancellation?.Cancel();
            Debug.WriteLine($"[SCREEN SHARE] ✓ Screen sharing stopped");
        }

        static async Task SendMessageToClient(string message)
        {
            if (_stream?.CanWrite == true && _connectedClient?.Connected == true)
            {
                try
                {
                    Debug.WriteLine($"[MESSAGE TO CLIENT] Sending: '{message}'");
                    byte[] data = Encoding.UTF8.GetBytes(message);
                    await _stream.WriteAsync(data, 0, data.Length);
                    await _stream.FlushAsync();
                    Debug.WriteLine($"[MESSAGE TO CLIENT] ✓ Message sent: '{message}'");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[MESSAGE TO CLIENT] ✗ Failed to send message '{message}': {ex.Message}");
                }
            }
            else
            {
                Debug.WriteLine($"[MESSAGE TO CLIENT] ✗ Cannot send message '{message}': client not connected");
            }
        }

        private static async Task ExecuteSystemInfoCommand(string command)
        {
            try
            {
                Debug.WriteLine($"[SYSTEM INFO] Executing system info command: {command}");

                switch (command.ToUpper())
                {
                    case "SYSTEM_INFO_GET_ALL":
                        await SendAllSystemInfo();
                        break;

                    case "SYSTEM_INFO_GET_CPU":
                        await SendCpuInfo();
                        break;

                    case "SYSTEM_INFO_GET_RAM":
                        await SendRamInfo();
                        break;

                    case "SYSTEM_INFO_GET_GPU":
                        await SendGpuInfo();
                        break;

                    case "SYSTEM_INFO_GET_MOTHERBOARD":
                        await SendMotherboardInfo();
                        break;

                    case "SYSTEM_INFO_GET_STORAGE":
                        await SendStorageInfo();
                        break;

                    case "SYSTEM_INFO_REFRESH":
                        _hardwareInfoService.RefreshAllInfo();
                        await SendMessageToClient("SYSTEM_INFO_REFRESHED");
                        break;

                    default:
                        Debug.WriteLine($"[SYSTEM INFO] Unknown system info command: {command}");
                        await SendMessageToClient($"UNKNOWN_SYSTEM_INFO_COMMAND:{command}");
                        break;
                }

                Debug.WriteLine($"[SYSTEM INFO] ✓ System info command executed: {command}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SYSTEM INFO] ✗ Error executing system info command '{command}': {ex.Message}");
                await SendMessageToClient($"SYSTEM_INFO_ERROR:{ex.Message}");
            }
        }

        // Методы для отправки конкретных типов системной информации
        private static async Task SendAllSystemInfo()
        {
            try
            {
                var systemInfo = new SystemInfo
                {
                    SystemName = Environment.MachineName,
                    UserName = Environment.UserName,
                    CPU = _hardwareInfoService.GetProcessorInfo(),
                    RAM = _hardwareInfoService.GetMemoryInfo(),
                    GPU = _hardwareInfoService.GetGraphicsInfo(),
                    Motherboard = _hardwareInfoService.GetMotherboardInfo(),
                    Storage = _hardwareInfoService.GetStorageInfo(),
                    Timestamp = DateTime.Now
                };

                string json = JsonSerializer.Serialize(systemInfo, new JsonSerializerOptions
                {
                    WriteIndented = false,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await SendMessageToClient($"SYSTEM_INFO_ALL:{json}");
                Debug.WriteLine($"[SYSTEM INFO] ✓ Sent all system info to client");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SYSTEM INFO] ✗ Error sending all system info: {ex.Message}");
                await SendMessageToClient($"SYSTEM_INFO_ERROR:{ex.Message}");
            }
        }

        private static async Task SendCpuInfo()
        {
            try
            {
                var cpuInfo = _hardwareInfoService.GetProcessorInfo();
                string json = JsonSerializer.Serialize(cpuInfo, new JsonSerializerOptions
                {
                    WriteIndented = false,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await SendMessageToClient($"SYSTEM_INFO_CPU:{json}");
                Debug.WriteLine($"[SYSTEM INFO] ✓ Sent CPU info to client");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SYSTEM INFO] ✗ Error sending CPU info: {ex.Message}");
                await SendMessageToClient($"SYSTEM_INFO_CPU_ERROR:{ex.Message}");
            }
        }

        private static async Task SendRamInfo()
        {
            try
            {
                var ramInfo = _hardwareInfoService.GetMemoryInfo();
                string json = JsonSerializer.Serialize(ramInfo, new JsonSerializerOptions
                {
                    WriteIndented = false,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await SendMessageToClient($"SYSTEM_INFO_RAM:{json}");
                Debug.WriteLine($"[SYSTEM INFO] ✓ Sent RAM info to client");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SYSTEM INFO] ✗ Error sending RAM info: {ex.Message}");
                await SendMessageToClient($"SYSTEM_INFO_RAM_ERROR:{ex.Message}");
            }
        }

        private static async Task SendGpuInfo()
        {
            try
            {
                var gpuInfo = _hardwareInfoService.GetGraphicsInfo();
                string json = JsonSerializer.Serialize(gpuInfo, new JsonSerializerOptions
                {
                    WriteIndented = false,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await SendMessageToClient($"SYSTEM_INFO_GPU:{json}");
                Debug.WriteLine($"[SYSTEM INFO] ✓ Sent GPU info to client");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SYSTEM INFO] ✗ Error sending GPU info: {ex.Message}");
                await SendMessageToClient($"SYSTEM_INFO_GPU_ERROR:{ex.Message}");
            }
        }

        private static async Task SendMotherboardInfo()
        {
            try
            {
                var motherboardInfo = _hardwareInfoService.GetMotherboardInfo();
                string json = JsonSerializer.Serialize(motherboardInfo, new JsonSerializerOptions
                {
                    WriteIndented = false,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await SendMessageToClient($"SYSTEM_INFO_MOTHERBOARD:{json}");
                Debug.WriteLine($"[SYSTEM INFO] ✓ Sent motherboard info to client");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SYSTEM INFO] ✗ Error sending motherboard info: {ex.Message}");
                await SendMessageToClient($"SYSTEM_INFO_MOTHERBOARD_ERROR:{ex.Message}");
            }
        }

        private static async Task SendStorageInfo()
        {
            try
            {
                var storageInfo = _hardwareInfoService.GetStorageInfo();
                string json = JsonSerializer.Serialize(storageInfo, new JsonSerializerOptions
                {
                    WriteIndented = false,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                await SendMessageToClient($"SYSTEM_INFO_STORAGE:{json}");
                Debug.WriteLine($"[SYSTEM INFO] ✓ Sent storage info to client");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SYSTEM INFO] ✗ Error sending storage info: {ex.Message}");
                await SendMessageToClient($"SYSTEM_INFO_STORAGE_ERROR:{ex.Message}");
            }
        }


        private static async Task ExecuteKeyboardCommand(string command)
        {
            try
            {
                Debug.WriteLine($"[KEYBOARD] Executing keyboard command: {command}");

                if (command.StartsWith("KEYBOARD_TEXT:", StringComparison.OrdinalIgnoreCase))
                {
                    string text = command.Substring("KEYBOARD_TEXT:".Length);
                    KeyboardController.SendText(text);
                    await SendMessageToClient($"TEXT_SENT:{text.Substring(0, Math.Min(text.Length, 50))}");
                }
                else
                {
                    switch (command.ToUpper())
                    {
                        case "KEYBOARD_WIN_DOWN":
                            KeyboardController.KeyDown(KeyboardController.VirtualKeyCodes.VK_LWIN);
                            break;
                        case "KEYBOARD_WIN_UP":
                            KeyboardController.KeyUp(KeyboardController.VirtualKeyCodes.VK_LWIN);
                            break;
                        case "KEYBOARD_WINDOWS":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_LWIN);
                            break;
                        case "KEYBOARD_ESCAPE":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_ESCAPE);
                            break;
                        case "KEYBOARD_ENTER":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_RETURN);
                            break;
                        case "KEYBOARD_TAB":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_TAB);
                            break;
                        case "KEYBOARD_SPACE":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_SPACE);
                            break;
                        case "KEYBOARD_BACKSPACE":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_BACK);
                            break;
                        case "KEYBOARD_DELETE":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_DELETE);
                            break;
                        case "KEYBOARD_UP":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_UP);
                            break;
                        case "KEYBOARD_DOWN":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_DOWN);
                            break;
                        case "KEYBOARD_LEFT":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_LEFT);
                            break;
                        case "KEYBOARD_RIGHT":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_RIGHT);
                            break;
                        case "KEYBOARD_HOME":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_HOME);
                            break;
                        case "KEYBOARD_END":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_END);
                            break;
                        case "KEYBOARD_INSERT":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_INSERT);
                            break;
                        case "KEYBOARD_PAGEUP":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_PRIOR);
                            break;
                        case "KEYBOARD_PAGEDOWN":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_NEXT);
                            break;
                        case "KEYBOARD_PRINTSCREEN":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_SNAPSHOT);
                            break;
                        case "KEYBOARD_SCROLLLOCK":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_SCROLL);
                            break;
                        case "KEYBOARD_PAUSE":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_PAUSE);
                            break;
                        case "KEYBOARD_CAPSLOCK":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_CAPITAL);
                            break;
                        case "KEYBOARD_NUMLOCK":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_NUMLOCK);
                            break;
                        // Модификаторы
                        case "KEYBOARD_CTRL_DOWN":
                            KeyboardController.KeyDown(KeyboardController.VirtualKeyCodes.VK_CONTROL);
                            break;
                        case "KEYBOARD_CTRL_UP":
                            KeyboardController.KeyUp(KeyboardController.VirtualKeyCodes.VK_CONTROL);
                            break;
                        case "KEYBOARD_SHIFT_DOWN":
                            KeyboardController.KeyDown(KeyboardController.VirtualKeyCodes.VK_SHIFT);
                            break;
                        case "KEYBOARD_SHIFT_UP":
                            KeyboardController.KeyUp(KeyboardController.VirtualKeyCodes.VK_SHIFT);
                            break;
                        case "KEYBOARD_ALT_DOWN":
                            KeyboardController.KeyDown(KeyboardController.VirtualKeyCodes.VK_MENU);
                            break;
                        case "KEYBOARD_ALT_UP":
                            KeyboardController.KeyUp(KeyboardController.VirtualKeyCodes.VK_MENU);
                            break;
                        case "KEYBOARD_MENU":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_APPS);
                            break;
                        // F-keys
                        case "KEYBOARD_F1":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F1);
                            break;
                        case "KEYBOARD_F2":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F2);
                            break;
                        case "KEYBOARD_F3":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F3);
                            break;
                        case "KEYBOARD_F4":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F4);
                            break;
                        case "KEYBOARD_F5":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F5);
                            break;
                        case "KEYBOARD_F6":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F6);
                            break;
                        case "KEYBOARD_F7":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F7);
                            break;
                        case "KEYBOARD_F8":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F8);
                            break;
                        case "KEYBOARD_F9":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F9);
                            break;
                        case "KEYBOARD_F10":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F10);
                            break;
                        case "KEYBOARD_F11":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F11);
                            break;
                        case "KEYBOARD_F12":
                            KeyboardController.PressKey(KeyboardController.VirtualKeyCodes.VK_F12);
                            break;
                        default:
                            Debug.WriteLine($"[KEYBOARD] Unknown keyboard command: {command}");
                            await SendMessageToClient($"UNKNOWN_KEYBOARD_COMMAND:{command}");
                            return;
                    }

                    await SendMessageToClient($"KEY_PRESSED:{command}");
                }

                Debug.WriteLine($"[KEYBOARD] ✓ Keyboard command executed: {command}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[KEYBOARD] ✗ Error executing keyboard command '{command}': {ex.Message}");
                await SendMessageToClient($"KEYBOARD_COMMAND_ERROR:{ex.Message}");
            }
        }

    }
}
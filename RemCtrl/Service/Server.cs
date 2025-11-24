using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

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


                Debug.WriteLine($"[SERVER] ✓ Server successfully started on port {PORT}");
                Debug.WriteLine($"[SERVER] Local IP addresses:");

                // Показываем все локальные IP адреса для удобства подключения
                var host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (var ip in host.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork)
                    {
                        Debug.WriteLine($"[SERVER]   - {ip}");
                    }
                }

                // Запускаем прослушивание клиентов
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

                    // Отправляем подтверждение подключения
                    Debug.WriteLine($"[LISTENER] Sending SERVER_READY to client...");
                    await SendMessageToClient("SERVER_READY");

                    // Запускаем прослушивание команд от этого клиента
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


                        // Обрабатываем команду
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
                // Проверяем команды без приведения к верхнему регистру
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

                // Для остальных команд используем верхний регистр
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

                var audioCommand = parts[0]; // Не приводим к верхнему регистру
                var parameter = parts.Length > 1 ? parts[1] : null;

                Debug.WriteLine($"[AUDIO] Executing audio command: {audioCommand} with parameter: {parameter}");

                // Используем StringComparison.OrdinalIgnoreCase для сравнения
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
                const int targetFps = 25; // Увеличиваем FPS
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
                            // Отправляем без ожидания подтверждения для уменьшения задержки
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

                    // Точное регулирование FPS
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
                // Создаем общий буфер
                byte[] dataSize = BitConverter.GetBytes(screenData.Length);
                byte[] buffer = new byte[dataSize.Length + screenData.Length];

                Buffer.BlockCopy(dataSize, 0, buffer, 0, dataSize.Length);
                Buffer.BlockCopy(screenData, 0, buffer, dataSize.Length, screenData.Length);

                // Отправляем все сразу с таймаутом
                var writeTask = _stream.WriteAsync(buffer, 0, buffer.Length, _screenCaptureCancellation.Token);
                var timeoutTask = Task.Delay(5000); // 5 секунд таймаут

                var completedTask = await Task.WhenAny(writeTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    Debug.WriteLine($"[SCREEN DATA] ✗ Send timeout after 5 seconds");
                    return false;
                }

                await writeTask; // Проверяем исключения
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

        private static async Task ExecuteMouseCommand(string command)
        {
            try
            {
                Debug.WriteLine($"[MOUSE] Executing mouse command: {command}");

                var parts = command.Split(':');
                if (parts.Length < 1) return;

                var mouseCommand = parts[0];

                // Обрабатываем команду MOUSE_CLICK
                if (mouseCommand.Equals("MOUSE_CLICK", StringComparison.OrdinalIgnoreCase))
                {
                    if (parts.Length >= 2)
                    {
                        var clickType = parts[1];
                        double x = 0.5, y = 0.5; // координаты по умолчанию (центр)

                        if (parts.Length >= 4)
                        {
                            double.TryParse(parts[2], NumberStyles.Any, CultureInfo.InvariantCulture, out x);
                            double.TryParse(parts[3], NumberStyles.Any, CultureInfo.InvariantCulture, out y);
                        }

                        // Получаем разрешение экрана
                        var screenSize = GetScreenSize();
                        int screenX = (int)(screenSize.Width * x);
                        int screenY = (int)(screenSize.Height * y);

                        Debug.WriteLine($"[MOUSE] Click at normalized: ({x}, {y}), absolute: ({screenX}, {screenY})");

                        // Сначала перемещаем курсор
                        MouseController.MoveCursor(screenX, screenY);

                        // Затем выполняем клик
                        if (clickType.Equals("LEFT", StringComparison.OrdinalIgnoreCase))
                        {
                            MouseController.LeftClick();
                            await SendMessageToClient("LEFT_CLICK_EXECUTED");
                        }
                        else if (clickType.Equals("RIGHT", StringComparison.OrdinalIgnoreCase))
                        {
                            MouseController.RightClick();
                            await SendMessageToClient("RIGHT_CLICK_EXECUTED");
                        }
                        else if (clickType.Equals("DOUBLE", StringComparison.OrdinalIgnoreCase))
                        {
                            MouseController.DoubleClick();
                            await SendMessageToClient("DOUBLE_CLICK_EXECUTED");
                        }
                        else
                        {
                            await SendMessageToClient($"UNKNOWN_CLICK_TYPE:{clickType}");
                        }
                    }
                }
                // Обрабатываем другие форматы команд для обратной совместимости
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
                else if (mouseCommand.Equals("MOUSE_MOVE", StringComparison.OrdinalIgnoreCase))
                {
                    if (parts.Length >= 2)
                    {
                        var coords = parts[1].Split(',');
                        if (coords.Length == 2 &&
                            double.TryParse(coords[0], NumberStyles.Any, CultureInfo.InvariantCulture, out double x) &&
                            double.TryParse(coords[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double y))
                        {
                            var screenSize = GetScreenSize();
                            int screenX = (int)(screenSize.Width * x);
                            int screenY = (int)(screenSize.Height * y);

                            MouseController.MoveCursor(screenX, screenY);
                            await SendMessageToClient("MOUSE_MOVED");
                        }
                    }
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

        // Добавьте метод для получения размера экрана
        private static (int Width, int Height) GetScreenSize()
        {
            try
            {
                // Используем ScreenCaptureService для получения размера экрана
                var primaryDisplay = DeviceDisplay.MainDisplayInfo;
                return ((int)primaryDisplay.Width, (int)primaryDisplay.Height);
            }
            catch
            {
                // Значения по умолчанию, если не удалось получить разрешение
                return (1920, 1080);
            }
        }
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;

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

    }
}
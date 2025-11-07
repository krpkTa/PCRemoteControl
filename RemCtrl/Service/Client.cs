using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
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

        public static bool IsConnected => _isConnected;

        public static async Task<bool> ConnectToServer(string serverIp, int port = 8080)
        {
            try
            {
                _cancellationTokenSource = new CancellationTokenSource();
                _tcpClient = new TcpClient();

                StatusChanged?.Invoke($"Connecting to {serverIp}:{port}...");

                var connectTask = _tcpClient.ConnectAsync(serverIp, port);
                var timeoutTask = Task.Delay(5000, _cancellationTokenSource.Token);

                var completedTask = await Task.WhenAny(connectTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    throw new TimeoutException("Connection timeout");
                }

                await connectTask;

                _networkStream = _tcpClient.GetStream();
                _isConnected = true;

                ConnectionStateChanged?.Invoke(true);
                StatusChanged?.Invoke(" Connected to PC");
                

                _ = Task.Run(() => ListenForServerMessages(_cancellationTokenSource.Token));

                return true;
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke($" Connection failed: {ex.Message}");
                Disconnect();
                return false;
            }
        }

        public static async Task SendCommand(string command)
        {
            if (!_isConnected || _networkStream?.CanWrite != true)
            {
                StatusChanged?.Invoke(" Not connected to server");
                return;
            }

            try
            {
                byte[] data = Encoding.UTF8.GetBytes(command);
                await _networkStream.WriteAsync(data, 0, data.Length);
                StatusChanged?.Invoke($" Sent: {command}");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke($" Send error: {ex.Message}");
                Disconnect();
            }
        }

        private static async Task ListenForServerMessages(CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[1024];

            try
            {
                while (_isConnected && !cancellationToken.IsCancellationRequested)
                {
                    if (_networkStream?.DataAvailable == true)
                    {
                        int bytesRead = await _networkStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                        if (bytesRead == 0) break;

                        string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        MessageReceived?.Invoke(message);
                    }
                    await Task.Delay(100, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
              
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke($" Connection error: {ex.Message}");
            }
            finally
            {
                Disconnect();
            }
        }

        public static void Disconnect()
        {
            _isConnected = false;
            _cancellationTokenSource?.Cancel();

            _networkStream?.Close();
            _tcpClient?.Close();

            ConnectionStateChanged?.Invoke(false);
            StatusChanged?.Invoke("Disconnected from PC");
        }

        
    }
}


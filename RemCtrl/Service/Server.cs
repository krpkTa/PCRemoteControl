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
        private static bool _isRunnung;
        private const int PORT = 8080;

        public static event Action<string> StatusChanged;
        public static event Action<string> CommandReceived;
        public static event Action<string> ClientConnected;
        public static event Action<string> ClientDisconnected;

        public static async Task StartServer()
        {
            try
            {
                _listener = new TcpListener(IPAddress.Any, PORT);
                _listener.Start();
                _isRunnung = true;

                var listenerTask = Task.Run(ListenForClient);
                await Task.WhenAny(listenerTask);
            }
            catch (Exception ex)
            {
            }
            finally
            {
                StopServer();
            }
        }

        public static void StopServer()
        {
            _isRunnung = false;
            _stream?.Close();
            _connectedClient?.Close();
            _listener?.Stop();
            Console.WriteLine("\nСервер остановлен");
        }

        static async Task ListenForClient()
        {
            while (_isRunnung)
            {
                try
                {
                    _connectedClient = await _listener.AcceptTcpClientAsync();
                    _stream = _connectedClient.GetStream();

                    await SendMessageToClient("Server_Ready");

                    await ListenForCommands();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during connection");
                    await Task.Delay(2000);
                }
            }
        }

        static async Task ListenForCommands()
        {
            byte[] buffer = new byte[1024];

            try
            {
                while(_connectedClient?.Connected == true)
                {
                    int bytesRead = await _stream.ReadAsync(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break;

                    string command = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    Console.WriteLine($"Получена команда: {command}");

                    bool success = ExecuteCommand(command);

                    string response = success ? $"COMMAND_OK:{command}" : $"COMMAND_ERROR:{command}";

                    await SendMessageToClient(response);
                }
            }
            catch(Exception ex)
               { Console.WriteLine($"Error in command reading: {ex.Message}"); }
            finally
            {
                Console.WriteLine("Smartphone disconnected");
                _stream?.Close();
                _connectedClient?.Close();
            }
        }

        private static bool ExecuteCommand(string command)
        {
            throw new NotImplementedException();
        }

        static async Task SendMessageToClient(string message)
        {
            if (_stream?.CanWrite == true && _connectedClient?.Connected == true)
            {
                try
                {
                    byte[] data = Encoding.UTF8.GetBytes(message);
                    await _stream.WriteAsync(data, 0, data.Length);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка отправки: {ex.Message}");
                }
            }
        }
    }
}

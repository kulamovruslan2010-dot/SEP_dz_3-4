using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace SEP_dz_3_4
{
    class Program
    {
        static void Main(string[] args)
        {
            var ipEndPoint = new IPEndPoint(IPAddress.Loopback, 8888);
            var server = new SEP_dz_3_4_Server(ipEndPoint, 10);

            Console.WriteLine("Сервер SEP_dz_3_4 запущен на порту 8888...");
            Console.WriteLine("Ожидание клиентов...");

            while (true)
            {
                try
                {
                    server.AcceptAndHandleClientAsync().Wait();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка при обработке клиента: {ex.Message}");
                }
            }
        }
    }

    public class SEP_dz_3_4_Server : IDisposable
    {
        private readonly Socket _serverSocket;
        private const int BufferSize = 1024;

        public SEP_dz_3_4_Server(EndPoint endPoint, int backlog)
        {
            _serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            _serverSocket.Bind(endPoint);
            _serverSocket.Listen(backlog);
            Console.WriteLine($"[Сервер] Прослушивание на {endPoint}");
        }

        public async Task AcceptAndHandleClientAsync()
        {
            // В .NET Framework AcceptAsync есть, он возвращает Task<Socket>
            using (var clientSocket = await _serverSocket.AcceptAsync())
            {
                Console.WriteLine("[Сервер] Клиент подключён.");

                try
                {
                    string request = await ReadStringAsync(clientSocket);
                    Console.WriteLine($"[Сервер] Получено: '{request}'");

                    if (string.IsNullOrWhiteSpace(request))
                    {
                        await SendAsync(clientSocket, "Ошибка: пустой запрос");
                        return;
                    }

                    if (!int.TryParse(request, out int number))
                    {
                        await SendAsync(clientSocket, "Ошибка: невалидное число");
                        return;
                    }

                    if (number < 0 || number > 25)
                    {
                        await SendAsync(clientSocket, "Ошибка: число должно быть от 0 до 25");
                        return;
                    }

                    BigInteger factorial = CalculateFactorial(number);
                    string response = $"Факториал {number}! = {factorial}";

                    await SendAsync(clientSocket, response);
                    Console.WriteLine($"[Сервер] Ответ отправлен: {response}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Сервер] Ошибка обработки клиента: {ex.Message}");
                    try { await SendAsync(clientSocket, $"Серверная ошибка: {ex.Message}"); } catch { }
                }
            }
        }

        private async Task<string> ReadStringAsync(Socket client)
        {
            var buffer = new byte[BufferSize];
            var stringBuilder = new StringBuilder();
            int bytesReceived;

            do
            {
                // В .NET Framework ReceiveAsync(byte[]) нет, поэтому делаем Receive внутри Task.Run
                bytesReceived = await Task.Run(() => client.Receive(buffer));
                if (bytesReceived > 0)
                {
                    stringBuilder.Append(Encoding.UTF8.GetString(buffer, 0, bytesReceived));
                }
            } while (bytesReceived == BufferSize);

            return stringBuilder.ToString().Trim();
        }

        private static async Task SendAsync(Socket client, string message)
        {
            byte[] responseBytes = Encoding.UTF8.GetBytes(message);
            // Аналогично: SendAsync(byte[]) в твоём окружении нет, используем Task.Run + Send
            await Task.Run(() => client.Send(responseBytes));
        }

        private static BigInteger CalculateFactorial(int n)
        {
            BigInteger result = 1;
            for (int i = 2; i <= n; i++)
            {
                result *= i;
            }
            return result;
        }

        public void Dispose()
        {
            _serverSocket?.Dispose();
        }
    }
}

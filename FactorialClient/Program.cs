using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Net;

namespace FactorialClient
{
    class Program
    {
        static void Main(string[] args)
        {
            const string Host = "127.0.0.1";
            const int Port = 8888;

            Console.Write("Введите число для вычисления факториала (0–25): ");
            string input = Console.ReadLine() ?? "";

            if (!int.TryParse(input, out int number) || number < 0 || number > 25)
            {
                Console.WriteLine("Некорректное число. Диапазон: 0–25.");
                return;
            }

            try
            {
                using (var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
                {
                    Console.WriteLine($"[Клиент] Подключение к {Host}:{Port}...");
                    client.Connect(Host, Port);
                    Console.WriteLine("[Клиент] Соединение установлено.");

                    byte[] sendBytes = Encoding.UTF8.GetBytes(number.ToString());
                    // Используем синхронный Send, обернутый в Task.Run для «псевдоасинхронности»
                    Task.Run(() => client.Send(sendBytes)).Wait();

                    // Сообщаем серверу, что мы закончили отправку
                    client.Shutdown(SocketShutdown.Send);

                    var buffer = new byte[1024];
                    var stringBuilder = new StringBuilder();
                    int bytesReceived;

                    do
                    {
                        bytesReceived = Task.Run(() => client.Receive(buffer)).Result;
                        if (bytesReceived > 0)
                        {
                            stringBuilder.Append(Encoding.UTF8.GetString(buffer, 0, bytesReceived));
                        }
                    } while (bytesReceived > 0);

                    string response = stringBuilder.ToString();
                    Console.WriteLine($"\n[Клиент] Ответ сервера: {response}");
                }
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
            {
                Console.WriteLine("Ошибка: Не удалось подключиться. Запущен ли сервер SEP_dz_3_4?");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Произошла ошибка: {ex.Message}");
            }

            Console.WriteLine("\nНажмите Enter для выхода...");
            Console.ReadLine();
        }
    }
}

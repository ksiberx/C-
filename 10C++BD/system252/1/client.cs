using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

class Client
{
    static void Main()
    {
        // Создаём UDP-клиент для отправки широковещательного запроса.
        using (UdpClient udp = new UdpClient())
        {
            // Разрешаем отправку broadcast-пакетов; без этого отправка завершится ошибкой.
            udp.EnableBroadcast = true;

            // Адрес Broadcast означает рассылку всем устройствам локальной сети.
            IPEndPoint broadcast = new IPEndPoint(IPAddress.Broadcast, 7100);
            byte[] request = Encoding.UTF8.GetBytes("ГДЕ_СЕРВЕР?");
            udp.Send(request, request.Length, broadcast);

            Console.WriteLine("Ищем серверы в локальной сети (3 секунды)...");

            // Общий таймер гарантирует, что поиск не продлится дольше трёх секунд.
            Stopwatch timer = Stopwatch.StartNew();
            bool found = false;

            while (timer.ElapsedMilliseconds < 3000)
            {
                int remaining = 3000 - (int)timer.ElapsedMilliseconds;
                udp.Client.ReceiveTimeout = Math.Max(1, remaining);

                try
                {
                    // Принимаем ответ и узнаём IP-адрес ответившего сервера.
                    IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    byte[] response = udp.Receive(ref remote);
                    string message = Encoding.UTF8.GetString(response);

                    if (message == "Я_СЕРВЕР")
                    {
                        found = true;
                        Console.WriteLine("Найден сервер по адресу " + remote.Address + "!");
                    }
                }
                catch (SocketException)
                {
                    // Таймаут означает, что новых ответов до истечения срока нет.
                    break;
                }
            }

            if (!found)
                Console.WriteLine("Сервер не найден.");
        }
    }
}

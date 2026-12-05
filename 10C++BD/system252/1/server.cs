using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

class Server
{
    static void Main()
    {
        // Слушаем UDP-порт 7100, на который приходят broadcast-запросы.
        using (UdpClient udp = new UdpClient(7100))
        {
            Console.WriteLine("Broadcast-сервер слушает порт 7100...");

            while (true)
            {
                // Receive принимает пакет и записывает адрес клиента в remote.
                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = udp.Receive(ref remote);
                string message = Encoding.UTF8.GetString(data);

                if (message == "ГДЕ_СЕРВЕР?")
                {
                    Console.WriteLine("Получен запрос от " + remote);

                    // Отвечаем только конкретному клиенту это unicast-ответ.
                    byte[] response = Encoding.UTF8.GetBytes("Я_СЕРВЕР");
                    udp.Send(response, response.Length, remote);
                }
            }
        }
    }
}

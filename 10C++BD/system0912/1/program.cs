
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        // Создаём сервер на порту 8080
        var listener = new TcpListener(IPAddress.Loopback, 8080);
        listener.Start();

        Console.WriteLine("HTTP server: http://localhost:8080");

        // Принимаем подключение
        using var client = await listener.AcceptTcpClientAsync();
        using var stream = client.GetStream();

        var requestBuilder = new StringBuilder();
        var buffer = new byte[4096];

        // Читаем HTTP-запрос до конца заголовков
        while (!requestBuilder.ToString().Contains("\r\n\r\n"))
        {
            int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);

            if (bytesRead == 0)
                break;

            requestBuilder.Append(
                Encoding.ASCII.GetString(buffer, 0, bytesRead));
        }

        string request = requestBuilder.ToString();

        // Разбираем первую строку запроса
        string firstLine = request.Split('\n')[0].Trim();
        string[] parts = firstLine.Split(' ');

        string method = "";
        string path = "";

        if (parts.Length >= 2)
        {
            method = parts[0];
            path = parts[1];
        }

        string status;
        string body;

        // Проверяем метод и путь
        if (method == "GET" && path == "/hello")
        {
            status = "HTTP/1.1 200 OK\r\n";
            body = "Hello, HTTP!";
        }
        else
        {
            status = "HTTP/1.1 404 Not Found\r\n";
            body = "Not Found";
        }

        // Формируем HTTP-ответ
        string response =
            status +
            "Content-Type: text/plain; charset=utf-8\r\n" +
            $"Content-Length: {Encoding.UTF8.GetByteCount(body)}\r\n" +
            "Connection: close\r\n" +
            "\r\n" +
            body;

        byte[] responseBytes = Encoding.UTF8.GetBytes(response);

        // Отправляем ответ клиенту
        await stream.WriteAsync(responseBytes, 0, responseBytes.Length);

        listener.Stop();
    }
}

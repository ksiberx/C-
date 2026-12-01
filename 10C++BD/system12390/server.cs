
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

class Program
{
    const int PORT = 5000;
    const int MAX_CLIENTS = 3;
    const int MAX_QUOTES = 5;

    static int clients = 0;
    static object locker = new object();

    static Dictionary<string, string> users =
        new Dictionary<string, string>()
        {
            { "admin", "12345" },
            { "user", "1111" }
        };

    static string[] quotes =
    {
        "Знание - сила.",
        "Время - деньги.",
        "Учиться никогда не поздно.",
        "Терпение и труд всё перетрут.",
        "Лучше сделать, чем жалеть."
    };

    static void Main()
    {
        RunServer().GetAwaiter().GetResult();
    }

    static async Task RunServer()
    {
        TcpListener listener =
            new TcpListener(IPAddress.Any, PORT);

        listener.Start();

        Console.WriteLine("Сервер запущен. Порт: " + PORT);

        while (true)
        {
            TcpClient client = await listener.AcceptTcpClientAsync();

            if (Interlocked.Increment(ref clients) > MAX_CLIENTS)
            {
                Interlocked.Decrement(ref clients);

                using (NetworkStream stream = client.GetStream())
                using (StreamWriter writer =
                    new StreamWriter(stream, Encoding.UTF8))
                {
                    writer.AutoFlush = true;
                    writer.WriteLine("SERVER_FULL");
                }

                client.Close();
                continue;
            }

            Task.Run(() => HandleClient(client));
        }
    }

    static async Task HandleClient(TcpClient client)
    {
        string username = "Неизвестный";
        List<string> userQuotes = new List<string>();

        try
        {
            using (NetworkStream stream = client.GetStream())
            using (StreamReader reader =
                new StreamReader(stream, Encoding.UTF8))
            using (StreamWriter writer =
                new StreamWriter(stream, Encoding.UTF8))
            {
                writer.AutoFlush = true;

                writer.WriteLine("Введите имя пользователя:");
                username = await reader.ReadLineAsync();

                writer.WriteLine("Введите пароль:");
                string password = await reader.ReadLineAsync();

                if (username == null || password == null ||
                    !users.ContainsKey(username) ||
                    users[username] != password)
                {
                    writer.WriteLine("AUTH_FAIL");
                    return;
                }

                writer.WriteLine("AUTH_OK");

                Log("Подключился: " + username);

                Random random = new Random();

                while (true)
                {
                    string command = await reader.ReadLineAsync();

                    if (command == null || command == "BYE")
                    {
                        writer.WriteLine("BYE_OK");
                        break;
                    }

                    if (command == "GET")
                    {
                        if (userQuotes.Count >= MAX_QUOTES)
                        {
                            writer.WriteLine("LIMIT");
                            break;
                        }

                        string quote =
                            quotes[random.Next(quotes.Length)];

                        userQuotes.Add(quote);

                        if (userQuotes.Count == MAX_QUOTES)
                        {
                            writer.WriteLine("QUOTE|" + quote + "|LIMIT");
                            break;
                        }

                        writer.WriteLine("QUOTE|" + quote);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log("Ошибка: " + ex.Message);
        }
        finally
        {
            Log("Пользователь: " + username);
            Log("Полученные цитаты: " +
                string.Join("; ", userQuotes));
            Log("Время отключения: " + DateTime.Now);

            client.Close();
            Interlocked.Decrement(ref clients);
        }
    }

    static void Log(string message)
    {
        lock (locker)
        {
            string text = DateTime.Now + " - " + message;

            Console.WriteLine(text);
            File.AppendAllText("server.log", text + Environment.NewLine);
        }
    }
}

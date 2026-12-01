
using System;
using System.Net.Sockets;
using System.IO;
using System.Text;
using System.Threading.Tasks;

class Program
{
    static void Main()
    {
        RunClient().GetAwaiter().GetResult();
    }

    static async Task RunClient()
    {
        try
        {
            using (TcpClient client = new TcpClient())
            {
                await client.ConnectAsync("127.0.0.1", 5000);

                using (NetworkStream stream = client.GetStream())
                using (StreamReader reader =
                    new StreamReader(stream, Encoding.UTF8))
                using (StreamWriter writer =
                    new StreamWriter(stream, Encoding.UTF8))
                {
                    writer.AutoFlush = true;

                    string response = await reader.ReadLineAsync();

                    if (response == "SERVER_FULL")
                    {
                        Console.WriteLine(
                            "Сервер перегружен. Попробуйте позже.");
                        return;
                    }

                    Console.WriteLine(response);
                    writer.WriteLine(Console.ReadLine());

                    response = await reader.ReadLineAsync();
                    Console.WriteLine(response);
                    writer.WriteLine(Console.ReadLine());

                    response = await reader.ReadLineAsync();

                    if (response != "AUTH_OK")
                    {
                        Console.WriteLine("Неверный логин или пароль!");
                        return;
                    }

                    Console.WriteLine("Вы успешно подключились!");

                    while (true)
                    {
                        Console.WriteLine(
                            "\nНажмите Enter для получения цитаты.");
                        Console.WriteLine("Введите exit для выхода.");

                        string input = Console.ReadLine();

                        if (input == "exit")
                        {
                            writer.WriteLine("BYE");
                            break;
                        }

                        writer.WriteLine("GET");

                        response = await reader.ReadLineAsync();

                        if (response == null)
                        {
                            Console.WriteLine("Соединение закрыто.");
                            break;
                        }

                        if (response == "LIMIT")
                        {
                            Console.WriteLine(
                                "Достигнут лимит цитат!");
                            break;
                        }

                        string[] data = response.Split('|');

                        if (data[0] == "QUOTE")
                        {
                            Console.WriteLine(
                                "Цитата: " + data[1]);

                            if (data.Length > 2 &&
                                data[2] == "LIMIT")
                            {
                                Console.WriteLine(
                                    "Достигнут лимит цитат!");
                                break;
                            }
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Ошибка подключения: " + ex.Message);
        }

        Console.WriteLine("Клиент отключен.");
    }
}

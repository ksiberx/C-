eusing System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CurrencyTcpProject
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("КУРС ВАЛЮТ");
            Console.WriteLine("1 - Запустить сервер");
            Console.WriteLine("2 - Запустить клиент");
            Console.Write("Выбор: ");

            string choice = Console.ReadLine();
            if (choice == "1")
                ServerInterface.Start();
            else if (choice == "2")
                ClientInterface.Start();
            else
                Console.WriteLine("Неверный выбор.");
        }
    }

    // Пользовательский интерфейс сервера. Сетевой код находится в TcpCurrencyServer.
    static class ServerInterface
    {
        public static void Start()
        {
            Console.Write("Порт сервера (например, 5000): ");
            int port = ReadNumber(5000);
            Console.Write("Максимум клиентов: ");
            int maxClients = ReadNumber(5);
            Console.Write("Максимум запросов за сессию: ");
            int maxRequests = ReadNumber(5);

            TcpCurrencyServer server = new TcpCurrencyServer(port, maxClients, maxRequests);
            server.AddUser("admin", "1234");
            server.AddUser("user", "1234");
            server.Start();

            Console.WriteLine();
            Console.WriteLine("Сервер запущен.");
            Console.WriteLine("Команды:");
            Console.WriteLine("add логин пароль - добавить пользователя");
            Console.WriteLine("limits - изменить ограничения");
            Console.WriteLine("users - показать логины");
            Console.WriteLine("exit - остановить сервер");

            while (true)
            {
                Console.Write("> ");
                string command = Console.ReadLine();
                if (command == null) continue;

                string[] parts = command.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 3 && parts[0].ToLower() == "add")
                {
                    server.AddUser(parts[1], parts[2]);
                    Console.WriteLine("Пользователь добавлен.");
                }
                else if (parts.Length == 1 && parts[0].ToLower() == "limits")
                {
                    Console.Write("Новое максимальное количество клиентов: ");
                    int clients = ReadNumber(server.MaxClients);
                    Console.Write("Новое максимальное количество запросов: ");
                    int requests = ReadNumber(server.MaxRequests);
                    server.SetLimits(clients, requests);
                    Console.WriteLine("Ограничения обновлены.");
                }
                else if (parts.Length == 1 && parts[0].ToLower() == "users")
                {
                    foreach (string name in server.GetUserNames())
                        Console.WriteLine(name);
                }
                else if (parts.Length == 1 && parts[0].ToLower() == "exit")
                {
                    server.Stop();
                    break;
                }
                else
                {
                    Console.WriteLine("Неизвестная команда.");
                }
            }
        }

        static int ReadNumber(int defaultValue)
        {
            int value;
            return int.TryParse(Console.ReadLine(), out value) && value > 0
                ? value : defaultValue;
        }
    }

    // Пользовательский интерфейс клиента. Он не содержит сетевых деталей.
    static class ClientInterface
    {
        public static void Start()
        {
            Console.Write("Адрес сервера (127.0.0.1): ");
            string host = Console.ReadLine();
            if (String.IsNullOrWhiteSpace(host)) host = "127.0.0.1";

            Console.Write("Порт (5000): ");
            int port;
            if (!int.TryParse(Console.ReadLine(), out port)) port = 5000;

            Console.Write("Логин: ");
            string login = Console.ReadLine();
            Console.Write("Пароль: ");
            string password = Console.ReadLine();

            using (TcpCurrencyClient client = new TcpCurrencyClient())
            {
                try
                {
                    client.Connect(host, port, login, password);
                    Console.WriteLine("Подключение выполнено. Пример: USD EUR");
                    Console.WriteLine("Для выхода введите exit.");

                    while (true)
                    {
                        Console.Write("Валюты: ");
                        string request = Console.ReadLine();
                        if (request == null || request.ToLower() == "exit")
                            break;

                        string answer = client.GetRate(request);
                        if (answer.StartsWith("OK_LIMIT|"))
                        {
                            Console.WriteLine(answer.Substring(9));
                            break;
                        }

                        Console.WriteLine(answer);
                        if (answer.StartsWith("LIMIT|") || answer.StartsWith("ERROR|"))
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ошибка: " + ex.Message);
                }
            }
        }
    }

    // Сетевая часть сервера.
    class TcpCurrencyServer
    {
        private readonly int port;
        private TcpListener listener;
        private volatile bool running;
        private int activeClients;
        private readonly object usersLock = new object();
        private readonly object statesLock = new object();
        private readonly Dictionary<string, string> users =
            new Dictionary<string, string>();
        private readonly Dictionary<string, UserState> states =
            new Dictionary<string, UserState>();

        public int MaxClients { get; private set; }
        public int MaxRequests { get; private set; }

        public TcpCurrencyServer(int port, int maxClients, int maxRequests)
        {
            this.port = port;
            MaxClients = maxClients;
            MaxRequests = maxRequests;
        }

        public void Start()
        {
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            running = true;
            Task.Run((Action)AcceptClients);
            Log("Сервер запущен на порту " + port);
        }

        public void Stop()
        {
            running = false;
            if (listener != null) listener.Stop();
            Log("Сервер остановлен.");
        }

        public void AddUser(string login, string password)
        {
            lock (usersLock)
                users[login] = password;
        }

        public List<string> GetUserNames()
        {
            lock (usersLock)
                return new List<string>(users.Keys);
        }

        public void SetLimits(int clients, int requests)
        {
            MaxClients = clients;
            MaxRequests = requests;
        }

        private void AcceptClients()
        {
            while (running)
            {
                try
                {
                    TcpClient client = listener.AcceptTcpClient();
                    int count = Interlocked.Increment(ref activeClients);

                    if (count > MaxClients)
                    {
                        Interlocked.Decrement(ref activeClients);
                        using (NetworkStream stream = client.GetStream())
                        using (StreamWriter writer = new StreamWriter(stream, Encoding.UTF8))
                        {
                            writer.AutoFlush = true;
                            writer.WriteLine("BUSY|Сервер загружен. Попробуйте позже.");
                        }
                        client.Close();
                        Log("Новому клиенту отказано: превышен лимит подключений.");
                        continue;
                    }

                    Task.Run(() => HandleClient(client));
                }
                catch (SocketException)
                {
                    if (running) Log("Ошибка сокета при ожидании клиента.");
                }
                catch (ObjectDisposedException) { }
            }
        }

        private void HandleClient(TcpClient client)
        {
            string login = "неизвестный";
            try
            {
                using (client)
                using (NetworkStream stream = client.GetStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                using (StreamWriter writer = new StreamWriter(stream, Encoding.UTF8))
                {
                    writer.AutoFlush = true;

                    string auth = reader.ReadLine();
                    if (auth == null)
                        return;

                    string[] authParts = auth.Split('|');
                    if (authParts.Length != 3 || authParts[0] != "AUTH")
                    {
                        writer.WriteLine("AUTH_FAIL|Неверный формат авторизации.");
                        return;
                    }

                    login = authParts[1];
                    string password = authParts[2];

                    if (!CheckUser(login, password))
                    {
                        writer.WriteLine("AUTH_FAIL|Неверный логин или пароль.");
                        Log("Неудачная попытка входа: " + login);
                        return;
                    }

                    int waitSeconds = GetWaitSeconds(login);
                    if (waitSeconds > 0)
                    {
                        writer.WriteLine("AUTH_WAIT|Повторное подключение возможно через " +
                                         waitSeconds + " сек.");
                        return;
                    }

                    writer.WriteLine("AUTH_OK");
                    Log("Подключился: " + login + " | " + DateTime.Now);

                    string request;
                    while ((request = reader.ReadLine()) != null)
                    {
                        if (request.ToLower() == "exit") break;

                        string response = ProcessRequest(login, request);
                        writer.WriteLine(response);

                        if (response.StartsWith("OK_LIMIT") ||
                            response.StartsWith("LIMIT"))
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Ошибка клиента " + login + ": " + ex.Message);
            }
            finally
            {
                Interlocked.Decrement(ref activeClients);
                Log("Отключился: " + login + " | " + DateTime.Now);
            }
        }

        private bool CheckUser(string login, string password)
        {
            lock (usersLock)
            {
                string savedPassword;
                return users.TryGetValue(login, out savedPassword) &&
                       savedPassword == password;
            }
        }

        private int GetWaitSeconds(string login)
        {
            lock (statesLock)
            {
                UserState state;
                if (!states.TryGetValue(login, out state)) return 0;

                TimeSpan left = state.BlockedUntil - DateTime.Now;
                if (left.TotalSeconds > 0)
                    return (int)Math.Ceiling(left.TotalSeconds);

                // После окончания минутной блокировки лимит начинается заново.
                state.Requests = 0;
                state.BlockedUntil = DateTime.MinValue;
                return 0;
            }
        }

        private string ProcessRequest(string login, string request)
        {
            UserState state;
            int requestNumber;

            lock (statesLock)
            {
                if (!states.TryGetValue(login, out state))
                {
                    state = new UserState();
                    states[login] = state;
                }

                if (state.BlockedUntil > DateTime.Now)
                    return "LIMIT|Лимит запросов исчерпан. Попробуйте позже.";

                if (state.BlockedUntil != DateTime.MinValue)
                {
                    state.Requests = 0;
                    state.BlockedUntil = DateTime.MinValue;
                }

                state.Requests++;
                requestNumber = state.Requests;

                if (requestNumber >= MaxRequests)
                    state.BlockedUntil = DateTime.Now.AddMinutes(1);
            }

            string[] currencies = request.Trim().ToUpper().Split(
                new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

            if (currencies.Length != 2)
                return "ERROR|Введите две валюты, например USD EUR.";

            decimal rate;
            if (!CurrencyRates.TryGetRate(currencies[0], currencies[1], out rate))
                return "ERROR|Неизвестная валюта или курс не найден.";

            Log("Запрос " + login + ": " + currencies[0] + " " + currencies[1] +
                " | курс: " + rate);

            string result = "OK|" + currencies[0] + " -> " + currencies[1] +
                            " = " + rate;

            if (requestNumber >= MaxRequests)
                return "OK_LIMIT|" + result.Substring(3) +
                       " | Лимит достигнут. Новая сессия через 1 минуту.";

            return result;
        }

        private static void Log(string message)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + message;
            Console.WriteLine(line);
            try { File.AppendAllText("server.log", line + Environment.NewLine); }
            catch { }
        }
    }

    class UserState
    {
        public int Requests;
        public DateTime BlockedUntil = DateTime.MinValue;
    }

    // Сетевая часть клиента отделена от интерфейса.
    class TcpCurrencyClient : IDisposable
    {
        private TcpClient client;
        private StreamReader reader;
        private StreamWriter writer;

        public void Connect(string host, int port, string login, string password)
        {
            client = new TcpClient();
            client.Connect(host, port);

            NetworkStream stream = client.GetStream();
            reader = new StreamReader(stream, Encoding.UTF8);
            writer = new StreamWriter(stream, Encoding.UTF8);
            writer.AutoFlush = true;

            writer.WriteLine("AUTH|" + login + "|" + password);
            string answer = reader.ReadLine();

            if (answer == "AUTH_OK") return;

            string[] parts = (answer ?? "AUTH_FAIL|Нет ответа сервера").Split('|');
            client.Close();
            throw new Exception(parts.Length > 1 ? parts[1] : answer);
        }

        public string GetRate(string request)
        {
            writer.WriteLine(request);
            string answer = reader.ReadLine();
            if (answer == null) return "Соединение закрыто сервером.";

            string[] parts = answer.Split(new char[] { '|' }, 2);
            if (parts.Length == 2)
            {
                if (parts[0] == "OK_LIMIT")
                    return "OK_LIMIT|" + parts[1];
                return parts[1];
            }
            return answer;
        }

        public void Dispose()
        {
            if (writer != null) writer.Dispose();
            if (reader != null) reader.Dispose();
            if (client != null) client.Close();
        }
    }

    static class CurrencyRates
    {
        private static readonly Dictionary<string, decimal> ToUsd =
            new Dictionary<string, decimal>
            {
                { "USD", 1.00m },
                { "EUR", 1.08m },
                { "RUB", 0.011m },
                { "GBP", 1.27m },
                { "JPY", 0.0067m }
            };

        public static bool TryGetRate(string from, string to, out decimal rate)
        {
            decimal fromUsd, toUsd;
            if (ToUsd.TryGetValue(from, out fromUsd) &&
                ToUsd.TryGetValue(to, out toUsd))
            {
                rate = fromUsd / toUsd;
                return true;
            }

            rate = 0;
            return false;
        }
    }
}

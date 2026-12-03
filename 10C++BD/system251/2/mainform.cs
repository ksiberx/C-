using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ComputerPartsUdpProject
{
    public class MainForm : Form
    {
        private TextBox serverPortBox, maxClientsBox, logBox;
        private Button startServerButton, stopServerButton;
        private TextBox clientHostBox, clientPortBox, clientNameBox, requestBox, answerBox;
        private Button connectButton, disconnectButton, sendButton;
        private UdpPartsServer server;
        private UdpPartsClient client;
        private System.Windows.Forms.Timer cleanupTimer;

        public MainForm()
        {
            Text = "Комплектующие — UDP сервер и клиент";
            Size = new Size(900, 650);
            StartPosition = FormStartPosition.CenterScreen;
            BuildInterface();

            cleanupTimer = new System.Windows.Forms.Timer();
            cleanupTimer.Interval = 30000;
            cleanupTimer.Tick += (s, e) =>
            {
                if (server != null) server.RemoveInactiveClients();
            };
            cleanupTimer.Start();
        }

        private void BuildInterface()
        {
            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            Controls.Add(tabs);

            TabPage serverTab = new TabPage("Сервер");
            TabPage clientTab = new TabPage("Клиент");
            tabs.TabPages.Add(serverTab);
            tabs.TabPages.Add(clientTab);

            Label portLabel = new Label { Text = "Порт:", Left = 20, Top = 22, Width = 70 };
            serverPortBox = new TextBox { Text = "5000", Left = 95, Top = 18, Width = 90 };
            Label maxLabel = new Label { Text = "Макс. клиентов:", Left = 210, Top = 22, Width = 110 };
            maxClientsBox = new TextBox { Text = "5", Left = 325, Top = 18, Width = 70 };
            startServerButton = new Button { Text = "Запустить сервер", Left = 420, Top = 16, Width = 140 };
            stopServerButton = new Button { Text = "Остановить", Left = 570, Top = 16, Width = 110, Enabled = false };

            startServerButton.Click += StartServer;
            stopServerButton.Click += StopServer;

            logBox = new TextBox
            {
                Left = 20, Top = 65, Width = 830, Height = 500,
                Multiline = true, ScrollBars = ScrollBars.Vertical,
                ReadOnly = true, Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                AnchorStyles.Left | AnchorStyles.Right
            };

            serverTab.Controls.AddRange(new Control[] {
                portLabel, serverPortBox, maxLabel, maxClientsBox,
                startServerButton, stopServerButton, logBox
            });

            int y = 25;
            AddClientLabel(clientTab, "Адрес сервера:", 20, y);
            clientHostBox = AddClientText(clientTab, "127.0.0.1", 130, y, 150);
            AddClientLabel(clientTab, "Порт:", 310, y);
            clientPortBox = AddClientText(clientTab, "5000", 360, y, 80);

            y = 70;
            AddClientLabel(clientTab, "Имя клиента:", 20, y);
            clientNameBox = AddClientText(clientTab, "Client1", 130, y, 150);
            connectButton = new Button { Text = "Подключиться", Left = 310, Top = y - 3, Width = 130 };
            disconnectButton = new Button { Text = "Отключиться", Left = 450, Top = y - 3, Width = 120, Enabled = false };
            connectButton.Click += ConnectClient;
            disconnectButton.Click += DisconnectClient;

            y = 130;
            AddClientLabel(clientTab, "Комплектующая:", 20, y);
            requestBox = AddClientText(clientTab, "Процессор", 130, y, 220);
            sendButton = new Button { Text = "Узнать цену", Left = 370, Top = y - 3, Width = 120, Enabled = false };
            sendButton.Click += SendRequest;

            answerBox = new TextBox
            {
                Left = 20, Top = 180, Width = 700, Height = 300,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            clientTab.Controls.AddRange(new Control[] {
                connectButton, disconnectButton, sendButton, answerBox
            });

            Label hint = new Label
            {
                Text = "Доступные названия: Процессор, Видеокарта, Оперативная память, SSD, Материнская плата, Блок питания",
                Left = 20, Top = 155, Width = 820, Height = 20
            };
            clientTab.Controls.Add(hint);
        }

        private void AddClientLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label { Text = text, Left = x, Top = y + 3, Width = 110 });
        }

        private TextBox AddClientText(Control parent, string value, int x, int y, int width)
        {
            TextBox box = new TextBox { Text = value, Left = x, Top = y, Width = width };
            parent.Controls.Add(box);
            return box;
        }

        private void StartServer(object sender, EventArgs e)
        {
            int port, maxClients;
            if (!int.TryParse(serverPortBox.Text, out port) ||
                !int.TryParse(maxClientsBox.Text, out maxClients) ||
                port < 1 || port > 65535 || maxClients < 1)
            {
                MessageBox.Show("Проверьте порт и максимальное количество клиентов.");
                return;
            }

            try
            {
                server = new UdpPartsServer(port, maxClients, AddLog);
                server.Start();
                startServerButton.Enabled = false;
                stopServerButton.Enabled = true;
                AddLog("Сервер запущен.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось запустить сервер: " + ex.Message);
            }
        }

        private void StopServer(object sender, EventArgs e)
        {
            if (server != null)
            {
                server.Stop();
                server = null;
            }
            startServerButton.Enabled = true;
            stopServerButton.Enabled = false;
            AddLog("Сервер остановлен.");
        }

        private void ConnectClient(object sender, EventArgs e)
        {
            int port;
            if (!int.TryParse(clientPortBox.Text, out port))
            {
                MessageBox.Show("Неверный порт.");
                return;
            }

            try
            {
                client = new UdpPartsClient(clientHostBox.Text, port);
                string result = client.Connect(clientNameBox.Text);
                answerBox.AppendText(result + Environment.NewLine);
                connectButton.Enabled = false;
                disconnectButton.Enabled = true;
                sendButton.Enabled = true;
            }
            catch (Exception ex)
            {
                client = null;
                MessageBox.Show(ex.Message);
            }
        }

        private void DisconnectClient(object sender, EventArgs e)
        {
            if (client != null)
            {
                client.Disconnect();
                client = null;
            }
            connectButton.Enabled = true;
            disconnectButton.Enabled = false;
            sendButton.Enabled = false;
            answerBox.AppendText("Клиент отключён." + Environment.NewLine);
        }

        private void SendRequest(object sender, EventArgs e)
        {
            if (client == null) return;
            try
            {
                string result = client.GetPrice(requestBox.Text);
                answerBox.AppendText(DateTime.Now.ToString("HH:mm:ss") + " — " +
                                     requestBox.Text + ": " + result + Environment.NewLine);
            }
            catch (Exception ex)
            {
                answerBox.AppendText("Ошибка: " + ex.Message + Environment.NewLine);
            }
        }

        private void AddLog(string message)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AddLog), message);
                return;
            }
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                          " | " + message;
            logBox.AppendText(line + Environment.NewLine);
            try { File.AppendAllText("server.log", line + Environment.NewLine); }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (client != null) client.Disconnect();
            if (server != null) server.Stop();
            cleanupTimer.Stop();
            base.OnFormClosing(e);
        }
    }

    // UDP-сервер: каждый клиент определяется по IP-адресу и UDP-порту.
    class UdpPartsServer
    {
        private readonly int port;
        private readonly int maxClients;
        private readonly Action<string> log;
        private UdpClient udp;
        private volatile bool running;
        private readonly object sync = new object();
        private readonly Dictionary<string, ClientInfo> clients =
            new Dictionary<string, ClientInfo>();

        private readonly Dictionary<string, decimal> prices =
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
            {
                { "Процессор", 18500m },
                { "Видеокарта", 42000m },
                { "Оперативная память", 4500m },
                { "SSD", 5200m },
                { "Материнская плата", 9800m },
                { "Блок питания", 6300m }
            };

        public UdpPartsServer(int port, int maxClients, Action<string> log)
        {
            this.port = port;
            this.maxClients = maxClients;
            this.log = log;
        }

        public void Start()
        {
            udp = new UdpClient(port);
            running = true;
            Task.Run((Action)ReceiveLoop);
            log("Ожидание UDP-запросов на порту " + port);
        }

        public void Stop()
        {
            running = false;
            if (udp != null) udp.Close();
        }

        private async void ReceiveLoop()
        {
            while (running)
            {
                try
                {
                    UdpReceiveResult received = await udp.ReceiveAsync();
                    string message = Encoding.UTF8.GetString(received.Buffer);
                    string key = received.RemoteEndPoint.ToString();
                    string[] parts = message.Split('|');

                    if (parts.Length == 2 && parts[0] == "HELLO")
                        HandleHello(key, parts[1], received.RemoteEndPoint);
                    else if (parts.Length == 1 && parts[0] == "BYE")
                        HandleBye(key);
                    else if (parts.Length == 2 && parts[0] == "PRICE")
                        HandlePrice(key, parts[1], received.RemoteEndPoint);
                    else
                        Send("ERROR|Неизвестная команда.", received.RemoteEndPoint);
                }
                catch (ObjectDisposedException) { break; }
                catch (SocketException) { if (running) log("Ошибка UDP-сокета."); }
                catch (Exception ex) { if (running) log("Ошибка: " + ex.Message); }
            }
        }

        private void HandleHello(string key, string name, IPEndPoint endpoint)
        {
            lock (sync)
            {
                RemoveInactiveClientsInternal();

                ClientInfo info;
                if (clients.TryGetValue(key, out info))
                {
                    info.LastActivity = DateTime.Now;
                    Send("WELCOME|Вы уже зарегистрированы.", endpoint);
                    return;
                }

                if (clients.Count >= maxClients)
                {
                    Send("BUSY|Достигнут лимит подключённых клиентов.", endpoint);
                    log("Отказано в подключении: " + key + " (сервер занят)");
                    return;
                }

                clients[key] = new ClientInfo(name, DateTime.Now);
                Send("WELCOME|Подключение выполнено.", endpoint);
                log("Клиент подключился: " + name + " [" + key + "]");
            }
        }

        private void HandleBye(string key)
        {
            lock (sync)
            {
                ClientInfo info;
                if (clients.TryGetValue(key, out info))
                {
                    clients.Remove(key);
                    log("Клиент отключился: " + info.Name + " [" + key +
                        "], время сессии: " + (DateTime.Now - info.ConnectedAt).ToString(@"hh\:mm\:ss"));
                }
            }
        }

        private void HandlePrice(string key, string partName, IPEndPoint endpoint)
        {
            string response;
            lock (sync)
            {
                ClientInfo info;
                if (!clients.TryGetValue(key, out info))
                {
                    Send("ERROR|Сначала подключитесь к серверу.", endpoint);
                    return;
                }

                info.LastActivity = DateTime.Now;

                DateTime now = DateTime.Now;
                info.Requests.RemoveAll(t => (now - t).TotalHours >= 1);
                if (info.Requests.Count >= 10)
                {
                    Send("LIMIT|Лимит: не более 10 запросов за час.", endpoint);
                    log("Превышен лимит запросов: " + info.Name);
                    return;
                }

                info.Requests.Add(now);
                decimal price;
                if (prices.TryGetValue(partName.Trim(), out price))
                    response = "PRICE_OK|Цена на " + partName + " — " +
                               price.ToString("0.00") + " руб.";
                else
                    response = "ERROR|Такой комплектующей нет в каталоге.";

                log("Запрос от " + info.Name + ": " + partName);
            }

            Send(response, endpoint);
        }

        public void RemoveInactiveClients()
        {
            lock (sync) RemoveInactiveClientsInternal();
        }

        private void RemoveInactiveClientsInternal()
        {
            List<string> remove = new List<string>();
            foreach (KeyValuePair<string, ClientInfo> item in clients)
            {
                if ((DateTime.Now - item.Value.LastActivity).TotalMinutes >= 10)
                    remove.Add(item.Key);
            }

            foreach (string key in remove)
            {
                ClientInfo info = clients[key];
                string name = info.Name;
                clients.Remove(key);
                log("Клиент отключён за неактивность (10 минут): " + name + " [" + key +
                    "], время сессии: " + (DateTime.Now - info.ConnectedAt).ToString(@"hh\:mm\:ss"));
            }
        }

        private void Send(string message, IPEndPoint endpoint)
        {
            if (udp == null || !running) return;
            byte[] data = Encoding.UTF8.GetBytes(message);
            try { udp.Send(data, data.Length, endpoint); }
            catch { }
        }
    }

    class ClientInfo
    {
        public string Name;
        public DateTime ConnectedAt;
        public DateTime LastActivity;
        public List<DateTime> Requests = new List<DateTime>();

        public ClientInfo(string name, DateTime time)
        {
            Name = name;
            ConnectedAt = time;
            LastActivity = time;
        }
    }

    // UDP-клиент. Тайм-аут нужен, так как UDP не гарантирует доставку пакетов.
    class UdpPartsClient
    {
        private UdpClient udp;
        private IPEndPoint server;

        public UdpPartsClient(string host, int port)
        {
            server = new IPEndPoint(Dns.GetHostAddresses(host)[0], port);
            udp = new UdpClient();
            udp.Client.ReceiveTimeout = 3000;
            udp.Connect(server);
        }

        public string Connect(string name)
        {
            Send("HELLO|" + name);
            string response = Receive();
            if (response.StartsWith("WELCOME|")) return response.Substring(8);
            throw new Exception(response.Contains("|") ? response.Split('|')[1] : response);
        }

        public string GetPrice(string partName)
        {
            Send("PRICE|" + partName);
            string response = Receive();
            string[] parts = response.Split(new char[] { '|' }, 2);
            return parts.Length == 2 ? parts[1] : response;
        }

        public void Disconnect()
        {
            if (udp == null) return;
            try { Send("BYE"); } catch { }
            udp.Close();
            udp = null;
        }

        private void Send(string message)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            udp.Send(data, data.Length);
        }

        private string Receive()
        {
            IPEndPoint remote = null;
            byte[] data = udp.Receive(ref remote);
            return Encoding.UTF8.GetString(data);
        }
    }
}

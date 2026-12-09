using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace NetworkProgrammingShort
{
    static class Program
    {
        [STAThread] static void Main()
        {
            Application.EnableVisualStyles();
            Application.Run(new Form1());
        }
    }

    public class Form1 : Form
    {
        TextBox key = new TextBox(), site = new TextBox(), word = new TextBox(), log = new TextBox();
        NumericUpDown time = new NumericUpDown(), threads = new NumericUpDown();
        Label dice = new Label();
        Crawler crawler;

        public Form1()
        {
            Text = "Практическая работа"; Size = new Size(800, 600);
            var tabs = new TabControl { Dock = DockStyle.Fill }; Controls.Add(tabs);
            var game = new TabPage("Кости"); tabs.TabPages.Add(game);
            Add(game, "API key:", key, 20, 20, 400);
            var mode = new ComboBox { Left = 20, Top = 60, Width = 200 };
            mode.Items.AddRange(new object[] { "Человек — человек", "Человек — компьютер" });
            mode.SelectedIndex = 0; game.Controls.Add(mode);
            var roll = new Button { Text = "Бросить", Left = 240, Top = 58 };
            game.Controls.Add(roll);
            dice.SetBounds(20, 120, 700, 100); dice.Font = new Font("Arial", 24, FontStyle.Bold);
            game.Controls.Add(dice);
            roll.Click += async (s, e) =>
            {
                try
                {
                    roll.Enabled = false; dice.Text = "Бросок...";
                    int[] n = await GetDice(key.Text);
                    dice.Text = "Игрок 1: " + n[0] + "       " +
                        (mode.SelectedIndex == 0 ? "Игрок 2: " : "Компьютер: ") + n[1] +
                        (n[0] == n[1] ? "   Ничья" : n[0] > n[1] ? "   Победил игрок 1" : "   Победил игрок 2");
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
                finally { roll.Enabled = true; }
            };

            var search = new TabPage("Поиск"); tabs.TabPages.Add(search);
            Add(search, "Сайт:", site, 20, 15, 650); site.Text = "https://example.com";
            Add(search, "Текст:", word, 20, 50, 650);
            time.SetBounds(20, 90, 80, 25); time.Minimum = 1; time.Maximum = 3600; time.Value = 60; search.Controls.Add(time);
            threads.SetBounds(120, 90, 80, 25); threads.Minimum = 1; threads.Maximum = 20; threads.Value = 3; search.Controls.Add(threads);
            var start = new Button { Text = "Старт / продолжить", Left = 220, Top = 88 };
            var pause = new Button { Text = "Пауза", Left = 370, Top = 88 };
            var stop = new Button { Text = "Стоп", Left = 450, Top = 88 };
            search.Controls.AddRange(new Control[] { start, pause, stop });
            log.SetBounds(20, 130, 730, 390); log.Multiline = true; log.ScrollBars = ScrollBars.Vertical; log.ReadOnly = true; search.Controls.Add(log);

            start.Click += async (s, e) =>
            {
                if (crawler != null && crawler.Paused) { crawler.Resume(); return; }
                Uri u;
                if (!Uri.TryCreate(site.Text, UriKind.Absolute, out u) || word.Text.Trim() == "")
                { MessageBox.Show("Проверьте сайт и текст."); return; }
                crawler = new Crawler(u, word.Text, (int)time.Value, (int)threads.Value, AddLog);
                await crawler.Run();
            };
            pause.Click += (s, e) => { if (crawler != null) crawler.Pause(); };
            stop.Click += (s, e) => { if (crawler != null) crawler.Stop(); };
            threads.ValueChanged += (s, e) => { if (crawler != null) crawler.Limit = (int)threads.Value; };
        }

        void Add(Control p, string label, TextBox box, int x, int y, int width)
        {
            p.Controls.Add(new Label { Text = label, Left = x, Top = y + 3, Width = 70 });
            box.SetBounds(x + 75, y, width, 25); p.Controls.Add(box);
        }
        void AddLog(string s)
        {
            if (IsDisposed) return;
            BeginInvoke((Action)(() => log.AppendText(s + Environment.NewLine)));
        }

        async Task<int[]> GetDice(string apiKey)
        {
            if (apiKey.Trim() == "") throw new Exception("Введите API-ключ Random.org.");
            var data = new { jsonrpc = "2.0", method = "generateIntegers",
                parameters = new { apiKey = apiKey, n = 2, min = 1, max = 6, replacement = true }, id = 1 };
            using (var http = new HttpClient())
            {
                var r = await http.PostAsync("https://api.random.org/json-rpc/4/invoke",
                    new StringContent(new JavaScriptSerializer().Serialize(data), Encoding.UTF8, "application/json"));
                var obj = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(await r.Content.ReadAsStringAsync());
                if (obj.ContainsKey("error")) throw new Exception("Ошибка Random.org: " + obj["error"]);
                var result = (Dictionary<string, object>)obj["result"];
                var random = (Dictionary<string, object>)result["random"];
                var values = (object[])random["data"];
                return new[] { Convert.ToInt32(values[0]), Convert.ToInt32(values[1]) };
            }
        }
    }

    public class Crawler
    {
        readonly Uri root;
        readonly string text, file = "search_results.txt";
        readonly int seconds;
        readonly Action<string> log;
        readonly ConcurrentQueue<Uri> urls = new ConcurrentQueue<Uri>();
        readonly ConcurrentDictionary<string, bool> seen = new ConcurrentDictionary<string, bool>();
        readonly ManualResetEventSlim gate = new ManualResetEventSlim(true);
        readonly CancellationTokenSource stop = new CancellationTokenSource();
        int active, count = 1;
        public int Limit = 3;
        public bool Paused { get; private set; }

        public Crawler(Uri u, string t, int sec, int threads, Action<string> output)
        {
            root = u; text = t; seconds = sec; Limit = threads; log = output;
            urls.Enqueue(u); seen.TryAdd(u.AbsoluteUri, true);
        }

        public async Task Run()
        {
            using (var http = new HttpClient())
            {
                var tasks = new Task[20];
                for (int i = 0; i < tasks.Length; i++) tasks[i] = Worker(http);
                var all = Task.WhenAll(tasks);
                if (await Task.WhenAny(all, Task.Delay(seconds * 1000)) != all)
                    stop.Cancel();
                try { await all; } catch { }
            }
            log("Поиск завершён. Результаты: " + file);
        }

        async Task Worker(HttpClient http)
        {
            while (!stop.IsCancellationRequested && Volatile.Read(ref count) > 0)
            {
                gate.Wait(stop.Token);
                if (Interlocked.Increment(ref active) > Limit)
                { Interlocked.Decrement(ref active); await Task.Delay(100); continue; }

                try
                {
                    Uri url;
                    if (!urls.TryDequeue(out url)) { await Task.Delay(100); continue; }
                    string html = await http.GetStringAsync(url);
                    string plain = WebUtility.HtmlDecode(Regex.Replace(html, "<.*?>", " "));
                    int pos = plain.IndexOf(text, StringComparison.OrdinalIgnoreCase);
                    if (pos >= 0)
                    {
                        string fragment = plain.Substring(Math.Max(0, pos - 80), Math.Min(200, plain.Length - Math.Max(0, pos - 80)));
                        lock (file) File.AppendAllText(file, "URL: " + url + "\nФрагмент: " + fragment + "\nHTML: " + html + "\n\n");
                        log("Найдено: " + url);
                    }

                    foreach (Match m in Regex.Matches(html, "href=[\\\"']([^\\\"'#]+)", RegexOptions.IgnoreCase))
                    {
                        Uri next;
                        if (Uri.TryCreate(url, WebUtility.HtmlDecode(m.Groups[1].Value), out next) &&
                            next.Host == root.Host && seen.TryAdd(next.AbsoluteUri, true) &&
                            Interlocked.Increment(ref count) < 1000) urls.Enqueue(next);
                    }
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) { log("Ошибка: " + ex.Message); }
                finally { Interlocked.Decrement(ref count); Interlocked.Decrement(ref active); }
            }
        }
        public void Pause() { Paused = true; gate.Reset(); log("Пауза"); }
        public void Resume() { Paused = false; gate.Set(); log("Продолжение"); }
        public void Stop() { stop.Cancel(); gate.Set(); log("Остановка"); }
    }
}

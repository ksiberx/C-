using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MemoryPairsWinForms
{
    public class Form1 : Form
    {
        private const int Rows = 4;
        private const int Columns = 4;
        private const int TotalPairs = 8;
        private const int MaxMoves = 20;
        private const string HistoryFile = "memory_history.txt";

        private readonly Random random = new Random();
        private readonly Button[,] cards = new Button[Rows, Columns];
        private readonly int[,] values = new int[Rows, Columns];
        private readonly bool[,] found = new bool[Rows, Columns];

        private TableLayoutPanel gridPanel;
        private Label lblMoves;
        private Label lblPairs;
        private Label lblStatus;
        private Button btnNewGame;
        private ListBox lstHistory;
        private Timer timerHide;

        private Button firstCard;
        private Button secondCard;
        private bool waiting;
        private bool gameFinished;
        private int moves;
        private int pairsFound;
        private readonly List<string> history = new List<string>();

        public Form1()
        {
            Text = "Найди пару";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(650, 620);
            Size = new Size(780, 700);
            BuildInterface();
            LoadHistory();
            NewGame();

            timerHide = new Timer();
            timerHide.Interval = 800;
            timerHide.Tick += TimerHide_Tick;
        }

        private void BuildInterface()
        {
            TableLayoutPanel main = new TableLayoutPanel();
            main.Dock = DockStyle.Fill;
            main.ColumnCount = 2;
            main.RowCount = 1;
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
            Controls.Add(main);

            Panel gamePanel = new Panel();
            gamePanel.Dock = DockStyle.Fill;
            main.Controls.Add(gamePanel, 0, 0);

            Panel rightPanel = new Panel();
            rightPanel.Dock = DockStyle.Fill;
            main.Controls.Add(rightPanel, 1, 0);

            lblMoves = new Label
            {
                Text = "Ходов: 0",
                Left = 15, Top = 15, Width = 130, Height = 30,
                Font = new Font("Arial", 12, FontStyle.Bold)
            };
            lblPairs = new Label
            {
                Text = "Пары: 0 из 8",
                Left = 160, Top = 15, Width = 150, Height = 30,
                Font = new Font("Arial", 12, FontStyle.Bold)
            };
            btnNewGame = new Button
            {
                Text = "Новая игра",
                Left = 15, Top = 55, Width = 140, Height = 35
            };
            btnNewGame.Click += (s, e) => NewGame();

            lblStatus = new Label
            {
                Text = "Найдите все пары!",
                Left = 170, Top = 58, Width = 330, Height = 30,
                Font = new Font("Arial", 10, FontStyle.Bold)
            };

            gridPanel = new TableLayoutPanel
            {
                Name = "gridPanel",
                Left = 15, Top = 110, Width = 500, Height = 500,
                RowCount = Rows, ColumnCount = Columns,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single
            };

            for (int i = 0; i < Rows; i++)
                gridPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 25));
            for (int i = 0; i < Columns; i++)
                gridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Columns; c++)
                {
                    Button card = new Button
                    {
                        Dock = DockStyle.Fill,
                        Margin = new Padding(5),
                        Font = new Font("Arial", 22, FontStyle.Bold),
                        Text = "?",
                        Tag = new Point(r, c),
                        BackColor = Color.LightSteelBlue
                    };
                    card.Click += Card_Click;
                    cards[r, c] = card;
                    gridPanel.Controls.Add(card, c, r);
                }
            }

            gamePanel.Controls.Add(lblMoves);
            gamePanel.Controls.Add(lblPairs);
            gamePanel.Controls.Add(btnNewGame);
            gamePanel.Controls.Add(lblStatus);
            gamePanel.Controls.Add(gridPanel);

            Label historyTitle = new Label
            {
                Text = "История игр",
                Left = 12, Top = 18, Width = 170, Height = 30,
                Font = new Font("Arial", 12, FontStyle.Bold)
            };
            lstHistory = new ListBox
            {
                Left = 12, Top = 55, Width = 190, Height = 400,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right
            };
            rightPanel.Controls.Add(historyTitle);
            rightPanel.Controls.Add(lstHistory);
        }

        private void NewGame()
        {
            timerHide?.Stop();
            List<int> deck = new List<int>();
            for (int i = 1; i <= TotalPairs; i++)
            {
                deck.Add(i);
                deck.Add(i);
            }

            // Перемешивание Фишера — Йетса.
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int temp = deck[i];
                deck[i] = deck[j];
                deck[j] = temp;
            }

            int index = 0;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Columns; c++)
                {
                    values[r, c] = deck[index++];
                    found[r, c] = false;
                    cards[r, c].Text = "?";
                    cards[r, c].Enabled = true;
                    cards[r, c].BackColor = Color.LightSteelBlue;
                }
            }

            firstCard = null;
            secondCard = null;
            waiting = false;
            gameFinished = false;
            moves = 0;
            pairsFound = 0;
            UpdateCounters();
            lblStatus.Text = "Найдите все пары!";
        }

        private void Card_Click(object sender, EventArgs e)
        {
            if (gameFinished || waiting) return;

            Button card = sender as Button;
            if (card == null || !card.Enabled) return;

            Point point = (Point)card.Tag;
            int r = point.X;
            int c = point.Y;

            if (found[r, c] || card == firstCard) return;

            card.Text = values[r, c].ToString();
            card.BackColor = Color.White;

            if (firstCard == null)
            {
                firstCard = card;
                lblStatus.Text = "Выберите вторую карточку.";
                return;
            }

            secondCard = card;
            moves++;
            UpdateCounters();

            Point firstPoint = (Point)firstCard.Tag;
            int firstValue = values[firstPoint.X, firstPoint.Y];

            if (firstValue == values[r, c])
            {
                found[firstPoint.X, firstPoint.Y] = true;
                found[r, c] = true;
                firstCard.Enabled = false;
                secondCard.Enabled = false;
                firstCard.BackColor = Color.LightGreen;
                secondCard.BackColor = Color.LightGreen;
                pairsFound++;
                firstCard = null;
                secondCard = null;
                UpdateCounters();
                lblStatus.Text = "Найдена пара!";

                if (pairsFound == TotalPairs)
                    FinishGame(true);
                else if (moves >= MaxMoves)
                    FinishGame(false);
            }
            else
            {
                waiting = true;
                lblStatus.Text = "Не совпало.";
                timerHide.Start();
            }
        }

        private void TimerHide_Tick(object sender, EventArgs e)
        {
            timerHide.Stop();

            if (firstCard != null)
            {
                firstCard.Text = "?";
                firstCard.BackColor = Color.LightSteelBlue;
            }
            if (secondCard != null)
            {
                secondCard.Text = "?";
                secondCard.BackColor = Color.LightSteelBlue;
            }

            firstCard = null;
            secondCard = null;
            waiting = false;

            if (moves >= MaxMoves)
                FinishGame(false);
            else
                lblStatus.Text = "Попробуйте ещё раз.";
        }

        private void UpdateCounters()
        {
            lblMoves.Text = "Ходов: " + moves + " / " + MaxMoves;
            lblPairs.Text = "Пары: " + pairsFound + " из " + TotalPairs;
        }

        private void FinishGame(bool won)
        {
            if (gameFinished) return;
            gameFinished = true;
            waiting = false;
            timerHide.Stop();

            foreach (Button card in cards)
                card.Enabled = false;

            string result = won ? "Победа" : "Поражение";
            lblStatus.Text = won ? "Победа! Все пары найдены." : "Поражение! Лимит ходов исчерпан.";
            string record = DateTime.Now.ToString("dd.MM.yyyy HH:mm") +
                            " — " + result + ", ходов: " + moves;

            history.Insert(0, record);
            if (history.Count > 5)
                history.RemoveRange(5, history.Count - 5);

            UpdateHistoryList();
            SaveHistory();
            MessageBox.Show(won ? "Поздравляем! Вы нашли все пары." :
                "Ходы закончились. Попробуйте ещё раз.",
                result, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LoadHistory()
        {
            try
            {
                if (File.Exists(HistoryFile))
                {
                    history.Clear();
                    history.AddRange(File.ReadAllLines(HistoryFile).Take(5));
                    UpdateHistoryList();
                }
            }
            catch
            {
                MessageBox.Show("Не удалось загрузить историю игр.");
            }
        }

        private void SaveHistory()
        {
            try
            {
                File.WriteAllLines(HistoryFile, history);
            }
            catch
            {
                MessageBox.Show("Не удалось сохранить историю игр.");
            }
        }

        private void UpdateHistoryList()
        {
            lstHistory.Items.Clear();
            foreach (string item in history)
                lstHistory.Items.Add(item);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!gameFinished && moves > 0)
            {
                DialogResult answer = MessageBox.Show(
                    "Игра не завершена. Выйти?",
                    "Подтверждение выхода",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (answer == DialogResult.No)
                {
                    e.Cancel = true;
                    return;
                }
            }

            base.OnFormClosing(e);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace sorting_lab_4
{
    public class MainForm : Form
    {
        private TabControl tabControl;

        // --- Поля для Задания 1 ---
        private TextBox? txtInput1;
        private TextBox? txtLog1;
        private ComboBox? cmbAlgo;
        private NumericUpDown? numDelay;
        private Button? btnSort1;
        private Button? btnPause1;
        private Panel? pnlBars;          
        private Panel? treeScrollPanel;  
        private PictureBox? treePictureBox; 
        private bool isSorting = false;
        private ManualResetEventSlim pauseEvent1 = new ManualResetEventSlim(true);

        private int[]? currentArray;
        private int highlightIdx1 = -1;
        private int highlightIdx2 = -1;
        private int swapIdx1 = -1;
        private int swapIdx2 = -1;
        private int rangeStart = -1;
        private int rangeEnd = -1;
        private int pivotIdx = -1;

        // Для дерева рекурсии
        private List<(int left, int right, int level, bool active, bool done)> treeNodes = new List<(int, int, int, bool, bool)>();

        // --- Поля для Задания 2 ---
        private TextBox? txtFileA;
        private TextBox? txtFileB;
        private TextBox? txtFileC;
        private ComboBox? cmbExtMethod;
        private ComboBox? cmbSortField;
        private List<string>? dataA;
        private bool isExtSorting = false;
        private TextBox? txtLog2;
        private Button? btnPause2;
        private ManualResetEventSlim pauseEvent2 = new ManualResetEventSlim(true);

        // --- Поля для Задания 3 ---
        private RichTextBox? rtbTextLog;
        private DataGridView? dgvResults;
        private ComboBox? cmbTextAlgoCompare;
        private ComboBox? cmbTextAlgoRadix;
        private string[]? loadedWords = null;
        private Button? btnPause3;
        private ManualResetEventSlim pauseEvent3 = new ManualResetEventSlim(true);

        // Панель для визуализации Radix
        private Panel? pnlRadixVis;
        private List<string> radixWordsToDraw = new List<string>();
        private int radixCurrentCharIdx = -1;
        private Dictionary<char, List<string>> radixBuckets = new Dictionary<char, List<string>>();

        public MainForm()
        {
            SetupUI();
        }

        private void SetupUI()
        {
            this.Text = "Лабораторная работа №4: Алгоритмы сортировки";
            this.Size = new Size(1200, 900);
            this.DoubleBuffered = true;

            tabControl = new TabControl { Dock = DockStyle.Fill };

            TabPage page1 = new TabPage("Задание 1. Внутренняя сортировка");
            TabPage page2 = new TabPage("Задание 2. Внешняя сортировка");
            TabPage page3 = new TabPage("Задание 3. Текст и эксперименты");

            tabControl.TabPages.Add(page1);
            tabControl.TabPages.Add(page2);
            tabControl.TabPages.Add(page3);

            SetupTask1(page1);
            SetupTask2(page2);
            SetupTask3(page3);

            this.Controls.Add(tabControl);
        }

        // ==========================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ДЛЯ ПАУЗЫ
        // ==========================================
        private void WaitIfPaused(ManualResetEventSlim pauseEvent, int delay)
        {
            pauseEvent.Wait();
            if (delay > 0) Thread.Sleep(delay);
        }

        private async Task WaitIfPausedAsync(ManualResetEventSlim pauseEvent, int delay)
        {
            while (!pauseEvent.IsSet) await Task.Delay(100);
            if (delay > 0) await Task.Delay(delay);
        }

        #region Задание 1: Внутренняя сортировка

        private void SetupTask1(TabPage page)
        {
            Panel topPanel = new Panel { Dock = DockStyle.Top, Height = 120 };

            Label lblIn = new Label { Text = "Исходный массив (через запятую):", Location = new Point(10, 10), AutoSize = true };
            txtInput1 = new TextBox { Location = new Point(10, 30), Width = 300, Text = "15, 4, 9, 1, 20, 6, 3, 8, 12, 7" };

            Button btnGenArr = new Button { Text = "Случайный массив", Location = new Point(320, 28), Width = 140 };
            btnGenArr.Click += (s, e) => {
                Random rnd = new Random();
                txtInput1.Text = string.Join(", ", Enumerable.Range(0, 15).Select(_ => rnd.Next(5, 100)));
            };

            Label lblAlgo = new Label { Text = "Алгоритм:", Location = new Point(10, 60), AutoSize = true };
            cmbAlgo = new ComboBox { Location = new Point(10, 80), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbAlgo.Items.AddRange(new string[] {
                "Квадратичная: Сортировка выбором (SelectSort)",
                "Квадратичная: Пузырьковая (BubbleSort)",
                "Квадратичная: Вставками (InsertSort)",
                "Субквадратичная: Шелла (ShellSort)",
                "Квадратичная: Шейкерная (CocktailSort)",
                "Усовершенствованная: Быстрая (QuickSort)",
                "Усовершенствованная: Пирамидальная (HeapSort)",
                "Усовершенствованная: Слиянием (MergeSort)",
                "Усовершенствованная: Гномья (GnomeSort)"
            });
            cmbAlgo.SelectedIndex = 0;

            Label lblDelay = new Label { Text = "Задержка (мс):", Location = new Point(320, 60), AutoSize = true };
            numDelay = new NumericUpDown { Location = new Point(320, 80), Width = 60, Maximum = 2000, Minimum = 0, Value = 150 };

            btnSort1 = new Button { Text = "Сортировать", Location = new Point(390, 78), Width = 110 };
            btnSort1.Click += BtnSort1_Click;

            btnPause1 = new Button { Text = "Пауза", Location = new Point(510, 78), Width = 100, Enabled = false };
            btnPause1.Click += (s, e) => {
                if (pauseEvent1.IsSet) { pauseEvent1.Reset(); btnPause1.Text = "Продолжить"; }
                else { pauseEvent1.Set(); btnPause1.Text = "Пауза"; }
            };

            Button btnSaveLog1 = new Button { Text = "Сохранить лог", Location = new Point(620, 78), Width = 110 };
            btnSaveLog1.Click += (s, e) => SaveLogToFile(txtLog1?.Text, "Log_Task1.txt");

            topPanel.Controls.Add(lblIn); topPanel.Controls.Add(txtInput1); topPanel.Controls.Add(btnGenArr);
            topPanel.Controls.Add(lblAlgo); topPanel.Controls.Add(cmbAlgo);
            topPanel.Controls.Add(lblDelay); topPanel.Controls.Add(numDelay);
            topPanel.Controls.Add(btnSort1); topPanel.Controls.Add(btnPause1); topPanel.Controls.Add(btnSaveLog1);

            pnlBars = new Panel { Dock = DockStyle.Top, Height = 200, BackColor = Color.White };
            pnlBars.Paint += PnlBars_Paint;

            treeScrollPanel = new Panel { Dock = DockStyle.Top, Height = 250, AutoScroll = true, BackColor = Color.WhiteSmoke };

            treePictureBox = new PictureBox
            {
                Location = new Point(0, 0),
                Size = new Size(1000, 500),
                BackColor = Color.WhiteSmoke
            };
            treePictureBox.Paint += TreePictureBox_Paint;

            treePictureBox.MouseWheel += (s, e) =>
            {
                float zoomFactor = e.Delta > 0 ? 1.2f : 0.8f;

                Point mousePos = treePictureBox.PointToClient(Cursor.Position);

                int newWidth = (int)(treePictureBox.Width * zoomFactor);
                int newHeight = (int)(treePictureBox.Height * zoomFactor);

                if (newWidth < 200 || newWidth > 10000 || newHeight < 100 || newHeight > 5000) return;

                treePictureBox.Size = new Size(newWidth, newHeight);

                treeScrollPanel.AutoScrollPosition = new Point(
                    (int)((treePictureBox.Width - treeScrollPanel.ClientSize.Width) * ((float)mousePos.X / treePictureBox.Width)),
                    (int)((treePictureBox.Height - treeScrollPanel.ClientSize.Height) * ((float)mousePos.Y / treePictureBox.Height))
                );

                treePictureBox.Invalidate();
            };

            treeScrollPanel.Controls.Add(treePictureBox);

            txtLog1 = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Font = new Font("Consolas", 10) };

            page.Controls.Add(txtLog1);
            page.Controls.Add(treeScrollPanel);
            page.Controls.Add(pnlBars);
            page.Controls.Add(topPanel);
        }

        private void PnlBars_Paint(object? sender, PaintEventArgs e)
        {
            if (pnlBars == null || currentArray == null || currentArray.Length == 0) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int n = currentArray.Length;
            int maxVal = currentArray.Max();
            int panelWidth = pnlBars.Width;
            int panelHeight = pnlBars.Height;

            int barWidth = (panelWidth - 20) / n;
            int spacing = 2;

            for (int i = 0; i < n; i++)
            {
                int val = currentArray[i];
                int barHeight = (int)((double)val / maxVal * (panelHeight - 40));
                int x = 10 + i * barWidth;
                int y = panelHeight - barHeight - 10;

                Brush brush = Brushes.LightGray;

                if (i >= rangeStart && i <= rangeEnd && rangeStart != -1) brush = Brushes.LightBlue;
                if (i == pivotIdx) brush = Brushes.MediumPurple;
                if (i == highlightIdx1 || i == highlightIdx2) brush = Brushes.Gold;
                if (i == swapIdx1 || i == swapIdx2) brush = Brushes.Red;

                g.FillRectangle(brush, x, y, barWidth - spacing, barHeight);
                g.DrawRectangle(Pens.Black, x, y, barWidth - spacing, barHeight);

                if (barWidth > 25)
                {
                    string text = val.ToString();
                    SizeF textSize = g.MeasureString(text, this.Font);
                    g.DrawString(text, this.Font, Brushes.Black, x + (barWidth - spacing - textSize.Width) / 2, y - 18);
                }
            }
        }

        private void TreePictureBox_Paint(object? sender, PaintEventArgs e)
        {
            if (sender is not PictureBox pb || currentArray == null || treeNodes.Count == 0) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            float startX = pb.Width / 2f;
            float startY = 50f;
            float maxSpacing = pb.Width / 8f;

            var root = treeNodes.OrderBy(n => n.level).FirstOrDefault();
            if (root != default) DrawNode(g, root, startX, startY, maxSpacing, pb);
        }

        private void DrawNode(Graphics g, (int left, int right, int level, bool active, bool done) node, float x, float y, float spacing, PictureBox pb)
        {
            if (currentArray == null) return;

            if (node.left < node.right)
            {
                int mid = (node.left + node.right) / 2;

                var leftChild = treeNodes.FirstOrDefault(n => n.level == node.level + 1 && n.left == node.left && n.right == mid);
                var rightChild = treeNodes.FirstOrDefault(n => n.level == node.level + 1 && n.left == mid + 1 && n.right == node.right);

                float verticalSpacing = (pb.Height - 100) / (float)(treeNodes.Max(n => n.level) + 1);
                float childY = y + verticalSpacing;

                float nextSpacing = spacing / 2f;

                if (leftChild != default)
                {
                    g.DrawLine(Pens.Gray, x, y, x - spacing, childY);
                    DrawNode(g, leftChild, x - spacing, childY, nextSpacing, pb);
                }

                if (rightChild != default)
                {
                    g.DrawLine(Pens.Gray, x, y, x + spacing, childY);
                    DrawNode(g, rightChild, x + spacing, childY, nextSpacing, pb);
                }
            }

            Brush b = Brushes.White;
            if (node.active) b = Brushes.LightGreen;
            else if (node.done) b = Brushes.LightGray;

            int radius = 16;
            g.FillEllipse(b, x - radius, y - radius, radius * 2, radius * 2);
            g.DrawEllipse(Pens.Black, x - radius, y - radius, radius * 2, radius * 2);

            string label = (node.left == node.right) ? currentArray[node.left].ToString() : $"{node.left}-{node.right}";
            SizeF textSize = g.MeasureString(label, this.Font);
            g.DrawString(label, this.Font, Brushes.Black, x - textSize.Width / 2, y - textSize.Height / 2);
        }

        private void ResetHighlights()
        {
            highlightIdx1 = -1; highlightIdx2 = -1;
            swapIdx1 = -1; swapIdx2 = -1;
            rangeStart = -1; rangeEnd = -1;
            pivotIdx = -1;
        }

        private void UpdateVisualizer(int h1 = -1, int h2 = -1, int s1 = -1, int s2 = -1, int rStart = -1, int rEnd = -1, int pivot = -1)
        {
            highlightIdx1 = h1; highlightIdx2 = h2;
            swapIdx1 = s1; swapIdx2 = s2;
            rangeStart = rStart; rangeEnd = rEnd;
            pivotIdx = pivot;

            if (pnlBars != null && pnlBars.InvokeRequired)
                pnlBars.Invoke(new Action(() => pnlBars.Invalidate()));
            else
                pnlBars?.Invalidate();
        }

        private async void BtnSort1_Click(object? sender, EventArgs e)
        {
            if (isSorting) return;

            Log1($"\r\n======================================================");
            Log1($"НОВЫЙ ЗАПУСК: {DateTime.Now:HH:mm:ss}");
            Log1($"======================================================");

            try
            {
                if (txtInput1 == null || cmbAlgo == null || numDelay == null || btnSort1 == null || btnPause1 == null) return;

                currentArray = txtInput1.Text.Split(',').Select(s => int.Parse(s.Trim())).ToArray();
                int delay = (int)numDelay.Value;
                string algo = cmbAlgo.SelectedItem?.ToString() ?? "";

                Log1($"Исходный массив: {string.Join(", ", currentArray)}");
                Log1($"Алгоритм: {algo}");
                Log1("--------------------------------------------------");

                ResetHighlights();
                treeNodes.Clear();
                pauseEvent1.Set();
                btnPause1.Text = "Пауза";
                UpdateVisualizer();
                if (treePictureBox != null) treePictureBox.Invalidate();

                long comparisons = 0;
                long swaps = 0;
                isSorting = true;
                btnSort1.Enabled = false;
                btnPause1.Enabled = true;

                await Task.Run(() =>
                {
                    if (algo.Contains("SelectSort")) SelectSort(currentArray, ref comparisons, ref swaps, delay);
                    else if (algo.Contains("BubbleSort")) BubbleSort(currentArray, ref comparisons, ref swaps, delay);
                    else if (algo.Contains("InsertSort")) InsertSort(currentArray, ref comparisons, ref swaps, delay);
                    else if (algo.Contains("ShellSort")) ShellSort(currentArray, ref comparisons, ref swaps, delay);
                    else if (algo.Contains("CocktailSort")) CocktailSort(currentArray, ref comparisons, ref swaps, delay);
                    else if (algo.Contains("QuickSort")) QuickSort(currentArray, 0, currentArray.Length - 1, ref comparisons, ref swaps, delay);
                    else if (algo.Contains("HeapSort")) HeapSort(currentArray, ref comparisons, ref swaps, delay);
                    else if (algo.Contains("MergeSort")) MergeSort(currentArray, 0, currentArray.Length - 1, 0, ref comparisons, ref swaps, delay);
                    else if (algo.Contains("GnomeSort")) GnomeSort(currentArray, ref comparisons, ref swaps, delay);
                });

                ResetHighlights();
                UpdateVisualizer();

                Log1("--------------------------------------------------");
                Log1($"Отсортированный массив: {string.Join(", ", currentArray)}");
                Log1($"Всего сравнений: {comparisons}");
                Log1($"Всего перестановок: {swaps}");
                Log1("--------------------------------------------------");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка ввода: " + ex.Message);
            }
            finally
            {
                isSorting = false;
                if (btnSort1 != null) btnSort1.Enabled = true;
                if (btnPause1 != null) btnPause1.Enabled = false;
            }
        }

        private void Log1(string msg)
        {
            if (txtLog1 == null || txtLog1.IsDisposed) return;
            if (txtLog1.InvokeRequired)
                txtLog1.Invoke(new Action(() => txtLog1.AppendText(msg + Environment.NewLine)));
            else
                txtLog1.AppendText(msg + Environment.NewLine);
        }

        private void Swap(int[] a, int i, int j) { int t = a[i]; a[i] = a[j]; a[j] = t; }

        // --- Алгоритмы ---
        private void SelectSort(int[] a, ref long comp, ref long swaps, int delay)
        {
            for (int i = 0; i < a.Length - 1; i++)
            {
                int minIdx = i;
                UpdateVisualizer(rStart: i, rEnd: a.Length - 1, h1: i);
                WaitIfPaused(pauseEvent1, delay);

                for (int j = i + 1; j < a.Length; j++)
                {
                    comp++;
                    UpdateVisualizer(rStart: i, rEnd: a.Length - 1, h1: minIdx, h2: j);
                    Log1($"[Сравнение] a[{minIdx}]={a[minIdx]} и a[{j}]={a[j]}");
                    WaitIfPaused(pauseEvent1, delay);

                    if (a[j] < a[minIdx])
                    {
                        minIdx = j;
                        UpdateVisualizer(rStart: i, rEnd: a.Length - 1, h1: minIdx);
                        WaitIfPaused(pauseEvent1, delay);
                    }
                }
                if (i != minIdx)
                {
                    UpdateVisualizer(rStart: i, rEnd: a.Length - 1, s1: i, s2: minIdx);
                    Log1($"[Перестановка] a[{i}]={a[i]} и a[{minIdx}]={a[minIdx]}");
                    WaitIfPaused(pauseEvent1, delay);
                    Swap(a, i, minIdx);
                    swaps++;
                }
            }
        }

        private void BubbleSort(int[] a, ref long comp, ref long swaps, int delay)
        {
            for (int i = 0; i < a.Length; i++)
            {
                for (int j = 0; j < a.Length - i - 1; j++)
                {
                    comp++;
                    UpdateVisualizer(h1: j, h2: j + 1);
                    Log1($"[Сравнение] a[{j}]={a[j]} и a[{j + 1}]={a[j + 1]}");
                    WaitIfPaused(pauseEvent1, delay);

                    if (a[j] > a[j + 1])
                    {
                        UpdateVisualizer(s1: j, s2: j + 1);
                        Log1($"[Перестановка] a[{j}]={a[j]} и a[{j + 1}]={a[j + 1]}");
                        WaitIfPaused(pauseEvent1, delay);
                        Swap(a, j, j + 1);
                        swaps++;
                    }
                }
            }
        }

        private void InsertSort(int[] a, ref long comp, ref long swaps, int delay)
        {
            for (int i = 1; i < a.Length; i++)
            {
                int key = a[i];
                int j = i - 1;
                UpdateVisualizer(h1: i);
                WaitIfPaused(pauseEvent1, delay);

                while (j >= 0 && a[j] > key)
                {
                    comp++;
                    UpdateVisualizer(h1: j, h2: i);
                    Log1($"[Сравнение] a[{j}]={a[j]} и key={key}");
                    WaitIfPaused(pauseEvent1, delay);

                    a[j + 1] = a[j];
                    swaps++;
                    UpdateVisualizer(s1: j, s2: j + 1);
                    WaitIfPaused(pauseEvent1, delay);
                    j--;
                }
                a[j + 1] = key;
            }
        }

        private void ShellSort(int[] a, ref long comp, ref long swaps, int delay)
        {
            int n = a.Length;
            for (int gap = n / 2; gap > 0; gap /= 2)
            {
                for (int i = gap; i < n; i += 1)
                {
                    int temp = a[i];
                    int j;
                    UpdateVisualizer(h1: i);
                    WaitIfPaused(pauseEvent1, delay);

                    for (j = i; j >= gap && a[j - gap] > temp; j -= gap)
                    {
                        comp++;
                        UpdateVisualizer(h1: j - gap, h2: i);
                        WaitIfPaused(pauseEvent1, delay);
                        a[j] = a[j - gap];
                        swaps++;
                    }
                    a[j] = temp;
                }
            }
        }

        private void CocktailSort(int[] a, ref long comp, ref long swaps, int delay)
        {
            bool swapped = true;
            int start = 0;
            int end = a.Length;

            while (swapped)
            {
                swapped = false;
                for (int i = start; i < end - 1; ++i)
                {
                    comp++;
                    UpdateVisualizer(h1: i, h2: i + 1);
                    WaitIfPaused(pauseEvent1, delay);
                    if (a[i] > a[i + 1])
                    {
                        UpdateVisualizer(s1: i, s2: i + 1);
                        WaitIfPaused(pauseEvent1, delay);
                        Swap(a, i, i + 1);
                        swaps++;
                        swapped = true;
                    }
                }
                if (!swapped) break;
                swapped = false;
                end--;
                for (int i = end - 1; i >= start; i--)
                {
                    comp++;
                    UpdateVisualizer(h1: i, h2: i + 1);
                    WaitIfPaused(pauseEvent1, delay);
                    if (a[i] > a[i + 1])
                    {
                        UpdateVisualizer(s1: i, s2: i + 1);
                        WaitIfPaused(pauseEvent1, delay);
                        Swap(a, i, i + 1);
                        swaps++;
                        swapped = true;
                    }
                }
                start++;
            }
        }

        private void QuickSort(int[] a, int low, int high, ref long comp, ref long swaps, int delay)
        {
            if (low < high)
            {
                Log1($"[Рекурсия] QuickSort для диапазона [{low}..{high}]");
                UpdateVisualizer(rStart: low, rEnd: high);
                WaitIfPaused(pauseEvent1, delay);

                int pi = Partition(a, low, high, delay, ref comp, ref swaps);

                QuickSort(a, low, pi - 1, ref comp, ref swaps, delay);
                QuickSort(a, pi + 1, high, ref comp, ref swaps, delay);
            }
        }

        private int Partition(int[] a, int low, int high, int delay, ref long comp, ref long swaps)
        {
            int pivot = a[high];
            UpdateVisualizer(rStart: low, rEnd: high, pivot: high);
            Log1($"[Pivot] Опорный элемент a[{high}]={pivot}");
            WaitIfPaused(pauseEvent1, delay);

            int i = (low - 1);

            for (int j = low; j < high; j++)
            {
                comp++;
                UpdateVisualizer(rStart: low, rEnd: high, h1: j, pivot: high);
                WaitIfPaused(pauseEvent1, delay);

                if (a[j] < pivot)
                {
                    i++;
                    if (i != j)
                    {
                        UpdateVisualizer(rStart: low, rEnd: high, s1: i, s2: j, pivot: high);
                        WaitIfPaused(pauseEvent1, delay);
                        Swap(a, i, j);
                        swaps++;
                    }
                }
            }
            UpdateVisualizer(rStart: low, rEnd: high, s1: i + 1, s2: high, pivot: high);
            WaitIfPaused(pauseEvent1, delay);
            Swap(a, i + 1, high);
            swaps++;
            return i + 1;
        }

        private void HeapSort(int[] a, ref long comp, ref long swaps, int delay)
        {
            int n = a.Length;
            for (int i = n / 2 - 1; i >= 0; i--)
                Heapify(a, n, i, delay, ref comp, ref swaps);

            for (int i = n - 1; i > 0; i--)
            {
                UpdateVisualizer(s1: 0, s2: i);
                WaitIfPaused(pauseEvent1, delay);
                Swap(a, 0, i);
                swaps++;
                Heapify(a, i, 0, delay, ref comp, ref swaps);
            }
        }

        private void Heapify(int[] a, int n, int i, int delay, ref long comp, ref long swaps)
        {
            int largest = i;
            int l = 2 * i + 1;
            int r = 2 * i + 2;

            if (l < n && a[l] > a[largest]) { largest = l; comp++; }
            if (r < n && a[r] > a[largest]) { largest = r; comp++; }

            if (largest != i)
            {
                UpdateVisualizer(h1: i, h2: largest);
                WaitIfPaused(pauseEvent1, delay);
                Swap(a, i, largest);
                swaps++;
                Heapify(a, n, largest, delay, ref comp, ref swaps);
            }
        }

        private void MergeSort(int[] a, int left, int right, int level, ref long comp, ref long swaps, int delay)
        {
            treeNodes.Add((left, right, level, true, false));
            if (treePictureBox != null) treePictureBox.Invoke(new Action(() => treePictureBox.Invalidate()));
            WaitIfPaused(pauseEvent1, delay);

            if (left < right)
            {
                int mid = (left + right) / 2;
                MergeSort(a, left, mid, level + 1, ref comp, ref swaps, delay);
                MergeSort(a, mid + 1, right, level + 1, ref comp, ref swaps, delay);

                Log1($"[Слияние] Диапазон [{left}..{right}]");
                Merge(a, left, mid, right, ref comp, ref swaps, delay);
            }

            var idx = treeNodes.FindLastIndex(x => x.left == left && x.right == right && x.level == level);
            if (idx != -1) treeNodes[idx] = (left, right, level, false, true);
            if (treePictureBox != null) treePictureBox.Invoke(new Action(() => treePictureBox.Invalidate()));
        }

        private void Merge(int[] a, int left, int mid, int right, ref long comp, ref long swaps, int delay)
        {
            int[] temp = new int[a.Length];
            int i = left, j = mid + 1, k = left;

            while (i <= mid && j <= right)
            {
                comp++;
                UpdateVisualizer(rStart: left, rEnd: right, h1: i, h2: j);
                WaitIfPaused(pauseEvent1, delay);
                if (a[i] <= a[j]) temp[k++] = a[i++];
                else temp[k++] = a[j++];
            }

            while (i <= mid) temp[k++] = a[i++];
            while (j <= right) temp[k++] = a[j++];

            for (i = left; i <= right; i++)
            {
                a[i] = temp[i];
                swaps++;
            }
            UpdateVisualizer(rStart: left, rEnd: right);
            WaitIfPaused(pauseEvent1, delay);
        }

        private void GnomeSort(int[] a, ref long comp, ref long swaps, int delay)
        {
            int index = 0;
            while (index < a.Length)
            {
                if (index == 0) index++;
                comp++;
                UpdateVisualizer(h1: index, h2: index - 1);
                WaitIfPaused(pauseEvent1, delay);
                if (a[index] >= a[index - 1]) index++;
                else
                {
                    UpdateVisualizer(s1: index, s2: index - 1);
                    WaitIfPaused(pauseEvent1, delay);
                    Swap(a, index, index - 1);
                    swaps++;
                    index--;
                }
            }
        }

        #endregion

        #region Задание 2: Внешняя сортировка

        private void SetupTask2(TabPage page)
        {
            Panel topPanel = new Panel { Dock = DockStyle.Top, Height = 120 };

            Label lblMethod = new Label { Text = "Метод сортировки:", Location = new Point(10, 10), AutoSize = true };
            cmbExtMethod = new ComboBox { Location = new Point(10, 30), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbExtMethod.Items.AddRange(new string[] { "Прямое слияние", "Естественное слияние", "Многопутевое слияние" });
            cmbExtMethod.SelectedIndex = 0;

            Label lblField = new Label { Text = "Сортировать по:", Location = new Point(200, 10), AutoSize = true };
            cmbSortField = new ComboBox { Location = new Point(200, 30), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSortField.Items.AddRange(new string[] { "Строка (Название)", "Число (Население)" });
            cmbSortField.SelectedIndex = 0;

            Button btnGenData = new Button { Text = "Сгенерировать", Location = new Point(360, 28), Width = 120 };
            btnGenData.Click += (s, e) => GenerateExternalData();

            Button btnLoadFile = new Button { Text = "Загрузить из файла", Location = new Point(490, 28), Width = 140 };
            btnLoadFile.Click += BtnLoadExternalFile_Click;

            Button btnStartSort = new Button { Text = "Начать сортировку", Location = new Point(640, 28), Width = 150, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            btnStartSort.Click += BtnExternalSort_Click;

            btnPause2 = new Button { Text = "Пауза", Location = new Point(800, 28), Width = 100, Enabled = false };
            btnPause2.Click += (s, e) => {
                if (pauseEvent2.IsSet) { pauseEvent2.Reset(); btnPause2.Text = "Продолжить"; }
                else { pauseEvent2.Set(); btnPause2.Text = "Пауза"; }
            };

            Button btnSaveLog = new Button { Text = "Сохранить лог", Location = new Point(910, 28), Width = 120 };
            btnSaveLog.Click += (s, e) => SaveLogToFile(txtLog2?.Text, "Log_Task2.txt");

            Label lblInfo = new Label { Text = "Визуализация файлов (| разделяет серии, указатели показаны в логе):", Location = new Point(10, 70), AutoSize = true };

            topPanel.Controls.Add(lblMethod); topPanel.Controls.Add(cmbExtMethod);
            topPanel.Controls.Add(lblField); topPanel.Controls.Add(cmbSortField);
            topPanel.Controls.Add(btnGenData); topPanel.Controls.Add(btnLoadFile);
            topPanel.Controls.Add(btnStartSort); topPanel.Controls.Add(btnPause2); topPanel.Controls.Add(btnSaveLog);
            topPanel.Controls.Add(lblInfo);

            TableLayoutPanel filePanel = new TableLayoutPanel { Dock = DockStyle.Top, Height = 250, ColumnCount = 3, RowCount = 2 };
            filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            filePanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34F));
            filePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
            filePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            filePanel.Controls.Add(new Label { Text = "Файл A (Исходный/Результат)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }, 0, 0);
            filePanel.Controls.Add(new Label { Text = "Файл B (Четные / Серия 1)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }, 1, 0);
            filePanel.Controls.Add(new Label { Text = "Файл C (Нечетные / Серия 2)", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter }, 2, 0);

            txtFileA = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9), ReadOnly = true, BackColor = Color.AliceBlue };
            txtFileB = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9), ReadOnly = true, BackColor = Color.Honeydew };
            txtFileC = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9), ReadOnly = true, BackColor = Color.MistyRose };

            filePanel.Controls.Add(txtFileA, 0, 1);
            filePanel.Controls.Add(txtFileB, 1, 1);
            filePanel.Controls.Add(txtFileC, 2, 1);

            txtLog2 = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Font = new Font("Consolas", 10) };

            page.Controls.Add(txtLog2);
            page.Controls.Add(filePanel);
            page.Controls.Add(topPanel);
        }

        private void GenerateExternalData()
        {
            Random rnd = new Random();
            dataA = Enumerable.Range(1, 20).Select(i =>
            {
                string countryName = $"Страна {i:D2}";
                long population = rnd.Next(1000000, 1500000000);
                return $"{countryName};{population}";
            }).OrderBy(x => Guid.NewGuid()).ToList();

            UpdateFileTextBoxes(dataA, null, null);
            if (txtLog2 != null) txtLog2.AppendText($"[{DateTime.Now:HH:mm:ss}] Данные сгенерированы (20 записей).\r\n");
        }

        private void BtnLoadExternalFile_Click(object? sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog { Filter = "Text Files|*.txt" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string[] lines = File.ReadAllLines(ofd.FileName);
                    dataA = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();

                    if (dataA.Count == 0) { MessageBox.Show("Файл пуст."); return; }

                    UpdateFileTextBoxes(dataA, null, null);
                    if (txtLog2 != null) txtLog2.AppendText($"\r\n[{DateTime.Now:HH:mm:ss}] Загружено записей: {dataA.Count}\r\n");
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }

        private void UpdateFileTextBoxes(List<string>? a, List<string>? b, List<string>? c, int bIdx = 0, int cIdx = 0)
        {
            if (txtFileA != null) txtFileA.Text = a == null ? "" : string.Join("\r\n", a);
            if (txtFileB != null) txtFileB.Text = b == null ? "" : string.Join("\r\n", b.Skip(bIdx));
            if (txtFileC != null) txtFileC.Text = c == null ? "" : string.Join("\r\n", c.Skip(cIdx));
        }

        private string FormatRuns(List<string> list, int runSize, int startIdx, int count)
        {
            List<string> parts = new List<string>();
            for (int i = startIdx; i < startIdx + count && i < list.Count; i++)
            {
                parts.Add(list[i]);
                if ((i - startIdx + 1) % runSize == 0) parts.Add("|");
            }
            return string.Join("\r\n", parts);
        }

        private void Log2(string msg)
        {
            if (txtLog2 == null || txtLog2.IsDisposed) return;
            if (txtLog2.InvokeRequired)
            {
                if (!txtLog2.IsDisposed)
                    txtLog2.Invoke(new Action(() => txtLog2.AppendText(msg + Environment.NewLine)));
            }
            else txtLog2.AppendText(msg + Environment.NewLine);
        }

        private async void BtnExternalSort_Click(object? sender, EventArgs e)
        {
            if (isExtSorting) return;
            if (dataA == null || dataA.Count == 0) { MessageBox.Show("Сначала сгенерируйте данные!"); return; }
            if (txtLog2 == null || cmbExtMethod == null || cmbSortField == null || btnPause2 == null) return;

            txtLog2.Clear();
            isExtSorting = true;
            string method = cmbExtMethod.SelectedItem?.ToString() ?? "";
            bool sortByString = cmbSortField.SelectedIndex == 0;

            Log2($"======================================================");
            Log2($"НАЧАЛО ВНЕШНЕЙ СОРТИРОВКИ: {method}");
            Log2($"Поле сортировки: {(sortByString ? "Строка" : "Число")}");
            Log2($"======================================================");

            UpdateFileTextBoxes(dataA, null, null);
            pauseEvent2.Set();
            btnPause2.Text = "Пауза";
            btnPause2.Enabled = true;
            await Task.Delay(500);

            try
            {
                if (method == "Прямое слияние") await DirectMergeSort(sortByString);
                else if (method == "Естественное слияние") await NaturalMergeSort(sortByString);
                else if (method == "Многопутевое слияние") await MultiWayMergeSort(sortByString);

                try
                {
                    File.WriteAllLines("result_sorted.txt", dataA!);
                    Log2("\r\n[Файл] Результат успешно сохранен в result_sorted.txt");
                }
                catch (Exception ex) { Log2($"\r\n[Ошибка] Не удалось сохранить файл: {ex.Message}"); }

                Log2("\r\n======================================================");
                Log2("СОРТИРОВКА ЗАВЕРШЕНА. Результат в Файле A.");
                Log2("======================================================");
            }
            catch (Exception ex) { Log2($"Ошибка: {ex.Message}"); }
            finally { isExtSorting = false; btnPause2.Enabled = false; }
        }

        private int CompareRecords(string x, string y, bool byString)
        {
            string[] partsX = x.Split(';');
            string[] partsY = y.Split(';');

            if (byString) return string.Compare(partsX[0], partsY[0], StringComparison.Ordinal);
            else
            {
                if (long.TryParse(partsX[1], out long popX) && long.TryParse(partsY[1], out long popY))
                    return popX.CompareTo(popY);
                return 0;
            }
        }

        private async Task DirectMergeSort(bool byString)
        {
            Log2("[Прямое слияние] Разбиваем исходный файл на серии по 1 элементу...");
            await Task.Delay(800);

            List<string> source = new List<string>(dataA!);
            int runSize = 1;
            int iteration = 1;

            while (runSize < source.Count)
            {
                Log2($"\r\n--- Итерация {iteration} (слияние серий по {runSize} элементов) ---");

                List<string> newSource = new List<string>();
                List<string> fileB = new List<string>();
                List<string> fileC = new List<string>();

                for (int i = 0; i < source.Count; i += runSize)
                {
                    List<string> chunk = source.Skip(i).Take(runSize).ToList();
                    if ((i / runSize) % 2 == 0) fileB.AddRange(chunk);
                    else fileC.AddRange(chunk);
                }

                if (txtFileA != null) txtFileA.Text = FormatRuns(source, runSize, 0, source.Count);
                if (txtFileB != null) txtFileB.Text = FormatRuns(fileB, runSize, 0, fileB.Count);
                if (txtFileC != null) txtFileC.Text = FormatRuns(fileC, runSize, 0, fileC.Count);

                Log2($"[Файлы] Распределено: в B ({fileB.Count}), в C ({fileC.Count}). Размер серии: {runSize}.");
                await WaitIfPausedAsync(pauseEvent2, 1000);

                int bIdx = 0, cIdx = 0;
                while (bIdx < fileB.Count || cIdx < fileC.Count)
                {
                    Log2($"Указатель B -> [Индекс {bIdx}: '{(bIdx < fileB.Count ? fileB[bIdx] : "EOF")}']");
                    Log2($"Указатель C -> [Индекс {cIdx}: '{(cIdx < fileC.Count ? fileC[cIdx] : "EOF")}']");

                    if (bIdx < fileB.Count && (cIdx >= fileC.Count || CompareRecords(fileB[bIdx], fileC[cIdx], byString) <= 0))
                    {
                        Log2($"[Сравнение] B[{bIdx}]='{fileB[bIdx]}' <= C[{cIdx}] -> пишем в A");
                        newSource.Add(fileB[bIdx]);
                        bIdx++;
                    }
                    else
                    {
                        Log2($"[Сравнение] C[{cIdx}]='{fileC[cIdx]}' < B[{bIdx}] -> пишем в A");
                        newSource.Add(fileC[cIdx]);
                        cIdx++;
                    }

                    if (txtFileA != null) txtFileA.Text = FormatRuns(newSource, runSize * 2, 0, newSource.Count);
                    if (txtFileB != null) txtFileB.Text = FormatRuns(fileB, runSize, bIdx, fileB.Count - bIdx);
                    if (txtFileC != null) txtFileC.Text = FormatRuns(fileC, runSize, cIdx, fileC.Count - cIdx);

                    await WaitIfPausedAsync(pauseEvent2, 150);
                }

                source = newSource;
                runSize *= 2;
                iteration++;
                Log2($"Серии объединены. Текущий размер серии: {runSize}");
                await WaitIfPausedAsync(pauseEvent2, 500);
            }

            dataA = source;
            UpdateFileTextBoxes(dataA, null, null);
        }

        private async Task NaturalMergeSort(bool byString)
        {
            Log2("[Естественное слияние] Ищем готовые отсортированные серии...");
            await Task.Delay(800);

            List<string> source = new List<string>(dataA!);
            bool sorted = false;

            while (!sorted)
            {
                List<int> runBounds = new List<int> { 0 };
                for (int i = 1; i < source.Count; i++)
                {
                    if (CompareRecords(source[i - 1], source[i], byString) > 0) runBounds.Add(i);
                }
                runBounds.Add(source.Count);

                if (runBounds.Count <= 2) { sorted = true; Log2("Осталась одна большая серия. Сортировка завершена."); break; }

                Log2($"\r\nНайдено естественных серий: {runBounds.Count - 1}");

                List<string> fileB = new List<string>();
                List<string> fileC = new List<string>();

                for (int i = 0; i < runBounds.Count - 1; i++)
                {
                    int start = runBounds[i];
                    int len = runBounds[i + 1] - start;
                    List<string> run = source.Skip(start).Take(len).ToList();

                    if (i % 2 == 0) fileB.AddRange(run);
                    else fileC.AddRange(run);
                }

                if (txtFileA != null) txtFileA.Text = FormatRuns(source, runBounds[1], 0, source.Count);
                if (txtFileB != null) txtFileB.Text = string.Join("\r\n", fileB);
                if (txtFileC != null) txtFileC.Text = string.Join("\r\n", fileC);

                Log2($"[Файлы] Серии распределены: в B ({fileB.Count}), в C ({fileC.Count}).");
                await WaitIfPausedAsync(pauseEvent2, 1000);

                List<string> newSource = new List<string>();
                int bIdx = 0, cIdx = 0;

                while (bIdx < fileB.Count || cIdx < fileC.Count)
                {
                    Log2($"Указатель B -> [Индекс {bIdx}: '{(bIdx < fileB.Count ? fileB[bIdx] : "EOF")}']");
                    Log2($"Указатель C -> [Индекс {cIdx}: '{(cIdx < fileC.Count ? fileC[cIdx] : "EOF")}']");

                    if (bIdx < fileB.Count && (cIdx >= fileC.Count || CompareRecords(fileB[bIdx], fileC[cIdx], byString) <= 0))
                    {
                        Log2($"[Сравнение] B[{bIdx}] <= C[{cIdx}] -> пишем в A");
                        newSource.Add(fileB[bIdx]);
                        bIdx++;
                    }
                    else
                    {
                        Log2($"[Сравнение] C[{cIdx}] < B[{bIdx}] -> пишем в A");
                        newSource.Add(fileC[cIdx]);
                        cIdx++;
                    }
                    if (txtFileA != null) txtFileA.Text = string.Join("\r\n", newSource);
                    if (txtFileB != null) txtFileB.Text = string.Join("\r\n", fileB.Skip(bIdx));
                    if (txtFileC != null) txtFileC.Text = string.Join("\r\n", fileC.Skip(cIdx));

                    await WaitIfPausedAsync(pauseEvent2, 150);
                }

                source = newSource;
                await WaitIfPausedAsync(pauseEvent2, 500);
            }

            dataA = source;
            UpdateFileTextBoxes(dataA, null, null);
        }

        private async Task MultiWayMergeSort(bool byString)
        {
            Log2("[Многопутевое слияние] Распределение на 3 файла...");
            await Task.Delay(800);

            List<string> source = new List<string>(dataA!);
            int runSize = 1;

            while (runSize < source.Count)
            {
                Log2($"\r\n--- Итерация (слияние по {runSize} из 3-х файлов) ---");

                List<string> newSource = new List<string>();
                List<string> fileB = new List<string>();
                List<string> fileC = new List<string>();
                List<string> fileD = new List<string>();

                for (int i = 0; i < source.Count; i += runSize)
                {
                    List<string> chunk = source.Skip(i).Take(runSize).ToList();
                    int fileIdx = (i / runSize) % 3;
                    if (fileIdx == 0) fileB.AddRange(chunk);
                    else if (fileIdx == 1) fileC.AddRange(chunk);
                    else fileD.AddRange(chunk);
                }

                if (txtFileA != null) txtFileA.Text = FormatRuns(source, runSize, 0, source.Count);
                if (txtFileB != null) txtFileB.Text = FormatRuns(fileB, runSize, 0, fileB.Count);
                if (txtFileC != null) txtFileC.Text = FormatRuns(fileC, runSize, 0, fileC.Count);

                Log2($"[Файлы] Распределено: B={fileB.Count}, C={fileC.Count}, D={fileD.Count} (D в логе).");
                await WaitIfPausedAsync(pauseEvent2, 1000);

                int bIdx = 0, cIdx = 0, dIdx = 0;

                while (bIdx < fileB.Count || cIdx < fileC.Count || dIdx < fileD.Count)
                {
                    Log2($"Указатели: B[{bIdx}], C[{cIdx}], D[{dIdx}]");

                    string? minRecord = null;
                    int sourceIdx = -1;

                    if (bIdx < fileB.Count) { minRecord = fileB[bIdx]; sourceIdx = 0; }
                    if (cIdx < fileC.Count && (minRecord == null || CompareRecords(fileC[cIdx], minRecord, byString) < 0))
                    { minRecord = fileC[cIdx]; sourceIdx = 1; }
                    if (dIdx < fileD.Count && (minRecord == null || CompareRecords(fileD[dIdx], minRecord, byString) < 0))
                    { minRecord = fileD[dIdx]; sourceIdx = 2; }

                    newSource.Add(minRecord!);
                    Log2($"[Сравнение] Минимум -> '{minRecord}' (из файла {(sourceIdx == 0 ? "B" : sourceIdx == 1 ? "C" : "D")})");

                    if (sourceIdx == 0) bIdx++;
                    else if (sourceIdx == 1) cIdx++;
                    else dIdx++;

                    if (txtFileA != null) txtFileA.Text = FormatRuns(newSource, runSize * 3, 0, newSource.Count);
                    if (txtFileB != null) txtFileB.Text = FormatRuns(fileB, runSize, bIdx, fileB.Count - bIdx);
                    if (txtFileC != null) txtFileC.Text = FormatRuns(fileC, runSize, cIdx, fileC.Count - cIdx);

                    await WaitIfPausedAsync(pauseEvent2, 150);
                }

                source = newSource;
                runSize *= 3;
                await WaitIfPausedAsync(pauseEvent2, 500);
            }

            dataA = source;
            UpdateFileTextBoxes(dataA, null, null);
        }

        #endregion

        #region Задание 3: Текст и эксперименты

        private NumericUpDown? numRadixCount;

        private void SetupTask3(TabPage page)
        {
            Panel topPanel = new Panel { Dock = DockStyle.Top, Height = 120 };

            Button btnLoadText = new Button { Text = "Загрузить текст", Location = new Point(10, 10), Width = 150 };
            btnLoadText.Click += BtnLoadText_Click;

            Button btnRunExp = new Button { Text = "Запустить замеры и демо", Location = new Point(170, 10), Width = 180 };
            btnRunExp.Click += BtnRunExperiment_Click;

            Label lblCount = new Label { Text = "Слов в демо:", Location = new Point(360, 13), AutoSize = true };
            numRadixCount = new NumericUpDown { Location = new Point(440, 10), Width = 50, Minimum = 5, Maximum = 50, Value = 10 };

            btnPause3 = new Button { Text = "Пауза", Location = new Point(500, 10), Width = 100, Enabled = false };
            btnPause3.Click += (s, e) => {
                if (pauseEvent3.IsSet) { pauseEvent3.Reset(); btnPause3.Text = "Продолжить"; }
                else { pauseEvent3.Set(); btnPause3.Text = "Пауза"; }
            };

            Button btnSaveLog3 = new Button { Text = "Сохранить лог", Location = new Point(610, 10), Width = 120 };
            btnSaveLog3.Click += (s, e) => SaveLogToFile(rtbTextLog?.Text, "Log_Task3.txt");

            Label lblA1 = new Label { Text = "Сравнительный (O(n^2) / O(n log n)):", Location = new Point(10, 50), AutoSize = true };
            cmbTextAlgoCompare = new ComboBox { Location = new Point(10, 70), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbTextAlgoCompare.Items.AddRange(new string[] { "BubbleSort", "InsertSort", "QuickSort" });
            cmbTextAlgoCompare.SelectedIndex = 2;

            Label lblA2 = new Label { Text = "Символьный (Специализированный):", Location = new Point(200, 50), AutoSize = true };
            cmbTextAlgoRadix = new ComboBox { Location = new Point(200, 70), Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbTextAlgoRadix.Items.AddRange(new string[] { "RadixSort" });
            cmbTextAlgoRadix.SelectedIndex = 0;

            topPanel.Controls.Add(btnLoadText); topPanel.Controls.Add(btnRunExp);
            topPanel.Controls.Add(lblCount); topPanel.Controls.Add(numRadixCount);
            topPanel.Controls.Add(btnPause3); topPanel.Controls.Add(btnSaveLog3);
            topPanel.Controls.Add(lblA1); topPanel.Controls.Add(cmbTextAlgoCompare);
            topPanel.Controls.Add(lblA2); topPanel.Controls.Add(cmbTextAlgoRadix);

            rtbTextLog = new RichTextBox { Location = new Point(10, 130), Width = 460, Height = 400, ReadOnly = true, Font = new Font("Consolas", 9) };

            dgvResults = new DataGridView { Location = new Point(480, 130), Width = 480, Height = 200, AllowUserToAddRows = false, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            dgvResults.Columns.Add("Size", "Размер (слов)");
            dgvResults.Columns.Add("TimeCompare", "Время Сравнит. (мс)");
            dgvResults.Columns.Add("TimeRadix", "Время Radix (мс)");
            dgvResults.Columns.Add("Speedup", "Ускорение (раз)");

            pnlRadixVis = new Panel { Location = new Point(480, 340), Width = 480, Height = 200, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle, AutoScroll = true };
            pnlRadixVis.Paint += PnlRadixVis_Paint;

            page.Controls.Add(topPanel);
            page.Controls.Add(rtbTextLog); page.Controls.Add(dgvResults); page.Controls.Add(pnlRadixVis);
        }

        private void BtnLoadText_Click(object? sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog { Filter = "Text Files|*.txt" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                string text = File.ReadAllText(ofd.FileName);
                char[] delimiters = new char[] { ' ', '\r', '\n', '.', ',', '!', '?', ';', ':', '-', '"', '\'' };
                loadedWords = text.Split(delimiters, StringSplitOptions.RemoveEmptyEntries);

                if (rtbTextLog != null)
                {
                    rtbTextLog.Clear();
                    rtbTextLog.AppendText($"Загружен файл: {ofd.FileName}\r\n");
                    rtbTextLog.AppendText($"Всего слов: {loadedWords.Length}\r\n");
                    rtbTextLog.AppendText("Первые 20 слов:\r\n");
                    rtbTextLog.AppendText(string.Join(", ", loadedWords.Take(20)) + "\r\n\r\n");
                }
                radixWordsToDraw.Clear();
                if (pnlRadixVis != null) pnlRadixVis.Invalidate();
            }
        }

        private void PnlRadixVis_Paint(object? sender, PaintEventArgs e)
        {
            if (pnlRadixVis == null || radixWordsToDraw.Count == 0) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Font font = new Font("Consolas", 10);

            int scrollY = pnlRadixVis.AutoScrollPosition.Y;

            g.DrawString($"Анализируем позицию: {(radixCurrentCharIdx == -1 ? "Завершено" : radixCurrentCharIdx.ToString())} (с конца)", this.Font, Brushes.Black, 10, 5 + scrollY);

            int yOffset = 35 + scrollY;
            int lineHeight = 25;

            for (int i = 0; i < radixWordsToDraw.Count; i++)
            {
                string word = radixWordsToDraw[i];
                int currentY = yOffset + i * lineHeight;

                if (currentY < 0 || currentY > pnlRadixVis.Height) continue;

                g.DrawString($"{i + 1}.", font, Brushes.Gray, 10, currentY);

                if (radixCurrentCharIdx >= 0 && radixCurrentCharIdx < word.Length)
                {
                    string prefix = word.Substring(0, radixCurrentCharIdx);
                    string current = word[radixCurrentCharIdx].ToString();
                    string suffix = word.Substring(radixCurrentCharIdx + 1);

                    SizeF prefSize = g.MeasureString(prefix, font);
                    SizeF curSize = g.MeasureString(current, font);

                    float xPos = 40;

                    g.DrawString(prefix, font, Brushes.Black, xPos, currentY);
                    g.FillRectangle(Brushes.Yellow, xPos + prefSize.Width, currentY, curSize.Width, curSize.Height);
                    g.DrawString(current, font, Brushes.Red, xPos + prefSize.Width, currentY);
                    g.DrawString(suffix, font, Brushes.Black, xPos + prefSize.Width + curSize.Width, currentY);
                }
                else
                {
                    g.DrawString(word, font, Brushes.Gray, 40, currentY);
                }
            }
        }

        private async void BtnRunExperiment_Click(object? sender, EventArgs e)
        {
            if (loadedWords == null || loadedWords.Length == 0) { MessageBox.Show("Сначала загрузите текстовый файл!"); return; }
            if (dgvResults == null || rtbTextLog == null || cmbTextAlgoCompare == null || cmbTextAlgoRadix == null || btnPause3 == null) return;

            dgvResults.Rows.Clear();
            rtbTextLog.AppendText($"[{DateTime.Now:HH:mm:ss}] Запуск экспериментов...\r\n");
            int[] sizes = { 100, 500, 1000, 2000, 5000 };

            pauseEvent3.Set();
            btnPause3.Text = "Пауза";
            btnPause3.Enabled = true;

            string algoComp = cmbTextAlgoCompare.SelectedItem?.ToString() ?? "";
            string algoRadix = cmbTextAlgoRadix.SelectedItem?.ToString() ?? "";

            try
            {
                // 1. ЗАМЕРЫ ВРЕМЕНИ
                foreach (int size in sizes)
                {
                    if (size > loadedWords.Length) break;

                    string[] testArray = loadedWords.Take(size).ToArray();
                    string[] arrCompare = (string[])testArray.Clone();
                    string[] arrRadix = (string[])testArray.Clone();

                    await WaitIfPausedAsync(pauseEvent3, 0);

                    Stopwatch sw1 = new Stopwatch();
                    sw1.Start();
                    RunStringSort(arrCompare, algoComp);
                    sw1.Stop();

                    Stopwatch sw2 = new Stopwatch();
                    sw2.Start();
                    RunStringSort(arrRadix, algoRadix);
                    sw2.Stop();

                    double time1 = Math.Round(sw1.Elapsed.TotalMilliseconds, 3);
                    double time2 = Math.Round(sw2.Elapsed.TotalMilliseconds, 3);

                    double speedup = time2 > 0 ? Math.Round(time1 / time2, 2) : 0;
                    if (time2 == 0) speedup = time1 > 0 ? 999 : 0;

                    dgvResults.Rows.Add(size, time1, time2, $"x{speedup}");
                    rtbTextLog.AppendText($"Размер {size}: {algoComp} = {time1} мс; {algoRadix} = {time2} мс (ускорение x{speedup})\r\n");
                }

                // 2. ВИЗУАЛИЗАЦИЯ RADIX
                int demoCount = (int)(numRadixCount?.Value ?? 10);
                rtbTextLog.AppendText($"\r\n--- Демонстрация работы RadixSort ({demoCount} слов) ---\r\n");

                radixWordsToDraw = loadedWords.Take(demoCount).ToList();
                int maxLen = radixWordsToDraw.Max(w => w.Length);

                // Устанавливаем высоту прокрутки ЗАРАНЕЕ, с запасом снизу (60 пикс)
                int totalHeight = 35 + radixWordsToDraw.Count * 25 + 60;
                pnlRadixVis.AutoScrollMinSize = new Size(0, totalHeight);

                // Прокрутка автоматически вниз при старте
                pnlRadixVis.AutoScrollPosition = new Point(0, totalHeight);

                for (int charIdx = maxLen - 1; charIdx >= 0; charIdx--)
                {
                    radixCurrentCharIdx = charIdx;
                    radixWordsToDraw = radixWordsToDraw.OrderBy(w => charIdx < w.Length ? w[charIdx] : '\0').ToList();

                    if (pnlRadixVis != null)
                    {
                        pnlRadixVis.Invalidate();
                        pnlRadixVis.AutoScrollPosition = new Point(0, totalHeight);
                    }

                    rtbTextLog.AppendText($"  Сортируем по {charIdx}-й букве с конца...\r\n");

                    await WaitIfPausedAsync(pauseEvent3, 800);
                }

                radixCurrentCharIdx = -1;
                if (pnlRadixVis != null) pnlRadixVis.Invalidate();
                rtbTextLog.AppendText("  Демонстрация завершена.\r\n");

                // 3. ЧАСТОТНЫЙ АНАЛИЗ
                rtbTextLog.AppendText("\r\nЧастотный анализ (Топ-20 слов):\r\n");
                var freq = loadedWords.GroupBy(w => w.ToLower()).Select(g => new { Word = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).Take(20);
                foreach (var item in freq) rtbTextLog.AppendText($"{item.Word}: {item.Count}\r\n");
            }
            finally { btnPause3.Enabled = false; }
        }

        private void RunStringSort(string[] arr, string algoName)
        {
            switch (algoName)
            {
                case "BubbleSort": BubbleSortStr(arr); break;
                case "InsertSort": InsertSortStr(arr); break;
                case "QuickSort": QuickSortStr(arr, 0, arr.Length - 1); break;
                case "RadixSort": RadixSortStr(arr); break;
            }
        }

        private void BubbleSortStr(string[] a)
        {
            for (int i = 0; i < a.Length; i++)
                for (int j = 0; j < a.Length - i - 1; j++)
                    if (string.Compare(a[j], a[j + 1], StringComparison.Ordinal) > 0)
                    { var t = a[j]; a[j] = a[j + 1]; a[j + 1] = t; }
        }

        private void InsertSortStr(string[] a)
        {
            for (int i = 1; i < a.Length; i++)
            {
                string key = a[i];
                int j = i - 1;
                while (j >= 0 && string.Compare(a[j], key, StringComparison.Ordinal) > 0)
                {
                    a[j + 1] = a[j];
                    j--;
                }
                a[j + 1] = key;
            }
        }

        private void QuickSortStr(string[] a, int low, int high)
        {
            if (low < high)
            {
                int pi = PartitionStr(a, low, high);
                QuickSortStr(a, low, pi - 1);
                QuickSortStr(a, pi + 1, high);
            }
        }

        private int PartitionStr(string[] a, int low, int high)
        {
            string pivot = a[high];
            int i = (low - 1);
            for (int j = low; j < high; j++)
            {
                if (string.Compare(a[j], pivot, StringComparison.Ordinal) < 0)
                {
                    i++;
                    var t = a[i]; a[i] = a[j]; a[j] = t;
                }
            }
            var t2 = a[i + 1]; a[i + 1] = a[high]; a[high] = t2;
            return i + 1;
        }

        private void RadixSortStr(string[] arr)
        {
            if (arr.Length == 0) return;
            int maxLen = arr.Max(s => s.Length);
            for (int i = maxLen - 1; i >= 0; i--)
            {
                CountingSortByChar(arr, i);
            }
        }

        private void CountingSortByChar(string[] arr, int charIndex)
        {
            int n = arr.Length;
            string[] output = new string[n];
            int[] count = new int[65536];

            for (int i = 0; i < 65536; i++) count[i] = 0;
            for (int i = 0; i < n; i++)
            {
                int charVal = (charIndex < arr[i].Length) ? arr[i][charIndex] : 0;
                count[charVal]++;
            }
            for (int i = 1; i < 65536; i++) count[i] += count[i - 1];
            for (int i = n - 1; i >= 0; i--)
            {
                int charVal = (charIndex < arr[i].Length) ? arr[i][charIndex] : 0;
                output[count[charVal] - 1] = arr[i];
                count[charVal]--;
            }
            for (int i = 0; i < n; i++) arr[i] = output[i];
        }

        #endregion

        #region Общие методы

        private void SaveLogToFile(string? text, string defaultFileName)
        {
            if (string.IsNullOrWhiteSpace(text)) { MessageBox.Show("Лог пуст, нечего сохранять."); return; }

            SaveFileDialog sfd = new SaveFileDialog { Filter = "Text Files|*.txt", FileName = defaultFileName };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try { File.WriteAllText(sfd.FileName, text); MessageBox.Show("Лог успешно сохранен!"); }
                catch (Exception ex) { MessageBox.Show("Ошибка при сохранении: " + ex.Message); }
            }
        }

        #endregion
    }
}
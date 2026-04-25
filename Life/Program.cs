using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.IO;
using System.Text.Json;

namespace cli_life
{

    public class SimConfig
    {
        public int Width      { get; set; } = 50;
        public int Height     { get; set; } = 20;
        public int CellSize   { get; set; } = 1;
        public double Density { get; set; } = 0.5;
        public int SleepMs    { get; set; } = 1000;

        public static SimConfig Load(string path)
        {
            if (!File.Exists(path)) return new SimConfig();
            var text = File.ReadAllText(path);
            return JsonSerializer.Deserialize<SimConfig>(text) ?? new SimConfig();
        }

        public void Save(string path)
        {
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(path, JsonSerializer.Serialize(this, opts));
        }
    }

    public class Cell
    {
        public bool IsAlive;
        public readonly List<Cell> neighbors = new List<Cell>();
        private bool nextState;

        public void DetermineNextLiveState()
        {
            int alive = neighbors.Count(n => n.IsAlive);
            if (IsAlive)
                nextState = alive == 2 || alive == 3;
            else
                nextState = alive == 3;
        }

        public void Advance()
        {
            IsAlive = nextState;
        }
    }

    public class Board
    {
        public readonly Cell[,] Cells;
        public readonly int CellSize;

        public int Columns => Cells.GetLength(0);
        public int Rows    => Cells.GetLength(1);
        public int Width   => Columns * CellSize;
        public int Height  => Rows * CellSize;

        private readonly Random rng = new Random();

        public Board(int width, int height, int cellSize, double density = 0.1)
        {
            CellSize = cellSize;
            Cells = new Cell[width / cellSize, height / cellSize];
            for (int x = 0; x < Columns; x++)
                for (int y = 0; y < Rows; y++)
                    Cells[x, y] = new Cell();
            LinkNeighbors();
            Randomize(density);
        }

        public void Randomize(double density)
        {
            foreach (var cell in Cells)
                cell.IsAlive = rng.NextDouble() < density;
        }

        public void Advance()
        {
            foreach (var cell in Cells)
                cell.DetermineNextLiveState();
            foreach (var cell in Cells)
                cell.Advance();
        }

        public int CountAlive() => Cells.Cast<Cell>().Count(c => c.IsAlive);

        private void LinkNeighbors()
        {
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    int left  = x > 0          ? x - 1 : Columns - 1;
                    int right = x < Columns - 1 ? x + 1 : 0;
                    int up    = y > 0          ? y - 1 : Rows - 1;
                    int down  = y < Rows - 1   ? y + 1 : 0;

                    Cells[x, y].neighbors.Add(Cells[left,  up  ]);
                    Cells[x, y].neighbors.Add(Cells[x,     up  ]);
                    Cells[x, y].neighbors.Add(Cells[right, up  ]);
                    Cells[x, y].neighbors.Add(Cells[left,  y   ]);
                    Cells[x, y].neighbors.Add(Cells[right, y   ]);
                    Cells[x, y].neighbors.Add(Cells[left,  down]);
                    Cells[x, y].neighbors.Add(Cells[x,     down]);
                    Cells[x, y].neighbors.Add(Cells[right, down]);
                }
            }
        }

        public void SaveToFile(string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{Columns} {Rows} {CellSize}");
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Columns; col++)
                    sb.Append(Cells[col, row].IsAlive ? '1' : '0');
                sb.AppendLine();
            }
            File.WriteAllText(path, sb.ToString());
        }

        public static Board LoadFromFile(string path)
        {
            var lines  = File.ReadAllLines(path);
            var header = lines[0].Split(' ');
            int cols     = int.Parse(header[0]);
            int rows     = int.Parse(header[1]);
            int cellSize = int.Parse(header[2]);

            var board = new Board(cols * cellSize, rows * cellSize, cellSize, 0.0);
            for (int row = 0; row + 1 < lines.Length && row < rows; row++)
            {
                string line = lines[row + 1];
                for (int col = 0; col < cols && col < line.Length; col++)
                    board.Cells[col, row].IsAlive = line[col] == '1';
            }
            return board;
        }

        public List<List<(int x, int y)>> GetGroups()
        {
            var visited = new bool[Columns, Rows];
            var result  = new List<List<(int, int)>>();

            for (int x = 0; x < Columns; x++)
                for (int y = 0; y < Rows; y++)
                    if (Cells[x, y].IsAlive && !visited[x, y])
                    {
                        var group = new List<(int, int)>();
                        Bfs(x, y, visited, group);
                        result.Add(group);
                    }

            return result;
        }

        private void Bfs(int sx, int sy, bool[,] visited, List<(int, int)> group)
        {
            var queue = new Queue<(int, int)>();
            queue.Enqueue((sx, sy));
            visited[sx, sy] = true;

            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                group.Add((x, y));

                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = (x + dx + Columns) % Columns;
                        int ny = (y + dy + Rows)    % Rows;
                        if (Cells[nx, ny].IsAlive && !visited[nx, ny])
                        {
                            visited[nx, ny] = true;
                            queue.Enqueue((nx, ny));
                        }
                    }
            }
        }
    }

    public static class PatternMatcher
    {
        public static readonly Dictionary<string, List<(int, int)>> KnownShapes = new()
        {
            ["Block"]   = new() { (0,0),(1,0),(0,1),(1,1) },
            ["Beehive"] = new() { (1,0),(2,0),(0,1),(3,1),(1,2),(2,2) },
            ["Loaf"]    = new() { (1,0),(2,0),(0,1),(3,1),(1,2),(3,2),(2,3) },
            ["Boat"]    = new() { (0,0),(1,0),(0,1),(2,1),(1,2) },
            ["Tub"]     = new() { (1,0),(0,1),(2,1),(1,2) },
            ["Blinker"] = new() { (0,0),(1,0),(2,0) },
            ["Glider"]  = new() { (1,0),(2,1),(0,2),(1,2),(2,2) },
        };

        public static string Identify(List<(int x, int y)> group)
        {
            int minX = group.Min(c => c.x);
            int minY = group.Min(c => c.y);
            var norm = group
                .Select(c => (c.x - minX, c.y - minY))
                .OrderBy(c => c.Item1).ThenBy(c => c.Item2)
                .ToList();

            foreach (var (name, shape) in KnownShapes)
                if (FitsShape(norm, shape))
                    return name;

            return "Unknown";
        }

        private static bool FitsShape(List<(int, int)> norm, List<(int, int)> shape)
        {
            if (norm.Count != shape.Count) return false;

            for (int rot = 0; rot < 4; rot++)
            {
                var rotated = ApplyRotation(shape, rot);
                int mx = rotated.Min(c => c.Item1);
                int my = rotated.Min(c => c.Item2);
                var normShape = rotated
                    .Select(c => (c.Item1 - mx, c.Item2 - my))
                    .OrderBy(c => c.Item1).ThenBy(c => c.Item2)
                    .ToList();

                if (norm.SequenceEqual(normShape)) return true;
            }
            return false;
        }

        private static List<(int, int)> ApplyRotation(List<(int, int)> pts, int times)
        {
            var res = pts.ToList();
            for (int i = 0; i < times; i++)
                res = res.Select(p => (-p.Item2, p.Item1)).ToList();
            return res;
        }
    }

    public static class ConvergenceTracker
    {
        public static int FindStableGen(
            Board board,
            int maxGen       = 500,
            int windowSize   = 10)
        {
            int prev    = board.CountAlive();
            int streak  = 0;

            for (int gen = 1; gen <= maxGen; gen++)
            {
                board.Advance();
                int cur = board.CountAlive();

                if (cur == prev)
                {
                    streak++;
                    if (streak >= windowSize)
                        return gen - windowSize + 1;
                }
                else
                {
                    streak = 0;
                    prev   = cur;
                }
            }
            return -1;
        }

        public static Dictionary<double, double> Experiment(
            int width, int height, int cellSize,
            double[] densities,
            int runs       = 20,
            int maxGen     = 500,
            int windowSize = 10)
        {
            var result = new Dictionary<double, double>();

            foreach (double d in densities)
            {
                int total = 0;
                int hits  = 0;
                for (int i = 0; i < runs; i++)
                {
                    var b   = new Board(width, height, cellSize, d);
                    int gen = FindStableGen(b, maxGen, windowSize);
                    if (gen >= 0) { total += gen; hits++; }
                }
                result[d] = hits > 0 ? (double)total / hits : maxGen;
            }

            return result;
        }
    }

    public static class ConsoleChart
    {
        public static string Draw(Dictionary<double, double> data,
            int w = 60, int h = 20)
        {
            var xs    = data.Keys.OrderBy(k => k).ToList();
            var ys    = xs.Select(x => data[x]).ToList();
            double lo = ys.Min();
            double hi = ys.Max();
            double rng = hi - lo == 0 ? 1 : hi - lo;

            var grid = new char[h, w];
            for (int r = 0; r < h; r++)
                for (int c = 0; c < w; c++)
                    grid[r, c] = ' ';

            for (int r = 0; r < h; r++) grid[r, 0] = '|';
            for (int c = 0; c < w; c++) grid[h - 1, c] = '-';
            grid[h - 1, 0] = '+';

            for (int i = 0; i < xs.Count; i++)
            {
                int col = 1 + (int)((double)i / (xs.Count - 1) * (w - 2));
                int row = (int)((1.0 - (ys[i] - lo) / rng) * (h - 2));
                row = Math.Clamp(row, 0, h - 2);
                col = Math.Clamp(col, 1, w - 1);
                grid[row, col] = 'o';
            }

            var sb = new StringBuilder();
            sb.AppendLine($"  Поколений до стабилизации  [макс={hi:F0}]");
            for (int r = 0; r < h; r++)
            {
                if (r == 0)        sb.Append($"{hi,5:F0} ");
                else if (r == h-1) sb.Append($"{lo,5:F0} ");
                else               sb.Append("      ");
                sb.AppendLine(new string(
                    Enumerable.Range(0, w).Select(c => grid[r, c]).ToArray()));
            }
            sb.Append("      ");
            sb.Append(xs[0].ToString("F2").PadRight(w / 2));
            sb.AppendLine(xs[^1].ToString("F2").PadLeft(w / 2));
            sb.AppendLine("                         Плотность");
            return sb.ToString();
        }
    }

    class Program
    {
        static Board board   = null!;
        static SimConfig cfg = new SimConfig();

        static void Restart()
        {
            board = new Board(cfg.Width, cfg.Height, cfg.CellSize, cfg.Density);
        }

        static void Render()
        {
            for (int row = 0; row < board.Rows; row++)
            {
                for (int col = 0; col < board.Columns; col++)
                    Console.Write(board.Cells[col, row].IsAlive ? '#' : '.');
                Console.WriteLine();
            }
        }

        static void ShowMenu()
        {
            Console.WriteLine("\n=== Игра «Жизнь» ===");
            Console.WriteLine("1 — Запустить симуляцию");
            Console.WriteLine("2 — Сохранить состояние");
            Console.WriteLine("3 — Загрузить состояние");
            Console.WriteLine("4 — Загрузить колонию");
            Console.WriteLine("5 — Анализ поля");
            Console.WriteLine("6 — Эксперимент по стабилизации");
            Console.WriteLine("7 — Новое случайное поле");
            Console.WriteLine("0 — Выход");
            Console.Write("Выбор: ");
        }

        static void Main(string[] args)
        {
            string cfgPath = "settings.json";
            cfg = SimConfig.Load(cfgPath);
            cfg.Save(cfgPath);
            Restart();

            while (true)
            {
                ShowMenu();
                string input = Console.ReadLine() ?? "";

                switch (input.Trim())
                {
                    case "1": RunSimulation();   break;
                    case "2": SaveState();       break;
                    case "3": LoadState();       break;
                    case "4": LoadColony();      break;
                    case "5": AnalyzeField();    break;
                    case "6": RunExperiment();   break;
                    case "7": Restart(); Console.WriteLine("Поле обновлено."); break;
                    case "0": return;
                    default:  Console.WriteLine("Неверный ввод."); break;
                }
            }
        }

        static void RunSimulation()
        {
            Console.Write("Число шагов (0 = до Esc): ");
            int steps    = int.TryParse(Console.ReadLine(), out int s) ? s : 0;
            bool endless = steps == 0;

            for (int i = 0; endless || i < steps; i++)
            {
                Console.Clear();
                Render();
                Console.WriteLine($"Шаг: {i + 1}   Живых: {board.CountAlive()}");
                board.Advance();
                Thread.Sleep(cfg.SleepMs);

                if (!endless && i == steps - 1) break;
                if (Console.KeyAvailable &&
                    Console.ReadKey(true).Key == ConsoleKey.Escape) break;
            }
        }

        static void SaveState()
        {
            Console.Write("Имя файла (Enter = save.txt): ");
            string file = Console.ReadLine()?.Trim() ?? "";
            if (string.IsNullOrEmpty(file)) file = "save.txt";
            board.SaveToFile(file);
            Console.WriteLine($"Сохранено в {file}");
        }

        static void LoadState()
        {
            Console.Write("Имя файла: ");
            string file = Console.ReadLine()?.Trim() ?? "";
            if (!File.Exists(file)) { Console.WriteLine("Файл не найден."); return; }
            board = Board.LoadFromFile(file);
            Console.WriteLine("Состояние загружено.");
        }

        static void LoadColony()
        {
            string dir = "colonies";
            if (!Directory.Exists(dir)) { Console.WriteLine("Папка colonies/ не найдена."); return; }

            var files = Directory.GetFiles(dir, "*.txt");
            if (files.Length == 0) { Console.WriteLine("Нет файлов колоний."); return; }

            Console.WriteLine("Доступные колонии:");
            for (int i = 0; i < files.Length; i++)
                Console.WriteLine($"  {i + 1}. {Path.GetFileName(files[i])}");

            Console.Write("Номер: ");
            if (!int.TryParse(Console.ReadLine(), out int idx) ||
                idx < 1 || idx > files.Length)
            { Console.WriteLine("Неверный номер."); return; }

            board = Board.LoadFromFile(files[idx - 1]);
            Console.WriteLine($"Загружена: {Path.GetFileName(files[idx - 1])}");
        }

        static void AnalyzeField()
        {
            var groups = board.GetGroups();
            Console.WriteLine($"\nЖивых клеток: {board.CountAlive()}");
            Console.WriteLine($"Групп:        {groups.Count}");

            var freq = new Dictionary<string, int>();
            foreach (var g in groups)
            {
                string name = PatternMatcher.Identify(g);
                freq[name] = freq.GetValueOrDefault(name, 0) + 1;
            }

            Console.WriteLine("Фигуры:");
            foreach (var (name, cnt) in freq.OrderByDescending(kv => kv.Value))
                Console.WriteLine($"  {name}: {cnt}");
        }

        static void RunExperiment()
        {
            Console.WriteLine("Запуск эксперимента...");
            double[] densities = { 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9 };

            var result = ConvergenceTracker.Experiment(
                cfg.Width, cfg.Height, cfg.CellSize,
                densities, runs: 20, maxGen: 500, windowSize: 10);

            Directory.CreateDirectory("../Data");

            var sb = new StringBuilder();
            sb.AppendLine("density\tavg_generations");
            foreach (var (d, g) in result.OrderBy(kv => kv.Key))
                sb.AppendLine($"{d:F2}\t{g:F2}");
            File.WriteAllText("../Data/data.txt", sb.ToString());
            Console.WriteLine("Данные → Data/data.txt");

            try
            {
                double[] xArr = result.Keys.OrderBy(k => k).ToArray();
                double[] yArr = xArr.Select(k => result[k]).ToArray();
                var plt = new ScottPlot.Plot();
                plt.Add.Scatter(xArr, yArr);
                plt.Axes.Bottom.Label.Text = "Плотность";
                plt.Axes.Left.Label.Text   = "Среднее поколений до стабилизации";
                plt.Axes.Title.Label.Text  = "Игра «Жизнь»: стабилизация";
                plt.SavePng("../Data/plot.png", 600, 400);
                Console.WriteLine("График → Data/plot.png");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"PNG не сохранён: {ex.Message}");
            }

            Console.WriteLine(ConsoleChart.Draw(result));
        }
    }
}
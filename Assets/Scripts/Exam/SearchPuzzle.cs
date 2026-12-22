using System.Collections.Generic;
using UnityEngine;

namespace University.Exam
{
    /// <summary>搜索寻路的纯逻辑：队列/栈规则、方向顺序、访问记录与路径回溯。</summary>
    public static class SearchPuzzle
    {
        public sealed class State
        {
            public readonly List<string> Queue = new List<string>();
            public readonly Dictionary<string, string> Parent = new Dictionary<string, string>();
            public readonly List<string> Visited = new List<string>();
            public readonly List<string> Path = new List<string>();
            public readonly List<string> Added = new List<string>();
            public string Current;
            public bool Done, Found;
            public int Peak = 1, Tick;
        }

        static readonly Dictionary<string, int[]> Dirs = new Dictionary<string, int[]>
        {
            { "rdlu", new[] { 1, 0, 0, 1, -1, 0, 0, -1 } },
            { "drul", new[] { 0, 1, 1, 0, 0, -1, -1, 0 } },
            { "uldr", new[] { 0, -1, -1, 0, 0, 1, 1, 0 } }
        };

        public static bool IsOpen(int x, int y)
        {
            if (y < 0 || y >= ExamData.Map.Length) return false;
            string row = ExamData.Map[y];
            return x >= 0 && x < row.Length && row[x] == '.';
        }

        public static List<string> Neighbors(string cell, string order)
        {
            var result = new List<string>();
            Split(cell, out int x, out int y);
            var d = Dirs[order];
            for (int i = 0; i < 4; i++)
            {
                int nx = x + d[i * 2], ny = y + d[i * 2 + 1];
                if (IsOpen(nx, ny)) result.Add(nx + "," + ny);
            }
            return result;
        }

        public static State Create()
        {
            var s = new State();
            s.Queue.Add(ExamData.StartCell);
            s.Parent[ExamData.StartCell] = null;
            return s;
        }

        public static void Advance(State s, string take, string put, string order)
        {
            if (s.Done) return;
            if (s.Queue.Count == 0) { s.Done = true; return; }

            int index = take == "front" ? 0 : s.Queue.Count - 1;
            s.Current = s.Queue[index];
            s.Queue.RemoveAt(index);
            s.Visited.Add(s.Current);
            s.Tick++;
            s.Added.Clear();

            if (s.Current == ExamData.GoalCell)
            {
                s.Done = true;
                s.Found = true;
                string p = ExamData.GoalCell;
                while (p != null)
                {
                    s.Path.Insert(0, p);
                    s.Parent.TryGetValue(p, out p);
                }
                return;
            }

            foreach (var n in Neighbors(s.Current, order))
            {
                if (s.Parent.ContainsKey(n)) continue;
                s.Parent[n] = s.Current;
                s.Added.Add(n);
                if (put == "back") s.Queue.Add(n);
                else s.Queue.Insert(0, n);
            }
            if (s.Queue.Count > s.Peak) s.Peak = s.Queue.Count;
        }

        public static State Solve(string take, string put, string order, int maxSteps = 1000)
        {
            var s = Create();
            for (int n = 0; n < maxSteps && !s.Done; n++) Advance(s, take, put, order);
            return s;
        }

        static int _shortest = -1;

        public static int Shortest
        {
            get
            {
                if (_shortest < 0) _shortest = Solve("front", "back", "rdlu").Path.Count - 1;
                return _shortest;
            }
        }

        public static void Split(string cell, out int x, out int y)
        {
            int comma = cell.IndexOf(',');
            int.TryParse(cell.Substring(0, comma), out x);
            int.TryParse(cell.Substring(comma + 1), out y);
        }

        public static string OrderLabel(string order)
        {
            int i = System.Array.IndexOf(ExamData.Orders, order);
            return i < 0 ? order : ExamData.OrderLabels[i];
        }

        public static string PositionLabel(string position) => position == "front" ? "队首" : position == "back" ? "队尾" : null;
    }
}

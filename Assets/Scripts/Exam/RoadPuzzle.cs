using System.Collections.Generic;
using UnityEngine;

namespace University.Exam
{
    /// <summary>铅笔画路的纯逻辑：判断条件、生成路线、沿路线通行。不依赖任何界面对象。</summary>
    public static class RoadPuzzle
    {
        public readonly struct Segment
        {
            public readonly float X1, Y1, X2, Y2;
            public readonly string Action;
            public readonly bool Clear;

            public Segment(float x1, float y1, float x2, float y2, string action, bool clear)
            {
                X1 = x1; Y1 = y1; X2 = x2; Y2 = y2; Action = action; Clear = clear;
            }
        }

        public enum Outcome { Running, Success, NoGround, OutOfBounds, Blocked, BelowExit, AboveExit }

        // 与原型一致：沿这段位移逐点检查身体占位（半宽 7，身高 29）是否越界或撞到实体障碍。
        public static bool PathClear(float x, float y, float dy)
        {
            for (int step = 0; step <= 104; step++)
            {
                float nx = x + step * .5f;
                float ny = y + dy * step / 104f;
                if (nx - ExamData.ActorHalfWidth < ExamData.MinX || nx + ExamData.ActorHalfWidth > ExamData.MaxX ||
                    ny - ExamData.ActorHeight < ExamData.CeilingY || ny > ExamData.FloorY) return false;
                foreach (var b in ExamData.Obstacles)
                    if (nx + ExamData.ActorHalfWidth > b.x && nx - ExamData.ActorHalfWidth < b.xMax &&
                        ny > b.y && ny - ExamData.ActorHeight < b.yMax) return false;
            }
            return true;
        }

        public static bool Condition(string key, float x, float y)
        {
            switch (key)
            {
                case "below": return y > ExamData.ExitY;
                case "above": return y < ExamData.ExitY;
                case "equal": return Mathf.Abs(y - ExamData.ExitY) < .001f;
                case "upBlocked": return !PathClear(x, y, ExamData.UpDy);
                case "upClear": return PathClear(x, y, ExamData.UpDy);
                case "flatBlocked": return !PathClear(x, y, 0f);
                case "downBlocked": return !PathClear(x, y, ExamData.DownDy);
                case "downClear": return PathClear(x, y, ExamData.DownDy);
                default: return false;
            }
        }

        // values 与 ExamData.RoadSlotKeys 一一对应；缺失字段就停在已生成的部分，不自动补全。
        public static List<Segment> Plan(string[] values)
        {
            var segments = new List<Segment>();
            if (values == null || values.Length < 8 || !int.TryParse(values[0], out int count)) return segments;
            float x = ExamData.StartX, y = ExamData.StartY;
            for (int n = 0; n < count; n++)
            {
                int slot = 7;
                for (int i = 1; i <= 3; i++)
                {
                    string key = values[i * 2 - 1];
                    if (key == null) return segments;
                    if (Condition(key, x, y)) { slot = i * 2; break; }
                }
                string action = values[slot];
                if (action == null) return segments;
                float dy = action == "up" ? ExamData.UpDy : action == "down" ? ExamData.DownDy : 0f;
                segments.Add(new Segment(x, y, x + ExamData.StepX, y + dy, action, PathClear(x, y, ExamData.UpDy)));
                x += ExamData.StepX;
                y += dy;
            }
            return segments;
        }

        // 给定 x 处的路面高度；没有路面时返回 false。
        public static bool TryRoadY(IReadOnlyList<Segment> plan, float x, out float y)
        {
            y = ExamData.StartY;
            if (x <= ExamData.StartX) return true;
            int i = (int)((x - ExamData.StartX) / ExamData.StepX);
            if (i >= plan.Count) return false;
            var s = plan[i];
            y = s.Y1 + (s.Y2 - s.Y1) * (x - s.X1) / ExamData.StepX;
            return true;
        }

        // 角色走到 x 处时的情况；Running 表示还能继续走。
        public static Outcome Evaluate(IReadOnlyList<Segment> plan, float x, out float y)
        {
            bool hasGround = TryRoadY(plan, x, out y);
            if (hasGround && x >= ExamData.GoalX && Mathf.Abs(y - ExamData.ExitY) < 3f) return Outcome.Success;
            if (x >= ExamData.GoalX && plan.Count > 0)
            {
                var last = plan[plan.Count - 1];
                if (last.X2 == ExamData.GoalX && last.Y2 == ExamData.ExitY) return Outcome.Success;
            }
            if (!hasGround) return Outcome.NoGround;
            if (y < 50f || y > 443f || x > 725f) return Outcome.OutOfBounds;
            foreach (var b in ExamData.Obstacles)
                if (x + ExamData.ActorHalfWidth > b.x && x - ExamData.ActorHalfWidth < b.xMax &&
                    y > b.y && y - ExamData.ActorHeight < b.yMax) return Outcome.Blocked;
            if (x >= ExamData.GoalX && y > 207f) return Outcome.BelowExit;
            if (x > 633f && y < 198f) return Outcome.AboveExit;
            return Outcome.Running;
        }

        // 一次性跑完，供验证与测试使用；界面上是同一套判定的动画版本。
        public static Outcome Simulate(string[] values, out float endX, out float endY)
        {
            var plan = Plan(values);
            float x = 88f;
            endX = x;
            endY = ExamData.StartY;
            for (int i = 0; i < 4000; i++)
            {
                x += 1f;
                var o = Evaluate(plan, x, out float y);
                if (o != Outcome.Running) { endX = x; endY = y; return o; }
            }
            return Outcome.Running;
        }

        public static string Title(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.Success: return "路线验证通过";
                case Outcome.NoGround: return "道路未连接出口";
                case Outcome.OutOfBounds: return "道路超出范围";
                case Outcome.Blocked: return "通道受阻";
                case Outcome.BelowExit: return "道路低于出口";
                case Outcome.AboveExit: return "道路高于出口";
                default: return "程序正在执行";
            }
        }

        public static string Detail(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.Success: return "";
                case Outcome.NoGround: return "道路在抵达出口前结束。";
                case Outcome.OutOfBounds: return "部分路段超出可通行区域。";
                case Outcome.Blocked: return "此处没有足够的通行空间。";
                case Outcome.BelowExit: return "道路撞到了出口台座。";
                case Outcome.AboveExit: return "道路未接上出口地面。";
                default: return "";
            }
        }
    }
}

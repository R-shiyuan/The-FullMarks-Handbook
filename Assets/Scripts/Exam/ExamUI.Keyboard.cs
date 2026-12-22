using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace University.Exam
{
    public sealed partial class ExamUI
    {
        // 108 键布局骨架。长中文词条使用覆盖键组的宽键帽；只有词库键可交互。
        void BuildVocabularyKeyboard(RectTransform parent, bool search)
        {
            const float x = 368f, unit = 50f, rowY = 800f, pitch = 49f, keyHeight = 43f;
            const float navX = 1136f, padX = 1304f, functionY = 750f;
            var keys = new List<(Rect bounds, RectTransform root)>();

            void Physical(string legend, float px, float py, float width, float height)
            {
                var root = Node(parent, "PhysicalKey_" + keys.Count, px, py, width, height);
                var skin = Icon(root, "LockedKeycap", "Exam_Button_Locked", 0, 0, width, height);
                skin.type = Image.Type.Sliced;
                skin.pixelsPerUnitMultiplier = 2f;
                int legendSize = legend.Length >= 4 ? 14 : 16;
                Label(root, "Legend", 2, -2, width - 4, height, legend, legendSize,
                    new Color32(124, 131, 148, 255), TextAnchor.MiddleCenter);
                keys.Add((new Rect(px, py, width, height), root));
            }
            void Row(string[] legends, float[] units, float py)
            {
                float px = x;
                for (int i = 0; i < legends.Length; i++)
                {
                    Physical(legends[i], px, py, units[i] * unit - 4, keyHeight);
                    px += units[i] * unit;
                }
            }
            float[] Uniform(int count)
            {
                var result = new float[count];
                for (int i = 0; i < count; i++) result[i] = 1;
                return result;
            }

            // 功能区：Esc、F1–F12、系统键和四个附加键。
            Physical("Esc", x, functionY, 46, 32);
            for (int i = 0; i < 12; i++)
                Physical("F" + (i + 1), x + 75 + i * unit + (i / 4) * 25, functionY, 46, 32);
            string[] topNav = { "PrtSc", "ScrLk", "Pause" };
            for (int i = 0; i < 3; i++) Physical(topNav[i], navX + i * unit, functionY, 46, 32);
            string[] extra = { "M1", "M2", "M3", "M4" };
            for (int i = 0; i < 4; i++) Physical(extra[i], padX + i * unit, functionY, 46, 32);

            var numberUnits = Uniform(14); numberUnits[13] = 2;
            Row(new[] { "`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=", "Backspace" }, numberUnits, rowY);
            var tabUnits = Uniform(14); tabUnits[0] = 1.5f; tabUnits[13] = 1.5f;
            Row(new[] { "Tab", "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[", "]", "\\" }, tabUnits, rowY + pitch);
            var capsUnits = Uniform(13); capsUnits[0] = 1.75f; capsUnits[12] = 2.25f;
            Row(new[] { "Caps", "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "'", "Enter" }, capsUnits, rowY + pitch * 2);
            var shiftUnits = Uniform(12); shiftUnits[0] = 2.25f; shiftUnits[11] = 2.75f;
            Row(new[] { "Shift", "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/", "Shift" }, shiftUnits, rowY + pitch * 3);
            Row(new[] { "Ctrl", "Win", "Alt", "", "Alt", "Win", "Menu", "Ctrl" },
                new[] { 1.25f, 1.25f, 1.25f, 6.25f, 1.25f, 1.25f, 1.25f, 1.25f }, rowY + pitch * 4);

            // 导航六键和独立倒 T 方向区。
            string[] navigation = { "Ins", "Home", "PgUp", "Del", "End", "PgDn" };
            for (int i = 0; i < 6; i++) Physical(navigation[i], navX + (i % 3) * unit, rowY + (i / 3) * pitch, 46, keyHeight);
            Physical("↑", navX + unit, rowY + pitch * 3, 46, keyHeight);
            Physical("←", navX, rowY + pitch * 4, 46, keyHeight);
            Physical("↓", navX + unit, rowY + pitch * 4, 46, keyHeight);
            Physical("→", navX + unit * 2, rowY + pitch * 4, 46, keyHeight);

            // 数字区：双高 + / Enter，双宽 0。
            string[] padTop = { "Num", "/", "*", "-" };
            for (int i = 0; i < 4; i++) Physical(padTop[i], padX + i * unit, rowY, 46, keyHeight);
            string[] digits = { "7", "8", "9", "4", "5", "6", "1", "2", "3" };
            for (int i = 0; i < 9; i++) Physical(digits[i], padX + (i % 3) * unit, rowY + (i / 3 + 1) * pitch, 46, keyHeight);
            Physical("+", padX + unit * 3, rowY + pitch, 46, keyHeight + pitch);
            Physical("Enter", padX + unit * 3, rowY + pitch * 3, 46, keyHeight + pitch);
            Physical("0", padX, rowY + pitch * 4, 96, keyHeight);
            Physical(".", padX + unit * 2, rowY + pitch * 4, 46, keyHeight);
            if (keys.Count != 108) Debug.LogError("考试键盘骨架应为108键，实际为 " + keys.Count);

            void Word(string kind, string value, string legend, Rect bounds)
            {
                foreach (var key in keys)
                    if (key.bounds.Overlaps(bounds)) key.root.gameObject.SetActive(false);
                var root = Node(parent, "WordKey_" + kind + "_" + value, bounds.x, bounds.y, bounds.width, bounds.height);
                var border = Box(root, "GoldFeedback", 0, 0, bounds.width, bounds.height, 6, Color.clear, out _);
                var fill = Icon(root, "ArtKeycap", "Exam_Key_BlueNormal", 2, 2, bounds.width - 4, bounds.height - 4);
                fill.type = Image.Type.Sliced;
                fill.pixelsPerUnitMultiplier = 2f;
                var text = Label(root, "Label", 6, -3, bounds.width - 12, bounds.height, legend, 24,
                    Color.white, TextAnchor.MiddleCenter, true);
                (search ? SearchTokens : RoadTokens).Add(new TokenView
                    { Kind = kind, Value = value, Root = root, Border = border, Fill = fill, Label = text,
                      Skin = "Exam_Key_BlueNormal", LabelOrigin = text.rectTransform.anchoredPosition });
            }
            if (!search)
            {
                for (int i = 0; i < 12; i++)
                    Word("number", (i + 1).ToString(), (i + 1).ToString(),
                        new Rect(x + 75 + i * unit + (i / 4) * 25, functionY, 46, 32));
                for (int i = 0; i < ExamData.Conditions.Length; i++)
                {
                    var item = ExamData.Conditions[i];
                    // 平路条件放在第三行右侧；第二行右侧不再覆盖物理键。
                    int position = item.key == "flatBlocked" ? 8 : i;
                    Word("condition", item.key, item.label,
                        new Rect(x + 20 + (position % 3) * 240, rowY + pitch * (1 + position / 3), 228, keyHeight));
                }
                for (int i = 0; i < ExamData.Actions.Length; i++)
                {
                    var item = ExamData.Actions[i];
                    Word("action", item.key, item.label,
                        new Rect(x + 20 + i * 240, rowY + pitch * 4, 228, keyHeight));
                }
            }
            else
            {
                for (int i = 0; i < ExamData.Positions.Length; i++)
                {
                    var item = ExamData.Positions[i];
                    Word("end", item.key, item.label, new Rect(x + 95 + i * 250, rowY + pitch, 180, keyHeight));
                }
                for (int i = 0; i < ExamData.Orders.Length; i++)
                    Word("order", ExamData.Orders[i], ExamData.OrderLabels[i],
                        new Rect(x + 20 + i * 240, rowY + pitch * 2, 228, keyHeight));
            }
        }
    }
}

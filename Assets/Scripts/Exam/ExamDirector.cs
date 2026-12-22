using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace University.Exam
{
    /// <summary>大一考试关：两题共用一套电脑界面。判定在 RoadPuzzle / SearchPuzzle，界面在 ExamUI。</summary>
    public sealed class ExamDirector : MonoBehaviour
    {
        enum RoadPhase { Edit, Pencil, Walk }
        const int ModeEdit = 0, ModeRunning = 1, ModePaused = 2, ModeDone = 3;

        [SerializeField] TMPro.TMP_FontAsset interfaceFont;
        ExamUI _ui;
        int _tab;
        string _selectedSlot = "count";
        string _toast;

        Vector2 _mouse;
        float _lastSlotClick = -1f;
        string _lastSlotKey;
        TokenView _dragToken, _selectedToken;
        bool _slotAwaitingToken;
        Vector2 _dragStart, _dragGrabPoint;
        bool _dragMoved;
        SlotView _hoverSlot;
        TokenView _hoverToken;
        ButtonView _hoverButton, _pressedButton;
        int _hoverTab = -1;

        // 第一题
        readonly string[] _road = new string[8];
        readonly List<string[]> _roadUndo = new List<string[]>();
        RoadPhase _phase = RoadPhase.Edit;
        List<RoadPuzzle.Segment> _plan = new List<RoadPuzzle.Segment>();
        int _dashUsed;
        float _ink;
        float _walkX = 88f, _walkY = ExamData.StartY;
        RoadPuzzle.Outcome? _roadResult;
        bool _roadPaused, _roadPreview = true;

        // 第二题
        readonly string[] _search = new string[3];
        readonly List<string[]> _searchUndo = new List<string[]>();
        SearchPuzzle.State _sim, _prediction;
        int _mode = ModeEdit;
        float _stepTimer;
        const float SearchStepSeconds = .18f;
        bool _preview = true;

        void Start()
        {
            if (!interfaceFont)
            {
                Debug.LogError("考试关未绑定中文 SDF 字体，请在 ExamDirector 上配置 Interface Font。", this);
                enabled = false;
                return;
            }
            _ui = new ExamUI(transform, interfaceFont);
            ResetRoad();
            RefreshAll();
        }

        void OnDestroy()
        {
            _ui?.Dispose();
        }

        void Update()
        {
            if (_ui == null) return;
            AnimateRoad(Time.deltaTime);
            AnimateSearch(Time.deltaTime);
            ReadInput();
            UpdateDragGhost();
            _ui.AnimateOutputIcons(Time.unscaledDeltaTime);
            if (_tab == 1) _ui.UpdateMazeFocus(_mouse, _sim?.Current);
        }

        // ———————————————————————————— 通用状态 ————————————————————————————

        bool RoadFilled
        {
            get
            {
                foreach (var v in _road) if (v == null) return false;
                return true;
            }
        }

        bool SearchFilled => _search[0] != null && _search[1] != null && _search[2] != null;

        bool RoadLocked => _phase != RoadPhase.Edit && !_roadPaused;
        bool SearchLocked => _mode == ModeRunning;

        static string KindOf(string key)
        {
            switch (key)
            {
                case "count": return "number";
                case "condition1": case "condition2": case "condition3": return "condition";
                case "action1": case "action2": case "action3": case "fallback": return "action";
                case "take": case "put": return "end";
                case "order": return "order";
            }
            return null;
        }

        static string KindName(string kind)
        {
            switch (kind)
            {
                case "number": return "次数";
                case "condition": return "判断条件";
                case "action": return "画路动作";
                case "end": return "位置";
                case "order": return "遍历顺序";
            }
            return "对应";
        }

        // 槽里显示词块上的中文，不是内部 key
        static string ValueLabel(string slotKey, string value)
        {
            if (value == null) return null;
            switch (KindOf(slotKey))
            {
                case "number": return value;
                case "condition":
                    foreach (var c in ExamData.Conditions) if (c.key == value) return c.label;
                    return value;
                case "action":
                    foreach (var a in ExamData.Actions) if (a.key == value) return a.label;
                    return value;
                case "end": return SearchPuzzle.PositionLabel(value) ?? value;
                case "order": return SearchPuzzle.OrderLabel(value);
            }
            return value;
        }

        string[] Values => _tab == 0 ? _road : _search;
        string[] SlotKeys => _tab == 0 ? ExamData.RoadSlotKeys : ExamData.SearchSlotKeys;
        Dictionary<string, SlotView> Slots => _tab == 0 ? _ui.RoadSlots : _ui.SearchSlots;

        // ———————————————————————————— 输入 ————————————————————————————

        void ReadInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            _mouse = mouse.position.ReadValue();
            bool down = mouse.leftButton.wasPressedThisFrame;
            bool up = mouse.leftButton.wasReleasedThisFrame;
            bool held = mouse.leftButton.isPressed;

            _hoverTab = -1;
            for (int i = 0; i < 2; i++)
                if (Hit(_ui.TabRoots[i])) _hoverTab = i;

            _hoverButton = null;
            _hoverSlot = null;
            _hoverToken = null;
            if (_hoverTab < 0)
            {
                var buttons = _tab == 0 ? _ui.RoadButtons : _ui.SearchButtons;
                foreach (var b in buttons)
                    if (Hit(b.Root)) { _hoverButton = b; break; }
                foreach (var s in Slots.Values)
                    if (Hit(s.Root)) { _hoverSlot = s; break; }
                var tokens = _tab == 0 ? _ui.RoadTokens : _ui.SearchTokens;
                foreach (var t in tokens)
                    if (Hit(t.Root)) { _hoverToken = t; break; }
            }

            if (_dragToken != null && held && Vector2.Distance(_dragStart, _mouse) > 8f) _dragMoved = true;

            if (down)
            {
                _pressedButton = _hoverButton;
                if (_hoverTab >= 0) SwitchTab(_hoverTab);
                else if (_hoverButton != null) ClickButton(_hoverButton);
                else if (_hoverSlot != null) ClickSlot(_hoverSlot);
                else if (_hoverToken != null && CanEdit)
                {
                    _dragToken = _hoverToken;
                    _dragStart = _mouse;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_dragToken.Root, _mouse, null, out var grab);
                    var rect = _dragToken.Root.rect;
                    _dragGrabPoint = new Vector2(
                        Mathf.Clamp01((grab.x - rect.xMin) / rect.width),
                        Mathf.Clamp01((grab.y - rect.yMin) / rect.height));
                    _dragMoved = false;
                }
            }

            if (up)
            {
                _pressedButton = null;
                if (_dragToken != null)
                {
                    if (!_dragMoved) TokenClick(_dragToken);
                    else if (_hoverSlot != null) Fill(_hoverSlot.Key, _dragToken.Kind, _dragToken.Value);
                    _dragToken = null;
                    _dragMoved = false;
                    RefreshInteractive();
                }
            }

            RefreshInteractive();
        }

        bool CanEdit => _tab == 0 ? !RoadLocked : !SearchLocked;

        bool Hit(RectTransform rect) =>
            rect && rect.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(rect, _mouse, null);

        void UpdateDragGhost()
        {
            var ghost = _ui.DragGhost;
            bool show = _dragToken != null && _dragMoved;
            if (ghost.gameObject.activeSelf != show) ghost.gameObject.SetActive(show);
            if (!show) return;
            _ui.PositionDragGhost(_dragToken, _mouse, _dragGrabPoint);
        }

        // ———————————————————————————— 点击处理 ————————————————————————————

        void SwitchTab(int index)
        {
            if (index == _tab) return;
            if (_tab == 0 && _phase != RoadPhase.Edit) _roadPaused = true;
            if (_tab == 1 && _mode == ModeRunning) _mode = ModePaused;
            _tab = index;
            _toast = "";
            _dragToken = null;
            _selectedToken = null;
            _slotAwaitingToken = false;
            _selectedSlot = FirstOpenSlot();
            RefreshAll();
        }

        string FirstOpenSlot()
        {
            var keys = SlotKeys;
            var values = Values;
            for (int i = 0; i < keys.Length; i++)
                if (values[i] == null) return keys[i];
            return keys[0];
        }

        void ClickSlot(SlotView slot)
        {
            if (!CanEdit) return;
            int valueIndex = System.Array.IndexOf(SlotKeys, slot.Key);
            if (Time.unscaledTime - _lastSlotClick < .35f && _lastSlotKey == slot.Key &&
                valueIndex >= 0 && Values[valueIndex] != null)
            {
                ClearField(slot.Key);
                _lastSlotKey = null;
                return;
            }
            _lastSlotClick = Time.unscaledTime;
            _lastSlotKey = slot.Key;
            _selectedSlot = slot.Key;
            if (_selectedToken != null)
            {
                var token = _selectedToken;
                _selectedToken = null;
                _slotAwaitingToken = false;
                Fill(slot.Key, token.Kind, token.Value);
                return;
            }
            _slotAwaitingToken = true;
            _toast = "";
            RefreshAll();
        }

        void ClickButton(ButtonView button)
        {
            if (ButtonLocked(button)) return;
            switch (button.Id)
            {
                case "undo": Undo(); break;
                case "clear": ClearAll(); break;
                case "run": RunRoad(); break;
                case "s_undo": Undo(); break;
                case "s_clear": ClearAll(); break;
                case "road_step": StepRoad(); break;
                case "road_pause": _roadPaused = !_roadPaused; RefreshAll(); break;
                case "road_predict": _roadPreview = !_roadPreview; RefreshAll(); break;
                case "s_pause":
                    if (_mode == ModeRunning) _mode = ModePaused;
                    else if (_mode == ModePaused) { _mode = ModeRunning; _stepTimer = 0f; }
                    RefreshAll(); break;
                case "s_step": StepSearch(); break;
                case "s_run": RunSearch(); break;
                case "predict": _preview = !_preview; RefreshAll(); break;
            }
        }

        void TokenClick(TokenView token)
        {
            if (!CanEdit) return;
            if (_slotAwaitingToken)
            {
                _slotAwaitingToken = false;
                Fill(_selectedSlot, token.Kind, token.Value);
                return;
            }
            _selectedToken = token;
            _toast = "已选中：" + token.Label.text;
            RefreshStatus();
            RefreshInteractive();
        }

        // ———————————————————————————— 填词 / 撤销 / 清空 ————————————————————————————

        void Fill(string key, string kind, string value)
        {
            if (!CanEdit) return;
            if (KindOf(key) != kind)
            {
                _toast = "需要" + KindName(KindOf(key)) + "词块。";
                RefreshAll();
                return;
            }
            var keys = SlotKeys;
            var values = Values;
            int index = System.Array.IndexOf(keys, key);
            if (index < 0) return;
            if (values[index] != value)
            {
                SaveUndo();
                values[index] = value;
            }
            _selectedToken = null;
            _slotAwaitingToken = false;
            _selectedSlot = FirstOpenSlot();
            _toast = "";
            AfterEdit();
        }

        void ClearField(string key)
        {
            if (!CanEdit) return;
            var keys = SlotKeys;
            var values = Values;
            int index = System.Array.IndexOf(keys, key);
            if (index < 0 || values[index] == null) return;
            SaveUndo();
            values[index] = null;
            _selectedSlot = key;
            _toast = "字段已清除。";
            AfterEdit();
        }

        void Undo()
        {
            var undo = _tab == 0 ? _roadUndo : _searchUndo;
            if (!CanEdit || undo.Count == 0) return;
            var values = Values;
            var previous = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            for (int i = 0; i < values.Length; i++) values[i] = previous[i];
            _toast = "已撤销。";
            AfterEdit();
        }

        void ClearAll()
        {
            if (!CanEdit) return;
            var values = Values;
            bool any = false;
            foreach (var v in values) if (v != null) any = true;
            if (!any) return;
            SaveUndo();
            for (int i = 0; i < values.Length; i++) values[i] = null;
            _selectedSlot = SlotKeys[0];
            _toast = "本题已清空。";
            AfterEdit();
        }

        void SaveUndo()
        {
            var undo = _tab == 0 ? _roadUndo : _searchUndo;
            undo.Add((string[])Values.Clone());
            if (undo.Count > 60) undo.RemoveAt(0);
        }

        void AfterEdit()
        {
            if (_tab == 0)
            {
                ResetRoad();
            }
            else
            {
                _prediction = SearchFilled
                    ? SearchPuzzle.Solve(_search[0], _search[1], _search[2])
                    : null;
                _sim = null;
                _stepTimer = 0f;
                _mode = ModeEdit;
            }
            RefreshAll();
        }

        void ResetRoad()
        {
            _phase = RoadPhase.Edit;
            _roadPaused = false;
            _roadResult = null;
            _ink = 0;
            _walkX = 88f;
            _walkY = ExamData.StartY;
            _plan = RoadPuzzle.Plan(_road);
        }

        // ———————————————————————————— 第一题运行 ————————————————————————————

        void BeginRoad()
        {
            _plan = RoadPuzzle.Plan(_road);
            _ink = 0;
            _walkX = 88f;
            _walkY = ExamData.StartY;
            _roadResult = null;
            _roadPaused = false;
            _phase = RoadPhase.Pencil;
            _toast = "";
        }

        void RunRoad()
        {
            if (_tab != 0 || !RoadFilled || RoadLocked) return;
            if (_phase == RoadPhase.Edit) BeginRoad();
            _roadPaused = false;
            RefreshAll();
        }

        // 画路阶段一次画一段；通行阶段一次验证至下一个路段端点。
        void StepRoad()
        {
            if (_tab != 0 || !RoadFilled || RoadLocked) return;
            if (_phase == RoadPhase.Edit) BeginRoad();
            _roadPaused = true;
            if (_phase == RoadPhase.Pencil)
            {
                _ink = Mathf.Min(_plan.Count, Mathf.Floor(_ink + .0001f) + 1f);
                if (_ink >= _plan.Count)
                {
                    _phase = RoadPhase.Walk;
                    _walkX = 88f;
                    _walkY = ExamData.StartY;
                }
            }
            else if (_phase == RoadPhase.Walk)
            {
                float nextX = _walkX < ExamData.StartX ? ExamData.StartX
                    : ExamData.StartX + (Mathf.Floor((_walkX - ExamData.StartX) / ExamData.StepX + .0001f) + 1f) * ExamData.StepX;
                AdvanceRoadWalk(Mathf.Max(1f, nextX - _walkX));
            }
            RefreshAll();
        }

        void AdvanceRoadWalk(float distance)
        {
            while (distance > 0f && _phase == RoadPhase.Walk)
            {
                float step = Mathf.Min(distance, 2f);
                distance -= step;
                _walkX += step;
                var outcome = RoadPuzzle.Evaluate(_plan, _walkX, out _walkY);
                if (outcome == RoadPuzzle.Outcome.Running) continue;
                if (outcome == RoadPuzzle.Outcome.Success)
                {
                    _walkX = 642f;
                    _walkY = ExamData.ExitY;
                }
                FinishRoad(outcome);
            }
        }

        void AnimateRoad(float dt)
        {
            if (_tab != 0 || _roadPaused) return;
            if (_phase == RoadPhase.Pencil)
            {
                _ink += dt * ExamData.PencilSpeed;
                if (_ink >= _plan.Count)
                {
                    _ink = _plan.Count;
                    _phase = RoadPhase.Walk;
                    _walkX = 88f;
                    _walkY = ExamData.StartY;
                }
                ApplyRoadInk();
                RefreshRoadCharacter();
                RefreshRoadClearance();
                RefreshStatus();
                return;
            }
            if (_phase != RoadPhase.Walk) return;

            AdvanceRoadWalk(ExamData.WalkSpeed * dt);
            ApplyRoadInk();
            RefreshRoadCharacter();
            RefreshRoadClearance();
            RefreshStatus();
        }

        void FinishRoad(RoadPuzzle.Outcome outcome)
        {
            _phase = RoadPhase.Edit;
            _roadPaused = false;
            _ink = _plan.Count;
            _roadResult = outcome;
            _toast = null;
            RefreshAll();
        }

        // ———————————————————————————— 第二题运行 ————————————————————————————

        void RunSearch()
        {
            if (_tab != 1 || !SearchFilled || _mode == ModeRunning) return;
            if (_mode == ModeEdit || _mode == ModeDone)
            {
                _sim = SearchPuzzle.Create();
                _stepTimer = 0f;
            }
            _mode = ModeRunning;
            RefreshAll();
        }

        void StepSearch()
        {
            if (_tab != 1 || !SearchFilled) return;
            if (_mode == ModeEdit || _mode == ModeDone)
            {
                _sim = SearchPuzzle.Create();
                _mode = ModePaused;
            }
            SearchPuzzle.Advance(_sim, _search[0], _search[1], _search[2]);
            if (_sim.Done) _mode = ModeDone;
            RefreshAll();
        }

        void AnimateSearch(float dt)
        {
            if (_tab != 1 || _mode != ModeRunning) return;
            _stepTimer -= dt;
            int guard = 0;
            while (_stepTimer <= 0f && _mode == ModeRunning && guard++ < 8)
            {
                StepSearch();
                _stepTimer += SearchStepSeconds;
            }
        }

        // ———————————————————————————— 刷新 ————————————————————————————

        void RefreshAll()
        {
            _ui.RoadRoot.gameObject.SetActive(_tab == 0);
            _ui.SearchRoot.gameObject.SetActive(_tab == 1);
            _ui.RoadKeysRoot.gameObject.SetActive(_tab == 0);
            _ui.SearchKeysRoot.gameObject.SetActive(_tab == 1);
            for (int i = 0; i < 2; i++) _ui.SetTab(i, _tab == i, _hoverTab == i);
            RefreshInteractive();
            RefreshStatus();
            if (_tab == 0) RefreshRoadVisual(); else RefreshSearchVisual();
        }

        void RefreshInteractive()
        {
            if (_ui == null) return;
            for (int i = 0; i < 2; i++) _ui.SetTab(i, _tab == i, _hoverTab == i);

            // 当前题的缺口与字块（另一题隐藏，不必刷新）
            var keys = SlotKeys;
            var values = Values;
            var slots = Slots;
            bool locked = _tab == 0 ? RoadLocked : SearchLocked;
            for (int i = 0; i < keys.Length; i++)
            {
                if (!slots.TryGetValue(keys[i], out var slot)) continue;
                SlotState state;
                if (locked) state = SlotState.Locked;
                else if (slot.Key == _selectedSlot) state = SlotState.Selected;
                else if (slot == _hoverSlot) state = SlotState.Hover;
                else state = SlotState.Normal;
                bool empty = values[i] == null;
                bool showPick = state == SlotState.Selected && empty;
                string text = empty ? (showPick ? HintFor(keys[i]) : ExamUI.EmptyMark) : ValueLabel(keys[i], values[i]);
                _ui.SetSlot(slot, state, text, showPick);
            }

            var tokens = _tab == 0 ? _ui.RoadTokens : _ui.SearchTokens;
            foreach (var token in tokens)
            {
                bool hover = token == _hoverToken || token == _dragToken;
                bool pressed = token == _dragToken && !_dragMoved;
                _ui.SetToken(token, hover, token == _selectedToken || (token == _dragToken && _dragMoved), locked, pressed);
            }

            var buttons = _tab == 0 ? _ui.RoadButtons : _ui.SearchButtons;
            foreach (var button in buttons)
            {
                _ui.SetButton(button, button == _hoverButton, button == _pressedButton, ButtonLocked(button));
                switch (button.Id)
                {
                    case "run": button.Label.text = _roadPaused ? "继续运行" : _roadResult.HasValue ? "重新运行" : "运行验证"; break;
                    case "road_pause": button.Label.text = _roadPaused ? "继续" : "暂停"; break;
                    case "road_predict": button.Label.text = _roadPreview ? "预测：开" : "预测：关"; break;
                    case "s_run": button.Label.text = _mode == ModePaused ? "继续运行" : _mode == ModeDone ? "重新运行" : "运行搜索"; break;
                    case "s_pause": button.Label.text = _mode == ModePaused ? "继续" : "暂停"; break;
                    case "predict": button.Label.text = _preview ? "预测：开" : "预测：关"; break;
                }
            }
        }

        bool ButtonLocked(ButtonView button)
        {
            if (_tab == 0)
            {
                switch (button.Id)
                {
                    case "undo": return RoadLocked || _roadUndo.Count == 0;
                    case "clear": return RoadLocked || !AnyFilled(_road);
                    case "run": case "road_step": return RoadLocked || !RoadFilled;
                    case "road_pause": return _phase == RoadPhase.Edit;
                    case "road_predict": return false;
                }
                return false;
            }
            switch (button.Id)
            {
                case "s_undo": return SearchLocked || _searchUndo.Count == 0;
                case "s_clear": return SearchLocked || !AnyFilled(_search);
                case "s_pause": return _mode != ModeRunning && _mode != ModePaused;
                case "s_step": case "s_run": return !SearchFilled || _mode == ModeRunning;
                case "predict": return false;
            }
            return false;
        }

        static bool AnyFilled(string[] values)
        {
            foreach (var v in values) if (v != null) return true;
            return false;
        }

        void RefreshStatus()
        {
            if (_tab == 0)
            {
                if (_phase == RoadPhase.Pencil)
                {
                    int seg = _plan.Count > 0 ? Mathf.Min(_plan.Count, Mathf.FloorToInt(_ink) + 1) : 0;
                    _ui.SetOutput(_tab, _roadPaused ? "画路已暂停" : "程序正在执行",
                        "绘制路段 " + seg + " / " + _plan.Count,
                        "",
                        _roadPaused ? OutputVisual.Paused : OutputVisual.Running);
                    return;
                }
                if (_phase == RoadPhase.Walk)
                {
                    _ui.SetOutput(_tab, _roadPaused ? "通行已暂停" : "程序正在执行",
                        "角色正在验证通路。",
                        "",
                        _roadPaused ? OutputVisual.Paused : OutputVisual.Running);
                    return;
                }
                if (_roadResult.HasValue)
                {
                    _ui.SetOutput(_tab, RoadPuzzle.Title(_roadResult.Value), RoadPuzzle.Detail(_roadResult.Value), "",
                        _roadResult.Value == RoadPuzzle.Outcome.Success ? OutputVisual.Success : OutputVisual.Failure);
                    return;
                }
                _ui.SetOutput(_tab, FilledCount(_road) + " / 8 个空格已填入", _toast ?? "", MissingHint(_road, ExamData.RoadSlotKeys));
                return;
            }

            if (_mode == ModeDone)
            {
                _ui.SetOutput(_tab, _sim.Found ? "已找到出口" : "未找到出口",
                    _sim.Found ? "" : "待探索列表已空。",
                    _sim.Found ? "最短路 " + SearchPuzzle.Shortest + " 格" : "",
                    _sim.Found ? OutputVisual.Success : OutputVisual.Failure);
                return;
            }
            if (_mode == ModeRunning)
            {
                _ui.SetOutput(_tab, "搜索正在展开", "", "", OutputVisual.Running);
                return;
            }
            if (_mode == ModePaused)
            {
                _ui.SetOutput(_tab, "搜索已暂停", "", "", OutputVisual.Paused);
                return;
            }
            _ui.SetOutput(_tab, FilledCount(_search) + " / 3 个空格已填入", _toast ?? "", MissingHint(_search, ExamData.SearchSlotKeys));
        }

        static int FilledCount(string[] values)
        {
            int n = 0;
            foreach (var v in values) if (v != null) n++;
            return n;
        }

        // “还差 3 个动作”这类提示；已填满则提示可以运行
        static string MissingHint(string[] values, string[] keys)
        {
            int numbers = 0, conditions = 0, actions = 0, ends = 0, orders = 0;
            for (int i = 0; i < keys.Length && i < values.Length; i++)
            {
                if (values[i] != null) continue;
                switch (KindOf(keys[i]))
                {
                    case "number": numbers++; break;
                    case "condition": conditions++; break;
                    case "action": actions++; break;
                    case "end": ends++; break;
                    case "order": orders++; break;
                }
            }
            var parts = new List<string>();
            if (numbers > 0) parts.Add(numbers + " 个次数");
            if (conditions > 0) parts.Add(conditions + " 个判断");
            if (actions > 0) parts.Add(actions + " 个动作");
            if (ends > 0) parts.Add(ends + " 个位置");
            if (orders > 0) parts.Add(orders + " 个顺序");
            if (parts.Count == 0) return keys == ExamData.RoadSlotKeys ? "可以运行验证" : "可以运行搜索";
            if (parts.Count > 2)
                return "还差 " + parts[0] + "\n" + string.Join("、", parts.GetRange(1, parts.Count - 1));
            return "还差 " + string.Join("、", parts);
        }

        static string HintFor(string slotKey)
        {
            switch (KindOf(slotKey))
            {
                case "number": return "放入次数";
                case "condition": return "放入判断";
                case "action": return "放入动作";
                case "end": return "放入位置";
                case "order": return "放入顺序";
            }
            return "放入";
        }

        // ———————————————————————————— 第一题画面 ————————————————————————————

        void RefreshRoadVisual()
        {
            _plan = RoadPuzzle.Plan(_road);

            int used = 0;
            foreach (var s in _plan)
            {
                Vector2 a = _ui.WorldToScreen(s.X1, s.Y1), b = _ui.WorldToScreen(s.X2, s.Y2);
                int count = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 9f));
                for (int i = 0; i < count && used < _ui.RoadDashes.Length; i++)
                {
                    float t0 = i / (float)count, t1 = Mathf.Min(1f, (i + .55f) / count);
                    var line = _ui.RoadDashes[used++];
                    line.gameObject.SetActive(true);
                    ExamUI.SetLine(line, Mathf.Lerp(a.x, b.x, t0), Mathf.Lerp(a.y, b.y, t0),
                        Mathf.Lerp(a.x, b.x, t1), Mathf.Lerp(a.y, b.y, t1), 2.4f);
                }
            }
            for (int i = used; i < _dashUsed; i++) _ui.RoadDashes[i].gameObject.SetActive(false);
            _dashUsed = used;

            for (int i = 0; i < _dashUsed; i++) _ui.RoadDashes[i].gameObject.SetActive(_roadPreview);
            ApplyRoadInk();
            RefreshRoadCharacter();
            RefreshRoadClearance();
        }

        void ApplyRoadInk()
        {
            for (int i = 0; i < _plan.Count; i++)
            {
                float f = Mathf.Clamp01(_ink - i);
                var line = _ui.RoadInk[i];
                if (f <= .001f) { line.gameObject.SetActive(false); continue; }
                var s = _plan[i];
                Vector2 a = _ui.WorldToScreen(s.X1, s.Y1), b = _ui.WorldToScreen(s.X2, s.Y2);
                Vector2 p = Vector2.Lerp(a, b, f);
                line.gameObject.SetActive(true);
                ExamUI.SetLine(line, a.x, a.y, p.x, p.y, 5f);
            }
            for (int i = _plan.Count; i < _ui.RoadInk.Length; i++) _ui.RoadInk[i].gameObject.SetActive(false);
        }

        void RefreshRoadCharacter()
        {
            _ui.UpdateRoadActor(_walkX, _walkY, _phase == RoadPhase.Walk);

            bool showPencil = _phase != RoadPhase.Walk;
            _ui.RoadPencil.gameObject.SetActive(showPencil);
            if (!showPencil) return;
            Vector2 tip;
            if (_plan.Count == 0) tip = _ui.WorldToScreen(ExamData.StartX, ExamData.StartY);
            else
            {
                int i = Mathf.Clamp(Mathf.FloorToInt(_ink), 0, _plan.Count - 1);
                float f = Mathf.Clamp01(_ink - i);
                var s = _plan[i];
                tip = _ui.WorldToScreen(Mathf.Lerp(s.X1, s.X2, f), Mathf.Lerp(s.Y1, s.Y2, f));
            }
            _ui.RoadPencil.rectTransform.anchoredPosition = new Vector2(tip.x, -tip.y);
        }

        void RefreshRoadClearance()
        {
            bool show = _roadPreview && _phase != RoadPhase.Walk;
            if (_ui.RoadClearBox.gameObject.activeSelf != show) _ui.RoadClearBox.gameObject.SetActive(show);
            if (!show) return;

            float x, y;
            bool clear;
            if (_plan.Count > 0)
            {
                int i = Mathf.Clamp(Mathf.FloorToInt(_ink), 0, _plan.Count - 1);
                x = _plan[i].X1;
                y = _plan[i].Y1;
                clear = _plan[i].Clear;
            }
            else
            {
                x = ExamData.StartX;
                y = ExamData.StartY;
                clear = RoadPuzzle.PathClear(x, y, ExamData.UpDy);
            }

            Vector2 a = _ui.WorldToScreen(x - 7f, y);
            Vector2 b = _ui.WorldToScreen(x + 59f, y - 71f);
            Vector2 center = (a + b) * .5f;
            float angle = Mathf.Atan2(-(b.y - a.y), b.x - a.x) * Mathf.Rad2Deg;
            var rt = _ui.RoadClearBox.rectTransform;
            rt.anchoredPosition = new Vector2(center.x, -center.y);
            rt.sizeDelta = new Vector2(Vector2.Distance(a, b), 20f);
            rt.localRotation = Quaternion.Euler(0, 0, angle);
            _ui.RoadClearBox.color = clear ? ExamData.ClearTint : ExamData.BlockedTint;
        }

        // ———————————————————————————— 第二题画面 ————————————————————————————

        Vector2 CellCenter(string cell) => _ui.MazeCenter(cell);

        void RefreshSearchVisual()
        {
            var wait = new HashSet<string>();
            var done = new HashSet<string>();
            if (_sim != null)
            {
                foreach (var c in _sim.Queue) wait.Add(c);
                foreach (var c in _sim.Visited) done.Add(c);
            }
            else if (SearchFilled)
            {
                wait.Add(ExamData.StartCell);
            }

            for (int y = 0; y < ExamUI.MazeH; y++)
            {
                for (int x = 0; x < ExamUI.MazeW; x++)
                {
                    int i = y * ExamUI.MazeW + x;
                    string key = x + "," + y;
                    Color32 color;
                    if (!SearchPuzzle.IsOpen(x, y)) color = ExamData.MazeWall;
                    else if (done.Contains(key)) color = ExamData.MazeChecked;
                    else if (wait.Contains(key)) color = ExamData.MazeWaiting;
                    else color = ExamData.MazeOpen;
                    _ui.MazeCells[i].color = color;
                }
            }

            // 当前检查的位置
            bool hasCurrent = _sim != null && !string.IsNullOrEmpty(_sim.Current);
            if (_ui.MazeCurrent.gameObject.activeSelf != hasCurrent) _ui.MazeCurrent.gameObject.SetActive(hasCurrent);
            if (hasCurrent)
            {
                Vector2 c = CellCenter(_sim.Current);
                float size = ExamUI.MazeCellSize * .8f;
                var rt = _ui.MazeCurrent.rectTransform;
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(c.x - size * .5f, -(c.y - size * .5f));
            }

            // 路线：运行时优先用模拟结果，编辑时用预测
            IReadOnlyList<string> path = null;
            if (_sim != null && _sim.Path.Count > 0) path = _sim.Path;
            else if (_sim == null && _preview && _prediction != null && _prediction.Path.Count > 0) path = _prediction.Path;

            int lineCount = 0;
            if (path != null)
            {
                for (int i = 0; i + 1 < path.Count && lineCount < _ui.MazePathLines.Length; i++)
                {
                    Vector2 a = CellCenter(path[i]), b = CellCenter(path[i + 1]);
                    var line = _ui.MazePathLines[lineCount++];
                    line.gameObject.SetActive(true);
                    ExamUI.SetLine(line, a.x, a.y, b.x, b.y, 4f);
                }
            }
            for (int i = lineCount; i < _ui.MazePathLines.Length; i++)
                if (_ui.MazePathLines[i].gameObject.activeSelf) _ui.MazePathLines[i].gameObject.SetActive(false);

            RefreshQueueChips();
            RefreshSearchMetrics();
        }

        void RefreshQueueChips()
        {
            var queue = _sim != null ? _sim.Queue : null;
            List<string> shown = queue;
            if (shown == null) shown = SearchFilled ? new List<string> { ExamData.StartCell } : new List<string>();
            int takeIndex = _search[0] == "front" ? 0 : shown.Count - 1;

            for (int i = 0; i < _ui.QueueChips.Length; i++)
            {
                var chip = _ui.QueueChips[i];
                bool on = i < shown.Count;
                if (chip.gameObject.activeSelf != on) chip.gameObject.SetActive(on);
                if (!on) continue;
                int row = i / 12, col = i % 12;
                var rt = chip.rectTransform;
                rt.anchoredPosition = new Vector2(_ui.QueueOrigin.x + col * 50f, -(_ui.QueueOrigin.y + row * 28f));
                chip.color = i == takeIndex && shown.Count > 0
                    ? new Color32(232, 180, 99, 255)
                    : new Color32(240, 240, 232, 255);
                _ui.QueueChipLabels[i].text = shown[i];
            }
        }

        void RefreshSearchMetrics()
        {
            var result = _sim ?? (_preview ? _prediction : null);
            _ui.SearchMetrics.text = result != null
                ? (_sim != null ? "检查 " : "预计检查 ") + result.Visited.Count + " 处　｜　队列峰值 " +
                  result.Peak + "　｜　" + (result.Found ? "路线 " + (result.Path.Count - 1) + " 格" : "尚未连接出口")
                : "";
        }
    }
}

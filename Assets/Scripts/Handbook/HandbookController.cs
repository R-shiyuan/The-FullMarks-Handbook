using UnityEngine;
using UnityEngine.InputSystem;
using static University.Handbook.HandbookRecords;

namespace University.Handbook
{
    // CampusExplorer 先询问此控制器，避免同一帧的按键、拖放再传给场景。
    internal sealed class HandbookController
    {
        enum State { Closed, Menu, Opening, Reading, Peeking, Dragging, Settling, Closing }
        const float TurnSeconds = .42f, CoverSeconds = .51f;
        readonly HandbookRecords _data;
        readonly HandbookView _view;
        State _state;
        int _index, _target;
        float _previousScale, _time, _duration, _start, _finish;
        float _grabX, _grabY, _grabOffset;
        bool _paused, _moved, _edgePress, _closeAfterTurn;
        Vector2 _pointer;

        public HandbookController(bool samplePages)
        {
            _data = new HandbookRecords(samplePages);
            _view = new HandbookView(_data);
        }

        public bool Owned => _data.Owned;

        public void Receive()
        {
            _data.Receive();
            Open();
        }

        void Pause()
        {
            if (_paused) return;
            _paused = true;
            _previousScale = Time.timeScale;
            Time.timeScale = 0;
        }

        public void Reset()
        {
            if (_paused) Time.timeScale = _previousScale;
            _paused = false;
            _closeAfterTurn = false;
            _state = State.Closed;
            if (_view.Root) _view.Hide();
        }

        public void Dispose()
        {
            Reset();
            if (_view.Root) Object.Destroy(_view.Root.gameObject);
        }

        void Open()
        {
            Pause();
            _data.Unread = false;
            _state = State.Opening;
            _time = 0;
            _view.Begin(_index,_index,true);
            _view.Cover(0);
        }

        void Rest(int index)
        {
            _index = index;
            _state = State.Reading;
            _view.AtRest(index);
        }

        void Close()
        {
            if (_state == State.Settling || _state == State.Dragging || _state == State.Peeking)
            {
                _closeAfterTurn = true;
                if (_state != State.Settling) Settle(_view.Pose.Progress >= .5f);
                return;
            }
            if (_state != State.Opening) _time = CoverSeconds;
            _state = State.Closing;
            _view.Begin(_index,_index,true);
            _view.Cover(_time / CoverSeconds);
        }

        bool Hit(RectTransform r) => r.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(r,_pointer);

        int HitIndex(RectTransform[] controls)
        {
            for (int i=0;i<controls.Length;i++) if (Hit(controls[i])) return i;
            return -1;
        }

        void Prepare(int target)
        {
            if (_state == State.Peeking && _target == target) return;
            _target = target;
            _view.Begin(_index,target,false);
            _view.Bend(0);
        }

        void Settle(bool forward)
        {
            _start = _view.Pose.Progress;
            _finish = forward ? 1 : 0;
            _duration = TurnSeconds * Mathf.Sqrt(Mathf.Abs(_finish - _start));
            _time = 0;
            _state = State.Settling;
        }

        void Turn(int target)
        {
            if (target < 0 || target == _index) return;
            Prepare(target);
            Settle(true);
        }

        public bool Tick(bool transitioning, bool inDialogue)
        {
            if (transitioning)
            {
                if (_paused) Reset();
                _view.Root.gameObject.SetActive(false);
                return true;
            }
            if (!_view.Root.gameObject.activeSelf) _view.Root.gameObject.SetActive(true);
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            _pointer = mouse == null ? new Vector2(-10,-10) : mouse.position.ReadValue();
            bool down = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool b = keys != null && keys.bKey.wasPressedThisFrame && Owned;
            bool esc = keys != null && keys.escapeKey.wasPressedThisFrame;
            float dt = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            if (_state == State.Closed)
            {
                if (Time.timeScale <= 0) return true;
                if (b || (down && Hit(_view.Open))) Open();
                else if ((esc && !inDialogue) || (down && Hit(_view.Menu)))
                {
                    Pause();
                    _state = State.Menu;
                    _view.MenuOnly();
                }
                else return false;
                return true;
            }
            if (_state == State.Menu)
            {
                if (b || (down && Hit(_view.Read))) Open();
                else if (esc || (down && Hit(_view.Continue))) Reset();
                return true;
            }
            if (_state != State.Closing && (b || esc || (down && Hit(_view.Close))))
            {
                Close();
                return true;
            }
            switch (_state)
            {
                case State.Opening:
                    _time = Mathf.Min(CoverSeconds,_time + dt);
                    _view.Cover(_time / CoverSeconds);
                    if (_time >= CoverSeconds) Rest(_index);
                    break;
                case State.Closing:
                    _time = Mathf.Max(0,_time - dt);
                    _view.Cover(_time / CoverSeconds);
                    if (_time <= 0) Reset();
                    break;
                case State.Settling:
                    _time += dt;
                    float t = Mathf.Clamp01(_time / Mathf.Max(.001f,_duration));
                    _view.Bend(Mathf.SmoothStep(_start,_finish,t));
                    if (t >= 1)
                    {
                        Rest(_finish == 1 ? _target : _index);
                        if (_closeAfterTurn) Close();
                    }
                    break;
                default:
                    Read(mouse,keys,down,dt);
                    break;
            }
            return true;
        }

        void Read(Mouse mouse, Keyboard keys, bool down, float dt)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_view.Book,_pointer,null,out var p);
            if (_state == State.Dragging)
            {
                float distance = (_grabX - p.x) * _view.Pose.Direction;
                _moved |= Mathf.Abs(distance) > 9;
                if (_moved)
                {
                    float amount = _view.Pose.Follow(Mathf.Abs(_grabX) / PaperPose.Width, _grabY, p.x + _grabOffset);
                    _view.Bend(amount);
                }
                if (mouse == null || !mouse.leftButton.isPressed || !Application.isFocused)
                    Settle(Application.isFocused && (_moved ? _view.Pose.Progress >= .42f : _edgePress));
                return;
            }

            int step = 0;
            if (keys != null)
            {
                if (keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame) step = -1;
                if (keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame) step = 1;
            }
            if (down && Hit(_view.Previous)) step = -1;
            if (down && Hit(_view.Next)) step = 1;
            if (step != 0) { Turn(_data.Adjacent(_index,step)); return; }

            int choice = _index == 0 && _data.Goal < 0 ? HitIndex(_view.Right.Choices) : -1;
            _view.Right.Highlight(choice);
            if (down)
            {
                int year = HitIndex(_view.YearsIndex), tab = HitIndex(_view.Tabs);
                if (year >= 0) { Turn(_data.First(year)); return; }
                if (tab >= 0) { Turn(_data.First(_data[_index].Year,(Section)tab)); return; }
                if (choice >= 0)
                {
                    _data.WriteGoal(choice);
                    Rest(_index);
                    return;
                }
            }

            float xAbs = Mathf.Abs(p.x);
            int side = p.x > 0 ? 1 : -1;
            int next = _data.Adjacent(_index,side);
            bool onPage = choice < 0 && next >= 0 && xAbs > 55 &&
                          xAbs <= PaperPose.Width && Mathf.Abs(p.y) <= PaperPose.HalfHeight;
            bool edge = onPage && xAbs >= PaperPose.Width - 84;
            if (down && onPage)
            {
                Prepare(next);
                _grabX = p.x;
                _grabY = p.y;
                _view.Pose.Tilt = Mathf.Clamp(p.y / PaperPose.HalfHeight,-1,1);
                _grabOffset = _view.Pose.Project(xAbs / PaperPose.Width,p.y,false,out _,false).x - _grabX;
                _moved = false;
                _edgePress = edge;
                _state = State.Dragging;
            }
            else if (edge || _state == State.Peeking)
            {
                if (edge)
                {
                    Prepare(next);
                    _state = State.Peeking;
                    _view.Pose.Tilt = Mathf.Clamp(p.y / PaperPose.HalfHeight,-1,1);
                }
                float peek = Mathf.MoveTowards(_view.Pose.Progress,edge ? .066f : 0,dt * .57f);
                if (!Mathf.Approximately(peek,_view.Pose.Progress)) _view.Bend(peek);
                if (!edge && peek <= 0) Rest(_index);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using University.Handbook;

namespace University.Campus
{
    [DisallowMultipleComponent]
    public sealed class CampusExplorer : MonoBehaviour
    {
        public Camera View;
        public CampusPoint[] Points;
        [Header("横向行走")]
        public Vector2 Limits = new Vector2(-19, 20);
        [Min(.1f)] public float Speed = 4.25f;
        [Min(1)] public float Acceleration = 30;
        [Min(1)] public float Braking = 42;

        public bool IsReading { get; private set; }
        public CampusPoint FocusedPoint { get; private set; }
        public bool IsApproaching => FocusedPoint && !IsReading;
        public bool CanExplore => (!_flow || !_flow.IsTransitioning) && Time.timeScale > 0;

        GameFlow _flow;
        CampusHUD _hud;
        HandbookController _book;
        CampusWalkCycle _walk;
        CampusPoint _hover;
        float _speed;
        bool _guided;

        void Start()
        {
            _flow = FindAnyObjectByType<GameFlow>();
            _walk = GetComponentInChildren<CampusWalkCycle>();
            _hud = new CampusHUD(View, Points);
            _book = new HandbookController(_flow && _flow.IsCampusPreview);
        }

        void Update()
        {
            if (_book.Tick(_flow && _flow.IsTransitioning, IsReading)) return;
            if (!CanExplore) return;

            var keys = Keyboard.current;
            bool left = keys != null && (keys.aKey.isPressed || keys.leftArrowKey.isPressed);
            bool right = keys != null && (keys.dKey.isPressed || keys.rightArrowKey.isPressed);
            bool use = keys != null && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame);
            bool cancel = keys != null && keys.escapeKey.wasPressedThisFrame;
            var mouse = Mouse.current;
            bool pointer = mouse != null && View.pixelRect.Contains(mouse.position.ReadValue()) &&
                (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject());
            bool click = pointer && mouse.leftButton.wasPressedThisFrame;
            _hover = pointer ? Pick(mouse.position.ReadValue()) : null;
            cancel |= pointer && mouse.rightButton.wasPressedThisFrame;

            if (IsReading)
            {
                if (click || use || cancel) Close();
                return; // 消耗这次输入，不让关闭对话的点击再次选中建筑。
            }

            if (left || right || cancel)
                FocusedPoint = null;
            else if (click)
                FocusedPoint = _hover;
            else if (use)
            {
                var near = Nearest();
                if (near) { Read(near); return; }
            }

            int direction = (right ? 1 : 0) - (left ? 1 : 0);
            if (direction != 0 || FocusedPoint) _guided = true;
            if (FocusedPoint && !FocusedPoint.isActiveAndEnabled) FocusedPoint = null;
            Walk(direction);
        }

        void Walk(int direction)
        {
            float x = transform.position.x;
            float desired = direction * Speed;
            float destination = x;
            if (FocusedPoint)
            {
                destination = Mathf.Clamp(FocusedPoint.StopX, Limits.x, Limits.y);
                float remaining = destination - x;
                float stopSpeed = Mathf.Sqrt(2 * Braking * Mathf.Abs(remaining));
                desired = Mathf.Sign(remaining) * Mathf.Min(Speed, stopSpeed);
            }

            float dt = Time.deltaTime;
            float rate = Mathf.Abs(desired) < Mathf.Abs(_speed) || desired * _speed < 0 ? Braking : Acceleration;
            _speed = Mathf.MoveTowards(_speed, desired, rate * dt);
            float next = Mathf.Clamp(x + _speed * dt, Limits.x, Limits.y);
            bool arrived = FocusedPoint && ((destination - x) * (destination - next) <= 0 ||
                                            Mathf.Abs(destination - next) < .015f);
            if (arrived) next = destination;
            if (next <= Limits.x || next >= Limits.y) _speed = 0;
            transform.position += Vector3.right * (next - x);
            if (_walk) _walk.Step(next - x, _speed / Speed);
            if (arrived) Read(FocusedPoint);
        }

        void Read(CampusPoint point)
        {
            _guided = true;
            _speed = 0;
            if (_walk) _walk.Rest(point.transform.position.x - transform.position.x);
            if (point.GivesHandbook && !_book.Owned)
            {
                FocusedPoint = null;
                _book.Receive();
                return;
            }
            FocusedPoint = point;
            IsReading = true;
            _hud.ShowText(point);
        }

        void Close()
        {
            FocusedPoint = null;
            IsReading = false;
            _hud.HideText();
        }

        CampusPoint Pick(Vector2 screen)
        {
            var world = View.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -View.transform.position.z));
            foreach (var p in Points)
                if (p && p.isActiveAndEnabled && (_hud.HitsMarker(p, screen) || p.Contains(world))) return p;
            return null;
        }

        CampusPoint Nearest()
        {
            CampusPoint best = null;
            float distance = float.PositiveInfinity;
            foreach (var p in Points)
            {
                if (!p || !p.isActiveAndEnabled || !p.InReach(transform.position.x)) continue;
                float gap = Mathf.Abs(transform.position.x - p.StopX);
                if (gap < distance) { best = p; distance = gap; }
            }
            return best;
        }

        // 由相机先完成跟随，再将标记投影到本帧的画面上。
        void LateUpdate()
        {
            _hud.Draw(CanExplore, !_guided, IsReading, FocusedPoint, _hover, Nearest());
        }

        void OnDisable()
        {
            _hud?.SetVisible(false);
            _book?.Reset();
        }
        void OnDestroy()
        {
            _book?.Dispose();
            _hud?.Dispose();
        }
    }
}

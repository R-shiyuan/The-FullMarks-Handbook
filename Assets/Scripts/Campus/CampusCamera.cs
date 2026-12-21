using UnityEngine;

namespace University.Campus
{
    // 相机只在横向跟随。转向的提前量随实际走过的距离改变，停下时不自动回中。
    [DefaultExecutionOrder(-50), DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class CampusCamera : MonoBehaviour
    {
        public Transform Player;
        public SpriteRenderer Walkway;
        [Header("水平跟随")]
        [Range(0, .45f)] public float LookAhead = .23f;
        [Range(0, .25f)] public float DeadZone = .045f;
        [Range(.03f, .6f)] public float SmoothTime = .19f;
        [Header("视差层（0 跟随地面，1 固定在画面中）")]
        public Transform Skyline, Buildings, Foreground;
        [Range(0, 1)] public float SkylineFactor = .69f;
        [Range(0, 1)] public float BuildingsFactor = .33f;
        [Range(-.6f, 0)] public float ForegroundFactor = -.24f;
        public SpriteRenderer[] Trunks;

        Camera _camera;
        CampusExplorer _explorer;
        float _startX, _lastPlayerX, _lead, _goal, _velocity;
        float _skyX, _buildingX, _frontX;
        float[] _opacity;

        void Awake()
        {
            _camera = GetComponent<Camera>();
            _explorer = Player.GetComponent<CampusExplorer>();
            _startX = transform.position.x;
            _lastPlayerX = Player.position.x;
            _lead = _startX - _lastPlayerX;
            _goal = _startX;
            _skyX = Skyline.position.x;
            _buildingX = Buildings.position.x;
            _frontX = Foreground.position.x;
            _opacity = new float[Trunks.Length];
            for (int i = 0; i < Trunks.Length; i++) _opacity[i] = Trunks[i].color.a;
            Follow(0);
        }

        void LateUpdate()
        {
            if (Time.deltaTime > 0) Follow(Time.deltaTime);
        }

        void Follow(float dt)
        {
            var road = Walkway.bounds;
            float half = Mathf.Min(_camera.orthographicSize * _camera.aspect, road.extents.x);
            float left = road.min.x + half, right = road.max.x - half;
            float px = Player.position.x;
            float dx = px - _lastPlayerX;
            _lastPlayerX = px;
            // 保持校门口的初始构图，窄屏上仍让主角留在可视区域。
            _lead = Mathf.Clamp(_lead, -half * .41f, half * .41f);
            if (dx != 0)
                _lead = Mathf.MoveTowards(_lead, Mathf.Sign(dx) * half * LookAhead, Mathf.Abs(dx) * .82f);

            float target = px + _lead;
            float slack = half * DeadZone;
            _goal = Mathf.Clamp(Mathf.Clamp(_goal, target - slack, target + slack), left, right);
            float x = dt > 0 ? Mathf.SmoothDamp(transform.position.x, _goal, ref _velocity,
                SmoothTime, Mathf.Infinity, dt) : _goal;
            x = Mathf.Clamp(x, left, right);
            SetX(transform, x);
            // 始终按初始位置计算，反复往返不会累计漂移。
            float travel = x - _startX;
            SetX(Skyline, _skyX + travel * SkylineFactor);
            SetX(Buildings, _buildingX + travel * BuildingsFactor);
            SetX(Foreground, _frontX + travel * ForegroundFactor);
            for (int i = 0; i < Trunks.Length; i++)
            {
                var trunk = Trunks[i];
                float distance = Mathf.Abs(px - trunk.transform.position.x);
                float clear = Mathf.InverseLerp(trunk.bounds.extents.x + .32f, 1.65f, distance);
                float visibility = Mathf.SmoothStep(.12f, 1, clear);
                // 从咨询亭看向志愿者或楼门时，前景也要让出目标的轮廓。
                if (_explorer)
                    foreach (var point in _explorer.Points)
                    {
                        if (!point || !point.isActiveAndEnabled) continue;
                        float gap = Mathf.Abs(point.transform.position.x - trunk.transform.position.x);
                        visibility = Mathf.Min(visibility, Mathf.SmoothStep(.18f, 1, Mathf.InverseLerp(.35f, 1.1f, gap)));
                    }
                Color color = trunk.color;
                color.a = _opacity[i] * visibility;
                trunk.color = color;
            }
        }

        static void SetX(Transform layer, float x)
        {
            Vector3 p = layer.position;
            p.x = x;
            layer.position = p;
        }
    }
}

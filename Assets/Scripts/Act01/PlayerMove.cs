using UnityEngine;
using UnityEngine.InputSystem;

namespace University.Act01
{
    /// <summary>
    /// 以第一人称镜头的朝向沿台面行走，沿讲台边缘滑动。
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerMove : MonoBehaviour
    {
        [Header("控制权（由 Act01Director 切换）")]
        public bool MoveEnabled;

        [Header("参数")]
        public float Speed = 2.4f;
        [Tooltip("可移动区域（x/z 范围，舞台台面内）")]
        public Vector2 AreaMin = new Vector2(-4.8f, -0.45f);
        public Vector2 AreaMax = new Vector2(4.8f, 1.95f);

        [Header("讲台占位（防止穿模）")]
        public Vector3 PodiumCenter = new Vector3(0f, 0f, 1.26f);
        public Vector2 PodiumHalf = new Vector2(0.62f, 0.42f);

        Transform _view;

        void Awake()
        {
            var view = GetComponentInChildren<Camera>(true);
            _view = view != null ? view.transform : transform;
        }

        void Update()
        {
            if (!MoveEnabled || Cursor.lockState != CursorLockMode.Locked) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            float fwd = 0f, side = 0f;
            if (kb.wKey.isPressed) fwd += 1f;
            if (kb.sKey.isPressed) fwd -= 1f;
            if (kb.dKey.isPressed) side += 1f;
            if (kb.aKey.isPressed) side -= 1f;
            if (fwd == 0f && side == 0f) return;

            Vector3 f = _view.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) return;
            f.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, f);

            Vector3 dir = f * fwd + r * side;
            if (dir.sqrMagnitude < 1e-4f) return;
            dir.Normalize();

            Vector3 from = transform.position;
            Vector3 p = from + dir * (Speed * Time.deltaTime);
            p.x = Mathf.Clamp(p.x, AreaMin.x, AreaMax.x);
            p.z = Mathf.Clamp(p.z, AreaMin.y, AreaMax.y);

            // 分轴截住跨过讲台边缘的步子，避免低帧率时从另一侧被推出。
            if (Mathf.Abs(from.z - PodiumCenter.z) < PodiumHalf.y)
                p.x = ClipAtPodium(from.x, p.x, PodiumCenter.x, PodiumHalf.x);
            if (Mathf.Abs(p.x - PodiumCenter.x) < PodiumHalf.x)
                p.z = ClipAtPodium(from.z, p.z, PodiumCenter.z, PodiumHalf.y);
            transform.position = p;
        }

        static float ClipAtPodium(float from, float to, float center, float half)
        {
            if (from <= center - half) return Mathf.Min(to, center - half);
            if (from >= center + half) return Mathf.Max(to, center + half);
            return to;
        }
    }
}

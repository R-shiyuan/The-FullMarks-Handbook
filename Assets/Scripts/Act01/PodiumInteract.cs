using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace University.Act01
{
    /// <summary>讲台后方的脚印、灯光和交互提示只在走向讲台时存在。</summary>
    [DisallowMultipleComponent]
    public sealed class PodiumInteract : MonoBehaviour
    {
        [Min(0.1f)] public float TriggerRadius = 0.95f;

        PlayerMove _player;
        Act01FlowUI _ui;
        Light _spot;
        float _initialIntensity;
        SpriteRenderer _marker;
        Sprite _sprite;
        Texture2D _texture;
        bool _confirmed;

        public static Vector3 StandingPoint(Vector3 podiumCenter) =>
            new Vector3(podiumCenter.x, 0.6f, podiumCenter.z - 0.78f);

        public IEnumerator WaitForInteraction(PlayerMove player, Act01FlowUI ui, Light spot)
        {
            _player = player;
            _ui = ui;
            _spot = spot;
            _initialIntensity = spot != null ? spot.intensity : 0f;
            _confirmed = false;

            try
            {
                CreateMarker(StandingPoint(player.PodiumCenter));
                player.MoveEnabled = true;
                bool wasInRange = false;
                float elapsed = 0f;
                while (_player != null && !_confirmed)
                {
                    elapsed += Time.deltaTime;
                    float pulse = Mathf.Sin(elapsed * 3f);
                    if (_spot != null) _spot.intensity = _initialIntensity * (1.1f + 0.1f * pulse);
                    _marker.color = new Color(1f, 1f, 1f, 0.8f + 0.18f * pulse);

                    bool inRange = InRange() && Cursor.lockState == CursorLockMode.Locked;
                    if (wasInRange != inRange)
                    {
                        if (inRange) ui.ShowPrompt(Act01Lines.PromptE);
                        else ui.HidePrompt();
                        wasInRange = inRange;
                    }

                    if (inRange && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                        Confirm();
                    if (!_confirmed) yield return null;
                }
            }
            finally
            {
                ClearInteraction();
            }
        }

        public void Confirm()
        {
            if (InRange()) _confirmed = true;
        }

        bool InRange()
        {
            if (_player == null) return false;
            Vector3 offset = _player.transform.position - StandingPoint(_player.PodiumCenter);
            return offset.x * offset.x + offset.z * offset.z <= TriggerRadius * TriggerRadius;
        }

        void OnDisable() => ClearInteraction();

        void ClearInteraction()
        {
            if (_player != null) _player.MoveEnabled = false;
            if (_ui != null) _ui.HidePrompt();
            if (_spot != null) _spot.intensity = _initialIntensity;
            if (_marker != null) Destroy(_marker.gameObject);
            if (_sprite != null) Destroy(_sprite);
            if (_texture != null) Destroy(_texture);
            _player = null;
            _ui = null;
            _spot = null;
            _marker = null;
            _sprite = null;
            _texture = null;
        }

        void CreateMarker(Vector3 position)
        {
            const int size = 128;
            const float diameter = 0.86f;
            var pixels = new Color32[size * size];
            Color32 ring = new Color32(255, 204, 94, 255);
            Color32 foot = new Color32(255, 236, 173, 255);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) - Vector2.one * (size * 0.5f);
                if (Mathf.Abs(p.magnitude - 56f) < 2f) pixels[y * size + x] = ring;
                // 两枚鞋印，脚尖朝向观众席。
                p.x = Mathf.Abs(p.x) - 15f;
                if (p.x * p.x / 64f + (p.y - 6f) * (p.y - 6f) / 196f < 1f ||
                    (p + Vector2.up * 17f).sqrMagnitude < 42f)
                    pixels[y * size + x] = foot;
            }

            _texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            _texture.SetPixels32(pixels);
            _texture.Apply();
            _sprite = Sprite.Create(_texture, new Rect(0, 0, size, size), Vector2.one * 0.5f,
                                    size / diameter, 0, SpriteMeshType.FullRect);
            _marker = new GameObject("PodiumFootprints").AddComponent<SpriteRenderer>();
            _marker.transform.SetParent(transform, false);
            _marker.sprite = _sprite;
            _marker.transform.SetPositionAndRotation(position + Vector3.up * 0.015f,
                                                     Quaternion.Euler(90f, 0f, 0f));
        }
    }
}

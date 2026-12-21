using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace University.Act01
{
    // 眼高在 Pitch 上，镜头位于旋转中心。交还视角时从当前朝向继续。
    [DisallowMultipleComponent]
    public sealed class FirstPersonLook : MonoBehaviour
    {
        [SerializeField] Transform yawPivot;
        [SerializeField] Transform pitchPivot;
        [SerializeField] float sensitivity = .12f;
        [SerializeField] bool invertY;
        [SerializeField] float pitchMin = -50f;
        [SerializeField] float pitchMax = 40f;
        float _yaw, _pitch;
        bool _manual;

        public void SetManual(bool manual)
        {
            _manual = manual;
            if (manual)
            {
                _yaw = yawPivot.localEulerAngles.y;
                _pitch = Mathf.DeltaAngle(0, pitchPivot.localEulerAngles.x);
            }
            SetCursor(manual);
        }

        static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void OnDisable() => SetCursor(false);

        void Update()
        {
            if (!_manual || Mouse.current == null) return;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetCursor(Cursor.lockState != CursorLockMode.Locked);
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame) SetCursor(true);
                return;
            }
            Vector2 delta = Mouse.current.delta.ReadValue() * sensitivity;
            _yaw = Mathf.Repeat(_yaw + delta.x, 360f);
            _pitch = Mathf.Clamp(_pitch + (invertY ? delta.y : -delta.y), pitchMin, pitchMax);
            yawPivot.localRotation = Quaternion.Euler(0, _yaw, 0);
            pitchPivot.localRotation = Quaternion.Euler(_pitch, 0, 0);
        }

        public IEnumerator Frame(Vector3 feet, float yaw, float pitch, float duration)
        {
            Vector3 from = transform.position;
            Quaternion fromYaw = yawPivot.localRotation, fromPitch = pitchPivot.localRotation;
            Quaternion toYaw = Quaternion.Euler(0, yaw, 0), toPitch = Quaternion.Euler(pitch, 0, 0);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / duration);
                transform.position = Vector3.Lerp(from, feet, k);
                yawPivot.localRotation = Quaternion.Slerp(fromYaw, toYaw, k);
                pitchPivot.localRotation = Quaternion.Slerp(fromPitch, toPitch, k);
                yield return null;
            }
            transform.position = feet;
            yawPivot.localRotation = toYaw;
            pitchPivot.localRotation = toPitch;
        }
    }
}

using UnityEngine;

namespace University.Campus
{
    // 白模步相由实际位移驱动，换成角色动画后可单独替换这个组件。
    public sealed class CampusWalkCycle : MonoBehaviour
    {
        public Transform Torso, LeftHip, RightHip, Arm;
        [Min(.1f)] public float Stride = 1.95f;

        float _phase, _weight;
        Vector3 _rest;

        void Awake() => _rest = Torso.localPosition;

        public void Step(float distance, float speed)
        {
            if (Mathf.Abs(distance) > .0001f)
            {
                transform.localScale = new Vector3(Mathf.Sign(distance), 1, 1);
                _phase += Mathf.Abs(distance) * Mathf.PI * 2 / Stride;
            }
            _weight = Mathf.MoveTowards(_weight, Mathf.Abs(speed), 10 * Time.deltaTime);
            Pose();
        }

        public void Rest(float face)
        {
            if (Mathf.Abs(face) > .2f) transform.localScale = new Vector3(Mathf.Sign(face), 1, 1);
            _weight = 0;
            Pose();
        }

        void Pose()
        {
            float swing = Mathf.Sin(_phase) * _weight;
            LeftHip.localRotation = Quaternion.Euler(0, 0, 31 * swing);
            RightHip.localRotation = Quaternion.Euler(0, 0, -31 * swing);
            Arm.localRotation = Quaternion.Euler(0, 0, -26 * swing);
            Torso.localPosition = _rest + Vector3.up * (.05f * Mathf.Abs(swing));
            Torso.localRotation = Quaternion.Euler(0, 0, -3.5f * _weight);
        }
    }
}

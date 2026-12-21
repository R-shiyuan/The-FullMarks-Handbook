using UnityEngine;

namespace University.Campus
{
    // 将点击范围、提示位置和路面上的停步点分开，方便替换白模或调整 NPC 站位。
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
    public sealed class CampusPoint : MonoBehaviour
    {
        public string Title;
        public bool GivesHandbook;
        [TextArea(1, 3)] public string Description;
        public Vector2 MarkerOffset;
        public float StopOffset;
        [Min(.1f)] public float Reach = 1.15f;

        BoxCollider2D _area;
        public float StopX => transform.position.x + StopOffset;
        public Vector3 Marker => transform.position + (Vector3)MarkerOffset;
        public bool InReach(float x) => Mathf.Abs(x - StopX) <= Reach;

        void Awake() => _area = GetComponent<BoxCollider2D>();

        public bool Contains(Vector2 world) => isActiveAndEnabled && _area.OverlapPoint(world);

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1, .68f, .22f);
            Gizmos.DrawWireSphere(Marker, .14f);
            var feet = new Vector3(StopX, -3.36f, 0);
            Gizmos.DrawLine(feet + Vector3.left * Reach, feet + Vector3.right * Reach);
            Gizmos.DrawWireSphere(feet, .1f);
        }
    }
}

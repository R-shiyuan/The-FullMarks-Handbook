using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace University.Handbook
{
    // 同一张纸的纸面、插图和字形共用一条曲线。书脊是固定点，纸宽是弧长。
    internal sealed class PaperPose
    {
        public const float Width = 520f, HalfHeight = 310f;
        public float Progress, Tilt;
        public int Direction;
        public bool HardCover;

        // 沿纸宽积分切线角。内侧先转，外侧滞后；从书页上下不同位置抓取时弧线略有偏转。
        public Vector2 Project(float u, float y, bool reverse, out float brightness, bool clip = true)
        {
            float row = y / HalfHeight;
            float t = Progress;
            float lift = Mathf.Sin(Mathf.PI * t);
            t += Tilt * row * lift * .044f;
            float angle = Mathf.PI * t;
            float bend = (HardCover ? .16f : 2.36f) * Mathf.Sin(angle);
            float start = angle + bend * .5f;
            // 在切线与视线平行处裁开两面，翻到背面的文字不会镜像透过来。
            float split = bend > .0001f ? Mathf.Clamp01((start - Mathf.PI * .5f) / bend)
                                        : (t < .5f ? 0f : 1f);
            if (clip) u = reverse ? Mathf.Min(u, split) : Mathf.Max(u, split);
            float h = .5f * bend * u;
            float radius = Width * u * (h < .0001f ? 1 : Mathf.Sin(h) / h);
            float x = radius * Mathf.Cos(start - h);
            float depth = radius * Mathf.Sin(start - h);
            float tilt = Mathf.Sin(start - 2 * h);
            brightness = 1f - Mathf.Abs(tilt) * (reverse ? .23f : .14f)
                            + .035f * lift * Mathf.Cos(5 * u);
            // 轻微俯视，离开桌面的纸张在屏幕上向上弯，同时向上下边缘展开。
            return new Vector2(Direction * x, y + depth * (.19f + .095f * row));
        }

        // 直接用比例映射会使纸边在中段突然跑到鼠标前面。反求抓取点落到指针处时的翻转量。
        public float Follow(float u, float y, float cursorX)
        {
            float lo = 0, hi = 1;
            for (int i = 0; i < 10; i++)
            {
                Progress = (lo + hi) * .5f;
                float projected = Project(u,y,false,out _,false).x;
                if ((projected - cursorX) * Direction > 0) lo = Progress;
                else hi = Progress;
            }
            return (lo + hi) * .5f;
        }
    }

    // 仅用于直接挂在半页下的 Image、RawImage 与 Text。保持原始字体图集和 UV。
    [RequireComponent(typeof(Graphic))]
    internal sealed class PaperBend : BaseMeshEffect
    {
        readonly List<UIVertex> _source = new();
        PaperPose _pose;
        Vector2 _offset;
        bool _reverse, _paper;

        public void Configure(PaperPose pose, bool paper)
        {
            var rt = graphic.rectTransform;
            Vector2 half = ((RectTransform)rt.parent).anchoredPosition;
            _offset = half + rt.anchoredPosition;
            _pose = pose;
            _reverse = pose != null && half.x * pose.Direction < 0;
            _paper = paper;
            graphic.SetVerticesDirty();
        }

        public void Refresh() => graphic.SetVerticesDirty();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || (_pose == null && !_paper)) return;
            _source.Clear();
            UIVertex v = default;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                _source.Add(v);
            }
            vh.Clear();
            for (int i = 0; i + 3 < _source.Count; i += 4)
            {
                // UGUI 的简单矩形和字形都由四顶点组成，起点和环绕顺序可能不同。
                var a = _source[i];
                var b = _source[i+1];
                var d = _source[i+3];
                if (Mathf.Abs(b.position.x - a.position.x) < .01f) (b, d) = (d, b);
                Vector3 across = b.position - a.position, down = d.position - a.position;
                if (Mathf.Abs(across.x) < .001f || Mathf.Abs(down.y) < .001f) continue;
                Vector4 du = b.uv0 - a.uv0, dv = d.uv0 - a.uv0;
                int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(across.x) / (_paper ? 7f : 12f)));
                int rows = _pose == null ? 1 : Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(down.y) / 23f));
                int first = vh.currentVertCount;
                for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= cols; c++)
                {
                    float s = (float)c / cols, f = (float)r / rows;
                    Vector2 flat = (Vector2)(a.position + across * s + down * f) + _offset;
                    float u = Mathf.Clamp01(Mathf.Abs(flat.x) / PaperPose.Width);
                    float value = 1;
                    var point = _pose != null ? _pose.Project(u, flat.y, _reverse, out value) : flat;
                    if (_paper)
                        value *= 1 - .16f * Mathf.Exp(-u * 32) - .032f * Mathf.Exp(-u * 6);
                    v = a;
                    v.position = point - _offset;
                    v.uv0 = a.uv0 + du * s + dv * f;
                    v.color = (Color)a.color * new Color(value, value, value, 1);
                    vh.AddVert(v);
                    if (r == 0 || c == 0) continue;
                    int k = first + r * (cols+1) + c;
                    vh.AddTriangle(k-cols-2,k-1,k);
                    vh.AddTriangle(k-cols-2,k,k-cols-1);
                }
            }
        }
    }
}

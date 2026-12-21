using UnityEngine;
using UnityEngine.UI;

namespace University.Handbook
{
    // 纸离开桌面后，投影变宽、变软。边界跟随抓取角度，始终裁在摊开的书上。
    internal sealed class PageShadow : Graphic
    {
        public PaperPose Pose { get; set; }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Pose == null) return;
            float rise = Mathf.Sin(Mathf.PI * Pose.Progress);
            const int columns = 40, rows = 10;
            for (int j = 0; j <= rows; j++)
            {
                float y = Mathf.Lerp(-PaperPose.HalfHeight, PaperPose.HalfHeight, (float)j / rows);
                float edge = Pose.Project(1, y, false, out _).x;
                float left = Mathf.Min(0, edge), right = Mathf.Max(0, edge);
                float spread = 25 + rise * 108;
                for (int i = 0; i <= columns; i++)
                {
                    float x = Mathf.Lerp(left-spread, right+spread, (float)i / columns);
                    float dist = Mathf.Max(0, Mathf.Max(left-x, x-right));
                    float shade = .28f * rise * Mathf.SmoothStep(1, 0, dist / spread);
                    var point = new Vector2(Mathf.Clamp(x, -PaperPose.Width, PaperPose.Width), y);
                    vh.AddVert(point, new Color(.11f,.13f,.15f,shade), Vector2.zero);
                    if (i == 0 || j == 0) continue;
                    int k = vh.currentVertCount-1;
                    vh.AddTriangle(k-columns-2,k-1,k);
                    vh.AddTriangle(k-columns-2,k,k-columns-1);
                }
            }
        }
    }
}

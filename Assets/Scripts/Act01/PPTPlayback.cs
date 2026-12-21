using UnityEngine;
using UnityEngine.UI;

namespace University.Act01
{
    // 一块世界空间画布直接贴在礼堂投影面上。无需独立相机、RT 或临时 Layer。
    [DisallowMultipleComponent]
    public sealed class PPTPlayback : MonoBehaviour
    {
        Image _paper;
        Text _year, _title, _detail;

        public void Prepare(Renderer screen)
        {
            // 礼堂白板的局部 X/Z 是宽高，-Y 指向观众。随白板移动，避免用世界包围盒定位。
            var bounds = screen.localBounds;
            var panel = StageUI.Rect(screen.transform, "Projection", 1280, 720);
            panel.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            const float surfaceGap = .0005f; // 仅留 0.5 mm，避免和白板正面深度冲突。
            panel.SetLocalPositionAndRotation(
                new Vector3(bounds.center.x, bounds.min.y - surfaceGap, bounds.center.z),
                Quaternion.LookRotation(Vector3.up, Vector3.forward));
            panel.localScale = new Vector3(bounds.size.x / 1280f, bounds.size.z / 720f, 1);
            _paper = StageUI.Paint(panel, Color.black);
            _year = StageUI.Label(StageUI.Rect(panel, "Year", 400, 78, -360, 250), "", 46, StageUI.Gold, true);
            _year.alignment = TextAnchor.MiddleLeft;
            StageUI.Paint(StageUI.Rect(panel, "Rule", 1120, 3, 0, 187), StageUI.Gold);
            _title = StageUI.Label(StageUI.Rect(panel, "Title", 1160, 155, 0, 50), "", 90, Color.white, true);
            _detail = StageUI.Label(StageUI.Rect(panel, "Detail", 1120, 100, 0, -92), "", 48, StageUI.Gold);
            panel.gameObject.SetActive(false);
        }

        public void ShowSlide(int index)
        {
            var slide = Act01Lines.Slides[index];
            _paper.color = slide.Background;
            _year.text = slide.Year;
            _title.text = slide.Title;
            _detail.text = slide.Detail;
            _paper.gameObject.SetActive(true);
        }
    }
}

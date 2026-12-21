using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace University.Act01
{
    /// <summary>礼堂镜头和录像演出。由 Director 顺序调用，不自行监听输入或启动剧情。</summary>
    [DisallowMultipleComponent]
    public sealed class Act01VisionSequence : MonoBehaviour
    {
        public Light[] StageLights = Array.Empty<Light>();
        public Volume PostVolume;
        public Renderer ScreenRenderer;
        public Renderer Lectern;
        [UnityEngine.Serialization.FormerlySerializedAs("CurtainToHide")]
        public Renderer StageCurtain;
        [Min(.25f)] public float CurtainDuration = 3.4f;
        public Camera MainCam;
        public FirstPersonLook FpsLook;
        [Range(.45f, .85f)] public float WindowWidthRatio = .62f;
        public Light PodiumLight { get; private set; }

        RenderTexture _pauseFrame, _endFrame;
        float[] _intensities;
        float _volumeWeight;
        bool _postEnabled;

        public void Prepare(bool startClosed)
        {
            _intensities = new float[StageLights.Length];
            for (int i = 0; i < StageLights.Length; i++)
            {
                var light = StageLights[i];
                if (!light) continue;
                _intensities[i] = light.intensity;
                if (light.name == "Spot_Podium") PodiumLight = light;
                light.useViewFrustumForShadowCasterCull = false;
            }
            ScreenRenderer.shadowCastingMode = ShadowCastingMode.Off;
            if (StageCurtain)
            {
                StageCurtain.shadowCastingMode = ShadowCastingMode.Off;
                if (StageCurtain.sharedMaterial && StageCurtain.sharedMaterial.HasProperty(OpeningId))
                {
                    _curtainBlock = new MaterialPropertyBlock();
                    StageCurtain.GetPropertyBlock(_curtainBlock);
                    SetOpening(startClosed ? 0 : 1, true);
                }
            }
            if (PostVolume) _volumeWeight = PostVolume.weight;
            _postEnabled = MainCam.GetUniversalAdditionalCameraData().renderPostProcessing;
        }

        static readonly int OpeningId = Shader.PropertyToID("_Opening");
        static readonly int OpenedAtId = Shader.PropertyToID("_OpenedAt");
        MaterialPropertyBlock _curtainBlock;

        void SetOpening(float progress, bool skipSettle = false)
        {
            if (!StageCurtain || _curtainBlock == null) return;
            _curtainBlock.SetFloat(OpeningId, progress);
            if (progress >= 1)
                _curtainBlock.SetFloat(OpenedAtId, skipSettle ? -2 : Time.timeSinceLevelLoad);
            StageCurtain.SetPropertyBlock(_curtainBlock);
        }

        public IEnumerator OpenCurtain()
        {
            if (_curtainBlock == null) yield break;
            // 拉轨结束后，烘焙的余摆和微风继续播放，主持人可同时开口。
            yield return new WaitForSeconds(.35f);
            for (float t = 0; t < CurtainDuration; t += Time.deltaTime)
            {
                SetOpening(t / CurtainDuration);
                yield return null;
            }
            SetOpening(1);
        }

        public RectTransform ShowScript()
        {
            // 在话筒与讲台近侧边缘之间摆一块小提词屏。使用网格包围盒，避免把 FBX 原点当桌面。
            Bounds desk = Lectern.bounds;
            var panel = StageUI.Rect(transform, "Teleprompter", 1060, 196);
            panel.gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            panel.localScale = Vector3.one * (desk.size.x * .81f / 1060);
            panel.SetPositionAndRotation(new Vector3(desk.center.x, desk.max.y + .052f, desk.min.z + .125f),
                Quaternion.Euler(64, 0, 0));
            StageUI.Paint(panel, new Color32(15, 23, 35, 255));
            StageUI.Paint(StageUI.Rect(panel, "Rule", 960, 3, 0, 63), StageUI.Gold);
            StageUI.Label(StageUI.Rect(panel, "Last sentence", 980, 132, 0, -9),
                Act01Lines.Script, 49, Color.white, true);
            return panel;
        }

        // 仅保存两个真实机位的画面，不持续录屏、改场景层或创建另一套相机。
        RenderTexture Capture()
        {
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            RenderPipeline.SubmitRenderRequest(MainCam, new UniversalRenderPipeline.SingleCameraRequest { destination = rt });
            return rt;
        }

        public void RememberFrame() => _pauseFrame = Capture();

        public IEnumerator Playback(Act01FlowUI ui, Action<string> sound)
        {
            var data = MainCam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            yield return Animate(1.9f, k =>
            {
                for (int i = 0; i < StageLights.Length; i++)
                {
                    var light = StageLights[i];
                    if (light) light.intensity = _intensities[i] * Mathf.Lerp(1, light == PodiumLight ? .55f : .25f, k);
                }
                if (PostVolume) PostVolume.weight = Mathf.Lerp(_volumeWeight, .86f, k);
            });
            _endFrame = Capture();
            var backdrop = StageUI.Rect(ui.Root, "Recording");
            StageUI.Paint(backdrop, new Color32(4, 7, 12, 255));
            var frame = StageUI.Rect(backdrop, "Frame", ui.Root.rect.width, ui.Root.rect.height);
            var picture = frame.gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            picture.texture = _endFrame;
            // 轻微横向错位和短暂掉亮度，避免整个屏幕反复黑白闪烁。
            for (int i = 0; i < 3; i++)
            {
                sound("Glitch");
                frame.anchoredPosition = Vector2.right * (i == 1 ? -10 : 6);
                picture.color = new Color(.65f, .74f, .8f);
                yield return new WaitForSeconds(.065f);
                frame.anchoredPosition = Vector2.zero;
                picture.color = Color.white;
                yield return new WaitForSeconds(.22f);
            }

            Vector2 full = ui.Root.rect.size;
            float width = Mathf.Min(full.x * WindowWidthRatio, (full.y - 252) * (16f / 9));
            Vector2 small = new Vector2(width, width * 9 / 16f);
            yield return Animate(1.8f, k =>
            {
                frame.sizeDelta = Vector2.Lerp(full, small, k);
                frame.anchoredPosition = new Vector2(0, 48 * k);
            });
            RestoreLighting();
            yield return ReplayEnding(frame, picture, width, sound);
            yield return ui.FadeBlack(1, 1.2f);
            Destroy(backdrop.gameObject);
            ReleaseFrames();
        }

        IEnumerator ReplayEnding(RectTransform frame, RawImage picture, float width, Action<string> sound)
        {
            var chrome = StageUI.Rect(frame, "Controls", 0, 66, 0, -33, .5f, 0);
            StageUI.Paint(chrome, new Color32(23, 30, 42, 255));
            var state = StageUI.Label(StageUI.Rect(chrome, "State", 110, 52, 59, 0, 0), "播放中", 20, Color.white);
            float length = width - 150;
            var track = StageUI.Rect(chrome, "Track", length, 5, 42);
            StageUI.Paint(track, new Color32(75, 84, 105, 255));
            var filled = StageUI.Rect(track, "Played", length, 5, 0, 0, 0);
            filled.pivot = new Vector2(0, .5f);
            StageUI.Paint(filled, StageUI.Gold);
            var head = StageUI.Rect(track, "Playhead", 10, 19, 0, 0, 1);
            StageUI.Paint(head, Color.white);
            var pointer = StageUI.Rect(track, "Recorded pointer", 1, 1, 68, 96, 1);
            // 用三个笔画画出录像中的箭头，不改变系统鼠标位置。
            StageUI.Paint(StageUI.Rect(pointer, "Top", 14, 3, 7, 0), Color.white);
            StageUI.Paint(StageUI.Rect(pointer, "Side", 3, 14, 0, -7), Color.white);
            var stem = StageUI.Rect(pointer, "Stem", 28, 3, 10, -10);
            stem.localRotation = Quaternion.Euler(0, 0, -45);
            StageUI.Paint(stem, Color.white);

            yield return Animate(.7f, k => pointer.anchoredPosition = Vector2.Lerp(new Vector2(68, 96), Vector2.zero, k));
            sound("Rewind");
            yield return Animate(.95f, k =>
            {
                pointer.anchoredPosition = head.anchoredPosition = Vector2.left * (length * .24f * k);
                filled.sizeDelta = new Vector2(length + head.anchoredPosition.x, 5);
                if (k > .48f) picture.texture = _pauseFrame;
            });
            var caption = StageUI.Rect(frame, "Replay caption", 0, 65, 0, 50, .5f, 0);
            StageUI.Paint(caption, new Color(0, 0, 0, .68f));
            StageUI.Label(StageUI.Rect(caption, "Line"), Act01Lines.Interrupted, 30, Color.white);
            sound("ReplayLine");
            yield return Animate(1.9f, k =>
            {
                head.anchoredPosition = Vector2.left * (length * Mathf.Lerp(.24f, .15f, k));
                filled.sizeDelta = new Vector2(length + head.anchoredPosition.x, 5);
            });
            state.text = "已暂停";
            sound("Pause");
            yield return new WaitForSeconds(.5f);
            StageUI.Label(StageUI.Rect(chrome, "Score", 660, 70, 0, -93), Act01Lines.Score, 35, StageUI.Gold, true);
            var from = pointer.anchoredPosition;
            yield return Animate(.65f, k => pointer.anchoredPosition = Vector2.Lerp(from, new Vector2(-length / 2 + 145, -90), k));
            yield return new WaitForSeconds(2.6f);
        }

        static IEnumerator Animate(float seconds, Action<float> update)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                update(Mathf.SmoothStep(0, 1, t / seconds));
                yield return null;
            }
            update(1);
        }

        void RestoreLighting()
        {
            if (_intensities == null) return;
            for (int i = 0; i < _intensities.Length; i++)
                if (StageLights[i]) StageLights[i].intensity = _intensities[i];
            if (PostVolume) PostVolume.weight = _volumeWeight;
            if (MainCam && MainCam.TryGetComponent<UniversalAdditionalCameraData>(out var data))
                data.renderPostProcessing = _postEnabled;
            _intensities = null;
        }

        void ReleaseFrames()
        {
            if (_pauseFrame) { _pauseFrame.Release(); Destroy(_pauseFrame); }
            if (_endFrame) { _endFrame.Release(); Destroy(_endFrame); }
            _pauseFrame = _endFrame = null;
        }

        void OnDestroy()
        {
            SetOpening(1, true);
            RestoreLighting();
            ReleaseFrames();
        }
    }
}

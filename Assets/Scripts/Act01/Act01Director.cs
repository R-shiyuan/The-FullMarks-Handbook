using System.Collections;
using UnityEngine;

namespace University.Act01
{
    /// <summary>毕业典礼唯一入口。按剧本顺序等待镜头、台词和玩家操作。</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Act01VisionSequence))]
    public sealed class Act01Director : MonoBehaviour
    {
        public enum Phase { Opening, Slides, Walk, Questions, LastLine, Playback, Complete }
        public Phase CurrentPhase { get; private set; }
        public event System.Action Finished;
        public event System.Action<string> SoundRequested;

        [Header("主持词停留时间（秒）")]
        [Min(.1f)] public float HostIntroDur = 4f;
        [Min(.1f)] public float SlideDur = 5.5f;
        [Min(.1f)] public float AnnounceDur = 3.2f;

        Act01VisionSequence _stage;
        FirstPersonLook _look;
        PlayerMove _move;
        Act01FlowUI _ui;
        PPTPlayback _slides;
        bool _oldCursorVisible;
        CursorLockMode _oldCursorLock;

        IEnumerator Start()
        {
            _oldCursorLock = Cursor.lockState;
            _oldCursorVisible = Cursor.visible;
            _stage = GetComponent<Act01VisionSequence>();
            _look = _stage.FpsLook;
            if (!_look || !_stage.MainCam || !_stage.ScreenRenderer || !_stage.Lectern)
            {
                Debug.LogError("礼堂缺少视角、主相机、投影幕或讲台。请在编辑模式执行 Tools/Act01/场景维护/修复演出引用。", this);
                yield break;
            }

            var entry = Phase.Opening;
#if UNITY_EDITOR
            entry = (Phase)UnityEditor.SessionState.GetInt(PreviewKey, 0);
            UnityEditor.SessionState.EraseInt(PreviewKey);
#endif
            _ui = gameObject.AddComponent<Act01FlowUI>();
#if UNITY_EDITOR
            // 预览从礼堂黑场结束处进入，仍走正式的 Finished 事件。
            if (entry == Phase.Complete)
            {
                yield return _ui.FadeBlack(1, 0);
                yield return null;
                Finish();
                yield break;
            }
#endif
            _slides = gameObject.AddComponent<PPTPlayback>();
            _slides.Prepare(_stage.ScreenRenderer);
            _move = _look.GetComponent<PlayerMove>() ?? _look.gameObject.AddComponent<PlayerMove>();
            // 候场时只锁住脚步。走向讲台时沿用玩家的视线，确认上台后才收回镜头。
            _move.MoveEnabled = false;
            _look.SetManual(entry <= Phase.Walk);
            Cursor.visible = false;
            _stage.Prepare(entry == Phase.Opening);
            var center = _stage.Lectern.bounds.center;
            _move.PodiumCenter = new Vector3(center.x, 0, center.z);
            if (entry == Phase.Opening)
            {
                CurrentPhase = Phase.Opening;
                Sound("Blink");
                yield return _ui.BlinkOpen();
                yield return _stage.OpenCurtain();
                yield return _ui.Speak(Act01Lines.Host, Act01Lines.HostIntro, HostIntroDur);
                Sound("Applause");
                yield return new WaitForSeconds(1.1f);
            }

            if (entry <= Phase.Slides) yield return Introduction();
            else _slides.ShowSlide(Act01Lines.Slides.Length - 1);

            Vector3 mark = PodiumInteract.StandingPoint(_move.PodiumCenter);
            if (entry <= Phase.Walk)
            {
                CurrentPhase = Phase.Walk;
                _ui.ShowGuide(Act01Lines.GuideMove);
                Sound("PodiumLight");
                var podium = gameObject.AddComponent<PodiumInteract>();
                yield return podium.WaitForInteraction(_move, _ui, _stage.PodiumLight);
                _ui.HideGuide();
                _look.SetManual(false);
                Cursor.visible = false;
            }

            yield return _look.Frame(mark, 0, 6, entry <= Phase.Walk ? .85f : 0);
            if (entry <= Phase.Questions) yield return Questions();
            yield return LastLine();

            CurrentPhase = Phase.Playback;
            yield return _stage.Playback(_ui, Sound);
            Finish();
        }

        void Finish()
        {
            CurrentPhase = Phase.Complete;
            Finished?.Invoke();
        }

#if UNITY_EDITOR
        public const string PreviewKey = "University.Act01.NextPreview";
#endif
        void Sound(string cue) => SoundRequested?.Invoke(cue);

        IEnumerator Introduction()
        {
            CurrentPhase = Phase.Slides;
            for (int i = 0; i < Act01Lines.Slides.Length; i++)
            {
                _slides.ShowSlide(i);
                Sound("Slide");
                yield return _ui.Speak(Act01Lines.Host, Act01Lines.Slides[i].Narration, SlideDur);
            }
            yield return _ui.Thought(Act01Lines.Doubt, 2.4f);
            yield return _ui.Speak(Act01Lines.Host, Act01Lines.HostAnnounce, AnnounceDur);
            Sound("Applause");
            yield return new WaitForSeconds(1);
        }

        IEnumerator Questions()
        {
            CurrentPhase = Phase.Questions;
            yield return Decision(Act01Lines.Question, Act01Lines.Choices);
            // 录像里的第一次回答保持不变，第二次连选项本身也被覆盖。
            yield return _ui.Speak(Act01Lines.Speaker, Act01Lines.SpokenLine, 4.7f);
            yield return _ui.Thought(Act01Lines.Surprise, 1.1f);
            yield return _ui.Thought(Act01Lines.Protest, 2.1f);
            yield return _ui.Speak(Act01Lines.Host, Act01Lines.NextQuestion, 2.9f);
            yield return Decision(Act01Lines.NextQuestion, new[] { Act01Lines.Hesitate }, Act01Lines.Overwritten);
            yield return _ui.Speak(Act01Lines.Speaker, Act01Lines.Plan, 3.5f);
            yield return _ui.Speak(Act01Lines.Speaker, Act01Lines.Promise, 3.7f);
            yield return _ui.Thought(Act01Lines.Denial, .95f);
            yield return _ui.Thought(Act01Lines.Refusal, 2.2f);
        }

        IEnumerator LastLine()
        {
            CurrentPhase = Phase.LastLine;
            var feet = _move.transform.position;
            var script = _stage.ShowScript();
            yield return _look.Frame(feet, 0, 28, .95f);
            yield return new WaitForSeconds(1.1f);
            yield return _ui.Speak(Act01Lines.Speaker, Act01Lines.Interrupted, 1.7f);
            _stage.RememberFrame();
            yield return Decision(null, new[] { Act01Lines.Skip });
            script.gameObject.SetActive(false);
            yield return new WaitForSeconds(.65f);
            yield return _look.Frame(feet, 0, 3, 1.1f);
            yield return _ui.Speak(Act01Lines.Speaker, Act01Lines.Thanks, 1.6f);
            Sound("Applause");
            yield return _ui.Speak(Act01Lines.Host, Act01Lines.Closing, 2.4f);
        }

        IEnumerator Decision(string question, string[] options, string overwrite = null)
        {
            Cursor.visible = true;
            yield return _ui.Choose(question, options, overwrite);
            Cursor.visible = false;
            Sound("Choice");
        }

        void OnDestroy()
        {
            Cursor.lockState = _oldCursorLock;
            Cursor.visible = _oldCursorVisible;
        }
    }
}

using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using University.Act01;

namespace University.EditorTools
{
    // 预览只决定下一次 Play 从哪里开始，所有演出仍由场景内同一个 Director 执行。
    [InitializeOnLoad]
    internal static class Act01FlowMenus
    {
        const string Menu = "Tools/Act01/预览/";
        const string Rehearsal = "University.Act01.Rehearsal";

        static Act01FlowMenus()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Rehearsal, false))
                {
                    _walked = false;
                    _choiceAt = 0;
                    EditorApplication.update += Rehearse;
                }
                if (state != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseInt(Act01Director.PreviewKey);
                SessionState.EraseBool(Rehearsal);
                EditorApplication.update -= Rehearse;
            };
        }

        [MenuItem(Menu + "走向讲台", true)]
        [MenuItem(Menu + "讲台问答", true)]
        [MenuItem(Menu + "最后一句与回放", true)]
        [MenuItem(Menu + "大一开学转场", true)]
        [MenuItem(Menu + "整段自动联排", true)]
        static bool CanPreview() => Act01Setup.CanEdit();

        [MenuItem(Menu + "走向讲台", false, 10)]
        static void Walk() => Preview(Act01Director.Phase.Walk);
        [MenuItem(Menu + "讲台问答", false, 11)]
        static void Questions() => Preview(Act01Director.Phase.Questions);
        [MenuItem(Menu + "最后一句与回放", false, 12)]
        static void Ending() => Preview(Act01Director.Phase.LastLine);
        [MenuItem(Menu + "大一开学转场", false, 25)]
        static void Freshman() => Preview(Act01Director.Phase.Complete);
        [MenuItem(Menu + "整段自动联排", false, 30)]
        static void Run() => Preview(Act01Director.Phase.Opening, true);

        static void Preview(Act01Director.Phase phase, bool automatic = false)
        {
            if (!CanPreview()) return;
            var director = Act01Setup.Find("VisionSequence")?.GetComponent<Act01Director>();
            if (!director || !director.isActiveAndEnabled)
            {
                Debug.LogError("找不到礼堂导演，请先修复演出引用。");
                return;
            }
            SessionState.SetBool(Rehearsal, automatic);
            SessionState.SetInt(Act01Director.PreviewKey, (int)phase);
            EditorApplication.EnterPlaymode();
        }

        static bool _walked;
        static double _choiceAt;

        // 自动联排只代替玩家走到标记、确认、点击选项，不改剧情或场景资产。
        static void Rehearse()
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;
            var director = Object.FindAnyObjectByType<Act01Director>();
            if (!director) return;
            var stage = director.GetComponent<Act01VisionSequence>();
            var player = stage.FpsLook.GetComponent<PlayerMove>();
            if (!player) return;
            if (player.MoveEnabled)
            {
                var mark = PodiumInteract.StandingPoint(player.PodiumCenter);
                player.transform.position = Vector3.MoveTowards(player.transform.position, mark, player.Speed * Time.unscaledDeltaTime);
                if (player.transform.position == mark)
                {
                    director.GetComponent<PodiumInteract>().Confirm();
                    _walked = true;
                }
            }
            var ui = director.GetComponent<Act01FlowUI>();
            if (!ui) return;
            if (!ui.WaitingForChoice) _choiceAt = 0;
            else
            {
                if (_choiceAt == 0) _choiceAt = EditorApplication.timeSinceStartup + 1.2;
                if (EditorApplication.timeSinceStartup < _choiceAt) return;
                _choiceAt = 0;
                var option = ui.GetComponentInChildren<Button>();
                if (option)
                {
                    ExecuteEvents.Execute(option.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                }
            }
            if (director.CurrentPhase != Act01Director.Phase.Complete) return;
            EditorApplication.update -= Rehearse;
            if (_walked && ui.ConfirmedChoices == 3) Debug.Log("[Act01] 联排完成，讲台确认、三次选择、录像收尾均通过。");
            else Debug.LogError($"[Act01] 联排未通过，讲台确认 {_walked}，选择次数 {ui.ConfirmedChoices}。");
        }
    }
}

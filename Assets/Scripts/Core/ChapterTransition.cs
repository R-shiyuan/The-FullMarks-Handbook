using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace University
{
    // 与 GameFlow 常驻。换场景时遮罩、字的位置与铃声尾音都不受旧相机销毁影响。
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class ChapterTransition : MonoBehaviour
    {
        [SerializeField] AudioClip schoolBell;
        [SerializeField, Range(0, 1)] float bellVolume = .68f;
        [SerializeField, Min(0)] float leadIn = .6f;
        [SerializeField, Min(.01f)] float letterInterval = .24f;
        [SerializeField, Min(0)] float titleHold = 1.1f;
        [SerializeField, Min(.01f)] float revealDuration = 1.1f;

        CanvasGroup _cover;
        RectTransform _caption;
        CanvasGroup _letters;

        internal void Cover()
        {
            if (!_cover)
            {
                var root = StageUI.Rect(transform, "Chapter Fade");
                var canvas = root.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 1000;
                var scaler = root.gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600, 900);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                _cover = root.gameObject.AddComponent<CanvasGroup>();
                StageUI.Paint(StageUI.Rect(root, "Black"), Color.black);
                _caption = StageUI.Rect(root, "Chapter");
                _letters = _caption.gameObject.AddComponent<CanvasGroup>();
            }
            _cover.gameObject.SetActive(true);
            _cover.alpha = 1;
            _letters.alpha = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
        }

        internal IEnumerator FreshmanTitle()
        {
            const string title = "大一开学";
            yield return new WaitForSecondsRealtime(leadIn);
            _letters.alpha = 1;
            // 先留出整行的宽度，逐字显示时已出现的字不左右跳动。
            for (int i = 0; i < title.Length; i++)
            {
                float x = (i - (title.Length - 1) * .5f) * 69;
                StageUI.Label(StageUI.Rect(_caption, "Letter", 68, 92, x), title[i].ToString(),
                              52, new Color32(242, 241, 235, 255));
                yield return new WaitForSecondsRealtime(letterInterval);
            }

            if (schoolBell) GetComponent<AudioSource>().PlayOneShot(schoolBell, bellVolume);
            else Debug.LogWarning("未指定上课铃，继续进入校园。", this);
            yield return new WaitForSecondsRealtime(titleHold);
            yield return FadeOut(_letters, .46f);
            foreach (Transform letter in _caption) Destroy(letter.gameObject);
        }

        internal IEnumerator Reveal()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            yield return FadeOut(_cover, revealDuration);
            _cover.gameObject.SetActive(false);
            Cursor.visible = true;
        }

        internal void ShowError(string message)
        {
            Cover();
            _letters.alpha = 1;
            StageUI.Label(StageUI.Rect(_caption, "Load error", 1300, 120), message, 32, Color.white);
            Cursor.visible = true;
        }

        static IEnumerator FadeOut(CanvasGroup group, float duration)
        {
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1 - Mathf.SmoothStep(0, 1, t / duration);
                yield return null;
            }
            group.alpha = 0;
        }
    }
}

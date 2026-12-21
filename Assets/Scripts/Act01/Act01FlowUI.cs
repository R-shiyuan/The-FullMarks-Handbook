using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace University.Act01
{
    [DisallowMultipleComponent]
    public sealed class Act01FlowUI : MonoBehaviour
    {
        public RectTransform Root { get; private set; }
        Image _black;
        Text _caption, _thought, _guide, _prompt, _question;
        CanvasGroup _captionGroup, _thoughtGroup;
        RectTransform _choices;
        readonly Button[] _buttons = new Button[3];
        readonly Text[] _labels = new Text[3];
        int _picked;
        public bool WaitingForChoice => _picked < 0;
        public int ConfirmedChoices { get; private set; }

        void Awake()
        {
            Root = StageUI.Rect(transform, "Ceremony UI");
            var canvas = Root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = Root.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Root.gameObject.AddComponent<GraphicRaycaster>();
            if (!EventSystem.current && !FindAnyObjectByType<EventSystem>())
            {
                var input = new GameObject("Ceremony Input", typeof(EventSystem), typeof(InputSystemUIInputModule));
                input.transform.SetParent(transform, false);
            }

            var strip = StageUI.Rect(Root, "Speech", 1370, 88, 0, 95, .5f, 0);
            StageUI.Paint(strip, new Color(0, 0, 0, .89f));
            _captionGroup = strip.gameObject.AddComponent<CanvasGroup>();
            _captionGroup.alpha = 0;
            _caption = StageUI.Label(StageUI.Rect(strip, "Caption", 1310, 80), "", 30, Color.white);
            _thought = StageUI.Label(StageUI.Rect(Root, "Thought", 1200, 120, 0, -165), "", 38, Color.white);
            _thought.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            _thoughtGroup = _thought.gameObject.AddComponent<CanvasGroup>();
            _thoughtGroup.alpha = 0;
            _guide = StageUI.Label(StageUI.Rect(Root, "Guide", 1140, 68, 0, 84, .5f, 0), "", 28, Color.white);
            _prompt = StageUI.Label(StageUI.Rect(Root, "Prompt", 660, 72, 0, 180, .5f, 0), "", 36, StageUI.Gold, true);
            _guide.gameObject.AddComponent<Shadow>();
            _prompt.gameObject.AddComponent<Shadow>();

            _choices = StageUI.Rect(Root, "Choices", 900, 420);
            StageUI.Paint(_choices, StageUI.Ink);
            StageUI.Paint(StageUI.Rect(_choices, "Rule", 0, 3, 0, -1, .5f, 1), StageUI.Gold);
            _question = StageUI.Label(StageUI.Rect(_choices, "Question", 840, 94, 0, -57, .5f, 1), "", 34, Color.white, true);
            for (int i = 0; i < _buttons.Length; i++)
            {
                int index = i;
                var row = StageUI.Rect(_choices, $"Option {i+1}", 810, 74, 0, -154 - i * 92, .5f, 1);
                var image = StageUI.Paint(row, Color.white);
                image.raycastTarget = true;
                var btn = _buttons[i] = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = image;
                var colors = btn.colors;
                colors.normalColor = new Color32(40, 53, 73, 255);
                colors.highlightedColor = colors.selectedColor = new Color32(68, 89, 117, 255);
                colors.pressedColor = new Color32(100, 83, 56, 255);
                btn.colors = colors;
                _labels[i] = StageUI.Label(StageUI.Rect(row, "Text", 770, 70), "", 30, Color.white);
                btn.onClick.AddListener(() => { if (_picked < 0) _picked = index; });
            }
            _choices.gameObject.SetActive(false);
            _black = StageUI.Paint(StageUI.Rect(Root, "Fade"), Color.clear);
        }

        public IEnumerator FadeBlack(float target, float duration)
        {
            _black.transform.SetAsLastSibling();
            float from = _black.color.a;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                _black.color = new Color(0, 0, 0, Mathf.Lerp(from, target, t / duration));
                yield return null;
            }
            _black.color = new Color(0, 0, 0, target);
        }

        public IEnumerator BlinkOpen()
        {
            _black.color = Color.black;
            yield return FadeBlack(.35f, .16f);
            yield return FadeBlack(.86f, .11f);
            yield return FadeBlack(0, 1.5f);
        }

        public IEnumerator Speak(string speaker, string line, float seconds)
        {
            _caption.text = speaker + "　·　" + line;
            yield return Show(_captionGroup, seconds, .18f);
        }

        public IEnumerator Thought(string line, float seconds)
        {
            _thought.text = line;
            yield return Show(_thoughtGroup, seconds, .4f);
        }

        static IEnumerator Show(CanvasGroup group, float seconds, float fade)
        {
            for (float t = 0; t < fade; t += Time.deltaTime) { group.alpha = t / fade; yield return null; }
            group.alpha = 1;
            yield return new WaitForSeconds(seconds);
            for (float t = 0; t < fade; t += Time.deltaTime) { group.alpha = 1 - t / fade; yield return null; }
            group.alpha = 0;
        }

        public void ShowGuide(string line) => _guide.text = line;
        public void HideGuide() => _guide.text = "";
        public void ShowPrompt(string line) => _prompt.text = line;
        public void HidePrompt() => _prompt.text = "";

        public IEnumerator Choose(string question, string[] options, string overwrite = null)
        {
            _picked = -1;
            // 最后一次停顿只留下独立的跳过键，让观众看得见讲台上的原稿。
            bool skip = string.IsNullOrEmpty(question);
            _question.text = question;
            _choices.sizeDelta = skip ? new Vector2(350, 78) : new Vector2(900, 142 + 92 * options.Length);
            _choices.anchoredPosition = skip ? new Vector2(0, -316) : Vector2.zero;
            var first = (RectTransform)_buttons[0].transform;
            first.sizeDelta = new Vector2(skip ? 350 : 810, 74);
            first.anchoredPosition = new Vector2(0, skip ? -40 : -154);
            _labels[0].rectTransform.sizeDelta = new Vector2(skip ? 330 : 770, 70);
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].gameObject.SetActive(i < options.Length);
                if (i >= options.Length) continue;
                _labels[i].text = options[i];
                _labels[i].color = skip ? StageUI.Gold : Color.white;
            }
            _choices.gameObject.SetActive(true);
            _buttons[0].Select();
            yield return new WaitUntil(() => _picked >= 0);
            ConfirmedChoices++;
            if (overwrite != null)
            {
                var label = _labels[_picked];
                label.color = Color.clear;
                yield return new WaitForSeconds(.08f);
                label.text = overwrite;
                label.color = StageUI.Gold;
                yield return new WaitForSeconds(1.15f);
            }
            _choices.gameObject.SetActive(false);
        }
    }
}

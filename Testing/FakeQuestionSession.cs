using System;
using UnityEngine;
using UnityEngine.UI;

namespace KruChaang.Games.Testing
{
    public class FakeQuestionSession : IQuestionSession
    {
        private readonly QuestionPreset _preset;
        private GameObject _panel;
        private Text _label;
        private int _number = 1;

        public FakeQuestionSession(QuestionPreset preset, RectTransform area)
        {
            _preset = preset;
            IsOpen = true;
            BuildPanel(area);
            Refresh();
        }

        public event Action<AnswerResult> Answered;
        public event Action Closed;

        public bool IsOpen { get; private set; }

        public void AnswerNext(bool isCorrect)
        {
            if (!IsOpen)
            {
                return;
            }

            Answered?.Invoke(new AnswerResult(isCorrect, _preset.Kind));
            if (isCorrect)
            {
                _number++;
                Refresh();
            }
        }

        public void CloseFromTest() => Close();

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            if (_panel != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(_panel);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(_panel);
                }
            }

            Closed?.Invoke();
        }

        private void Refresh()
        {
            if (_label != null)
            {
                _label.text = $"Fake question {_number}\n{Describe()}";
            }
        }

        private string Describe()
        {
            return _preset.Kind == QuestionKind.SelectWord
                ? $"SelectWord, prompt {_preset.Prompt}, {_preset.Options} options, transliteration {_preset.ShowTransliteration}"
                : $"BuildSentence, {_preset.WordsToPlace} places, {_preset.ExtraWords} extra, transliteration {_preset.ShowTransliteration}, translation {_preset.ShowTranslation}";
        }

        private void BuildPanel(RectTransform area)
        {
            _panel = new GameObject("FakeQuestionPanel", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)_panel.transform;
            rect.SetParent(area, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);

            _label = CreateText("Label", rect, new Vector2(0f, 0.4f), new Vector2(1f, 1f));
            CreateButton("Right", rect, new Vector2(0f, 0.2f), new Vector2(0.5f, 0.4f), () => AnswerNext(true));
            CreateButton("Wrong", rect, new Vector2(0.5f, 0.2f), new Vector2(1f, 0.4f), () => AnswerNext(false));
            CreateButton("Close", rect, new Vector2(0f, 0f), new Vector2(1f, 0.2f), Close);
        }

        private static Text CreateText(string text, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);
            var label = go.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.text = text;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 8;
            label.resizeTextMaxSize = 36;
            return label;
        }

        private static void CreateButton(string text, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject($"{text}Button", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(8f, 8f);
            rect.offsetMax = new Vector2(-8f, -8f);
            go.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.25f, 1f);
            go.GetComponent<Button>().onClick.AddListener(onClick);
            CreateText(text, rect, Vector2.zero, Vector2.one);
        }
    }
}

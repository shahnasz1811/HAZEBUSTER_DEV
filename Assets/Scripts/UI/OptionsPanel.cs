using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using HazeBuster.Core;

namespace HazeBuster.UI
{
    /// <summary>
    /// The Options screen of the main menu: master volume, sound effects volume, fullscreen and screen shake.
    /// Changes apply at once and are stored by GameSettings, so they also hold in the game scene.
    /// Built from code, no scene setup. Escape or the Back button closes it.
    /// </summary>
    public class OptionsPanel : MonoBehaviour
    {
        private Transform board;

        public bool IsOpen
        {
            get { return gameObject.activeSelf; }
        }

        /// <summary>Builds the (hidden) Options screen under the given canvas object. Call Open() to show it.</summary>
        public static OptionsPanel Create(Transform parent)
        {
            RectTransform rect = RuntimeUI.CreateRect(parent, "OptionsPanel");
            RuntimeUI.Stretch(rect);

            OptionsPanel panel = rect.gameObject.AddComponent<OptionsPanel>();
            panel.Build();
            rect.gameObject.SetActive(false);
            return panel;
        }

        private void Build()
        {
            // Dim backdrop (also blocks clicks on the menu behind it)
            Image dim = RuntimeUI.CreateImage(transform, "Dim", new Color(0f, 0f, 0f, 0.82f));
            RuntimeUI.Stretch(dim.rectTransform);

            Image boardImage = RuntimeUI.CreateImage(transform, "Board", new Color(0.13f, 0.08f, 0.06f, 0.98f));
            RuntimeUI.Center(boardImage.rectTransform, new Vector2(1300f, 820f), Vector2.zero);
            board = boardImage.transform;

            Text title = RuntimeUI.CreateText(board, "Title", "OPTIONS", 84, new Color(1f, 0.55f, 0.2f));
            RuntimeUI.Center(title.rectTransform, new Vector2(1100f, 100f), new Vector2(0f, 320f));

            AddSliderRow("Master Volume", 170f, GameSettings.MasterVolume, v => GameSettings.MasterVolume = v);
            AddSliderRow("Sound Effects", 55f, GameSettings.SfxVolume, v => GameSettings.SfxVolume = v);
            AddToggleRow("Fullscreen", -60f, GameSettings.Fullscreen, v => GameSettings.Fullscreen = v);
            AddToggleRow("Screen Shake", -175f, GameSettings.ScreenShake, v => GameSettings.ScreenShake = v);

            Button back = RuntimeUI.CreateButton(board, "BackButton", "BACK", new Vector2(320f, 76f),
                new Color(0.45f, 0.2f, 0.2f, 1f), Close);
            RuntimeUI.Center(back.GetComponent<RectTransform>(), new Vector2(320f, 76f), new Vector2(0f, -315f));
            back.GetComponentInChildren<Text>().fontSize = 40;
        }

        private void AddSliderRow(string label, float y, float startValue, Action<float> onChanged)
        {
            Text labelText = RuntimeUI.CreateText(board, label + "Label", label, 40, Color.white, TextAnchor.MiddleLeft, false);
            RuntimeUI.Center(labelText.rectTransform, new Vector2(460f, 60f), new Vector2(-390f, y));

            Text valueText = RuntimeUI.CreateText(board, label + "Value", Percent(startValue), 38, new Color(1f, 0.9f, 0.3f), TextAnchor.MiddleRight, false);
            RuntimeUI.Center(valueText.rectTransform, new Vector2(150f, 60f), new Vector2(500f, y));

            Slider slider = RuntimeUI.CreateSlider(board, label + "Slider", new Vector2(480f, 56f), startValue, v =>
            {
                valueText.text = Percent(v);
                onChanged(v);
            });
            RuntimeUI.Center(slider.GetComponent<RectTransform>(), new Vector2(480f, 56f), new Vector2(110f, y));
        }

        private void AddToggleRow(string label, float y, bool startValue, Action<bool> onChanged)
        {
            Text labelText = RuntimeUI.CreateText(board, label + "Label", label, 40, Color.white, TextAnchor.MiddleLeft, false);
            RuntimeUI.Center(labelText.rectTransform, new Vector2(460f, 60f), new Vector2(-390f, y));

            bool state = startValue;
            Button toggle = null;
            Vector2 size = new Vector2(300f, 70f);
            toggle = RuntimeUI.CreateButton(board, label + "Toggle", "", size, ToggleColor(state), () =>
            {
                state = !state;
                Restyle(toggle, state);
                onChanged(state);
            });
            RuntimeUI.Center(toggle.GetComponent<RectTransform>(), size, new Vector2(110f, y));
            Restyle(toggle, state);
        }

        private static void Restyle(Button toggle, bool on)
        {
            toggle.targetGraphic.color = ToggleColor(on);
            Text label = toggle.GetComponentInChildren<Text>();
            label.text = on ? "ON" : "OFF";
            label.fontSize = 40;
        }

        private static Color ToggleColor(bool on)
        {
            return on ? new Color(0.2f, 0.6f, 0.35f, 1f) : new Color(0.35f, 0.35f, 0.38f, 1f);
        }

        private static string Percent(float value)
        {
            return Mathf.RoundToInt(value * 100f) + "%";
        }

        public void Open()
        {
            gameObject.SetActive(true);

            board.DOKill();
            board.localScale = Vector3.one * 0.92f;
            board.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        public void Close()
        {
            GameSettings.Save();
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (RuntimeUI.ConsumeEscape())
            {
                Close();
            }
        }
    }
}

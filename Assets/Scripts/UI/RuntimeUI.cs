using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HazeBuster.UI
{
    /// <summary>
    /// Small helpers that build uGUI objects from code. Used by the cutscene overlay, the game over /
    /// victory screen and the main menu, so they work without any scene setup.
    /// Every object is created with a RectTransform.
    /// </summary>
    public static class RuntimeUI
    {
        private static Font cachedFont;

        public static Font DefaultFont
        {
            get
            {
                if (cachedFont == null)
                {
                    cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return cachedFont;
            }
        }

        /// <summary>A full-screen overlay canvas that scales with the screen size.</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            EnsureEventSystem();
            return canvas;
        }

        /// <summary>Buttons need an EventSystem. Adds one if the scene has none.</summary>
        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        public static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Places a rect in the middle of its parent with a fixed size, offset by anchoredPosition.</summary>
        public static void Center(RectTransform rt, Vector2 size, Vector2 anchoredPosition)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPosition;
        }

        public static Image CreateImage(Transform parent, string name, Color color)
        {
            RectTransform rt = CreateRect(parent, name);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text CreateText(Transform parent, string name, string content, int fontSize, Color color,
                                      TextAnchor alignment = TextAnchor.MiddleCenter, bool outline = true)
        {
            RectTransform rt = CreateRect(parent, name);
            Text text = rt.gameObject.AddComponent<Text>();
            text.font = DefaultFont;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            if (outline)
            {
                Outline o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0f, 0f, 0f, 0.85f);
                o.effectDistance = new Vector2(3f, -3f);
            }
            return text;
        }

        public static Button CreateButton(Transform parent, string name, string label, Vector2 size, Color background, Action onClick)
        {
            Image bg = CreateImage(parent, name, background);
            bg.rectTransform.sizeDelta = size;

            Button button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Text text = CreateText(bg.transform, "Label", label, 46, Color.white);
            Stretch(text.rectTransform);

            button.onClick.AddListener(() =>
            {
                if (onClick != null) onClick();
            });
            return button;
        }

        /// <summary>
        /// A horizontal slider from 0 to 1, built from code. onChanged is called while it is dragged
        /// (not for the starting value).
        /// </summary>
        public static Slider CreateSlider(Transform parent, string name, Vector2 size, float value, Action<float> onChanged)
        {
            RectTransform root = CreateRect(parent, name);
            root.sizeDelta = size;

            float barHeight = size.y * 0.4f;

            Image background = CreateImage(root, "Background", new Color(0.25f, 0.17f, 0.14f, 1f));
            RectTransform bgRect = background.rectTransform;
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.sizeDelta = new Vector2(0f, barHeight);
            bgRect.anchoredPosition = Vector2.zero;

            // The fill grows from the left; it stops short of the edges so the handle never leaves the bar.
            RectTransform fillArea = CreateRect(root, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.sizeDelta = new Vector2(-size.y, barHeight);
            fillArea.anchoredPosition = Vector2.zero;

            Image fill = CreateImage(fillArea, "Fill", new Color(1f, 0.55f, 0.2f, 1f));
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

            RectTransform handleArea = CreateRect(root, "Handle Slide Area");
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(size.y * 0.5f, 0f);
            handleArea.offsetMax = new Vector2(-size.y * 0.5f, 0f);

            Image handle = CreateImage(handleArea, "Handle", Color.white);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(size.y * 0.6f, 0f);

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.value = Mathf.Clamp01(value);
            slider.onValueChanged.AddListener(v =>
            {
                if (onChanged != null) onChanged(v);
            });
            return slider;
        }

        private static int escapeFrame = -1;

        /// <summary>
        /// True once per frame when Escape was pressed and nothing else has used it yet. Menu screens call this so
        /// that one Escape press closes only the top screen and does not also trigger the screen below it.
        /// </summary>
        public static bool ConsumeEscape()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape) && escapeFrame != Time.frameCount)
            {
                escapeFrame = Time.frameCount;
                return true;
            }
#endif
            return false;
        }

        // Static fields survive a play session when Domain Reload is switched off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            escapeFrame = -1;
        }
    }
}

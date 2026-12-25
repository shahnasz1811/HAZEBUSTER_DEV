using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace HazeBuster.UI
{
    /// <summary>
    /// Cutscene screen layer, built from code: black cinema bars, a title and subtitle, a full-screen
    /// flash and a "skip" hint. All tweens use unscaled time, because the game is paused (timeScale 0)
    /// during cutscenes. Every method starts its animation and returns at once.
    /// </summary>
    public class CutsceneOverlay : MonoBehaviour
    {
        private const float BarHeight = 150f;

        private RectTransform topBar;
        private RectTransform bottomBar;
        private Image flash;
        private Text title;
        private Text subtitle;
        private Text skipHint;
        private float aliveTime;

        /// <summary>Called once if the player presses Space, Enter, Esc or the mouse button.</summary>
        public Action OnSkip;

        public static CutsceneOverlay Create(bool withBars)
        {
            Canvas canvas = RuntimeUI.CreateCanvas("_CutsceneOverlay", 500);
            CutsceneOverlay overlay = canvas.gameObject.AddComponent<CutsceneOverlay>();
            overlay.Build(canvas.transform, withBars);
            return overlay;
        }

        private void Build(Transform parent, bool withBars)
        {
            flash = RuntimeUI.CreateImage(parent, "Flash", new Color(1f, 1f, 1f, 0f));
            RuntimeUI.Stretch(flash.rectTransform);
            flash.raycastTarget = false;

            if (withBars)
            {
                topBar = CreateBar(parent, "TopBar", true);
                bottomBar = CreateBar(parent, "BottomBar", false);

                skipHint = RuntimeUI.CreateText(parent, "SkipHint", "SPACE / CLICK TO SKIP", 28,
                    new Color(1f, 1f, 1f, 0f), TextAnchor.LowerRight, false);
                RectTransform hint = skipHint.rectTransform;
                hint.anchorMin = new Vector2(1f, 0f);
                hint.anchorMax = new Vector2(1f, 0f);
                hint.pivot = new Vector2(1f, 0f);
                hint.sizeDelta = new Vector2(700f, 50f);
                hint.anchoredPosition = new Vector2(-40f, 45f);
            }

            title = RuntimeUI.CreateText(parent, "Title", "", 120, new Color(1f, 1f, 1f, 0f));
            RuntimeUI.Center(title.rectTransform, new Vector2(1800f, 180f), new Vector2(0f, 70f));

            subtitle = RuntimeUI.CreateText(parent, "Subtitle", "", 44, new Color(1f, 1f, 1f, 0f));
            RuntimeUI.Center(subtitle.rectTransform, new Vector2(1800f, 80f), new Vector2(0f, -40f));
        }

        private static RectTransform CreateBar(Transform parent, string name, bool top)
        {
            Image image = RuntimeUI.CreateImage(parent, name, Color.black);
            image.raycastTarget = false;

            RectTransform rt = image.rectTransform;
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(0f, BarHeight);
            // Start hidden, just outside the screen.
            rt.anchoredPosition = new Vector2(0f, top ? BarHeight : -BarHeight);
            return rt;
        }

        // ---------------------------------------------------------------- animations

        public void BarsIn(float duration)
        {
            MoveBar(topBar, 0f, duration);
            MoveBar(bottomBar, 0f, duration);
            if (skipHint != null)
            {
                skipHint.DOKill();
                skipHint.DOFade(0.7f, 0.4f).SetDelay(0.6f).SetUpdate(true).SetLink(gameObject);
            }
        }

        public void BarsOut(float duration)
        {
            MoveBar(topBar, BarHeight, duration);
            MoveBar(bottomBar, -BarHeight, duration);
            if (skipHint != null)
            {
                skipHint.DOKill();
                skipHint.DOFade(0f, 0.2f).SetUpdate(true).SetLink(gameObject);
            }
        }

        private void MoveBar(RectTransform bar, float y, float duration)
        {
            if (bar == null) return;
            bar.DOKill();
            bar.DOAnchorPosY(y, duration).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
        }

        public void ShowTitle(string titleText, string subtitleText, Color color)
        {
            title.DOKill();
            title.transform.DOKill();
            title.text = titleText;
            title.color = new Color(color.r, color.g, color.b, 0f);
            title.transform.localScale = Vector3.one * 2.2f;
            title.DOFade(1f, 0.25f).SetUpdate(true).SetLink(gameObject);
            title.transform.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);

            subtitle.DOKill();
            subtitle.text = subtitleText;
            subtitle.color = new Color(1f, 1f, 1f, 0f);
            subtitle.DOFade(1f, 0.6f).SetDelay(0.4f).SetUpdate(true).SetLink(gameObject);
        }

        public void HideTitle(float duration)
        {
            title.DOKill();
            subtitle.DOKill();
            title.DOFade(0f, duration).SetUpdate(true).SetLink(gameObject);
            subtitle.DOFade(0f, duration).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>A screen-wide colour flash: up to peakAlpha, then back to clear.</summary>
        public void Flash(Color color, float peakAlpha, float inTime, float outTime)
        {
            flash.DOKill();
            flash.color = new Color(color.r, color.g, color.b, 0f);
            flash.DOFade(peakAlpha, inTime).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => flash.DOFade(0f, outTime).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject));
        }

        public void Close()
        {
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- skipping

        private void Update()
        {
            aliveTime += Time.unscaledDeltaTime;

            if (OnSkip != null && aliveTime > 0.7f && SkipPressed())
            {
                Action skip = OnSkip;
                OnSkip = null;
                skip();
            }
        }

        private static bool SkipPressed()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                   Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }
    }
}

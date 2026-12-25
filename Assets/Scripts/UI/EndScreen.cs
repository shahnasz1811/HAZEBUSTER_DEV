using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using HazeBuster.Core;

namespace HazeBuster.UI
{
    /// <summary>
    /// The screen shown when a run ends: a big title (GAME OVER or VICTORY), a line of text, and
    /// Restart and Home buttons. Built from code, so it needs no scene setup. R restarts and H goes home.
    /// Animations use unscaled time because the game is paused.
    /// </summary>
    public class EndScreen : MonoBehaviour
    {
        private static EndScreen current;

        public static void Show(string title, Color titleColor, string subtitle)
        {
            if (current != null) return;

            Canvas canvas = RuntimeUI.CreateCanvas("_EndScreen", 450);
            EndScreen screen = canvas.gameObject.AddComponent<EndScreen>();
            current = screen;
            screen.Build(canvas.transform, title, titleColor, subtitle);
        }

        private void OnDestroy()
        {
            if (current == this)
            {
                current = null;
            }
        }

        private void Build(Transform parent, string titleText, Color titleColor, string subtitleText)
        {
            // Dark backdrop fades in
            Image backdrop = RuntimeUI.CreateImage(parent, "Backdrop", new Color(0f, 0f, 0f, 0f));
            RuntimeUI.Stretch(backdrop.rectTransform);
            backdrop.DOFade(0.78f, 0.5f).SetUpdate(true).SetLink(gameObject);

            // Title slams in
            Text title = RuntimeUI.CreateText(parent, "Title", titleText, 150, new Color(titleColor.r, titleColor.g, titleColor.b, 0f));
            RuntimeUI.Center(title.rectTransform, new Vector2(1800f, 220f), new Vector2(0f, 200f));
            title.transform.localScale = Vector3.one * 2f;
            title.DOFade(1f, 0.3f).SetDelay(0.2f).SetUpdate(true).SetLink(gameObject);
            title.transform.DOScale(1f, 0.45f).SetDelay(0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);

            // Result line
            Text subtitle = RuntimeUI.CreateText(parent, "Subtitle", subtitleText, 48, new Color(1f, 1f, 1f, 0f));
            RuntimeUI.Center(subtitle.rectTransform, new Vector2(1800f, 80f), new Vector2(0f, 70f));
            subtitle.DOFade(1f, 0.5f).SetDelay(0.7f).SetUpdate(true).SetLink(gameObject);

            // Buttons
            Vector2 buttonSize = new Vector2(400f, 120f);
            Button restart = RuntimeUI.CreateButton(parent, "RestartButton", "RESTART", buttonSize,
                new Color(0.2f, 0.6f, 0.35f, 1f), Restart);
            RuntimeUI.Center(restart.GetComponent<RectTransform>(), buttonSize, new Vector2(-240f, -110f));

            Button home = RuntimeUI.CreateButton(parent, "HomeButton", "HOME", buttonSize,
                new Color(0.25f, 0.4f, 0.65f, 1f), GoHome);
            RuntimeUI.Center(home.GetComponent<RectTransform>(), buttonSize, new Vector2(240f, -110f));

            PopIn(restart.transform, 1.0f);
            PopIn(home.transform, 1.12f);

            Text hint = RuntimeUI.CreateText(parent, "Hint", "R = Restart      H = Home", 30, new Color(1f, 1f, 1f, 0f), TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(hint.rectTransform, new Vector2(1000f, 50f), new Vector2(0f, -240f));
            hint.DOFade(0.6f, 0.5f).SetDelay(1.3f).SetUpdate(true).SetLink(gameObject);
        }

        private void PopIn(Transform t, float delay)
        {
            t.localScale = Vector3.zero;
            t.DOScale(1f, 0.35f).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        private void Update()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.R)) Restart();
            else if (Input.GetKeyDown(KeyCode.H)) GoHome();
#endif
        }

        private static void Restart()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartRun();
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private static void GoHome()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GoHome();
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(0);
            }
        }
    }
}

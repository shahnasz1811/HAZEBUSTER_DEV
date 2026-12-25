using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;

namespace HazeBuster.UI
{
    /// <summary>
    /// The home screen. Put this on one object in the MainMenu scene: it builds the whole screen
    /// (title, tagline, Play and Quit buttons) from code. The Home button on the game over screen loads
    /// the scene named "MainMenu", which must be in File > Build Profiles > Scene List.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Tooltip("The scene the Play button loads. It must be in the Build Profiles scene list.")]
        public string gameSceneName = "SampleScene";

        private void Start()
        {
            Time.timeScale = 1f;
            Build();
        }

        private void Build()
        {
            Canvas canvas = RuntimeUI.CreateCanvas("MainMenuCanvas", 0);
            Transform root = canvas.transform;

            Image background = RuntimeUI.CreateImage(root, "Background", new Color(0.09f, 0.05f, 0.04f, 1f));
            RuntimeUI.Stretch(background.rectTransform);

            // A warm glow band near the bottom, like embers under the haze.
            Image glow = RuntimeUI.CreateImage(root, "Glow", new Color(0.9f, 0.3f, 0.08f, 0.18f));
            RectTransform glowRect = glow.rectTransform;
            glowRect.anchorMin = new Vector2(0f, 0f);
            glowRect.anchorMax = new Vector2(1f, 0.35f);
            glowRect.offsetMin = Vector2.zero;
            glowRect.offsetMax = Vector2.zero;
            glow.DOFade(0.3f, 2.2f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);

            Text title = RuntimeUI.CreateText(root, "Title", "HAZEBUSTER", 190, new Color(1f, 0.5f, 0.15f, 0f));
            RuntimeUI.Center(title.rectTransform, new Vector2(1800f, 260f), new Vector2(0f, 220f));
            title.transform.localScale = Vector3.one * 0.8f;
            title.DOFade(1f, 0.6f).SetUpdate(true).SetLink(gameObject);
            title.transform.DOScale(1f, 0.7f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            title.rectTransform.DOAnchorPosY(232f, 2f).SetDelay(0.8f).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);

            Text tagline = RuntimeUI.CreateText(root, "Tagline", "Push back the haze. Save the peatland.", 48,
                new Color(1f, 1f, 1f, 0f), TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(tagline.rectTransform, new Vector2(1800f, 80f), new Vector2(0f, 60f));
            tagline.DOFade(0.85f, 0.7f).SetDelay(0.5f).SetUpdate(true).SetLink(gameObject);

            Vector2 buttonSize = new Vector2(460f, 120f);
            Button play = RuntimeUI.CreateButton(root, "PlayButton", "PLAY", buttonSize, new Color(0.2f, 0.6f, 0.35f, 1f), LoadGame);
            RuntimeUI.Center(play.GetComponent<RectTransform>(), buttonSize, new Vector2(0f, -110f));

            Button quit = RuntimeUI.CreateButton(root, "QuitButton", "QUIT", buttonSize, new Color(0.45f, 0.2f, 0.2f, 1f), QuitGame);
            RuntimeUI.Center(quit.GetComponent<RectTransform>(), buttonSize, new Vector2(0f, -260f));

            PopIn(play.transform, 0.9f);
            PopIn(quit.transform, 1.05f);
        }

        private void PopIn(Transform t, float delay)
        {
            t.localScale = Vector3.zero;
            t.DOScale(1f, 0.35f).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        private void LoadGame()
        {
            if (Application.CanStreamedLevelBeLoaded(gameSceneName))
            {
                SceneManager.LoadScene(gameSceneName);
            }
            else
            {
                Debug.LogError("[HAZEBUSTER] The scene \"" + gameSceneName + "\" is not in the Build Profiles scene list, so Play cannot load it.");
            }
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

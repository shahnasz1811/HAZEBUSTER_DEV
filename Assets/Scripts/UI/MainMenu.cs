using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using HazeBuster.MetaProgression;

namespace HazeBuster.UI
{
    /// <summary>
    /// The home screen, and the first thing the game shows. Put this on one object in the MainMenu scene:
    /// it builds the whole screen from code.
    ///
    ///  - 3 SAVE SLOTS: click one to select it, X deletes it (after a confirmation). The selected slot is the one
    ///    START plays and the UPGRADE SHOP edits.
    ///  - START: begins a run in the selected slot (an empty slot becomes a new game).
    ///  - UPGRADE SHOP: spend the Eco-Credits earned from dew during runs on permanent upgrades.
    ///  - OPTIONS: volume, fullscreen, screen shake.
    ///  - QUIT: asks "are you sure?" first. Escape on the menu opens the same question.
    ///
    /// The scene named "MainMenu" must be first in File > Build Profiles > Scene List so a built game opens on it.
    /// In the editor, HazeBuster > Play From Main Menu makes the Play button start here too.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        [Tooltip("The scene the START button loads. It must be in the Build Profiles scene list.")]
        public string gameSceneName = "SampleScene";

        private Transform root;
        private LabPanel shop;
        private OptionsPanel options;
        private readonly SaveSlotCard[] cards = new SaveSlotCard[SaveSlots.SlotCount];

        private void Start()
        {
            Time.timeScale = 1f;
            Build();
        }

        private void Update()
        {
            // Escape on the bare menu asks whether to quit. Open screens use Escape to close themselves.
            if (root == null || AnyScreenOpen()) return;
            if (RuntimeUI.ConsumeEscape())
            {
                AskToQuit();
            }
        }

        private bool AnyScreenOpen()
        {
            return ConfirmDialog.IsOpen
                || (shop != null && shop.IsOpen)
                || (options != null && options.IsOpen);
        }

        private void Build()
        {
            Canvas canvas = RuntimeUI.CreateCanvas("MainMenuCanvas", 0);
            root = canvas.transform;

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

            Text title = RuntimeUI.CreateText(root, "Title", "HAZEBUSTER", 160, new Color(1f, 0.5f, 0.15f, 0f));
            RuntimeUI.Center(title.rectTransform, new Vector2(1800f, 210f), new Vector2(0f, 395f));
            title.transform.localScale = Vector3.one * 0.8f;
            title.DOFade(1f, 0.6f).SetUpdate(true).SetLink(gameObject);
            title.transform.DOScale(1f, 0.7f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            title.rectTransform.DOAnchorPosY(405f, 2f).SetDelay(0.8f).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);

            Text tagline = RuntimeUI.CreateText(root, "Tagline", "Push back the haze. Save the peatland.", 40,
                new Color(1f, 1f, 1f, 0f), TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(tagline.rectTransform, new Vector2(1800f, 60f), new Vector2(0f, 285f));
            tagline.DOFade(0.85f, 0.7f).SetDelay(0.5f).SetUpdate(true).SetLink(gameObject);

            // The three save slots
            Vector2 cardSize = new Vector2(520f, 270f);
            float[] cardX = { -560f, 0f, 560f };
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = SaveSlotCard.Create(root, i, cardSize, new Vector2(cardX[i], 80f), SelectSlot, AskToDeleteSlot);
            }

            // START
            Vector2 startSize = new Vector2(560f, 120f);
            Button start = RuntimeUI.CreateButton(root, "StartButton", "START", startSize, new Color(0.2f, 0.6f, 0.35f, 1f), StartGame);
            RuntimeUI.Center(start.GetComponent<RectTransform>(), startSize, new Vector2(0f, -215f));

            // UPGRADE SHOP, OPTIONS and QUIT on one row underneath
            Vector2 smallSize = new Vector2(440f, 100f);
            Button shopButton = RuntimeUI.CreateButton(root, "ShopButton", "UPGRADE SHOP", smallSize, new Color(0.7f, 0.45f, 0.12f, 1f), OpenShop);
            RuntimeUI.Center(shopButton.GetComponent<RectTransform>(), smallSize, new Vector2(-480f, -375f));

            Button optionsButton = RuntimeUI.CreateButton(root, "OptionsButton", "OPTIONS", smallSize, new Color(0.25f, 0.4f, 0.65f, 1f), OpenOptions);
            RuntimeUI.Center(optionsButton.GetComponent<RectTransform>(), smallSize, new Vector2(0f, -375f));

            Button quit = RuntimeUI.CreateButton(root, "QuitButton", "QUIT", smallSize, new Color(0.45f, 0.2f, 0.2f, 1f), AskToQuit);
            RuntimeUI.Center(quit.GetComponent<RectTransform>(), smallSize, new Vector2(480f, -375f));

            for (int i = 0; i < cards.Length; i++)
            {
                PopIn(CardTransform(i), 0.7f + i * 0.08f);
            }
            PopIn(start.transform, 1.0f);
            PopIn(shopButton.transform, 1.1f);
            PopIn(optionsButton.transform, 1.18f);
            PopIn(quit.transform, 1.26f);

            // Screens that open on top. Built last so they draw over everything above.
            shop = LabPanel.Create(root);
            shop.Closed += RefreshSlots;
            options = OptionsPanel.Create(root);

            RefreshSlots();
        }

        private Transform CardTransform(int index)
        {
            return root.Find("SaveSlot" + (index + 1));
        }

        // ------------------------------------------------------------------ save slots

        private void RefreshSlots()
        {
            int active = SaveSlots.ActiveSlot;
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] != null) cards[i].Refresh(i == active);
            }
        }

        private void SelectSlot(int slot)
        {
            SaveSlots.ActiveSlot = slot;
            RefreshSlots();
        }

        private void AskToDeleteSlot(int slot)
        {
            ConfirmDialog.Show(root,
                "DELETE SAVE " + (slot + 1) + "?",
                "All Eco-Credits, upgrades and stats in this slot\nwill be lost. This cannot be undone.",
                "DELETE", "CANCEL", new Color(0.7f, 0.2f, 0.2f, 1f),
                () =>
                {
                    SaveSlots.DeleteSlot(slot);
                    RefreshSlots();
                });
        }

        // ------------------------------------------------------------------ buttons

        private void PopIn(Transform t, float delay)
        {
            if (t == null) return;
            t.localScale = Vector3.zero;
            t.DOScale(1f, 0.35f).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        private void OpenShop()
        {
            if (shop != null) shop.Open();
        }

        private void OpenOptions()
        {
            if (options != null) options.Open();
        }

        private void StartGame()
        {
            SaveSlots.Touch(); // an empty slot becomes a new game

            if (Application.CanStreamedLevelBeLoaded(gameSceneName))
            {
                SceneManager.LoadScene(gameSceneName);
            }
            else
            {
                Debug.LogError("[HAZEBUSTER] The scene \"" + gameSceneName + "\" is not in the Build Profiles scene list, so START cannot load it.");
            }
        }

        private void AskToQuit()
        {
            ConfirmDialog.Show(root,
                "QUIT GAME?",
                "Are you sure you want to quit?\nYour saves are kept.",
                "QUIT", "CANCEL", new Color(0.7f, 0.2f, 0.2f, 1f),
                QuitGame);
        }

        private void QuitGame()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

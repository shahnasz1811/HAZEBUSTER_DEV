using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using HazeBuster.Core;
using HazeBuster.Player;
using HazeBuster.Upgrades;
using HazeBuster.Boss;
using HazeBuster.MetaProgression;

namespace HazeBuster.UI
{
    /// <summary>
    /// Master UI Manager for HAZEBUSTER.
    /// Manages the HUD (Health, EXP, Survival Clock, Dash), Level-Up 3-Card Modal,
    /// Game Over screen, Victory screen, Boss Health bar, and the Meta-Progression Shop.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Player References")]
        public PlayerHealth playerHealth;
        public PlayerExperience playerExperience;
        public PlayerController playerController;

        [Header("HUD Elements")]
        public Slider healthSlider;
        public Text healthText;
        public Slider expSlider;
        public Text levelText;
        public Text timerText;
        public Text dewCountText;
        public Text dashText;

        [Header("Boss HUD")]
        public GameObject bossBarContainer;
        public Slider bossHealthSlider;
        public Text bossNameText;

        [Header("Level Up Modal")]
        public GameObject levelUpPanel;
        public UpgradeCardUI[] upgradeCards = new UpgradeCardUI[3];

        [Header("Reroll Button (created automatically under the cards when left empty)")]
        public Button rerollButton;
        public Text rerollText;

        [Header("Game Over & Victory Panels")]
        public GameObject gameOverPanel;
        public Text gameOverCreditsText;
        public Button gameOverRestartBtn;

        public GameObject victoryPanel;
        public Text victoryCreditsText;
        public Button victoryRestartBtn;

        [Header("Meta-Progression Shop Panel (Optional Hub)")]
        public GameObject metaShopPanel;
        public Text shopEcoCreditsText;

        private void Awake()
        {
            // Scene-scoped singleton ("latest wins"): a Retry reloads the scene with a fresh UI.
            if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            // Unsubscribe so a destroyed UI is never called by objects that outlive it.
            if (playerHealth != null) playerHealth.OnHealthChanged -= UpdateHealthBar;
            if (playerExperience != null) playerExperience.OnExperienceChanged -= UpdateExpBar;
            if (UpgradeManager.Instance != null) UpgradeManager.Instance.OnUpgradeSelectionReady -= ShowLevelUpPanel;
            if (GameManager.Instance != null) GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void Start()
        {
            FindPlayerReferences();

            // Hook into player events
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += UpdateHealthBar;
                UpdateHealthBar(playerHealth.currentHealth, playerHealth.maxHealth);
            }
            if (playerExperience != null)
            {
                playerExperience.OnExperienceChanged += UpdateExpBar;
                UpdateExpBar(playerExperience.currentExp, playerExperience.expToNextLevel, playerExperience.currentLevel);
            }

            // Hook into UpgradeManager
            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.OnUpgradeSelectionReady += ShowLevelUpPanel;
            }

            // Hook into GameManager state
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            }

            // Button listeners
            if (gameOverRestartBtn != null)
            {
                gameOverRestartBtn.onClick.AddListener(() => GameManager.Instance?.RestartRun());
            }
            if (victoryRestartBtn != null)
            {
                victoryRestartBtn.onClick.AddListener(() => GameManager.Instance?.RestartRun());
            }

            // Initial panel states
            if (levelUpPanel != null) levelUpPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (bossBarContainer != null) bossBarContainer.SetActive(false);
            if (metaShopPanel != null) metaShopPanel.SetActive(false);

            EnsureRerollButton();
        }

        private int lastShownLevel = 0;

        private void FindPlayerReferences()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                if (playerHealth == null) playerHealth = player.GetComponent<PlayerHealth>();
                if (playerExperience == null) playerExperience = player.GetComponent<PlayerExperience>();
                if (playerController == null) playerController = player.GetComponent<PlayerController>();
            }
        }

        private void Update()
        {
            UpdateHUDTimer();
            UpdateDashIndicator();
            UpdateDewCount();
            CheckBossHUD();

#if ENABLE_LEGACY_INPUT_MANAGER
            // R rerolls the cards while the level-up menu is open.
            if (levelUpPanel != null && levelUpPanel.activeSelf && Input.GetKeyDown(KeyCode.R))
            {
                OnRerollClicked();
            }
#endif
        }

        private void UpdateHUDTimer()
        {
            if (timerText != null && GameManager.Instance != null)
            {
                float t = GameManager.Instance.currentRunTimer;
                int minutes = Mathf.FloorToInt(t / 60f);
                int seconds = Mathf.FloorToInt(t % 60f);
                timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            }
        }

        private void UpdateDashIndicator()
        {
            if (dashText != null && playerController != null)
            {
                dashText.text = $"Dash: {playerController.currentDashCharges} / {playerController.maxDashCharges}";
            }
        }

        private void UpdateDewCount()
        {
            if (dewCountText != null && GameManager.Instance != null)
            {
                dewCountText.text = $"Dew: {GameManager.Instance.totalDewCollected}";
            }
        }

        private void UpdateHealthBar(float current, float max)
        {
            if (healthSlider != null)
            {
                // Smooth slide (unscaled time, so the final hit still animates at game over).
                healthSlider.DOKill();
                healthSlider.DOValue(Mathf.Clamp01(current / max), 0.2f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(healthSlider.gameObject);
            }
            if (healthText != null)
            {
                healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
            }
        }

        private void UpdateExpBar(int currentExp, int expToNext, int level)
        {
            if (expSlider != null)
            {
                float target = Mathf.Clamp01((float)currentExp / expToNext);
                expSlider.DOKill();
                if (target < expSlider.value)
                {
                    expSlider.value = target; // level-up reset: jump back instead of sliding backwards
                }
                else
                {
                    expSlider.DOValue(target, 0.15f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(expSlider.gameObject);
                }
            }
            if (levelText != null)
            {
                levelText.text = $"Lv. {level}";
                if (level != lastShownLevel && lastShownLevel > 0)
                {
                    levelText.transform.DOKill(true);
                    levelText.transform.DOPunchScale(Vector3.one * 0.3f, 0.35f, 6, 0.5f).SetUpdate(true).SetLink(levelText.gameObject);
                }
                lastShownLevel = level;
            }
        }

        private void CheckBossHUD()
        {
            if (FireBoss.Instance != null)
            {
                if (bossBarContainer != null && !bossBarContainer.activeSelf)
                {
                    bossBarContainer.SetActive(true);
                    if (bossNameText != null) bossNameText.text = FireBoss.Instance.enemyName;
                }
                if (bossHealthSlider != null)
                {
                    bossHealthSlider.value = Mathf.Clamp01(FireBoss.Instance.currentHealth / FireBoss.Instance.maxHealth);
                }
            }
            else
            {
                if (bossBarContainer != null && bossBarContainer.activeSelf)
                {
                    bossBarContainer.SetActive(false);
                }
            }
        }

        private bool HasUsableLevelUpCards()
        {
            if (levelUpPanel == null || upgradeCards == null) return false;
            for (int i = 0; i < upgradeCards.Length; i++)
            {
                if (upgradeCards[i] != null) return true;
            }
            return false;
        }

        private void ShowLevelUpPanel(List<UpgradeOffer> upgrades)
        {
            if (!HasUsableLevelUpCards())
            {
                // Safety net: the game is already paused, so with no cards to click it would stay frozen forever.
                Debug.LogError("[HAZEBUSTER] The Level-Up menu is not set up (UIManager has no Level Up Panel or no Upgrade Cards). " +
                               "Run HazeBuster > Create Complete Game UI & Level-Up Menu, then save the scene. " +
                               "The first upgrade is picked automatically so the game does not freeze.");
                if (upgrades != null && upgrades.Count > 0 && UpgradeManager.Instance != null)
                {
                    UpgradeManager.Instance.ApplySelectedUpgrade(upgrades[0]);
                }
                return;
            }

            if (levelUpPanel != null)
            {
                levelUpPanel.SetActive(true);

                for (int i = 0; i < upgradeCards.Length; i++)
                {
                    if (i < upgrades.Count && upgradeCards[i] != null)
                    {
                        upgradeCards[i].gameObject.SetActive(true);
                        upgradeCards[i].SetupCard(upgrades[i]);
                    }
                    else if (upgradeCards[i] != null)
                    {
                        upgradeCards[i].gameObject.SetActive(false);
                    }
                }

                RefreshRerollButton();
            }
        }

        // ------------------------------------------------------------------ reroll button

        /// <summary>Builds the Reroll button under the cards if the scene does not have one.</summary>
        private void EnsureRerollButton()
        {
            if (levelUpPanel == null) return;

            if (rerollButton == null)
            {
                Vector2 size = new Vector2(440f, 84f);
                rerollButton = RuntimeUI.CreateButton(levelUpPanel.transform, "RerollButton", "REROLL", size,
                    new Color(0.22f, 0.4f, 0.7f, 1f), OnRerollClicked);
                RuntimeUI.Center(rerollButton.GetComponent<RectTransform>(), size, new Vector2(0f, -335f));
            }
            else
            {
                rerollButton.onClick.AddListener(OnRerollClicked);
            }

            if (rerollText == null)
            {
                rerollText = rerollButton.GetComponentInChildren<Text>();
            }
            if (rerollText != null) rerollText.fontSize = 36;
        }

        private void OnRerollClicked()
        {
            if (UpgradeManager.Instance != null)
            {
                UpgradeManager.Instance.TryReroll();
            }
        }

        private void RefreshRerollButton()
        {
            if (rerollButton == null) return;

            UpgradeManager manager = UpgradeManager.Instance;
            int left = manager != null ? manager.RerollsRemaining : 0;
            bool canReroll = manager != null && manager.CanReroll;

            rerollButton.gameObject.SetActive(true);
            rerollButton.interactable = canReroll;
            if (rerollText != null)
            {
                if (left <= 0) rerollText.text = "NO REROLLS LEFT";
                else if (!canReroll) rerollText.text = "NO OTHER CARDS  (" + left + ")";
                else rerollText.text = "REROLL  (" + left + ")   [R]";
            }
        }

        private void HandleGameStateChanged(GameManager.GameState state)
        {
            if (state == GameManager.GameState.Playing)
            {
                if (levelUpPanel != null) levelUpPanel.SetActive(false);
            }
            else if (state == GameManager.GameState.GameOver)
            {
                // The runtime end screen has the GAME OVER text plus Restart and Home buttons.
                int dewForCredits = GameManager.Instance != null ? GameManager.Instance.totalDewCollected : 0;
                EndScreen.Show("GAME OVER", new Color(1f, 0.25f, 0.2f), "Dew harvested: +" + dewForCredits + " Eco-Credits");
                if (false && gameOverPanel != null)
                {
                    gameOverPanel.SetActive(true);
                    if (gameOverCreditsText != null && GameManager.Instance != null)
                    {
                        gameOverCreditsText.text = $"Dew Harvested: +{GameManager.Instance.totalDewCollected} Eco-Credits";
                    }
                }
            }
            else if (state == GameManager.GameState.Victory)
            {
                int dewForVictory = GameManager.Instance != null ? GameManager.Instance.totalDewCollected : 0;
                EndScreen.Show("VICTORY", new Color(0.4f, 1f, 0.55f), "Wildfire defeated! +" + (dewForVictory + 100) + " Eco-Credits");
                if (false && victoryPanel != null)
                {
                    victoryPanel.SetActive(true);
                    if (victoryCreditsText != null && GameManager.Instance != null)
                    {
                        victoryCreditsText.text = $"Wildfire Defeated! +{GameManager.Instance.totalDewCollected + 100} Eco-Credits";
                    }
                }
            }
        }

        // --- Meta Shop Interaction ---
        public void ToggleMetaShop()
        {
            if (metaShopPanel != null)
            {
                bool active = !metaShopPanel.activeSelf;
                metaShopPanel.SetActive(active);
                RefreshMetaShopUI();
            }
        }

        public void RefreshMetaShopUI()
        {
            if (shopEcoCreditsText != null && MetaProgressionManager.Instance != null)
            {
                shopEcoCreditsText.text = $"Eco-Credits: {MetaProgressionManager.Instance.totalEcoCredits}";
            }
        }

        public void BuyMetaUpgrade(string upgradeName)
        {
            if (MetaProgressionManager.Instance != null)
            {
                if (MetaProgressionManager.Instance.TryPurchaseUpgrade(upgradeName))
                {
                    RefreshMetaShopUI();
                    Debug.Log($"[MetaShop] Purchased {upgradeName}!");
                }
            }
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HazeBuster.Core
{
    /// <summary>
    /// Master controller for game state, run timer, score, and game over / victory flow.
    /// Designed for beginners: clean, well-commented, and easily accessible via GameManager.Instance.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum GameState
        {
            Playing,
            LevelingUp,
            Paused,
            GameOver,
            Victory,
            Cutscene // boss intro and death scenes: the world is frozen, the scene plays on unscaled time
        }

        [Header("State")]
        [Tooltip("Current state of the game loop.")]
        public GameState currentState = GameState.Playing;

        [Header("Survival Run Timer")]
        [Tooltip("Total run time required to summon the final Fire Boss (in seconds). E.g. 600 = 10 minutes.")]
        public float runDurationToBoss = 300f; // 5 minutes default for testing, scalable in Inspector
        public float currentRunTimer = 0f;
        public bool isBossSpawned = false;

        [Header("Session Stats")]
        public int totalDewCollected = 0;
        public int enemiesExtinguished = 0;

        public event Action<GameState> OnGameStateChanged;

        // Set once the run has been won or lost, so credits are never awarded twice.
        private bool runEnded = false;

        private void Awake()
        {
            // Scene-scoped singleton ("latest wins"): every run lives in its own scene load, so a Retry
            // builds a brand-new GameManager and the old one disappears with its scene.
            // Only a duplicate in the SAME scene is removed.
            if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            SetState(GameState.Playing);
        }

        private void Update()
        {
            if (currentState == GameState.Playing)
            {
                currentRunTimer += Time.deltaTime;

                // Check if time has come to summon the final Fire Boss
                if (currentRunTimer >= runDurationToBoss && !isBossSpawned)
                {
                    TriggerBossEncounter();
                }

                // Pause toggle
                if (Utility.InputHelper.IsPausePressed())
                {
                    TogglePause();
                }
            }
            else if (currentState == GameState.Paused)
            {
                if (Utility.InputHelper.IsPausePressed())
                {
                    TogglePause();
                }
            }
        }

        public void SetState(GameState newState)
        {
            currentState = newState;

            switch (newState)
            {
                case GameState.Playing:
                    Time.timeScale = 1f;
                    break;
                case GameState.LevelingUp:
                case GameState.Cutscene:
                case GameState.Paused:
                case GameState.GameOver:
                case GameState.Victory:
                    Time.timeScale = 0f;
                    break;
            }

            OnGameStateChanged?.Invoke(currentState);
        }

        public void TogglePause()
        {
            if (currentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
            else if (currentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        public void RegisterDewPickup(int amount)
        {
            totalDewCollected += amount;
        }

        public void RegisterEnemyDefeated()
        {
            enemiesExtinguished++;
        }

        private void TriggerBossEncounter()
        {
            isBossSpawned = true;
            Debug.Log("<color=orange>[HAZEBUSTER] Alert! The Mega Wildfire Boss has awakened!</color>");
            Enemies.EnemySpawner spawner = FindFirstObjectByType<Enemies.EnemySpawner>();
            if (spawner != null)
            {
                spawner.SpawnFireBoss();
            }
        }

        public void TriggerVictory()
        {
            if (runEnded) return;
            runEnded = true;
            Debug.Log("<color=green>[HAZEBUSTER] VICTORY! The Peatland Wildfire has been extinguished!</color>");
            // Award meta-currency
            MetaProgression.SaveSlots.RecordRun(currentRunTimer, true, totalDewCollected);
            MetaProgression.MetaProgressionManager.Instance?.AddEcoCredits(totalDewCollected + 100);
            SetState(GameState.Victory);
        }

        public void TriggerGameOver()
        {
            if (runEnded) return;
            runEnded = true;
            Debug.Log("<color=red>[HAZEBUSTER] Mission Failed. The haze consumed the peatland.</color>");
            // Save whatever credits the player harvested before falling
            MetaProgression.SaveSlots.RecordRun(currentRunTimer, false, totalDewCollected);
            MetaProgression.MetaProgressionManager.Instance?.AddEcoCredits(totalDewCollected);
            SetState(GameState.GameOver);
        }

        /// <summary>Name of the home screen scene. It must be in the Build Profiles scene list.</summary>
        public const string HomeSceneName = "MainMenu";

        /// <summary>Goes back to the home screen. Falls back to a restart if there is no MainMenu scene.</summary>
        public void GoHome()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(HomeSceneName))
            {
                SceneManager.LoadScene(HomeSceneName);
            }
            else
            {
                Debug.LogWarning("[HAZEBUSTER] No scene named \"" + HomeSceneName + "\" in the Build Profiles scene list, so Home restarts the run instead.");
                RestartRun();
            }
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}

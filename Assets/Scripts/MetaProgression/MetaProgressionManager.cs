using System;
using UnityEngine;

namespace HazeBuster.MetaProgression
{
    /// <summary>
    /// Manages persistent meta-progression saved between runs using PlayerPrefs.
    /// Tracks permanent Eco-Credits collected and unlocks base stat upgrades:
    /// Move Speed, Max Health, Dash Cooldown, Water Fire Rate, Vision Reach, Dew Magnet and Rerolls.
    ///
    /// Everything is saved in the ACTIVE SAVE SLOT picked on the main menu (see SaveSlots), so the three
    /// saves keep their own credits and upgrades. Eco-Credits are earned at the end of every run from the
    /// dew collected (see GameManager) and spent in the main menu's upgrade shop.
    /// </summary>
    public class MetaProgressionManager : MonoBehaviour
    {
        public static MetaProgressionManager Instance { get; private set; }

        [Header("Persistent Currency")]
        public int totalEcoCredits = 0;

        [Header("Meta Levels (0 to 5)")]
        public int moveSpeedLvl = 0;
        public int maxHealthLvl = 0;
        public int dashCdLvl = 0;
        public int waterFrLvl = 0;
        public int visionLvl = 0;
        public int magnetLvl = 0;
        public int rerollLvl = 0;

        public const int MAX_META_LEVEL = 5;

        public event Action OnMetaCreditsChanged;

        private void Awake()
        {
            // Scene-scoped singleton ("latest wins"). Saved progress lives in PlayerPrefs, so a fresh manager
            // after a Retry simply reloads it. DontDestroyOnLoad was removed on purpose: this component shares
            // the _GameManagers object with the GameManager, spawner and upgrade manager, and keeping that
            // object alive carried a stale run into the next one.
            if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            LoadProgress();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Reads the active save slot. Call again after the active slot changes.</summary>
        public void LoadProgress()
        {
            int slot = SaveSlots.ActiveSlot;
            totalEcoCredits = PlayerPrefs.GetInt(SaveSlots.Key(slot, SaveSlots.EcoCredits), 0);
            moveSpeedLvl = PlayerPrefs.GetInt(SaveSlots.Key(slot, SaveSlots.MoveSpeedLvl), 0);
            maxHealthLvl = PlayerPrefs.GetInt(SaveSlots.Key(slot, SaveSlots.MaxHealthLvl), 0);
            dashCdLvl = PlayerPrefs.GetInt(SaveSlots.Key(slot, SaveSlots.DashCdLvl), 0);
            waterFrLvl = PlayerPrefs.GetInt(SaveSlots.Key(slot, SaveSlots.WaterFrLvl), 0);
            visionLvl = PlayerPrefs.GetInt(SaveSlots.Key(slot, SaveSlots.VisionLvl), 0);
            magnetLvl = PlayerPrefs.GetInt(SaveSlots.Key(slot, SaveSlots.MagnetLvl), 0);
            rerollLvl = PlayerPrefs.GetInt(SaveSlots.Key(slot, SaveSlots.RerollLvl), 0);
            OnMetaCreditsChanged?.Invoke();
        }

        /// <summary>Writes the active save slot (and marks an empty slot as a real save).</summary>
        public void SaveProgress()
        {
            int slot = SaveSlots.ActiveSlot;
            PlayerPrefs.SetInt(SaveSlots.Key(slot, SaveSlots.EcoCredits), totalEcoCredits);
            PlayerPrefs.SetInt(SaveSlots.Key(slot, SaveSlots.MoveSpeedLvl), moveSpeedLvl);
            PlayerPrefs.SetInt(SaveSlots.Key(slot, SaveSlots.MaxHealthLvl), maxHealthLvl);
            PlayerPrefs.SetInt(SaveSlots.Key(slot, SaveSlots.DashCdLvl), dashCdLvl);
            PlayerPrefs.SetInt(SaveSlots.Key(slot, SaveSlots.WaterFrLvl), waterFrLvl);
            PlayerPrefs.SetInt(SaveSlots.Key(slot, SaveSlots.VisionLvl), visionLvl);
            PlayerPrefs.SetInt(SaveSlots.Key(slot, SaveSlots.MagnetLvl), magnetLvl);
            PlayerPrefs.SetInt(SaveSlots.Key(slot, SaveSlots.RerollLvl), rerollLvl);
            PlayerPrefs.Save();
            SaveSlots.Touch();
            OnMetaCreditsChanged?.Invoke();
        }

        public void AddEcoCredits(int amount)
        {
            totalEcoCredits += amount;
            SaveProgress();
        }

        public int GetUpgradeCost(int currentLevel)
        {
            // Scaling cost: 20 -> 50 -> 100 -> 180 -> 300
            int[] costs = { 20, 50, 100, 180, 300 };
            if (currentLevel >= MAX_META_LEVEL) return 999999;
            return costs[Mathf.Clamp(currentLevel, 0, costs.Length - 1)];
        }

        public bool TryPurchaseUpgrade(string upgradeName)
        {
            int currentLvl = 0;
            switch (upgradeName)
            {
                case "MoveSpeed": currentLvl = moveSpeedLvl; break;
                case "MaxHealth": currentLvl = maxHealthLvl; break;
                case "DashCooldown": currentLvl = dashCdLvl; break;
                case "WaterFireRate": currentLvl = waterFrLvl; break;
                case "VisionRadius": currentLvl = visionLvl; break;
                case "MagnetRadius": currentLvl = magnetLvl; break;
                case "Rerolls": currentLvl = rerollLvl; break;
                default: return false;
            }

            if (currentLvl >= MAX_META_LEVEL) return false;

            int cost = GetUpgradeCost(currentLvl);
            if (totalEcoCredits >= cost)
            {
                totalEcoCredits -= cost;
                switch (upgradeName)
                {
                    case "MoveSpeed": moveSpeedLvl++; break;
                    case "MaxHealth": maxHealthLvl++; break;
                    case "DashCooldown": dashCdLvl++; break;
                    case "WaterFireRate": waterFrLvl++; break;
                    case "VisionRadius": visionLvl++; break;
                    case "MagnetRadius": magnetLvl++; break;
                    case "Rerolls": rerollLvl++; break;
                }
                SaveProgress();
                return true;
            }

            return false;
        }

        // --- Bonus Calculations applied in run ---
        public float GetMoveSpeedBonus() => moveSpeedLvl * 0.35f;
        public float GetMaxHealthBonus() => maxHealthLvl * 20f;
        public float GetDashCooldownReduction() => dashCdLvl * 0.15f;
        public float GetWaterFireRateBonus() => waterFrLvl * 0.4f;
        public float GetVisionRadiusBonus() => visionLvl * 0.8f;
        public float GetMagnetRadiusBonus() => magnetLvl * 0.8f;
        /// <summary>Extra rerolls at the start of every run (+1 per level).</summary>
        public int GetRerollBonus() => rerollLvl;

        [ContextMenu("Reset Active Save Slot")]
        public void ResetSaveData()
        {
            // Only wipes the active slot (credits, upgrades and stats). Other slots and the options stay.
            SaveSlots.DeleteSlot(SaveSlots.ActiveSlot);
            LoadProgress();
            Debug.Log("[HAZEBUSTER] The active save slot was reset to zero.");
        }
    }
}

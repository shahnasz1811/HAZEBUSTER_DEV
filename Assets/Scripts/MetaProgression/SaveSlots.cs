using System;
using UnityEngine;

namespace HazeBuster.MetaProgression
{
    /// <summary>What one save slot looks like from the outside. Used by the slot cards on the main menu.</summary>
    public struct SlotInfo
    {
        public int slot;          // 0 to 2
        public bool used;         // false = empty slot, nothing saved yet
        public int ecoCredits;
        public int upgradeLevels; // all permanent upgrade levels added up
        public int runs;
        public int wins;
        public float bestTime;    // longest survival time, in seconds
        public int totalDew;      // dew collected over every run in this slot
        public string lastPlayed;
    }

    /// <summary>
    /// The three save slots. Each slot keeps its own Eco-Credits, permanent upgrade levels and run stats in
    /// PlayerPrefs, under keys that start with the slot number (HB_S1_..., HB_S2_..., HB_S3_...).
    ///
    /// ActiveSlot is the slot picked on the main menu. The game scene and the upgrade shop both read and write
    /// that slot only, so the three saves never mix. Options are not per slot (see GameSettings).
    ///
    /// Saves from before the slots existed (the old single "HB_EcoCredits..." keys) are moved into slot 1 the
    /// first time this runs, so nobody loses their progress.
    /// </summary>
    public static class SaveSlots
    {
        public const int SlotCount = 3;

        private const string KeyActive = "HB_ActiveSlot";
        private const string KeyMigrated = "HB_SavesMigrated";

        // The names saved for every slot. The upgrade levels keep the names the old single save used.
        public const string EcoCredits = "EcoCredits";
        public const string MoveSpeedLvl = "MoveSpeed_Lvl";
        public const string MaxHealthLvl = "MaxHealth_Lvl";
        public const string DashCdLvl = "DashCD_Lvl";
        public const string WaterFrLvl = "WaterFR_Lvl";
        public const string VisionLvl = "Vision_Lvl";
        public const string MagnetLvl = "Magnet_Lvl";
        public const string RerollLvl = "Reroll_Lvl";

        private const string Created = "Created";
        private const string Runs = "Runs";
        private const string Wins = "Wins";
        private const string BestTime = "BestTime";
        private const string TotalDew = "TotalDew";
        private const string LastPlayed = "LastPlayed";

        private static readonly string[] LevelNames =
        {
            MoveSpeedLvl, MaxHealthLvl, DashCdLvl, WaterFrLvl, VisionLvl, MagnetLvl, RerollLvl
        };

        private static readonly string[] AllNames =
        {
            EcoCredits, MoveSpeedLvl, MaxHealthLvl, DashCdLvl, WaterFrLvl, VisionLvl, MagnetLvl, RerollLvl,
            Created, Runs, Wins, BestTime, TotalDew, LastPlayed
        };

        // ------------------------------------------------------------------ active slot

        /// <summary>The slot the game is playing and the shop is editing (0 to 2).</summary>
        public static int ActiveSlot
        {
            get
            {
                EnsureMigrated();
                return Mathf.Clamp(PlayerPrefs.GetInt(KeyActive, 0), 0, SlotCount - 1);
            }
            set
            {
                PlayerPrefs.SetInt(KeyActive, Mathf.Clamp(value, 0, SlotCount - 1));
                PlayerPrefs.Save();
            }
        }

        /// <summary>The PlayerPrefs key for a saved value of the ACTIVE slot.</summary>
        public static string Key(string name)
        {
            return Key(ActiveSlot, name);
        }

        public static string Key(int slot, string name)
        {
            return "HB_S" + (slot + 1) + "_" + name;
        }

        // ------------------------------------------------------------------ reading

        public static bool IsUsed(int slot)
        {
            EnsureMigrated();
            return PlayerPrefs.GetInt(Key(slot, Created), 0) == 1;
        }

        public static SlotInfo GetInfo(int slot)
        {
            EnsureMigrated();

            SlotInfo info = new SlotInfo();
            info.slot = slot;
            info.used = IsUsed(slot);
            info.ecoCredits = PlayerPrefs.GetInt(Key(slot, EcoCredits), 0);
            info.runs = PlayerPrefs.GetInt(Key(slot, Runs), 0);
            info.wins = PlayerPrefs.GetInt(Key(slot, Wins), 0);
            info.bestTime = PlayerPrefs.GetFloat(Key(slot, BestTime), 0f);
            info.totalDew = PlayerPrefs.GetInt(Key(slot, TotalDew), 0);
            info.lastPlayed = PlayerPrefs.GetString(Key(slot, LastPlayed), "");

            for (int i = 0; i < LevelNames.Length; i++)
            {
                info.upgradeLevels += PlayerPrefs.GetInt(Key(slot, LevelNames[i]), 0);
            }
            return info;
        }

        // ------------------------------------------------------------------ writing

        /// <summary>
        /// Marks the active slot as a real save (an empty slot becomes a new game) and stamps the date.
        /// Called when the game starts and whenever the slot's progress is saved.
        /// </summary>
        public static void Touch()
        {
            int slot = ActiveSlot;
            PlayerPrefs.SetInt(Key(slot, Created), 1);
            PlayerPrefs.SetString(Key(slot, LastPlayed), DateTime.Now.ToString("dd MMM yyyy"));
            PlayerPrefs.Save();
        }

        /// <summary>Adds one finished run (win or loss) to the active slot's stats.</summary>
        public static void RecordRun(float survivedSeconds, bool won, int dewCollected)
        {
            int slot = ActiveSlot;
            PlayerPrefs.SetInt(Key(slot, Runs), PlayerPrefs.GetInt(Key(slot, Runs), 0) + 1);
            if (won)
            {
                PlayerPrefs.SetInt(Key(slot, Wins), PlayerPrefs.GetInt(Key(slot, Wins), 0) + 1);
            }
            PlayerPrefs.SetInt(Key(slot, TotalDew), PlayerPrefs.GetInt(Key(slot, TotalDew), 0) + Mathf.Max(0, dewCollected));

            float best = PlayerPrefs.GetFloat(Key(slot, BestTime), 0f);
            if (survivedSeconds > best)
            {
                PlayerPrefs.SetFloat(Key(slot, BestTime), survivedSeconds);
            }
            Touch();
        }

        /// <summary>Wipes one slot completely: credits, upgrades and stats. It becomes an empty slot again.</summary>
        public static void DeleteSlot(int slot)
        {
            EnsureMigrated();
            for (int i = 0; i < AllNames.Length; i++)
            {
                PlayerPrefs.DeleteKey(Key(slot, AllNames[i]));
            }
            PlayerPrefs.Save();
        }

        // ------------------------------------------------------------------ old single save

        private static bool migrationChecked;

        /// <summary>Moves a save from before the slots existed into slot 1. Does nothing after the first time.</summary>
        private static void EnsureMigrated()
        {
            if (migrationChecked) return;
            migrationChecked = true;

            if (PlayerPrefs.GetInt(KeyMigrated, 0) == 1) return;

            bool movedAnything = false;
            for (int i = 0; i < LevelNames.Length + 1; i++)
            {
                string name = i == 0 ? EcoCredits : LevelNames[i - 1];
                string oldKey = "HB_" + name;
                if (!PlayerPrefs.HasKey(oldKey)) continue;

                PlayerPrefs.SetInt(Key(0, name), PlayerPrefs.GetInt(oldKey, 0));
                PlayerPrefs.DeleteKey(oldKey);
                movedAnything = true;
            }

            if (movedAnything)
            {
                PlayerPrefs.SetInt(Key(0, Created), 1);
                PlayerPrefs.SetString(Key(0, LastPlayed), DateTime.Now.ToString("dd MMM yyyy"));
            }
            PlayerPrefs.SetInt(KeyMigrated, 1);
            PlayerPrefs.Save();
        }

        // Static fields survive a play session when Domain Reload is switched off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            migrationChecked = false;
        }
    }
}

using UnityEngine;

namespace HazeBuster.Upgrades
{
    /// <summary>
    /// Holds the five rank style assets and rolls a random rank by their weights.
    /// The game loads it from Resources (Assets/Resources/HazeBusterUpgradeRanks.asset). If that asset or any
    /// slot is missing, the built-in default look for that rank is used, so the cards always work.
    /// </summary>
    [CreateAssetMenu(fileName = "HazeBusterUpgradeRanks", menuName = "HazeBuster/Upgrade Rank Library")]
    public class UpgradeRankLibrary : ScriptableObject
    {
        public const string ResourceName = "HazeBusterUpgradeRanks";

        public UpgradeRankStyle common;
        public UpgradeRankStyle uncommon;
        public UpgradeRankStyle rare;
        public UpgradeRankStyle epic;
        public UpgradeRankStyle legendary;

        private static UpgradeRankLibrary instance;
        private static UpgradeRankStyle[] fallbackStyles;

        // Static fields can survive a play session when Domain Reload is switched off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            fallbackStyles = null;
        }

        public static UpgradeRankLibrary Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Resources.Load<UpgradeRankLibrary>(ResourceName);
                    if (instance == null)
                    {
                        instance = CreateInstance<UpgradeRankLibrary>(); // empty: every rank uses its default look
                    }
                }
                return instance;
            }
        }

        public UpgradeRankStyle GetStyle(UpgradeRank rank)
        {
            UpgradeRankStyle style = null;
            switch (rank)
            {
                case UpgradeRank.Common: style = common; break;
                case UpgradeRank.Uncommon: style = uncommon; break;
                case UpgradeRank.Rare: style = rare; break;
                case UpgradeRank.Epic: style = epic; break;
                case UpgradeRank.Legendary: style = legendary; break;
            }
            return style != null ? style : GetFallback(rank);
        }

        private static UpgradeRankStyle GetFallback(UpgradeRank rank)
        {
            if (fallbackStyles == null || fallbackStyles.Length != 5 || fallbackStyles[0] == null)
            {
                fallbackStyles = new UpgradeRankStyle[5];
                for (int i = 0; i < 5; i++)
                {
                    fallbackStyles[i] = UpgradeRankStyle.CreateDefault((UpgradeRank)i);
                }
            }
            return fallbackStyles[(int)rank];
        }

        /// <summary>Picks a rank at random, using each style's Roll Weight.</summary>
        public UpgradeRank RollRank()
        {
            float total = 0f;
            for (int i = 0; i < 5; i++)
            {
                total += Mathf.Max(0f, GetStyle((UpgradeRank)i).rollWeight);
            }
            if (total <= 0f) return UpgradeRank.Common;

            float roll = Random.value * total;
            for (int i = 0; i < 5; i++)
            {
                roll -= Mathf.Max(0f, GetStyle((UpgradeRank)i).rollWeight);
                if (roll <= 0f) return (UpgradeRank)i;
            }
            return UpgradeRank.Common;
        }
    }
}

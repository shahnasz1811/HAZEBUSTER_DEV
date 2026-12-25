using UnityEngine;

namespace HazeBuster.Upgrades
{
    /// <summary>
    /// Everything that makes ONE rank of upgrade card look and feel different: how often it appears, how strong
    /// it is, and its colours, sprites, glow and extra decoration. There is one asset per rank in
    /// Assets/Resources/UpgradeRanks, so each rank can be restyled on its own without touching code.
    /// Create more with Right Click > Create > HazeBuster > Upgrade Rank Style.
    /// </summary>
    [CreateAssetMenu(fileName = "Rank_New", menuName = "HazeBuster/Upgrade Rank Style")]
    public class UpgradeRankStyle : ScriptableObject
    {
        [Header("Rank")]
        public UpgradeRank rank = UpgradeRank.Common;
        [Tooltip("Text shown at the top of the card.")]
        public string displayName = "COMMON";

        [Header("Rolling & Power")]
        [Tooltip("How often this rank is offered, compared with the other ranks. 60 vs 1 means 60 times more often.")]
        [Min(0f)] public float rollWeight = 60f;
        [Tooltip("Multiplies the upgrade's effect. 1 = normal, 2 = twice as strong.")]
        [Min(0f)] public float effectMultiplier = 1f;

        [Header("Card Background")]
        [Tooltip("Optional. Leave empty for a plain coloured card.")]
        public Sprite backgroundSprite;
        public Color backgroundColor = new Color(0.15f, 0.22f, 0.25f, 0.95f);

        [Header("Card Frame")]
        [Tooltip("Optional frame image drawn over the card edge (use a 9-sliced sprite). Leave empty to use a coloured outline.")]
        public Sprite frameSprite;
        public Color frameColor = Color.white;
        [Tooltip("Outline thickness in pixels, used when there is no frame sprite.")]
        [Min(0f)] public float outlineThickness = 3f;

        [Header("Text Colours")]
        public Color labelColor = Color.white;
        public Color titleColor = new Color(1f, 0.9f, 0.3f);
        public Color descriptionColor = Color.white;

        [Header("Glow")]
        [Tooltip("Optional glow sprite. Leave empty for a soft round glow. Set the colour's alpha to 0 for no glow.")]
        public Sprite glowSprite;
        public Color glowColor = new Color(1f, 1f, 1f, 0f);
        [Tooltip("How much larger than the card the glow is.")]
        [Min(1f)] public float glowSize = 1.35f;
        public bool pulseGlow = false;
        [Min(0.1f)] public float pulseSpeed = 1.5f;

        [Header("Animation")]
        [Min(1f)] public float hoverScale = 1.06f;

        [Header("Extra Decoration")]
        [Tooltip("Optional UI prefab (shine, sparkles, corner ornaments...) placed on top of the card. It is created for every card of this rank.")]
        public GameObject decorationPrefab;

        /// <summary>
        /// The built-in look for a rank. Used when the rank assets have not been created yet, and as the
        /// starting values of the assets the editor tool creates.
        /// </summary>
        public static UpgradeRankStyle CreateDefault(UpgradeRank rank)
        {
            UpgradeRankStyle s = CreateInstance<UpgradeRankStyle>();
            s.rank = rank;
            s.name = "Rank_" + rank;

            switch (rank)
            {
                case UpgradeRank.Uncommon:
                    s.displayName = "UNCOMMON";
                    s.rollWeight = 25f;
                    s.effectMultiplier = 1.25f;
                    s.backgroundColor = new Color(0.11f, 0.25f, 0.17f, 0.95f);
                    s.frameColor = new Color(0.35f, 0.85f, 0.45f, 1f);
                    s.labelColor = new Color(0.45f, 0.95f, 0.55f);
                    s.titleColor = new Color(0.75f, 1f, 0.8f);
                    s.glowColor = new Color(0.3f, 0.9f, 0.4f, 0.16f);
                    break;

                case UpgradeRank.Rare:
                    s.displayName = "RARE";
                    s.rollWeight = 10f;
                    s.effectMultiplier = 1.5f;
                    s.backgroundColor = new Color(0.1f, 0.18f, 0.33f, 0.95f);
                    s.frameColor = new Color(0.3f, 0.6f, 1f, 1f);
                    s.labelColor = new Color(0.45f, 0.7f, 1f);
                    s.titleColor = new Color(0.75f, 0.9f, 1f);
                    s.glowColor = new Color(0.25f, 0.55f, 1f, 0.24f);
                    s.pulseGlow = true;
                    break;

                case UpgradeRank.Epic:
                    s.displayName = "EPIC";
                    s.rollWeight = 4f;
                    s.effectMultiplier = 2f;
                    s.backgroundColor = new Color(0.22f, 0.1f, 0.33f, 0.95f);
                    s.frameColor = new Color(0.78f, 0.4f, 1f, 1f);
                    s.labelColor = new Color(0.85f, 0.55f, 1f);
                    s.titleColor = new Color(0.95f, 0.8f, 1f);
                    s.glowColor = new Color(0.7f, 0.3f, 1f, 0.3f);
                    s.pulseGlow = true;
                    s.pulseSpeed = 1.8f;
                    s.hoverScale = 1.08f;
                    break;

                case UpgradeRank.Legendary:
                    s.displayName = "LEGENDARY";
                    s.rollWeight = 1f;
                    s.effectMultiplier = 3f;
                    s.backgroundColor = new Color(0.33f, 0.21f, 0.05f, 0.97f);
                    s.frameColor = new Color(1f, 0.8f, 0.25f, 1f);
                    s.outlineThickness = 4f;
                    s.labelColor = new Color(1f, 0.85f, 0.3f);
                    s.titleColor = new Color(1f, 0.95f, 0.6f);
                    s.glowColor = new Color(1f, 0.75f, 0.15f, 0.42f);
                    s.pulseGlow = true;
                    s.pulseSpeed = 2.4f;
                    s.hoverScale = 1.1f;
                    break;

                default: // Common
                    s.displayName = "COMMON";
                    s.rollWeight = 60f;
                    s.effectMultiplier = 1f;
                    s.backgroundColor = new Color(0.15f, 0.22f, 0.25f, 0.95f);
                    s.frameColor = new Color(0.6f, 0.66f, 0.7f, 1f);
                    s.labelColor = new Color(0.75f, 0.8f, 0.83f);
                    s.titleColor = new Color(1f, 0.9f, 0.3f);
                    break;
            }
            return s;
        }
    }
}

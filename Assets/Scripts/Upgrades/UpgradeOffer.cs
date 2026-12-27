namespace HazeBuster.Upgrades
{
    /// <summary>
    /// One card as offered to the player. Two kinds:
    ///  - an ordinary upgrade plus the rank it rolled, with the rank-scaled value and card text worked out;
    ///  - a WEAPON card: one step of a weapon's ladder (unlock, upgrades 1 to 5, or the Ultimate). Weapon cards
    ///    have fixed effects, so they do not roll a rank.
    /// </summary>
    public class UpgradeOffer
    {
        public readonly UpgradeData data;
        public readonly UpgradeRank rank;
        public readonly float value;
        public readonly string description;

        /// <summary>Which weapon this card belongs to. None for ordinary upgrade cards.</summary>
        public readonly WeaponKind weaponKind;

        /// <summary>Weapon cards only: 0 = unlock the weapon, 1 to 5 = upgrade, 6 = the Ultimate.</summary>
        public readonly int weaponTier;

        private readonly string title;

        public string Title
        {
            get { return title; }
        }

        public bool IsWeaponCard
        {
            get { return weaponKind != WeaponKind.None; }
        }

        public bool IsNewWeapon
        {
            get { return IsWeaponCard && weaponTier <= 0; }
        }

        public bool IsUltimate
        {
            get { return IsWeaponCard && weaponTier >= WeaponProgression.UltimateTier; }
        }

        /// <summary>An ordinary upgrade card with a rolled rank.</summary>
        public UpgradeOffer(UpgradeData data, UpgradeRank rank)
        {
            this.data = data;
            this.rank = UpgradeRankRules.IsRankable(data) ? rank : UpgradeRank.Common;
            title = data.title;

            float multiplier = UpgradeRankLibrary.Instance.GetStyle(this.rank).effectMultiplier;
            value = UpgradeRankRules.ScaledValue(data, multiplier);
            description = UpgradeRankRules.Describe(data, value, multiplier);
        }

        /// <summary>A weapon card for one step of that weapon's ladder.</summary>
        public UpgradeOffer(UpgradeData data, WeaponKind kind, int tier)
        {
            this.data = data;
            rank = UpgradeRank.Common;
            value = data != null ? data.value : 0f;
            weaponKind = kind;
            weaponTier = tier;

            WeaponProgression.Step step = WeaponProgression.GetStep(kind, tier);
            title = step.title;
            description = step.description;
        }
    }
}

namespace HazeBuster.Upgrades
{
    /// <summary>
    /// One card as offered to the player: an upgrade plus the rank it rolled, with the rank-scaled value
    /// and the matching card text already worked out.
    /// </summary>
    public class UpgradeOffer
    {
        public readonly UpgradeData data;
        public readonly UpgradeRank rank;
        public readonly float value;
        public readonly string description;

        public string Title
        {
            get { return data.title; }
        }

        public UpgradeOffer(UpgradeData data, UpgradeRank rank)
        {
            this.data = data;
            this.rank = UpgradeRankRules.IsRankable(data) ? rank : UpgradeRank.Common;

            float multiplier = UpgradeRankLibrary.Instance.GetStyle(this.rank).effectMultiplier;
            value = UpgradeRankRules.ScaledValue(data, multiplier);
            description = UpgradeRankRules.Describe(data, value, multiplier);
        }
    }
}

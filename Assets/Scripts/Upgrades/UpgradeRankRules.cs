using UnityEngine;

namespace HazeBuster.Upgrades
{
    /// <summary>
    /// Which upgrades can have a rank, how a rank scales their value, and the card text that shows the
    /// scaled numbers.
    /// </summary>
    public static class UpgradeRankRules
    {
        /// <summary>
        /// Unlock cards (weapons, dash evolutions) and "+1 dash charge" do not get stronger with rank,
        /// so they are always Common.
        /// </summary>
        public static bool IsRankable(UpgradeData data)
        {
            if (data == null || !data.canHaveRank || data.isUnlockUpgrade) return false;
            return data.upgradeType != UpgradeType.DashExtraCharge;
        }

        private static bool IsWholeNumber(UpgradeType type)
        {
            return type == UpgradeType.WaterGunMultishot ||
                   type == UpgradeType.WaterGunPierce ||
                   type == UpgradeType.SprinklerNozzles ||
                   type == UpgradeType.DashExtraCharge;
        }

        /// <summary>The upgrade's value after the rank multiplier, rounded or capped where that makes sense.</summary>
        public static float ScaledValue(UpgradeData data, float multiplier)
        {
            float v = data.value * multiplier;

            if (IsWholeNumber(data.upgradeType))
            {
                v = Mathf.Max(1f, Mathf.Floor(v + 0.5f)); // streams, pierces and nozzles come in whole numbers
            }

            // Keep stackable protections below 100 %.
            if (data.upgradeType == UpgradeType.RespiratorMask) v = Mathf.Min(v, 0.5f);
            if (data.upgradeType == UpgradeType.DashCooldown) v = Mathf.Min(v, 0.6f);

            return v;
        }

        private static string Pct(float v)
        {
            return Mathf.RoundToInt(v * 100f) + "%";
        }

        private static string Plural(float v, string singular, string plural)
        {
            return Mathf.RoundToInt(v) == 1 ? singular : plural;
        }

        /// <summary>
        /// Card text with the rank-scaled numbers. Built-in upgrades are written from their type; upgrades made
        /// as assets keep their own text and get a "rank bonus" line.
        /// </summary>
        public static string Describe(UpgradeData data, float value, float multiplier)
        {
            if (!data.autoDescribe)
            {
                if (Mathf.Approximately(multiplier, 1f)) return data.description;
                return data.description + "\n(Rank bonus x" + multiplier.ToString("0.##") + ")";
            }

            int whole = Mathf.RoundToInt(value);
            switch (data.upgradeType)
            {
                case UpgradeType.WaterGunFireRate: return "Increases Water Gun firing speed by +" + Pct(value) + ".";
                case UpgradeType.WaterGunDamage: return "Increases Water Gun droplet damage by +" + Pct(value) + ".";
                case UpgradeType.WaterGunMultishot: return "Adds +" + whole + " additional water " + Plural(value, "stream", "streams") + " in a fan spread.";
                case UpgradeType.WaterGunSize: return "Enlarges water projectiles by +" + Pct(value) + " for easier dousing.";
                case UpgradeType.WaterGunPierce: return "Water droplets pierce through +" + whole + " additional burning " + Plural(value, "enemy", "enemies") + ".";
                case UpgradeType.VisionRadius: return "Expands your vision light circle through the haze by +" + value.ToString("0.0") + "m.";
                case UpgradeType.PickupRange: return "Expands Morning Dew pickup magnet range by +" + value.ToString("0.0") + "m.";
                case UpgradeType.PlayerSpeed: return "Increases Scientist movement speed by +" + Pct(value) + ".";
                case UpgradeType.MaxHealth: return "Increases Max Health by +" + whole + " and heals " + whole + " HP.";
                case UpgradeType.SprinklerFireRate: return "Increases Peat Sprinkler spin and spray speed by +" + Pct(value) + ".";
                case UpgradeType.SprinklerNozzles: return "Adds +" + whole + " additional spray " + Plural(value, "nozzle", "nozzles") + " to the sprinkler.";
                case UpgradeType.FoamBombRadius: return "Increases Foam Bomb puddle radius by +" + value.ToString("0.0") + "m.";
                case UpgradeType.DashCooldown: return "Reduces Dash cooldown by " + Pct(value) + ".";
                case UpgradeType.SuitHeal: return "Instantly restores " + whole + " suit integrity (HP).";
                case UpgradeType.RespiratorMask: return "Smog exposure builds up " + Pct(value) + " slower during haze events.";
                default:
                    return Mathf.Approximately(multiplier, 1f)
                        ? data.description
                        : data.description + "\n(Rank bonus x" + multiplier.ToString("0.##") + ")";
            }
        }
    }
}

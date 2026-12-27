using UnityEngine;

namespace HazeBuster.Upgrades
{
    /// <summary>
    /// The weapon card ladder. Every weapon has 5 upgrade steps, and the 6th card for that weapon is its
    /// ULTIMATE version. The two secondary weapons also have a step 0 that unlocks them.
    ///
    /// This class only holds the card TEXT. The numbers in these texts are applied by each weapon's
    /// ApplyTier() (WaterGun, PeatSprinkler, FoamBombLauncher), so change a number in both places together.
    /// Each Ultimate keeps everything the first five steps gave and adds more on top, so it is always better
    /// than the plain weapon.
    /// </summary>
    public static class WeaponProgression
    {
        /// <summary>Upgrade steps before the Ultimate.</summary>
        public const int UpgradeTiers = 5;

        /// <summary>The 6th step: the Ultimate version.</summary>
        public const int UltimateTier = 6;

        public struct Step
        {
            public string title;
            public string description;

            public Step(string title, string description)
            {
                this.title = title;
                this.description = description;
            }
        }

        public static string DisplayName(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.WaterGun: return "Water Gun";
                case WeaponKind.Sprinkler: return "Peat Sprinkler";
                case WeaponKind.FoamBomb: return "Foam Bomb Mortar";
                default: return "Weapon";
            }
        }

        /// <summary>The colour of this weapon's cards (banner, frame and glow).</summary>
        public static Color AccentColor(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.WaterGun: return new Color(0.35f, 0.75f, 1f, 1f);
                case WeaponKind.Sprinkler: return new Color(0.45f, 0.9f, 0.5f, 1f);
                case WeaponKind.FoamBomb: return new Color(1f, 0.65f, 0.25f, 1f);
                default: return Color.white;
            }
        }

        /// <summary>Title and text of one step. Tier 0 = unlock the weapon, 1-5 = upgrades, 6 = Ultimate.</summary>
        public static Step GetStep(WeaponKind kind, int tier)
        {
            switch (kind)
            {
                case WeaponKind.WaterGun: return WaterGunStep(tier);
                case WeaponKind.Sprinkler: return SprinklerStep(tier);
                case WeaponKind.FoamBomb: return FoamBombStep(tier);
                default: return new Step("Weapon", "");
            }
        }

        private static Step WaterGunStep(int tier)
        {
            switch (tier)
            {
                case 1: return new Step("Rapid Pressure Valve", "Water Gun fires +30% faster.");
                case 2: return new Step("High-Velocity Jet", "Water Gun droplets deal +40% damage.");
                case 3: return new Step("Dual Stream Splitter", "Adds +1 water stream in a fan spread.");
                case 4: return new Step("Drilling Stream", "Droplets pierce +1 enemy and grow +40% larger.");
                case 5: return new Step("Max-Pressure Reservoir", "Water Gun fires +30% faster and deals +30% damage.");
                case 6: return new Step("TSUNAMI CANNON", "ULTIMATE: +2 streams, +2 pierce, +40% bolt size and +30% damage. Every 4th volley bursts into a full ring of water.");
                default: return new Step("Water Gun", "");
            }
        }

        private static Step SprinklerStep(int tier)
        {
            switch (tier)
            {
                case 0: return new Step("Deploy Peat Sprinkler", "Drops a spinning sprinkler where enemies gather. It sprays a ring of water, then packs away.");
                case 1: return new Step("Sprinkler Motor Overclock", "Sprinklers spin and spray +30% faster.");
                case 2: return new Step("Quad Nozzle Manifold", "Adds +2 spray nozzles to every sprinkler.");
                case 3: return new Step("Extended Reservoir", "Each sprinkler stays out +3 seconds longer.");
                case 4: return new Step("Rapid Redeploy", "A new sprinkler is placed 30% sooner.");
                case 5: return new Step("Pressure Boosters", "Sprinkler spray deals +40% damage and reaches +1.5m farther.");
                case 6: return new Step("MONSOON ARRAY", "ULTIMATE: +4 nozzles, +3s on station and a 50% wider haze-clearing circle. Every placement sets down TWO sprinklers.");
                default: return new Step("Peat Sprinkler", "");
            }
        }

        private static Step FoamBombStep(int tier)
        {
            switch (tier)
            {
                case 0: return new Step("Chemical Foam Mortar", "Equips a mortar that launches extinguishing foam canisters.");
                case 1: return new Step("Expanding Chemical Agent", "Foam puddle radius +1.0m.");
                case 2: return new Step("Rapid Loader", "The mortar reloads +35% faster.");
                case 3: return new Step("Concentrated Foam", "Foam deals +50% damage and puddles last +2 seconds longer.");
                case 4: return new Step("Twin Canisters", "Each shot launches 2 canisters, aimed at different groups.");
                case 5: return new Step("Heavy Payload", "+50% foam damage and +0.5m blast radius.");
                case 6: return new Step("FOAM STORM", "ULTIMATE: 3 canisters per shot, +1.0m blast radius, +50% damage and puddles last +3s longer.");
                default: return new Step("Foam Bomb Mortar", "");
            }
        }
    }
}

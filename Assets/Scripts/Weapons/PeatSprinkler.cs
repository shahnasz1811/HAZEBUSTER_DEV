using UnityEngine;
using HazeBuster.Upgrades;
using HazeBuster.Utility;

namespace HazeBuster.Weapons
{
    /// <summary>
    /// Secondary weapon: every so often it sets down a sprinkler where the enemies are gathering.
    /// The sprinkler spins and sprays a ring of water for a few seconds, then folds away.
    /// While it is out it also washes the haze away around itself.
    ///
    /// This component stays on the player and only decides WHEN and WHERE to place a sprinkler;
    /// the sprinkler itself is a PeatSprinklerUnit. Where: the group of enemies that would be hit
    /// the most (looking a moment ahead, since they walk toward the player), nudged toward the
    /// player so it sits in their path, never on top of the player, and away from the group the
    /// Foam Bomb is working on.
    /// </summary>
    public class PeatSprinkler : WeaponBase
    {
        [Header("Spray (what each sprinkler does)")]
        public GameObject dropletPrefab;
        public int nozzleCount = 4;
        public float rotationSpeed = 120f; // Degrees per second
        public float dropletSpeed = 8f;
        public float dropletSize = 0.8f;
        public int pierceCount = 1;
        [Tooltip("How far the spray reaches, in units.")]
        public float sprayRange = 6f;

        [Header("Haze")]
        [Tooltip("The sprinkler's spray washes the haze away in a circle of this radius around the placed sprinkler.")]
        public float hazeClearRadius = 3.2f;

        [Header("Deploying (when and where)")]
        [Tooltip("Optional. Your own sprinkler art. Put a child named 'Spinner' in it for the part that rotates. Empty = a simple stand-in is built from the droplet sprite.")]
        public GameObject sprinklerPrefab;
        [Tooltip("Seconds a sprinkler stays before it folds away.")]
        public float activeDuration = 7f;
        [Tooltip("Seconds from one placement to the next (varies a little each time).")]
        public float deployInterval = 10f;
        [Tooltip("How far from the player a sprinkler may be placed.")]
        public float deployRange = 8f;
        [Tooltip("A sprinkler is never placed closer to the player than this.")]
        public float minDistanceFromPlayer = 2f;
        [Tooltip("Only place a sprinkler if it would reach at least this many enemies.")]
        public int minEnemiesToDeploy = 2;
        [Tooltip("When there is nothing worth targeting, look again after this many seconds.")]
        public float retryDelay = 1f;

        [Header("Ultimate: Monsoon Array")]
        [Tooltip("How many sprinklers each placement sets down. The Ultimate makes this 2.")]
        public int sprinklersPerDeploy = 1;

        // The enemies keep walking while the sprinkler pops up, so aim a little ahead of them.
        private const float LookAheadSeconds = 0.8f;

        private float deployTimer;

        private void Start()
        {
            weaponName = "Peat Sprinkler";
            baseDamage = 8f;
            baseFireRate = 3f; // sprays per second while a sprinkler is out

            // The first sprinkler comes a random moment after unlocking, not on a fixed beat.
            deployTimer = Random.Range(0.5f, 2f);
        }

        protected override void Update()
        {
            if (!isUnlocked) return;

            deployTimer -= Time.deltaTime;
            if (deployTimer > 0f) return;

            if (dropletPrefab != null && TryDeploy())
            {
                // The Ultimate sets down more than one sprinkler. The first one is on the board by now,
                // so the next ones prefer a different group of enemies.
                for (int extra = 1; extra < sprinklersPerDeploy; extra++)
                {
                    TryDeploy();
                }

                // A little random spread, so it never settles into a rhythm with the Foam Bomb.
                deployTimer = deployInterval * Random.Range(0.85f, 1.15f);
            }
            else
            {
                deployTimer = retryDelay;
            }
        }

        // Placing a sprinkler is timer driven (see Update), not the usual fire-rate loop.
        protected override bool CanFire() { return false; }
        protected override void Fire() { }

        private bool TryDeploy()
        {
            Transform player = PlayerLocator.PlayerTransform;
            Vector2 origin = player != null ? (Vector2)player.position : (Vector2)transform.position;
            float coverRadius = sprayRange * 0.8f;

            Vector2 spot;
            int enemiesCovered;
            bool found = ClusterFinder.TryFindSpot(
                origin, deployRange, coverRadius, LookAheadSeconds,
                ZoneKind.Sprinkler, minEnemiesToDeploy,
                out spot, out enemiesCovered,
                0.2f, minDistanceFromPlayer, 0.8f);
            if (!found) return false;

            GameObject go = sprinklerPrefab != null
                ? Instantiate(sprinklerPrefab)
                : new GameObject("PeatSprinklerUnit");
            go.transform.position = new Vector3(spot.x, spot.y, 0f);

            PeatSprinklerUnit unit = go.GetComponent<PeatSprinklerUnit>();
            if (unit == null)
            {
                unit = go.AddComponent<PeatSprinklerUnit>();
            }

            PeatSprinklerUnit.Settings settings = new PeatSprinklerUnit.Settings();
            settings.dropletPrefab = dropletPrefab;
            settings.nozzleCount = nozzleCount;
            settings.rotationSpeed = rotationSpeed * fireRateMultiplier; // upgrades spin it faster...
            settings.spraysPerSecond = FinalFireRate;                    // ...and spray faster
            settings.damage = FinalDamage;
            settings.dropletSpeed = dropletSpeed;
            settings.dropletSize = dropletSize;
            settings.pierceCount = pierceCount;
            settings.knockback = 3f;
            settings.dropletLifetime = sprayRange / Mathf.Max(0.1f, dropletSpeed);
            settings.duration = activeDuration;
            settings.hazeClearRadius = hazeClearRadius;
            unit.Begin(settings);

            // Tell the Foam Bomb this area is taken while the sprinkler is out.
            WeaponZones.Register(ZoneKind.Sprinkler, spot, coverRadius, activeDuration);
            return true;
        }

        public override void ApplyUpgrade(UpgradeType upgradeType, float value)
        {
            switch (upgradeType)
            {
                case UpgradeType.SprinklerFireRate:
                    fireRateMultiplier += value;
                    break;
                case UpgradeType.SprinklerDamage:
                    damageMultiplier += value;
                    break;
                case UpgradeType.SprinklerNozzles:
                    nozzleCount += Mathf.RoundToInt(value);
                    break;
            }
            weaponLevel++;
        }

        /// <summary>
        /// The Peat Sprinkler's weapon-card ladder. The card texts are in WeaponProgression: keep the numbers in step.
        /// </summary>
        public override void ApplyTier(int tier)
        {
            switch (tier)
            {
                case 1: // Sprinkler Motor Overclock
                    fireRateMultiplier += 0.30f;
                    break;
                case 2: // Quad Nozzle Manifold
                    nozzleCount += 2;
                    break;
                case 3: // Extended Reservoir
                    activeDuration += 3f;
                    break;
                case 4: // Rapid Redeploy
                    deployInterval *= 0.7f;
                    break;
                case 5: // Pressure Boosters
                    damageMultiplier += 0.40f;
                    sprayRange += 1.5f;
                    break;
                case 6: // MONSOON ARRAY (Ultimate): everything above stays, and this is added on top
                    nozzleCount += 4;
                    activeDuration += 3f;
                    hazeClearRadius *= 1.5f;
                    sprinklersPerDeploy = 2;
                    break;
            }
            MarkTier(tier);
        }
    }
}

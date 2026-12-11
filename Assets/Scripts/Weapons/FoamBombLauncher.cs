using UnityEngine;
using HazeBuster.Upgrades;
using HazeBuster.Utility;

namespace HazeBuster.Weapons
{
    /// <summary>
    /// Secondary Weapon: Heavy mortar that launches chemical foam canisters
    /// to extinguish large patches of fire and blanket enemy clusters.
    ///
    /// Aiming: the canister takes a moment to land, so the mortar does not aim at where an enemy
    /// IS. It looks where the enemies WILL BE when the canister lands, and lobs it at the spot
    /// that catches the most of them inside the blast (see ClusterFinder). It also avoids
    /// groups the Peat Sprinkler or an earlier foam puddle is already working on.
    /// </summary>
    public class FoamBombLauncher : WeaponBase
    {
        [Header("Launcher Settings")]
        public GameObject bombProjectilePrefab;
        public float targetingRange = 10f;
        public float blastRadius = 3.5f;
        public float puddleDuration = 5f;
        public float puddleDPS = 25f;
        public float directImpactDamage = 35f;

        [Header("Aiming")]
        [Tooltip("Seconds the canister is in the air. The mortar aims where enemies will be after this long.")]
        public float flightDuration = 0.75f;
        [Tooltip("How often (seconds) the mortar looks for a new target while it is ready to fire.")]
        public float searchInterval = 0.1f;

        private Vector3 plannedTarget;
        private bool hasPlannedTarget;
        private float nextSearchTime;

        private void Start()
        {
            weaponName = "Foam Bomb Mortar";
            baseDamage = directImpactDamage;
            baseFireRate = 0.4f; // 1 shot every 2.5 seconds
        }

        protected override bool CanFire()
        {
            if (!isUnlocked || bombProjectilePrefab == null) return false;

            // Searching is a little work, so while the mortar waits for a target it only looks a few times a second.
            if (Time.time < nextSearchTime) return false;
            nextSearchTime = Time.time + searchInterval;

            hasPlannedTarget = TryPlanTarget(out plannedTarget);
            return hasPlannedTarget;
        }

        protected override void Fire()
        {
            if (!hasPlannedTarget) return;
            hasPlannedTarget = false;

            GameObject bomb = Instantiate(bombProjectilePrefab, transform.position, Quaternion.identity);
            FoamBombProjectile proj = bomb.GetComponent<FoamBombProjectile>();
            if (proj != null)
            {
                proj.Initialize(plannedTarget, flightDuration, blastRadius, puddleDuration, puddleDPS * damageMultiplier, FinalDamage);
            }

            // Tell the Peat Sprinkler (and the next bomb) this area is taken for a while.
            WeaponZones.Register(ZoneKind.FoamPuddle, plannedTarget, blastRadius, flightDuration + puddleDuration);
        }

        private bool TryPlanTarget(out Vector3 target)
        {
            Vector2 origin = transform.position;

            Vector2 spot;
            int enemiesCovered;
            bool found = ClusterFinder.TryFindSpot(
                origin, targetingRange,
                blastRadius * 0.85f,   // a little inside the blast edge, because enemies keep moving
                flightDuration,
                ZoneKind.FoamPuddle, 1,
                out spot, out enemiesCovered,
                0f, 0f, blastRadius * 0.1f);

            if (found)
            {
                target = new Vector3(spot.x, spot.y, 0f);
                return true;
            }

            // No enemy in range: throw it at the cursor (handy for dousing burning ground).
            target = Vector3.zero;
            if (Camera.main == null) return false;

            // Where the cursor points on the ground (a tilted camera cannot use ScreenToWorldPoint for this).
            Vector2 mouse = SlantedPerspective.ScreenToGround(Camera.main, InputHelper.GetMousePosition(), origin);
            if (Vector2.Distance(origin, mouse) > targetingRange) return false;

            target = new Vector3(mouse.x, mouse.y, 0f);
            return true;
        }

        public override void ApplyUpgrade(UpgradeType upgradeType, float value)
        {
            switch (upgradeType)
            {
                case UpgradeType.FoamBombFireRate:
                    fireRateMultiplier += value;
                    break;
                case UpgradeType.FoamBombDamage:
                    damageMultiplier += value;
                    break;
                case UpgradeType.FoamBombRadius:
                    blastRadius += value;
                    break;
            }
            weaponLevel++;
        }
    }
}

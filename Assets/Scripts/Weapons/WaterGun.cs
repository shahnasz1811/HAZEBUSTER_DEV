using UnityEngine;
using HazeBuster.Core;
using HazeBuster.Upgrades;
using HazeBuster.MetaProgression;
using HazeBuster.Utility;

namespace HazeBuster.Weapons
{
    /// <summary>
    /// The primary weapon of the Scientist Engineer.
    /// Fires pressurized water droplets towards the mouse cursor.
    /// Fully upgradeable in fire rate, multishot/spread, projectile size, and pierce.
    /// Uses InputHelper so mouse aiming and firing work in any input mode.
    /// </summary>
    public class WaterGun : WeaponBase
    {
        [Header("Water Gun Specifics")]
        public GameObject projectilePrefab;
        public Transform firePoint;
        public Camera mainCamera;

        [Header("Upgradable Parameters")]
        public int projectileCount = 1;
        public float spreadAngle = 12f;
        public float projectileSizeMultiplier = 1f;
        public float projectileSpeed = 14f;
        public int pierceCount = 1;
        public float knockback = 6f;

        [Header("Ultimate: Tsunami Cannon")]
        [Tooltip("Every this many volleys the Ultimate also bursts into a full ring of water.")]
        public int ultimateRingEvery = 4;
        public int ultimateRingDroplets = 12;
        [Tooltip("Ring droplets deal this share of a normal droplet's damage.")]
        public float ultimateRingDamageScale = 0.7f;

        private int volleyCount = 0;

        private void Start()
        {
            weaponName = "Hydro-Blaster Gun";
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            if (firePoint == null)
            {
                firePoint = transform;
            }

            // Apply meta-progression bonus to fire rate
            float metaFireRateBonus = MetaProgressionManager.Instance != null
                ? MetaProgressionManager.Instance.GetWaterFireRateBonus()
                : 0f;
            baseFireRate += metaFireRateBonus;
        }

        protected override bool CanFire()
        {
            // Fires when Left Mouse Button is held down via universal InputHelper
            return InputHelper.IsFireHeld();
        }

        protected override void Fire()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null) return;
            }

            if (projectilePrefab == null) return;

            // Where the cursor points on the ground (a tilted camera cannot use ScreenToWorldPoint for this).
            Vector2 mouseGroundPos = SlantedPerspective.ScreenToGround(mainCamera, InputHelper.GetMousePosition(), firePoint.position);
            Vector2 baseDirection = (mouseGroundPos - (Vector2)firePoint.position).normalized;

            // Multi-shot fan calculations
            float startAngle = -(spreadAngle * (projectileCount - 1)) / 2f;

            for (int i = 0; i < projectileCount; i++)
            {
                float currentAngle = startAngle + (i * spreadAngle);
                Vector2 dir = RotateVector(baseDirection, currentAngle);
                SpawnDroplet(dir, FinalDamage);
            }

            // The Ultimate also releases a ring of water every few volleys.
            volleyCount++;
            if (isUltimate && ultimateRingEvery > 0 && volleyCount % ultimateRingEvery == 0)
            {
                FireRing();
            }

            SoundManager.Instance?.PlayShootSound();
        }

        private void SpawnDroplet(Vector2 dir, float damage)
        {
            GameObject projObj = PoolManager.Spawn(projectilePrefab, firePoint.position, Quaternion.identity);
            WaterProjectile proj = projObj != null ? projObj.GetComponent<WaterProjectile>() : null;
            if (proj != null)
            {
                proj.Initialize(
                    dir,
                    damage,
                    projectileSpeed,
                    projectileSizeMultiplier,
                    pierceCount,
                    knockback
                );
            }
        }

        private void FireRing()
        {
            int count = Mathf.Max(4, ultimateRingDroplets);
            float offset = Random.Range(0f, 360f / count); // so the ring does not always hit the same gaps
            for (int i = 0; i < count; i++)
            {
                float angle = (offset + i * (360f / count)) * Mathf.Deg2Rad;
                SpawnDroplet(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), FinalDamage * ultimateRingDamageScale);
            }
        }

        private Vector2 RotateVector(Vector2 v, float degrees)
        {
            float sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            float cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            return new Vector2((cos * v.x) - (sin * v.y), (sin * v.x) + (cos * v.y));
        }

        public override void ApplyUpgrade(UpgradeType upgradeType, float value)
        {
            switch (upgradeType)
            {
                case UpgradeType.WaterGunFireRate:
                    fireRateMultiplier += value;
                    break;
                case UpgradeType.WaterGunDamage:
                    damageMultiplier += value;
                    break;
                case UpgradeType.WaterGunMultishot:
                    projectileCount += Mathf.RoundToInt(value);
                    break;
                case UpgradeType.WaterGunSize:
                    projectileSizeMultiplier += value;
                    break;
                case UpgradeType.WaterGunPierce:
                    pierceCount += Mathf.RoundToInt(value);
                    break;
            }
            weaponLevel++;
        }

        /// <summary>
        /// The Water Gun's weapon-card ladder. The card texts are in WeaponProgression: keep the numbers in step.
        /// </summary>
        public override void ApplyTier(int tier)
        {
            switch (tier)
            {
                case 1: // Rapid Pressure Valve
                    fireRateMultiplier += 0.30f;
                    break;
                case 2: // High-Velocity Jet
                    damageMultiplier += 0.40f;
                    break;
                case 3: // Dual Stream Splitter
                    projectileCount += 1;
                    break;
                case 4: // Drilling Stream
                    pierceCount += 1;
                    projectileSizeMultiplier += 0.40f;
                    break;
                case 5: // Max-Pressure Reservoir
                    fireRateMultiplier += 0.30f;
                    damageMultiplier += 0.30f;
                    break;
                case 6: // TSUNAMI CANNON (Ultimate): everything above stays, and this is added on top
                    projectileCount += 2;
                    pierceCount += 2;
                    projectileSizeMultiplier += 0.40f;
                    damageMultiplier += 0.30f;
                    break;
            }
            MarkTier(tier);
        }
    }
}

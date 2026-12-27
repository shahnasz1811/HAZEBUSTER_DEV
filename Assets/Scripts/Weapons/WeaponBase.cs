using UnityEngine;
using HazeBuster.Upgrades;

namespace HazeBuster.Weapons
{
    /// <summary>
    /// Base class for all offensive tools and hydro-equipment in HAZEBUSTER.
    /// </summary>
    public abstract class WeaponBase : MonoBehaviour
    {
        [Header("Weapon Meta")]
        public string weaponName = "Base Weapon";
        public int weaponLevel = 1;
        public bool isUnlocked = true;

        [Header("Weapon Cards")]
        [Tooltip("How many of the 5 upgrade cards this weapon has had (0 to 5). 6 = the Ultimate has been taken.")]
        public int upgradeTier = 0;
        [Tooltip("True once the Ultimate version has been taken.")]
        public bool isUltimate = false;

        [Header("Common Combat Stats")]
        public float baseDamage = 15f;
        public float damageMultiplier = 1f;
        public float baseFireRate = 2f; // Attacks per second
        public float fireRateMultiplier = 1f;
        [Tooltip("Set by the acid rain Acid Soak meter (1 = normal, lower = the tank is corroding). Not saved.")]
        [HideInInspector] public float corrosionMultiplier = 1f;

        protected float fireCooldownTimer = 0f;

        public float FinalDamage => baseDamage * damageMultiplier;
        public float FinalFireRate => baseFireRate * fireRateMultiplier * corrosionMultiplier;

        protected virtual void Update()
        {
            if (!isUnlocked) return;

            fireCooldownTimer -= Time.deltaTime;
            if (fireCooldownTimer <= 0f && CanFire())
            {
                Fire();
                fireCooldownTimer = 1f / Mathf.Max(0.1f, FinalFireRate);
            }
        }

        protected abstract bool CanFire();
        protected abstract void Fire();

        public abstract void ApplyUpgrade(UpgradeType upgradeType, float value);

        /// <summary>
        /// Applies one weapon-card step: 1 to 5 are the five upgrades, 6 is the Ultimate version.
        /// The card text for each step lives in WeaponProgression, so keep the two in step.
        /// </summary>
        public virtual void ApplyTier(int tier) { }

        /// <summary>Call at the end of ApplyTier so the weapon remembers how far its ladder has gone.</summary>
        protected void MarkTier(int tier)
        {
            upgradeTier = tier;
            isUltimate = tier >= WeaponProgression.UltimateTier;
            weaponLevel = 1 + tier;
        }
    }
}

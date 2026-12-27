using UnityEngine;

namespace HazeBuster.Upgrades
{
    /// <summary>
    /// ScriptableObject defining an in-run upgrade card.
    /// Create these in the Unity Project via Right Click -> Create -> HazeBuster -> Upgrade Data.
    /// </summary>
    [CreateAssetMenu(fileName = "NewUpgrade", menuName = "HazeBuster/Upgrade Data")]
    public class UpgradeData : ScriptableObject
    {
        [Header("Card Information")]
        public string upgradeId;
        public string title;
        [TextArea(2, 4)]
        public string description;
        public Sprite icon;

        [Header("Mechanic")]
        public UpgradeType upgradeType;
        [Tooltip("The numerical bonus applied (e.g. 0.25 = +25% fire rate, 1 = +1 projectile, 1.5 = +1.5 vision radius)")]
        public float value = 1f;

        [Header("Availability & Rules")]
        public bool isUnlockUpgrade = false; // e.g. Unlocking Sprinkler or Foam Bomb
        public int maxApplications = 5; // How many times this upgrade can be chosen in a single run
        [HideInInspector] public int currentApplications = 0;

        [Header("Ranks")]
        [Tooltip("If off, this card is always Common. Unlock cards are always Common anyway.")]
        public bool canHaveRank = true;
        [Tooltip("Built-in upgrades rewrite their description from the rank-scaled value. Leave off for hand-written text.")]
        public bool autoDescribe = false;

        [Header("Weapon Card")]
        [Tooltip("None = an ordinary upgrade card. Anything else makes this the weapon card for that weapon, with its own look and its 5 upgrades + Ultimate steps (see WeaponProgression).")]
        public WeaponKind weaponKind = WeaponKind.None;
    }
}

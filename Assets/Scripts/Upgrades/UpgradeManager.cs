using System;
using System.Collections.Generic;
using UnityEngine;
using HazeBuster.Core;
using HazeBuster.Player;
using HazeBuster.Weapons;
using HazeBuster.Haze;
using HazeBuster.MetaProgression;
using HazeBuster.UI;

namespace HazeBuster.Upgrades
{
    /// <summary>
    /// Manages the roguelite upgrade system: rolls 3 cards on level up, presents them to the player,
    /// pauses gameplay, and applies the selected perk.
    ///
    /// Two kinds of card:
    ///  - WEAPON cards: each weapon has one card slot with its own ladder. 5 upgrades, then the 6th pick is the
    ///    weapon's Ultimate version (see WeaponProgression). The two secondary weapons start locked, and their
    ///    first card unlocks them.
    ///  - ordinary upgrade cards (vision, speed, health, dash, mask...) that roll a rank (Common to Legendary).
    ///
    /// REROLLS: the level-up menu has a Reroll button. Each run starts with a few rerolls
    /// (Base Rerolls Per Run + the permanent Lab upgrade). A reroll swaps the offered cards for new ones.
    /// </summary>
    public class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        private const int OffersPerLevelUp = 3;

        [Header("ScriptableObject Upgrade Pool (Optional)")]
        public List<UpgradeData> customUpgradePool = new List<UpgradeData>();

        [Header("Runtime Upgrade Pool")]
        private List<UpgradeData> activePool = new List<UpgradeData>();

        [Header("Player & Weapon References")]
        public PlayerController playerController;
        public PlayerHealth playerHealth;
        public PlayerVision playerVision;
        public PlayerExperience playerExperience;
        public WaterGun waterGun;
        public PeatSprinkler peatSprinkler;
        public FoamBombLauncher foamBombLauncher;

        public event Action<List<UpgradeOffer>> OnUpgradeSelectionReady;

        [Header("Ranks")]
        [Tooltip("Each offered ordinary card rolls a rank (Common to Legendary). Look and odds are set in Assets/Resources/UpgradeRanks.")]
        public bool enableRanks = true;

        [Header("Weapon Cards")]
        [Tooltip("How much more likely a weapon card is to be offered than an ordinary upgrade card. 2 = twice as likely.")]
        public float weaponCardWeight = 2f;

        [Header("Rerolls")]
        [Tooltip("Rerolls every run starts with. The permanent Lab upgrade (main menu) adds more on top.")]
        public int baseRerollsPerRun = 1;

        /// <summary>Rerolls left in this run.</summary>
        public int RerollsRemaining { get; private set; }

        // The three weapon cards (one per weapon). They are not part of the ordinary pool.
        private readonly Dictionary<WeaponKind, UpgradeData> weaponCards = new Dictionary<WeaponKind, UpgradeData>();
        private static readonly WeaponKind[] WeaponKinds = { WeaponKind.WaterGun, WeaponKind.Sprinkler, WeaponKind.FoamBomb };

        private struct Candidate
        {
            public UpgradeData data;
            public WeaponKind kind;
            public int tier;
            public float weight;
            public string key;
        }

        // Level-ups waiting for a card choice. One big dew pickup can cause several level-ups at once.
        private int pendingSelections = 0;
        private bool selectionOpen = false;
        private List<UpgradeOffer> currentOffers;

        private void Awake()
        {
            // Scene-scoped singleton ("latest wins"): a Retry reloads the scene with a fresh UpgradeManager.
            if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            FindReferencesIfNull();
            InitializeUpgradePool();
            LockSecondaryWeapons();
            ResetRerolls();
        }

        /// <summary>A new run starts with the base rerolls plus whatever the Lab upgrade gives.</summary>
        private void ResetRerolls()
        {
            int labBonus = MetaProgressionManager.Instance != null ? MetaProgressionManager.Instance.GetRerollBonus() : 0;
            RerollsRemaining = Mathf.Max(0, baseRerollsPerRun) + labBonus;
        }

        /// <summary>
        /// The Peat Sprinkler and Foam Mortar start locked and switched off. A weapon component that is
        /// disabled never runs Update, so the unlock card must switch it on (see ApplyWeaponCard).
        /// </summary>
        private void LockSecondaryWeapons()
        {
            if (peatSprinkler != null)
            {
                peatSprinkler.isUnlocked = false;
                peatSprinkler.enabled = false;
            }
            if (foamBombLauncher != null)
            {
                foamBombLauncher.isUnlocked = false;
                foamBombLauncher.enabled = false;
            }
        }

        private void FindReferencesIfNull()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                if (playerController == null) playerController = player.GetComponent<PlayerController>();
                if (playerHealth == null) playerHealth = player.GetComponent<PlayerHealth>();
                if (playerVision == null) playerVision = player.GetComponent<PlayerVision>();
                if (playerExperience == null) playerExperience = player.GetComponent<PlayerExperience>();
                if (waterGun == null) waterGun = player.GetComponentInChildren<WaterGun>();
                if (peatSprinkler == null) peatSprinkler = player.GetComponentInChildren<PeatSprinkler>();
                if (foamBombLauncher == null) foamBombLauncher = player.GetComponentInChildren<FoamBombLauncher>();
            }
        }

        private void InitializeUpgradePool()
        {
            activePool.Clear();
            CreateWeaponCards();

            if (customUpgradePool != null && customUpgradePool.Count > 0)
            {
                foreach (var up in customUpgradePool)
                {
                    UpgradeData clone = Instantiate(up);
                    clone.currentApplications = 0;
                    activePool.Add(clone);
                }
                return;
            }

            // Ordinary upgrade cards. The weapons' own upgrades are weapon cards now (see CreateWeaponCards),
            // and healing comes from health pickups dropped by enemies, not from a card.

            // 1. Vision & Utility
            CreateBuiltInUpgrade("vis_radius", "Halogen High-Beam", "Expands your vision light circle through the haze by +2.0m.", UpgradeType.VisionRadius, 2.0f, 4);
            CreateBuiltInUpgrade("pickup_range", "Hydro-Vacuum Tank", "Expands Morning Dew pickup magnet range by +1.2m.", UpgradeType.PickupRange, 1.2f, 4);
            CreateBuiltInUpgrade("move_speed", "Pneumatic Boots", "Increases Scientist movement speed by +15%.", UpgradeType.PlayerSpeed, 0.15f, 4);
            CreateBuiltInUpgrade("max_hp", "Reinforced Hazmat Lining", "Increases Max Health by +30 and heals 30 HP.", UpgradeType.MaxHealth, 30f, 4);

            // 2. Dash Evolutions
            CreateBuiltInUpgrade("dash_hydro", "Hydro-Dash Trail", "Dashing leaves an extinguishing water puddle that douses burning ground.", UpgradeType.DashHydroTrail, 1f, 1, true);
            CreateBuiltInUpgrade("dash_steam", "Steam Burst Exhaust", "Dashing releases a blast of steam that knocks back nearby embers.", UpgradeType.DashSteamBurst, 1f, 1, true);
            CreateBuiltInUpgrade("dash_charge", "Auxiliary Water Reservoir", "Grants +1 additional Dash charge for quick evasions.", UpgradeType.DashExtraCharge, 1f, 2);
            CreateBuiltInUpgrade("dash_cd", "Hydraulic Recoil Valve", "Reduces Dash cooldown by 20%.", UpgradeType.DashCooldown, 0.20f, 3);

            // 3. Haze protection
            CreateBuiltInUpgrade("haze_mask", "Respirator Filter Mask", "Smog exposure builds up 20% slower during haze events.", UpgradeType.RespiratorMask, 0.20f, 3);
        }

        private void CreateBuiltInUpgrade(string id, string title, string desc, UpgradeType type, float val, int maxApp, bool isUnlock = false)
        {
            UpgradeData data = ScriptableObject.CreateInstance<UpgradeData>();
            data.upgradeId = id;
            data.title = title;
            data.description = desc;
            data.upgradeType = type;
            data.value = val;
            data.maxApplications = maxApp;
            data.currentApplications = 0;
            data.isUnlockUpgrade = isUnlock;
            data.autoDescribe = true; // card text is rebuilt from the rank-scaled value
            activePool.Add(data);
        }

        /// <summary>One weapon card per weapon. Which step it offers comes from the weapon's own progress.</summary>
        private void CreateWeaponCards()
        {
            weaponCards.Clear();
            for (int i = 0; i < WeaponKinds.Length; i++)
            {
                WeaponKind kind = WeaponKinds[i];
                UpgradeData card = ScriptableObject.CreateInstance<UpgradeData>();
                card.upgradeId = "weapon_" + kind;
                card.title = WeaponProgression.DisplayName(kind);
                card.upgradeType = UpgradeType.WeaponCard;
                card.weaponKind = kind;
                card.maxApplications = WeaponProgression.UltimateTier + 1;
                card.canHaveRank = false; // weapon cards have fixed effects
                weaponCards[kind] = card;
            }
        }

        public void TriggerUpgradeSelection()
        {
            // Each level-up is queued and its 3 cards are shown one after the other.
            pendingSelections++;
            if (!selectionOpen)
            {
                OpenNextSelection();
            }
        }

        private void OpenNextSelection()
        {
            // Pause the entire game!
            GameManager.Instance?.SetState(GameManager.GameState.LevelingUp);

            List<UpgradeOffer> offers = RollOffers(null);
            if (offers.Count == 0)
            {
                // Nothing left to offer: skip the queue instead of showing an empty menu.
                pendingSelections = 0;
                selectionOpen = false;
                currentOffers = null;
                GameManager.Instance?.SetState(GameManager.GameState.Playing);
                return;
            }
            selectionOpen = true;
            currentOffers = offers;

            // Safety net: if nothing is listening, no menu can ever be shown and the paused game would never resume.
            if (OnUpgradeSelectionReady == null)
            {
                Debug.LogError("[HAZEBUSTER] Nothing is listening for level-ups (no UIManager in the scene?). The first upgrade is picked automatically so the game does not freeze.");
                ApplySelectedUpgrade(offers[0]);
                return;
            }

            OnUpgradeSelectionReady.Invoke(offers);
        }

        // ------------------------------------------------------------------ rolling cards

        /// <summary>
        /// Builds the 3 cards of one level-up.
        /// An Ultimate that is ready is always offered (up to 2 of them), so it can never hide for many level-ups.
        /// The other slots are picked at random, weapon cards weighing more than ordinary cards.
        /// Cards whose key is in "avoid" (the ones just shown, on a reroll) are skipped while anything else is left.
        /// </summary>
        private List<UpgradeOffer> RollOffers(HashSet<string> avoid)
        {
            List<Candidate> pool = new List<Candidate>();
            List<Candidate> ultimates = new List<Candidate>();
            BuildPool(pool, ultimates);

            List<UpgradeOffer> offers = new List<UpgradeOffer>(OffersPerLevelUp);

            int maxUltimateSlots = OffersPerLevelUp - 1;
            while (offers.Count < maxUltimateSlots && ultimates.Count > 0)
            {
                int index = UnityEngine.Random.Range(0, ultimates.Count);
                offers.Add(ToOffer(ultimates[index]));
                ultimates.RemoveAt(index);
            }

            while (offers.Count < OffersPerLevelUp && pool.Count > 0)
            {
                int index = PickWeighted(pool, avoid);
                offers.Add(ToOffer(pool[index]));
                pool.RemoveAt(index);
            }

            // A pool of only ultimates (nothing else left): fill the remaining slots with them.
            while (offers.Count < OffersPerLevelUp && ultimates.Count > 0)
            {
                int index = UnityEngine.Random.Range(0, ultimates.Count);
                offers.Add(ToOffer(ultimates[index]));
                ultimates.RemoveAt(index);
            }

            return offers;
        }

        /// <summary>Every card that could be offered right now. Ready Ultimates are listed separately.</summary>
        private void BuildPool(List<Candidate> pool, List<Candidate> ultimates)
        {
            FindReferencesIfNull();

            for (int i = 0; i < WeaponKinds.Length; i++)
            {
                WeaponKind kind = WeaponKinds[i];
                WeaponBase weapon = GetWeapon(kind);
                UpgradeData card;
                if (weapon == null || !weaponCards.TryGetValue(kind, out card)) continue;

                if (!weapon.isUnlocked)
                {
                    pool.Add(MakeWeaponCandidate(card, kind, 0)); // "new weapon" card
                    continue;
                }

                int tier = weapon.upgradeTier;
                if (tier >= WeaponProgression.UltimateTier) continue; // already has its Ultimate

                if (tier >= WeaponProgression.UpgradeTiers)
                {
                    ultimates.Add(MakeWeaponCandidate(card, kind, WeaponProgression.UltimateTier));
                }
                else
                {
                    pool.Add(MakeWeaponCandidate(card, kind, tier + 1));
                }
            }

            foreach (UpgradeData up in GetValidUpgrades())
            {
                Candidate c = new Candidate();
                c.data = up;
                c.kind = WeaponKind.None;
                c.weight = 1f;
                c.key = up.upgradeId;
                pool.Add(c);
            }
        }

        private Candidate MakeWeaponCandidate(UpgradeData card, WeaponKind kind, int tier)
        {
            Candidate c = new Candidate();
            c.data = card;
            c.kind = kind;
            c.tier = tier;
            c.weight = Mathf.Max(0.01f, weaponCardWeight);
            c.key = "weapon:" + kind;
            return c;
        }

        private UpgradeOffer ToOffer(Candidate c)
        {
            if (c.kind != WeaponKind.None)
            {
                return new UpgradeOffer(c.data, c.kind, c.tier);
            }
            return new UpgradeOffer(c.data, RollRank(c.data));
        }

        private static string OfferKey(UpgradeOffer offer)
        {
            return offer.IsWeaponCard ? "weapon:" + offer.weaponKind : offer.data.upgradeId;
        }

        /// <summary>Weighted random pick. Skips the avoided cards as long as at least one other card is left.</summary>
        private static int PickWeighted(List<Candidate> pool, HashSet<string> avoid)
        {
            bool skipAvoided = false;
            if (avoid != null && avoid.Count > 0)
            {
                for (int i = 0; i < pool.Count; i++)
                {
                    if (!avoid.Contains(pool[i].key))
                    {
                        skipAvoided = true;
                        break;
                    }
                }
            }

            float total = 0f;
            for (int i = 0; i < pool.Count; i++)
            {
                if (skipAvoided && avoid.Contains(pool[i].key)) continue;
                total += Mathf.Max(0.01f, pool[i].weight);
            }

            float roll = UnityEngine.Random.value * total;
            int last = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                if (skipAvoided && avoid.Contains(pool[i].key)) continue;
                last = i;
                roll -= Mathf.Max(0.01f, pool[i].weight);
                if (roll <= 0f) return i;
            }
            return last;
        }

        private WeaponBase GetWeapon(WeaponKind kind)
        {
            switch (kind)
            {
                case WeaponKind.WaterGun: return waterGun;
                case WeaponKind.Sprinkler: return peatSprinkler;
                case WeaponKind.FoamBomb: return foamBombLauncher;
                default: return null;
            }
        }

        /// <summary>Rolls the rank of one offered card. Upgrades that cannot have a rank are always Common.</summary>
        private UpgradeRank RollRank(UpgradeData upgrade)
        {
            if (!enableRanks || !UpgradeRankRules.IsRankable(upgrade)) return UpgradeRank.Common;
            return UpgradeRankLibrary.Instance.RollRank();
        }

        private List<UpgradeData> GetValidUpgrades()
        {
            List<UpgradeData> valid = new List<UpgradeData>();

            foreach (var up in activePool)
            {
                if (up.currentApplications >= up.maxApplications) continue;

                // Weapon dependency checks (for custom upgrade assets that still use the old per-stat weapon cards)
                if (up.upgradeType == UpgradeType.SprinklerFireRate || up.upgradeType == UpgradeType.SprinklerNozzles || up.upgradeType == UpgradeType.SprinklerDamage)
                {
                    if (peatSprinkler == null || !peatSprinkler.isUnlocked) continue;
                }
                if (up.upgradeType == UpgradeType.FoamBombFireRate || up.upgradeType == UpgradeType.FoamBombRadius || up.upgradeType == UpgradeType.FoamBombDamage)
                {
                    if (foamBombLauncher == null || !foamBombLauncher.isUnlocked) continue;
                }

                valid.Add(up);
            }

            return valid;
        }

        // ------------------------------------------------------------------ rerolls

        /// <summary>True when the menu is open, a reroll is left, and there is at least one card that is not on screen yet.</summary>
        public bool CanReroll
        {
            get { return selectionOpen && RerollsRemaining > 0 && HasCardsNotShown(); }
        }

        /// <summary>
        /// Swaps the 3 cards on screen for new ones and uses up one reroll. It does not use up the level-up:
        /// the player still picks one card. Returns false if no reroll could be done.
        /// </summary>
        public bool TryReroll()
        {
            if (!CanReroll) return false;

            HashSet<string> shown = new HashSet<string>();
            for (int i = 0; i < currentOffers.Count; i++)
            {
                shown.Add(OfferKey(currentOffers[i]));
            }

            List<UpgradeOffer> fresh = RollOffers(shown);
            if (fresh.Count == 0) return false;

            RerollsRemaining--;
            currentOffers = fresh;
            OnUpgradeSelectionReady?.Invoke(fresh);
            return true;
        }

        private bool HasCardsNotShown()
        {
            if (currentOffers == null) return false;

            HashSet<string> shown = new HashSet<string>();
            for (int i = 0; i < currentOffers.Count; i++)
            {
                shown.Add(OfferKey(currentOffers[i]));
            }

            List<Candidate> pool = new List<Candidate>();
            List<Candidate> ultimates = new List<Candidate>();
            BuildPool(pool, ultimates);

            for (int i = 0; i < pool.Count; i++)
            {
                if (!shown.Contains(pool[i].key)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ applying the pick

        /// <summary>Applies an upgrade as a plain Common card.</summary>
        public void ApplySelectedUpgrade(UpgradeData upgrade)
        {
            ApplySelectedUpgrade(new UpgradeOffer(upgrade, UpgradeRank.Common));
        }

        /// <summary>Applies the chosen card, then shows the next queued level-up or resumes play.</summary>
        public void ApplySelectedUpgrade(UpgradeOffer offer)
        {
            if (offer.IsWeaponCard)
            {
                ApplyWeaponCard(offer);
                AdvanceSelectionQueue();
                return;
            }

            UpgradeData upgrade = offer.data;
            upgrade.currentApplications++;

            // The effect code below reads upgrade.value, so give it a copy that carries the rank-scaled value.
            UpgradeData effect = upgrade;
            if (!Mathf.Approximately(offer.value, upgrade.value))
            {
                effect = Instantiate(upgrade);
                effect.value = offer.value;
            }

            ApplyEffect(effect);

            if (effect != upgrade)
            {
                Destroy(effect);
            }

            AdvanceSelectionQueue();
        }

        private void ApplyWeaponCard(UpgradeOffer offer)
        {
            FindReferencesIfNull();
            WeaponBase weapon = GetWeapon(offer.weaponKind);
            if (weapon == null) return;

            if (offer.weaponTier <= 0)
            {
                // The "new weapon" card of a secondary weapon.
                weapon.isUnlocked = true;
                weapon.enabled = true; // a disabled weapon never fires
                return;
            }

            weapon.ApplyTier(offer.weaponTier);

            if (offer.IsUltimate)
            {
                UltimateBanner.Show(offer.Title, "ULTIMATE WEAPON UNLOCKED", WeaponProgression.AccentColor(offer.weaponKind));
            }
        }

        private void ApplyEffect(UpgradeData upgrade)
        {
            FindReferencesIfNull();

            switch (upgrade.upgradeType)
            {
                case UpgradeType.WaterGunFireRate:
                case UpgradeType.WaterGunDamage:
                case UpgradeType.WaterGunMultishot:
                case UpgradeType.WaterGunSize:
                case UpgradeType.WaterGunPierce:
                    waterGun?.ApplyUpgrade(upgrade.upgradeType, upgrade.value);
                    break;

                case UpgradeType.VisionRadius:
                    playerVision?.ExpandVision(upgrade.value);
                    break;

                case UpgradeType.PickupRange:
                    playerExperience?.ExpandPickupRadius(upgrade.value);
                    break;

                case UpgradeType.PlayerSpeed:
                    if (playerController != null)
                    {
                        playerController.baseMoveSpeed *= (1f + upgrade.value);
                        playerController.ApplyMetaBonuses(); // recalculates speed and keeps the permanent Lab bonus
                    }
                    break;

                case UpgradeType.MaxHealth:
                    if (playerHealth != null)
                    {
                        playerHealth.maxHealth += upgrade.value;
                        playerHealth.Heal(upgrade.value);
                    }
                    break;

                case UpgradeType.UnlockSprinkler:
                    if (peatSprinkler != null)
                    {
                        peatSprinkler.isUnlocked = true;
                        peatSprinkler.enabled = true; // a disabled weapon never fires
                    }
                    break;
                case UpgradeType.SprinklerFireRate:
                case UpgradeType.SprinklerDamage:
                case UpgradeType.SprinklerNozzles:
                    peatSprinkler?.ApplyUpgrade(upgrade.upgradeType, upgrade.value);
                    break;

                case UpgradeType.UnlockFoamBomb:
                    if (foamBombLauncher != null)
                    {
                        foamBombLauncher.isUnlocked = true;
                        foamBombLauncher.enabled = true; // a disabled weapon never fires
                    }
                    break;
                case UpgradeType.FoamBombFireRate:
                case UpgradeType.FoamBombDamage:
                case UpgradeType.FoamBombRadius:
                    foamBombLauncher?.ApplyUpgrade(upgrade.upgradeType, upgrade.value);
                    break;

                case UpgradeType.DashHydroTrail:
                    if (playerController != null) playerController.hasHydroDash = true;
                    break;
                case UpgradeType.DashSteamBurst:
                    if (playerController != null) playerController.hasSteamBurst = true;
                    break;
                case UpgradeType.DashExtraCharge:
                    if (playerController != null)
                    {
                        playerController.maxDashCharges += Mathf.RoundToInt(upgrade.value);
                        playerController.currentDashCharges++;
                    }
                    break;
                case UpgradeType.DashCooldown:
                    if (playerController != null)
                    {
                        playerController.baseDashCooldown *= (1f - upgrade.value);
                        playerController.ApplyMetaBonuses(); // recalculates cooldown and keeps the permanent Lab bonus
                    }
                    break;

                case UpgradeType.RespiratorMask:
                    HazeExposure.Instance?.AddMaskProtection(upgrade.value);
                    break;

                case UpgradeType.SuitHeal:
                    // No longer a card: healing is a pickup now. Kept so custom assets that still use it work.
                    playerHealth?.Heal(upgrade.value);
                    break;
            }
        }

        private void AdvanceSelectionQueue()
        {
            // Show the next queued level-up, or unpause and resume gameplay.
            pendingSelections = Mathf.Max(0, pendingSelections - 1);
            if (pendingSelections > 0)
            {
                OpenNextSelection();
                return;
            }
            selectionOpen = false;
            currentOffers = null;
            GameManager.Instance?.SetState(GameManager.GameState.Playing);
        }
    }
}

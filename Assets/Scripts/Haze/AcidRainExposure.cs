using System.Collections.Generic;
using UnityEngine;
using HazeBuster.Core;
using HazeBuster.Enemies;
using HazeBuster.Player;
using HazeBuster.Utility;
using HazeBuster.Weapons;

namespace HazeBuster.Haze
{
    /// <summary>
    /// The Acid Soak meter, tree wear and the shelter siege: everything the player lives through
    /// during an acid rain event.
    ///
    /// ACID SOAK: rain falling on the player fills the meter, cover empties it (fast). Trees take the rain
    /// off the player (see ShelterTreeField.CoverageAt). The fuller the meter, the worse it gets:
    ///   * from about 20 % full the water tank corrodes: weapons fire slower (down to Min Fire Rate),
    ///   * from about 55 % full the player slows down (down to Min Speed Multiplier),
    ///   * at 100 % the suit loses Drain Per Second HP every second, until the meter drops.
    /// While the player is dashing the meter does not move and the drain pauses.
    ///
    /// SHELTER: while the player stands under a tree in the rain, the tree corrodes (and collapses
    /// after about 15 seconds of use in total, see ShelterTreeField).
    ///
    /// SHELTER SIEGE: staying under cover is not free. After Siege Grace Seconds the enemies find the
    /// player: extra enemies spawn in a ring around the tree, faster the longer the player stays, up to
    /// Siege Max Enemies at once. Leaving cover makes the siege timer run down again.
    /// </summary>
    public class AcidRainExposure : MonoBehaviour
    {
        public static AcidRainExposure Instance { get; private set; }

        [Header("Acid Soak meter")]
        [Range(0f, 1f)]
        public float soak = 0f;
        [Range(0f, 0.95f)]
        [Tooltip("Rain lighter than this is harmless (the drizzle of the forecast stays under it).")]
        public float safeRain = 0.30f;
        [Tooltip("Meter filled per second in a downpour with no cover.")]
        public float fillPerSecond = 0.13f;
        [Tooltip("Meter emptied per second when dry (under a tree or out of the rain).")]
        public float recoverPerSecond = 0.40f;

        [Header("Penalties")]
        [Range(0.2f, 1f)]
        [Tooltip("Fire rate of your weapons when the tank is badly corroded.")]
        public float minFireRateMultiplier = 0.65f;
        [Range(0.3f, 1f)]
        public float minSpeedMultiplier = 0.8f;
        [Tooltip("HP lost per second while the meter is full.")]
        public float drainPerSecond = 4f;

        [Header("Shelter")]
        [Range(0.1f, 1f)]
        [Tooltip("How well covered the player must be to count as sheltered (1 = right under the trunk).")]
        public float minCoverage = 0.6f;

        [Header("Shelter siege")]
        [Tooltip("Seconds under cover before the enemies find the player.")]
        public float siegeGraceSeconds = 4f;
        [Tooltip("Seconds after the grace period until the siege is at full speed.")]
        public float siegeRampSeconds = 14f;
        [Tooltip("Seconds between spawns when the siege starts.")]
        public float siegeSlowestInterval = 3f;
        [Tooltip("Seconds between spawns at full siege.")]
        public float siegeFastestInterval = 0.9f;
        [Tooltip("Distance from the tree the besiegers appear at, in world units.")]
        public float siegeRadius = 7.5f;
        [Tooltip("Most siege enemies alive at once.")]
        public int siegeMaxEnemies = 10;
        [Tooltip("Siege timer lost per second while the player is out of cover.")]
        public float siegeCooldownPerSecond = 2f;

        /// <summary>How hard it rains where the player stands, 0 to 1 (before cover).</summary>
        public float CurrentRain { get; private set; }

        /// <summary>How well the player is covered by a tree, 0 to 1.</summary>
        public float Coverage { get; private set; }

        /// <summary>True while it rains hard enough to hurt.</summary>
        public bool IsRaining
        {
            get { return CurrentRain > safeRain; }
        }

        /// <summary>True while the player stands under a tree in the rain.</summary>
        public bool IsSheltered
        {
            get { return IsRaining && Coverage >= minCoverage; }
        }

        /// <summary>Seconds the player has been under cover (runs down when out of cover).</summary>
        public float ShelterSeconds { get; private set; }

        /// <summary>True once the enemies have found the player's shelter.</summary>
        public bool SiegeActive
        {
            get { return ShelterSeconds > siegeGraceSeconds; }
        }

        /// <summary>Health left in the tree the player is using, 1 = healthy, 0 = about to collapse. 1 when not sheltered.</summary>
        public float TreeIntegrity { get; private set; }

        private Transform playerTransform;
        private PlayerController controller;
        private PlayerHealth health;
        private WeaponBase[] weapons;
        private EnemySpawner spawner;
        private float spawnerSearchTimer;
        private float siegeSpawnTimer;
        private float drainTimer;
        private readonly List<GameObject> siegeEnemies = new List<GameObject>();

        private const float DrainStep = 0.25f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            TreeIntegrity = 1f;
        }

        private void OnDestroy()
        {
            ResetPenalties();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!ResolvePlayer()) return;

            // Paused, levelling up, game over: everything waits.
            if (GameManager.Instance != null && GameManager.Instance.currentState != GameManager.GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            Vector2 position = playerTransform.position;

            HazeZoneField field = HazeZoneField.Instance;
            ShelterTreeField trees = ShelterTreeField.Instance;

            CurrentRain = field != null ? field.RainAt(position) : 0f;
            Coverage = trees != null ? trees.CoverageAt(position) : 0f;

            // Rain that reaches the player: the downpour, minus what the tree holds off.
            float reaching = CurrentRain * (1f - Coverage);
            float effective = Mathf.Clamp01((reaching - safeRain) / Mathf.Max(0.01f, 1f - safeRain));

            bool dashing = controller != null && controller.isDashing;
            if (!dashing)
            {
                if (effective > 0.02f)
                {
                    soak += fillPerSecond * effective * dt;
                }
                else
                {
                    soak -= recoverPerSecond * dt;
                }
                soak = Mathf.Clamp01(soak);
            }

            UpdateShelter(position, trees, dt);
            ApplyPenalties(dashing, dt);
        }

        // ---------------------------------------------------------------- shelter and siege

        private void UpdateShelter(Vector2 position, ShelterTreeField trees, float dt)
        {
            if (!IsSheltered || trees == null)
            {
                TreeIntegrity = 1f;
                ShelterSeconds = Mathf.Max(0f, ShelterSeconds - (siegeCooldownPerSecond * dt));
                siegeSpawnTimer = 0f;
                PruneSiege();
                return;
            }

            // The tree pays for the shelter.
            ShelterTree tree = trees.FindCoveringTree(position, minCoverage);
            Vector2 center = position;
            if (tree != null)
            {
                trees.WearTree(tree, dt);
                TreeIntegrity = 1f - tree.wear;
                center = tree.position;
            }

            ShelterSeconds += dt;

            // The enemies find the shelter.
            if (ShelterSeconds > siegeGraceSeconds)
            {
                float t = Mathf.Clamp01((ShelterSeconds - siegeGraceSeconds) / Mathf.Max(0.1f, siegeRampSeconds));
                float interval = Mathf.Lerp(siegeSlowestInterval, siegeFastestInterval, t);

                siegeSpawnTimer += dt;
                if (siegeSpawnTimer >= interval)
                {
                    siegeSpawnTimer = 0f;
                    SpawnBesieger(center);
                }
            }
        }

        private void SpawnBesieger(Vector2 center)
        {
            PruneSiege();
            if (siegeEnemies.Count >= siegeMaxEnemies) return;

            if (spawner == null)
            {
                spawnerSearchTimer -= Time.deltaTime;
                if (spawnerSearchTimer > 0f) return;
                spawnerSearchTimer = 2f;
                spawner = Object.FindFirstObjectByType<EnemySpawner>();
                if (spawner == null) return;
            }

            GameObject enemy = spawner.SpawnSiegeEnemy(center, siegeRadius * WorldScale.CharacterHeight);
            if (enemy != null)
            {
                siegeEnemies.Add(enemy);
            }
        }

        private void PruneSiege()
        {
            for (int i = siegeEnemies.Count - 1; i >= 0; i--)
            {
                if (siegeEnemies[i] == null)
                {
                    siegeEnemies.RemoveAt(i);
                }
            }
        }

        // ---------------------------------------------------------------- penalties

        private void ApplyPenalties(bool dashing, float dt)
        {
            float corrosion = Mathf.Lerp(1f, minFireRateMultiplier, SmoothEdge(0.2f, 0.8f, soak));
            if (weapons != null)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    if (weapons[i] != null) weapons[i].corrosionMultiplier = corrosion;
                }
            }

            if (controller != null)
            {
                controller.rainSpeedMultiplier = Mathf.Lerp(1f, minSpeedMultiplier, SmoothEdge(0.55f, 1f, soak));
            }

            if (health != null && soak >= 0.999f && !dashing)
            {
                drainTimer += dt;
                while (drainTimer >= DrainStep)
                {
                    drainTimer -= DrainStep;
                    health.TakeEnvironmentDamage(drainPerSecond * DrainStep);
                }
            }
            else
            {
                drainTimer = 0f;
            }
        }

        private bool ResolvePlayer()
        {
            if (playerTransform == null)
            {
                playerTransform = PlayerLocator.PlayerTransform;
                if (playerTransform == null) return false;

                controller = playerTransform.GetComponent<PlayerController>();
                health = playerTransform.GetComponent<PlayerHealth>();
                weapons = playerTransform.GetComponentsInChildren<WeaponBase>(true);
            }
            return true;
        }

        private void ResetPenalties()
        {
            if (controller != null) controller.rainSpeedMultiplier = 1f;
            if (weapons != null)
            {
                for (int i = 0; i < weapons.Length; i++)
                {
                    if (weapons[i] != null) weapons[i].corrosionMultiplier = 1f;
                }
            }
        }

        private static float SmoothEdge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - (2f * t));
        }
    }
}

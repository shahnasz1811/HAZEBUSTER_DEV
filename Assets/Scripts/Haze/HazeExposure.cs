using UnityEngine;
using HazeBuster.Core;
using HazeBuster.Player;
using HazeBuster.Utility;

namespace HazeBuster.Haze
{
    /// <summary>
    /// The smog exposure meter.
    ///
    /// Standing in thick haze fills the meter, clean air empties it. The player is not hurt at once;
    /// the fuller the meter, the worse it gets:
    ///   * from about 20 % full, the vision circle starts to shrink (down to Min Vision Multiplier),
    ///   * from about 55 % full, the player slows down (down to Min Speed Multiplier),
    ///   * at 100 % the suit loses Drain Per Second HP every second, until the meter drops.
    ///
    /// While the player is dashing the meter does not move (neither up nor down, and no drain).
    /// Masks (the Respirator Filter upgrade) slow the filling down through Add Mask Protection.
    /// </summary>
    public class HazeExposure : MonoBehaviour
    {
        public static HazeExposure Instance { get; private set; }

        [Header("Meter")]
        [Range(0f, 1f)]
        public float exposure = 0f;
        [Range(0f, 0.95f)]
        [Tooltip("Haze thinner than this is harmless (the forecast stays under it).")]
        public float safeDensity = 0.30f;
        [Tooltip("Meter filled per second in the thickest haze, before masks.")]
        public float fillPerSecond = 0.10f;
        [Tooltip("Meter emptied per second in clean air.")]
        public float recoverPerSecond = 0.22f;

        [Header("Mask")]
        [Range(0f, 0.8f)]
        [Tooltip("0 = no protection. 0.5 = the meter fills half as fast. Raised by the Respirator Filter upgrade.")]
        public float maskProtection = 0f;

        [Header("Penalties")]
        [Range(0.2f, 1f)]
        public float minVisionMultiplier = 0.5f;
        [Range(0.3f, 1f)]
        public float minSpeedMultiplier = 0.75f;
        [Tooltip("HP lost per second while the meter is full.")]
        public float drainPerSecond = 4f;

        /// <summary>How thick the haze is where the player stands (0 to 1).</summary>
        public float CurrentDensity { get; private set; }

        /// <summary>True while the haze at the player is thick enough to fill the meter.</summary>
        public bool InHaze
        {
            get { return CurrentDensity > safeDensity; }
        }

        private Transform playerTransform;
        private PlayerHealth health;
        private PlayerController controller;
        private PlayerVision vision;
        private float drainTimer;

        private const float DrainStep = 0.25f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            ResetPenalties();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Adds mask protection (for example 0.2 per Respirator Filter rank).</summary>
        public void AddMaskProtection(float amount)
        {
            maskProtection = Mathf.Clamp(maskProtection + amount, 0f, 0.8f);
        }

        private void Update()
        {
            if (!ResolvePlayer()) return;

            // Paused, levelling up, game over: the meter waits.
            if (GameManager.Instance != null && GameManager.Instance.currentState != GameManager.GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            HazeZoneField field = HazeZoneField.Instance;
            CurrentDensity = field != null ? field.DensityAt(playerTransform.position) : 0f;

            bool dashing = controller != null && controller.isDashing;
            if (!dashing)
            {
                float effective = Mathf.Clamp01((CurrentDensity - safeDensity) / Mathf.Max(0.01f, 1f - safeDensity));
                if (effective > 0.02f)
                {
                    exposure += fillPerSecond * effective * (1f - maskProtection) * dt;
                }
                else
                {
                    exposure -= recoverPerSecond * dt;
                }
                exposure = Mathf.Clamp01(exposure);
            }

            ApplyPenalties(dashing, dt);
        }

        private void ApplyPenalties(bool dashing, float dt)
        {
            if (vision != null)
            {
                vision.hazeVisionMultiplier = Mathf.Lerp(1f, minVisionMultiplier, SmoothEdge(0.2f, 0.9f, exposure));
            }
            if (controller != null)
            {
                controller.speedMultiplier = Mathf.Lerp(1f, minSpeedMultiplier, SmoothEdge(0.55f, 1f, exposure));
            }

            if (health != null && exposure >= 0.999f && !dashing)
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

                health = playerTransform.GetComponent<PlayerHealth>();
                controller = playerTransform.GetComponent<PlayerController>();
                vision = playerTransform.GetComponent<PlayerVision>();
                if (vision == null) vision = playerTransform.GetComponentInChildren<PlayerVision>();
            }
            return true;
        }

        private void ResetPenalties()
        {
            if (vision != null) vision.hazeVisionMultiplier = 1f;
            if (controller != null) controller.speedMultiplier = 1f;
        }

        private static float SmoothEdge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - (2f * t));
        }
    }
}

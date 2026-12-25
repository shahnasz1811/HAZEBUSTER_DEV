using System;
using System.Collections;
using UnityEngine;
using DG.Tweening;
using HazeBuster.Core;
using HazeBuster.Enemies;
using HazeBuster.Environment;
using HazeBuster.Utility;

namespace HazeBuster.Boss
{
    /// <summary>
    /// The Mega Wildfire Nexus: The core Fire Boss that symbolizes the slash-and-burn crisis.
    /// A huge, slow, heavy-hitting multi-phase boss with fireball barrages, ember summons and ground infernos.
    /// It cannot be knocked back. It arrives with an intro cutscene (camera shake and name banner) and dies in
    /// an explosion that ends with the fire being put out. Defeating it triggers VICTORY!
    /// </summary>
    public class FireBoss : EnemyBase
    {
        public static FireBoss Instance { get; private set; }

        public enum BossPhase
        {
            Phase1_BlazeSurge,
            Phase2_HazeSmother,
            Phase3_GambutInferno
        }

        [Header("Boss Identity")]
        public BossPhase currentPhase = BossPhase.Phase1_BlazeSurge;

        [Header("Boss Attacks")]
        public GameObject fireballPrefab;
        public GameObject emberMinionPrefab;
        public GameObject burningGroundPrefab;
        public float attackInterval = 3.5f;

        [Header("Heavy Hitter Tuning")]
        [Tooltip("The boss is drawn and hit-tested this many times larger than its Art Library size.")]
        public float sizeMultiplier = 1.7f;
        [Tooltip("Fireballs are this many times larger than the Fireball prefab.")]
        public float fireballScale = 1.8f;
        public float novaDamage = 35f;
        public float novaSpeed = 5.5f;
        public float barrageDamage = 45f;
        public float barrageSpeed = 7.5f;

        [Header("Intro & Death Scenes")]
        public bool playIntroCutscene = true;
        public string introTitle = "THE MEGA WILDFIRE NEXUS";
        public string introSubtitle = "The peatland is burning. Put it out!";

        public event Action<float, float> OnBossHealthChanged; // (current, max)

        private float attackTimer = 0f;
        private bool introPlaying = false;
        private bool dying = false;

        // Starting values for a NEW boss. Once the prefab exists, the numbers in its Inspector are the
        // ones used. (They used to be forced in Start() on every spawn, so changing them did nothing.)
        public FireBoss()
        {
            enemyName = "The Mega Wildfire Nexus";
            maxHealth = 3500f;      // sturdy
            moveSpeed = 0.9f;       // slow
            contactDamage = 55f;    // heavy
            dewDropAmount = 25;     // Massive reward for defeating boss
            immuneToKnockback = true;
        }

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            despawnWhenFar = false;      // the boss must never vanish when the player runs far away
            immuneToKnockback = true;    // too heavy to be pushed around
        }

        protected override void Start()
        {
            base.Start(); // fills health from the Inspector's Max Health

            OnBossHealthChanged?.Invoke(currentHealth, maxHealth);
            StartCoroutine(StartupRoutine());
        }

        /// <summary>
        /// Freezes the world at once, grows the boss to its full size and plays the intro cutscene.
        /// </summary>
        private IEnumerator StartupRoutine()
        {
            introPlaying = true;

            if (playIntroCutscene && GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameManager.GameState.Cutscene);
            }

            // Wait one frame so ArtSlot (which runs later) finishes sizing the sprite, hitbox and shadow
            // before the scale is changed.
            yield return null;

            Vector3 finalScale = transform.localScale * sizeMultiplier;

            if (!playIntroCutscene)
            {
                transform.localScale = finalScale;
                introPlaying = false;
                yield break;
            }

            transform.localScale = finalScale * 0.05f; // it rises out of the ground during the cutscene
            BossCutscene.PlayIntro(this, finalScale, introTitle, introSubtitle, EndIntro);
        }

        private void EndIntro()
        {
            introPlaying = false;
            if (GameManager.Instance != null && GameManager.Instance.currentState == GameManager.GameState.Cutscene)
            {
                GameManager.Instance.SetState(GameManager.GameState.Playing);
            }
        }

        protected override void Update()
        {
            base.Update();

            if (introPlaying || dying) return;

            if (GameManager.Instance != null && GameManager.Instance.currentState != GameManager.GameState.Playing)
            {
                return;
            }

            // Phase transitions based on HP percentage
            float hpPercent = currentHealth / maxHealth;
            if (hpPercent > 0.66f)
            {
                currentPhase = BossPhase.Phase1_BlazeSurge;
            }
            else if (hpPercent > 0.33f)
            {
                currentPhase = BossPhase.Phase2_HazeSmother;
            }
            else
            {
                currentPhase = BossPhase.Phase3_GambutInferno;
            }

            // Attack cycle
            attackTimer += Time.deltaTime;
            float currentCooldown = currentPhase == BossPhase.Phase3_GambutInferno ? attackInterval * 0.7f : attackInterval;

            if (attackTimer >= currentCooldown)
            {
                attackTimer = 0f;
                PerformRandomAttack();
            }
        }

        protected override void Move()
        {
            if (playerTransform == null) return;

            // Looming, slow approach
            Vector2 dir = ((Vector2)(playerTransform.position - transform.position)).normalized;
            rb.linearVelocity = dir * moveSpeed;

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = dir.x < 0;
            }
        }

        public override void TakeWaterDamage(float damageAmount)
        {
            // Untouchable while it rises for the intro scene and while it blows up.
            if (introPlaying || dying) return;

            base.TakeWaterDamage(damageAmount);
            OnBossHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private void PerformRandomAttack()
        {
            int attackRoll = UnityEngine.Random.Range(0, 3);

            switch (attackRoll)
            {
                case 0:
                    StartCoroutine(AttackFireballNova());
                    break;
                case 1:
                    StartCoroutine(AttackFireBreathBarrage());
                    break;
                case 2:
                    if (currentPhase == BossPhase.Phase3_GambutInferno)
                        AttackGambutInferno();
                    else
                        AttackSummonEmbers();
                    break;
            }
        }

        /// <summary>A heavy attack makes the body heave and the camera thump.</summary>
        private void Telegraph(float shakeStrength, float shakeTime)
        {
            transform.DOPunchScale(transform.localScale * 0.12f, 0.35f, 6, 0.6f).SetLink(gameObject);

            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.Shake(shakeStrength, shakeTime);
            }
        }

        /// <summary>Spawns one big fireball from the pool. Each reuse gets its size set again.</summary>
        private FireProjectile SpawnFireball()
        {
            GameObject fb = PoolManager.Spawn(fireballPrefab, transform.position, Quaternion.identity);
            fb.transform.localScale = fireballPrefab.transform.localScale * fireballScale;
            return fb.GetComponent<FireProjectile>();
        }

        /// <summary>
        /// Attack 1: Emits an expanding concentric ring of heavy fireballs in 360 degrees.
        /// </summary>
        private IEnumerator AttackFireballNova()
        {
            if (fireballPrefab == null) yield break;

            Telegraph(0.35f, 0.45f);

            int count = currentPhase == BossPhase.Phase3_GambutInferno ? 20 : 12;
            float step = 360f / count;

            for (int i = 0; i < count; i++)
            {
                float angle = i * step;
                float rad = angle * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                FireProjectile fp = SpawnFireball();
                if (fp != null)
                {
                    fp.Initialize(dir, novaDamage, novaSpeed);
                }
            }

            yield return null;
        }

        /// <summary>
        /// Attack 2: Rapid stream of heavy fireballs aimed at the player's position.
        /// </summary>
        private IEnumerator AttackFireBreathBarrage()
        {
            if (fireballPrefab == null || playerTransform == null) yield break;

            int burstCount = 5;
            for (int i = 0; i < burstCount; i++)
            {
                if (playerTransform == null || dying) break;
                Vector2 dir = ((Vector2)(playerTransform.position - transform.position)).normalized;

                FireProjectile fp = SpawnFireball();
                if (fp != null)
                {
                    fp.Initialize(dir, barrageDamage, barrageSpeed);
                }

                if (CameraFollow.Instance != null)
                {
                    CameraFollow.Instance.Shake(0.12f, 0.15f);
                }

                yield return new WaitForSeconds(0.25f);
            }
        }

        /// <summary>
        /// Attack 3A: Summons a pack of ember swarmers around the boss.
        /// </summary>
        private void AttackSummonEmbers()
        {
            if (emberMinionPrefab == null) return;

            Telegraph(0.25f, 0.35f);

            int spawnCount = 6;
            for (int i = 0; i < spawnCount; i++)
            {
                Vector3 spawnOffset = (Vector3)UnityEngine.Random.insideUnitCircle * 3f;
                Instantiate(emberMinionPrefab, transform.position + spawnOffset, Quaternion.identity);
            }
        }

        /// <summary>
        /// Attack 3B: Ignites several patches of smoldering peat around the arena floor.
        /// </summary>
        private void AttackGambutInferno()
        {
            if (burningGroundPrefab == null) return;

            Telegraph(0.4f, 0.5f);

            int patchCount = 8;
            for (int i = 0; i < patchCount; i++)
            {
                Vector3 randomOffset = (Vector3)UnityEngine.Random.insideUnitCircle * 7f;
                Instantiate(burningGroundPrefab, transform.position + randomOffset, Quaternion.identity);
            }
        }

        protected override void Die()
        {
            if (dying) return;
            dying = true;

            Debug.Log("<color=green>[FireBoss] Wildfire core extinguished!</color>");

            // Stop it hurting anyone and freeze the world for the death scene.
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            {
                c.enabled = false;
            }
            rb.linearVelocity = Vector2.zero;
            GameManager.Instance?.SetState(GameManager.GameState.Cutscene);

            BossCutscene.PlayDeath(this, FinishDeath);
        }

        /// <summary>Runs when the explosion scene ends: drops the reward, removes the boss, wins the run.</summary>
        private void FinishDeath()
        {
            base.Die(); // dew drops, kill count, remove the boss
            GameManager.Instance?.TriggerVictory();
        }
    }
}

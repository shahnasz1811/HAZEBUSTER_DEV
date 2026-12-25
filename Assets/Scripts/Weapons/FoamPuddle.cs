using UnityEngine;
using DG.Tweening;
using HazeBuster.Environment;
using HazeBuster.Enemies;
using HazeBuster.Haze;

namespace HazeBuster.Weapons
{
    /// <summary>
    /// Created when a Foam Bomb detonates.
    /// Spreads an expanding chemical foam circle that douses burning ground and drenches enemies.
    /// </summary>
    public class FoamPuddle : MonoBehaviour
    {
        [Header("Puddle Stats")]
        public float duration = 5f;
        public float damagePerSecond = 25f;
        public float slowMultiplier = 0.4f;
        public float maxRadius = 3f;

        [Header("Haze")]
        [Tooltip("The puddle washes the haze away in a circle this many times its radius.")]
        public float hazeClearRadiusScale = 1.3f;

        private SpriteRenderer sr;
        private CircleCollider2D col;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            col = GetComponent<CircleCollider2D>();
            if (col == null)
            {
                col = gameObject.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
            }
        }

        public void Initialize(float puddleDuration, float radius, float dps)
        {
            duration = puddleDuration;
            maxRadius = radius;
            damagePerSecond = dps;
            // The collider radius is in local units and the puddle is scaled up to maxRadius,
            // so use half the sprite width here: the world radius then equals maxRadius.
            col.radius = (sr != null && sr.sprite != null ? sr.sprite.bounds.size.x : 1f) * 0.5f;

            // The foam also washes the haze out of the air around it.
            HazeClearer.AddPocket(transform.position, radius * hazeClearRadiusScale, puddleDuration);

            PlayLifecycle();
        }

        /// <summary>
        /// Expand quickly, douse nearby fires, stay for the rest of the duration, fade out, then remove.
        /// </summary>
        private void PlayLifecycle()
        {
            float expandTime = 0.3f;
            float fadeTime = 0.5f;
            float spriteWidth = (sr != null && sr.sprite != null) ? sr.sprite.bounds.size.x : 1f;
            Vector3 targetScale = Vector3.one * (maxRadius * 2f / Mathf.Max(0.01f, spriteWidth));

            transform.localScale = Vector3.zero;

            Sequence seq = DOTween.Sequence().SetLink(gameObject);
            seq.Append(transform.DOScale(targetScale, expandTime).SetEase(Ease.OutCubic));
            seq.AppendCallback(ExtinguishOverlappingGround);
            seq.AppendInterval(Mathf.Max(0f, duration - expandTime - fadeTime));
            if (sr != null)
            {
                seq.Append(sr.DOFade(0f, fadeTime).SetEase(Ease.Linear));
            }
            else
            {
                seq.AppendInterval(fadeTime);
            }
            seq.OnComplete(() => Destroy(gameObject));
        }

        private void ExtinguishOverlappingGround()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, maxRadius);
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Hazard") || hit.GetComponent<BurningGround>() != null)
                {
                    hit.GetComponent<BurningGround>()?.Extinguish();
                }
            }
        }

        private void OnTriggerStay2D(Collider2D collision)
        {
            if (collision.CompareTag("Enemy"))
            {
                EnemyBase enemy = collision.GetComponent<EnemyBase>();
                if (enemy != null)
                {
                    enemy.TakeWaterDamage(damagePerSecond * Time.deltaTime);
                }
            }
            if (collision.CompareTag("Hazard") || collision.GetComponent<BurningGround>() != null)
            {
                collision.GetComponent<BurningGround>()?.Extinguish();
            }
        }
    }
}

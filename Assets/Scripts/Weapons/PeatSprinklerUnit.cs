using UnityEngine;
using HazeBuster.Utility;
using HazeBuster.Haze;

namespace HazeBuster.Weapons
{
    /// <summary>
    /// One sprinkler standing on the ground. It pops up, spins and sprays a ring of water for a
    /// few seconds, then folds away and disappears. Created by PeatSprinkler.
    ///
    /// Art: if PeatSprinkler has a Sprinkler Prefab, that is used as the look. Put a child object
    /// named "Spinner" inside it for the part that should rotate (if there is none, the whole
    /// prefab rotates). With no prefab, a simple stand-in is built from the water droplet sprite.
    /// </summary>
    public class PeatSprinklerUnit : MonoBehaviour
    {
        /// <summary>Everything the sprinkler needs to know, copied from the weapon when it is placed.</summary>
        public struct Settings
        {
            public GameObject dropletPrefab;
            public int nozzleCount;
            public float rotationSpeed;     // degrees per second
            public float spraysPerSecond;
            public float damage;
            public float dropletSpeed;
            public float dropletSize;
            public int pierceCount;
            public float knockback;
            public float dropletLifetime;   // seconds in the air: sets how far the spray reaches
            public float duration;          // seconds the sprinkler stays before it folds away
            public float hazeClearRadius;   // haze is washed away this far around the sprinkler
        }

        private const float GrowTime = 0.25f;
        private const float ShrinkTime = 0.35f;

        private Settings settings;
        private Vector3 fullScale = Vector3.one;
        private Transform spinner;
        private float age;
        private float spinAngle;
        private float sprayTimer;
        private bool running;

        public void Begin(Settings s)
        {
            settings = s;
            fullScale = transform.localScale;
            age = 0f;
            spinAngle = Random.Range(0f, 360f);
            sprayTimer = 0f;

            BuildVisualIfNeeded();
            SlantedPerspective.MakeUpright(gameObject);

            transform.localScale = Vector3.zero; // grows in during the first moments
            running = true;
        }

        private void Update()
        {
            if (!running) return;

            age += Time.deltaTime;
            if (age >= settings.duration)
            {
                Destroy(gameObject);
                running = false;
                return;
            }

            // Pop up at the start, fold away at the end.
            float scale = 1f;
            if (age < GrowTime) scale = age / GrowTime;
            else if (age > settings.duration - ShrinkTime) scale = Mathf.Clamp01((settings.duration - age) / ShrinkTime);
            transform.localScale = fullScale * scale;

            // The spray washes the haze out of the air around the sprinkler.
            // (The clear pocket removes itself shortly after these calls stop.)
            HazeClearer.SetFollowPocket(GetInstanceID(), transform.position, settings.hazeClearRadius);

            // Spin.
            spinAngle = Mathf.Repeat(spinAngle + settings.rotationSpeed * Time.deltaTime, 360f);
            if (spinner != null)
            {
                spinner.localRotation = Quaternion.Euler(0f, 0f, spinAngle);
            }

            // Spray, but not while it is still popping up or already folding away.
            if (age < GrowTime || age > settings.duration - ShrinkTime) return;

            sprayTimer -= Time.deltaTime;
            if (sprayTimer <= 0f)
            {
                Spray();
                sprayTimer = 1f / Mathf.Max(0.1f, settings.spraysPerSecond);
            }
        }

        private void Spray()
        {
            if (settings.dropletPrefab == null) return;

            int nozzles = Mathf.Max(1, settings.nozzleCount);
            float step = 360f / nozzles;

            for (int i = 0; i < nozzles; i++)
            {
                float rad = (spinAngle + (i * step)) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                GameObject obj = PoolManager.Spawn(settings.dropletPrefab, transform.position, Quaternion.identity);
                WaterProjectile proj = obj != null ? obj.GetComponent<WaterProjectile>() : null;
                if (proj != null)
                {
                    proj.Initialize(dir, settings.damage, settings.dropletSpeed, settings.dropletSize,
                        settings.pierceCount, settings.knockback, settings.dropletLifetime);
                }
            }
        }

        // ------------------------------------------------------------ look

        private void BuildVisualIfNeeded()
        {
            spinner = transform.Find("Spinner");

            // A prefab that already has its own art is used as it is.
            if (GetComponentInChildren<SpriteRenderer>(true) != null)
            {
                if (spinner == null) spinner = transform;
                return;
            }

            spinner = new GameObject("Spinner").transform;
            spinner.SetParent(transform, false);

            SpriteRenderer reference = settings.dropletPrefab != null
                ? settings.dropletPrefab.GetComponentInChildren<SpriteRenderer>()
                : null;
            Sprite sprite = reference != null ? reference.sprite : null;
            if (sprite == null)
            {
                Debug.LogWarning("[HAZEBUSTER] The Peat Sprinkler has no picture to show. Give the Peat Sprinkler a Sprinkler Prefab, or a Droplet Prefab that has a sprite.");
                return;
            }

            // Sizes are measured in "player heights" so the stand-in fits whatever size your art has.
            float characterHeight = WorldScale.CharacterHeight;
            float unit = characterHeight / Mathf.Max(0.001f, sprite.bounds.size.y); // scale that makes this sprite one player tall

            AddPart("Head", transform, Vector3.zero, 0.4f * unit, new Color(0.55f, 0.72f, 0.85f, 1f), sprite, reference, -1);

            int nozzles = Mathf.Max(1, settings.nozzleCount);
            for (int i = 0; i < nozzles; i++)
            {
                float rad = (360f / nozzles) * i * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * (0.35f * characterHeight);
                AddPart("Nozzle" + i, spinner, pos, 0.18f * unit, new Color(0.15f, 0.75f, 1f, 1f), sprite, reference, 0);
            }
        }

        private static void AddPart(string partName, Transform parent, Vector3 localPosition, float scale,
            Color color, Sprite sprite, SpriteRenderer reference, int orderOffset)
        {
            GameObject go = new GameObject(partName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerID = reference.sortingLayerID;
            sr.sortingOrder = reference.sortingOrder + orderOffset;
        }
    }
}

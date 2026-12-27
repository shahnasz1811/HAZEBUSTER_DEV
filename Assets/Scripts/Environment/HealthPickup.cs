using UnityEngine;
using HazeBuster.Player;
using HazeBuster.Utility;

namespace HazeBuster.Environment
{
    /// <summary>
    /// Suit coolant pickup: heals the player when collected. Dropped now and then by defeated enemies.
    /// It stays on the ground while the player is at full health, so it is never wasted.
    /// Art: put a sprite at Assets/Resources/HealthPickup to replace the built-in red cross.
    /// </summary>
    public class HealthPickup : MonoBehaviour
    {
        private const float HealAmount = 30f;
        private const int MaxOnGround = 5;
        private const float DespawnDistance = 40f;
        private const float HeightInCharacters = 0.45f;

        /// <summary>
        /// The drop chance rises as the player gets hurt: at 0 HP missing it is the enemy's normal chance, and at
        /// almost no health it is (1 + this) times higher. This replaces the old heal card, so healing finds you
        /// when you need it.
        /// </summary>
        private const float LowHealthBonus = 3f;

        private static int activeCount;
        private static Sprite cachedSprite;

        private float speed = 7f;
        private bool attracted;

        /// <summary>Rolls the drop chance and, if it succeeds, leaves a health pickup at the position.</summary>
        public static void TryDrop(Vector3 position, float chance, SpriteRenderer sortingReference)
        {
            if (chance <= 0f || activeCount >= MaxOnGround) return;
            if (Random.value > chance * LowHealthMultiplier()) return;

            GameObject go = new GameObject("HealthPickup");
            go.transform.position = position;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetSprite();
            if (sortingReference != null)
            {
                sr.sortingLayerID = sortingReference.sortingLayerID;
                sr.sortingOrder = sortingReference.sortingOrder + 1;
            }

            float height = Mathf.Max(0.001f, sr.sprite.bounds.size.y);
            go.transform.localScale = Vector3.one * (WorldScale.CharacterHeight * HeightInCharacters / height);

            SlantedPerspective.MakeUpright(go);
            go.AddComponent<HealthPickup>();
        }

        private void OnEnable() { activeCount++; }
        private void OnDisable() { activeCount--; }

        /// <summary>1 at full health, up to 1 + LowHealthBonus when the player is nearly dead.</summary>
        private static float LowHealthMultiplier()
        {
            Transform player = PlayerLocator.PlayerTransform;
            if (player == null) return 1f;

            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health == null || health.maxHealth <= 0f) return 1f;

            float missing = 1f - Mathf.Clamp01(health.currentHealth / health.maxHealth);
            return 1f + LowHealthBonus * missing;
        }

        private void Update()
        {
            Transform player = PlayerLocator.PlayerTransform;
            if (player == null) return;

            float distance = Vector2.Distance(transform.position, player.position);
            if (distance > DespawnDistance)
            {
                Destroy(gameObject);
                return;
            }

            PlayerHealth health = player.GetComponent<PlayerHealth>();
            if (health == null || health.currentHealth <= 0f || health.currentHealth >= health.maxHealth)
            {
                attracted = false;
                speed = 7f;
                return;
            }

            PlayerExperience experience = PlayerLocator.Experience;
            float range = experience != null ? experience.currentMagnetRadius : 1.2f;
            if (distance <= range) attracted = true;
            if (!attracted) return;

            speed += 18f * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, player.position, speed * Time.deltaTime);

            if (Vector2.Distance(transform.position, player.position) < 0.45f)
            {
                health.Heal(HealAmount);
                enabled = false; // never heal twice
                Destroy(gameObject);
            }
        }

        private static Sprite GetSprite()
        {
            if (cachedSprite != null) return cachedSprite;

            cachedSprite = Resources.Load<Sprite>("HealthPickup");
            if (cachedSprite != null) return cachedSprite;

            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    bool border = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                    bool cross = (x >= 6 && x <= 9 && y >= 3 && y <= 12) || (y >= 6 && y <= 9 && x >= 3 && x <= 12);
                    Color color = border ? new Color(0.35f, 0.02f, 0.05f) : cross ? Color.white : new Color(0.9f, 0.15f, 0.2f);
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();

            cachedSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return cachedSprite;
        }

        // Static fields survive a play session when Domain Reload is switched off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            activeCount = 0;
            cachedSprite = null;
        }
    }
}

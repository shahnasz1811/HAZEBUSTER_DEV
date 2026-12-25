using UnityEngine;
using DG.Tweening;
using HazeBuster.Utility;

namespace HazeBuster.Boss
{
    /// <summary>
    /// Code-built visual effects for the boss scenes: fiery explosions and rising steam.
    /// They use one generated soft circle sprite, so no art files are needed, and all tweens use
    /// unscaled time because the game is paused during the cutscenes.
    /// </summary>
    public static class BossEffects
    {
        private static Sprite softCircle;

        // Static fields can survive a play session when Domain Reload is switched off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            softCircle = null;
        }

        /// <summary>A white circle with soft edges, generated once and tinted by each effect.</summary>
        public static Sprite SoftCircle
        {
            get
            {
                if (softCircle == null)
                {
                    const int size = 64;
                    Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;

                    Color32[] pixels = new Color32[size * size];
                    float radius = (size - 1) * 0.5f;
                    Vector2 centre = new Vector2(radius, radius);
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float d = Vector2.Distance(new Vector2(x, y), centre) / radius;
                            float a = Mathf.Clamp01(1f - d);
                            a = a * a * (3f - 2f * a); // smoothstep
                            pixels[(y * size) + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                        }
                    }
                    texture.SetPixels32(pixels);
                    texture.Apply();

                    softCircle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
                    softCircle.name = "FX_SoftCircle";
                }
                return softCircle;
            }
        }

        private static SpriteRenderer NewBlob(Vector3 position, Color color, int sortingOrder, float scale)
        {
            GameObject go = new GameObject("FX_Blob");
            go.transform.position = position;
            go.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SoftCircle;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            // Slanted camera: stand the effect up facing the camera instead of lying on the ground.
            SlantedPerspective.MakeUpright(go);
            return sr;
        }

        private static void GrowAndFade(SpriteRenderer sr, float endScale, float duration, Ease scaleEase)
        {
            GameObject go = sr.gameObject;
            go.transform.DOScale(endScale, duration).SetEase(scaleEase).SetUpdate(true).SetLink(go);
            sr.DOFade(0f, duration).SetEase(Ease.InQuad).SetUpdate(true).SetLink(go)
                .OnComplete(() => Object.Destroy(go));
        }

        /// <summary>A fireball burst: bright core, orange blast and flying sparks. Size is in world units.</summary>
        public static void Explosion(Vector3 position, float size)
        {
            float time = 0.55f;

            SpriteRenderer fire = NewBlob(position, new Color(1f, 0.45f, 0.08f, 0.95f), 140, size * 0.3f);
            GrowAndFade(fire, size * 1.5f, time * 1.3f, Ease.OutCubic);

            SpriteRenderer core = NewBlob(position, new Color(1f, 0.95f, 0.65f, 1f), 141, size * 0.2f);
            GrowAndFade(core, size * 0.9f, time, Ease.OutQuad);

            for (int i = 0; i < 7; i++)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                SpriteRenderer spark = NewBlob(position, new Color(1f, 0.75f, 0.2f, 1f), 142, size * 0.12f);
                Vector3 end = position + (Vector3)(direction * Random.Range(0.6f, 1.2f) * size);
                spark.transform.DOMove(end, time).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(spark.gameObject);
                GrowAndFade(spark, size * 0.04f, time, Ease.InQuad);
            }
        }

        /// <summary>A grey-white puff of steam that drifts up and fades: the fire going out.</summary>
        public static void SteamPuff(Vector3 position)
        {
            float duration = Random.Range(1.2f, 1.8f);
            float startScale = Random.Range(0.8f, 1.3f);

            SpriteRenderer puff = NewBlob(position, new Color(0.85f, 0.9f, 0.95f, 0.55f), 130, startScale);
            GameObject go = puff.gameObject;

            Vector3 end = position + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(1.5f, 2.5f), 0f);
            go.transform.DOMove(end, duration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(go);
            GrowAndFade(puff, startScale * 2.4f, duration, Ease.OutQuad);
        }
    }
}

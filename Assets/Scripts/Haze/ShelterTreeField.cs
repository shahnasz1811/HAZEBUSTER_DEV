using System.Collections.Generic;
using UnityEngine;
using HazeBuster.Art;
using HazeBuster.Utility;

namespace HazeBuster.Haze
{
    /// <summary>One shelter tree in the world.</summary>
    public class ShelterTree
    {
        public Vector2 position;
        public long key;
        public float heightInCharacters;
        public bool flip;
        /// <summary>0 = healthy, 1 = collapsed. Rises while the player shelters under it.</summary>
        public float wear;
        public bool collapsed;
        public SpriteRenderer renderer;
    }

    /// <summary>
    /// The trees that give cover from acid rain.
    ///
    /// LAYOUT: the world is cut into small cells (Cell Size). Each cell may hold one tree, decided only
    /// by (world seed, cell x, cell y), so a tree is always in the same place and nothing has to be
    /// stored. Trees exist all the time (the forest is part of the world); they only matter when it
    /// rains. Only the cells near the player are drawn.
    ///
    /// COVER: a tree shades a circle on the ground around its foot (Canopy Radius). The haze overlay
    /// draws that as a dry, shaded patch with no rain in it, so players can see where cover is.
    ///
    /// WEAR: while the player shelters under a tree in the rain it corrodes (WearTree), turns sickly
    /// yellow, and after Life Seconds of use it collapses into a stump that gives no cover. A collapsed
    /// tree stays collapsed for the rest of the run.
    ///
    /// ART: put your own tree and stump sprites in the Art Library (Shelter Tree, Collapsed Tree).
    /// Until then generated pixel-art placeholders are used. Trees have no collider: enemies and the
    /// player walk through them.
    /// </summary>
    [DefaultExecutionOrder(-40)] // after the zone field, before the exposure scripts
    public class ShelterTreeField : MonoBehaviour
    {
        public static ShelterTreeField Instance { get; private set; }

        [Header("Layout")]
        [Tooltip("Side of one cell in world units. Each cell has at most one tree.")]
        public float cellSize = 14f;
        [Range(0f, 1f)]
        [Tooltip("Chance that a cell has a tree. 0.55 puts cover within about 10 units of you almost everywhere.")]
        public float treeChance = 0.55f;
        [Tooltip("Trees closer than this to the world origin are skipped, so the player does not start inside one.")]
        public float clearRadiusAtOrigin = 4f;
        [Tooltip("Trees this far from the player (world units) or closer are drawn.")]
        public float loadRadius = 42f;

        [Header("Look")]
        [Tooltip("Tree height in character heights (the player's height).")]
        public Vector2 heightInCharacters = new Vector2(2.4f, 3.2f);
        [Tooltip("Height of the stump a tree leaves when it collapses, in character heights.")]
        public float stumpHeightInCharacters = 0.5f;
        [Tooltip("Above props and ground marks (-5), below the haze (-2) so haze and rain fall over the trees.")]
        public int sortingOrder = -4;

        [Header("Cover and wear")]
        [Tooltip("Radius of the dry patch under a tree, in character heights.")]
        public float canopyRadius = 2.0f;
        [Tooltip("Seconds of shelter a tree gives in total before it collapses.")]
        public float lifeSeconds = 15f;

        /// <summary>Time.time of the last collapse, for the HUD.</summary>
        public float LastCollapseTime { get; private set; } = -100f;

        /// <summary>Raised when a tree collapses, with its position.</summary>
        public event System.Action<Vector2> TreeCollapsed;

        private readonly Dictionary<Vector2Int, ShelterTree> loaded = new Dictionary<Vector2Int, ShelterTree>();
        private readonly Dictionary<long, float> wearByKey = new Dictionary<long, float>();
        private readonly List<ShelterTree> active = new List<ShelterTree>(32);
        private readonly List<Vector2Int> removeBuffer = new List<Vector2Int>();
        private readonly Stack<SpriteRenderer> idle = new Stack<SpriteRenderer>();
        private readonly List<Object> generated = new List<Object>();
        private readonly Dictionary<Sprite, Sprite> feetSprites = new Dictionary<Sprite, Sprite>();

        private Sprite treeSprite;
        private Sprite stumpSprite;
        private int seed = 12345;
        private Vector2Int lastCell;
        private bool hasCell;

        // ---------------------------------------------------------------- lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (HazeZoneField.Instance != null)
            {
                seed = HazeZoneField.Instance.seed;
            }

            BuildSprites();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            foreach (KeyValuePair<Vector2Int, ShelterTree> pair in loaded)
            {
                if (pair.Value != null && pair.Value.renderer != null)
                {
                    Destroy(pair.Value.renderer.gameObject);
                }
            }
            while (idle.Count > 0)
            {
                SpriteRenderer sr = idle.Pop();
                if (sr != null) Destroy(sr.gameObject);
            }
            for (int i = 0; i < generated.Count; i++)
            {
                if (generated[i] != null) Destroy(generated[i]);
            }
        }

        private void Update()
        {
            if (!WorldScale.IsReady) return;

            Transform player = PlayerLocator.PlayerTransform;
            if (player == null) return;

            Vector2 p = player.position;
            Vector2Int cell = new Vector2Int(Mathf.FloorToInt(p.x / cellSize), Mathf.FloorToInt(p.y / cellSize));

            // Nothing to do while the player stays in the same cell.
            if (hasCell && cell == lastCell) return;
            hasCell = true;
            lastCell = cell;

            int radiusCells = Mathf.Max(1, Mathf.CeilToInt(loadRadius / cellSize));

            removeBuffer.Clear();
            foreach (KeyValuePair<Vector2Int, ShelterTree> pair in loaded)
            {
                if (Mathf.Abs(pair.Key.x - cell.x) > radiusCells + 1 || Mathf.Abs(pair.Key.y - cell.y) > radiusCells + 1)
                {
                    removeBuffer.Add(pair.Key);
                }
            }
            for (int i = 0; i < removeBuffer.Count; i++)
            {
                UnloadCell(removeBuffer[i]);
            }

            for (int y = cell.y - radiusCells; y <= cell.y + radiusCells; y++)
            {
                for (int x = cell.x - radiusCells; x <= cell.x + radiusCells; x++)
                {
                    Vector2Int key = new Vector2Int(x, y);
                    if (!loaded.ContainsKey(key))
                    {
                        LoadCell(key);
                    }
                }
            }

            active.Clear();
            foreach (KeyValuePair<Vector2Int, ShelterTree> pair in loaded)
            {
                if (pair.Value != null) active.Add(pair.Value);
            }
        }

        // ---------------------------------------------------------------- cover queries

        /// <summary>How well this point is covered: 0 = open sky, 1 = right under a healthy tree.</summary>
        public float CoverageAt(Vector2 point)
        {
            if (active.Count == 0) return 0f;

            float radius = canopyRadius * WorldScale.CharacterHeight;
            float radiusSqr = radius * radius;
            float best = 0f;

            for (int i = 0; i < active.Count; i++)
            {
                ShelterTree tree = active[i];
                if (tree.collapsed) continue;

                float sqr = (tree.position - point).sqrMagnitude;
                if (sqr >= radiusSqr) continue;

                float d = Mathf.Sqrt(sqr);
                float falloff = 1f - SmoothEdge(0.55f * radius, radius, d);
                if (falloff > best) best = falloff;
            }
            return best;
        }

        /// <summary>The healthy tree that covers this point best, if it covers it at least Min Coverage.</summary>
        public ShelterTree FindCoveringTree(Vector2 point, float minCoverage)
        {
            float radius = canopyRadius * WorldScale.CharacterHeight;
            ShelterTree bestTree = null;
            float best = minCoverage;

            for (int i = 0; i < active.Count; i++)
            {
                ShelterTree tree = active[i];
                if (tree.collapsed) continue;

                float d = Vector2.Distance(tree.position, point);
                if (d >= radius) continue;

                float falloff = 1f - SmoothEdge(0.55f * radius, radius, d);
                if (falloff >= best)
                {
                    best = falloff;
                    bestTree = tree;
                }
            }
            return bestTree;
        }

        /// <summary>The closest healthy tree, for the HUD arrow.</summary>
        public bool TryGetNearestTree(Vector2 from, out Vector2 position)
        {
            position = Vector2.zero;
            float best = float.MaxValue;
            bool found = false;

            for (int i = 0; i < active.Count; i++)
            {
                ShelterTree tree = active[i];
                if (tree.collapsed) continue;

                float d = (tree.position - from).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    position = tree.position;
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Uses up some of a tree's life (seconds of shelter). It collapses at zero.</summary>
        public void WearTree(ShelterTree tree, float seconds)
        {
            if (tree == null || tree.collapsed) return;

            tree.wear = Mathf.Clamp01(tree.wear + (seconds / Mathf.Max(1f, lifeSeconds)));
            wearByKey[tree.key] = tree.wear;

            if (tree.wear >= 0.999f)
            {
                tree.collapsed = true;
                LastCollapseTime = Time.time;
                ApplyLook(tree);

                if (TreeCollapsed != null)
                {
                    TreeCollapsed(tree.position);
                }
            }
            else
            {
                ApplyTint(tree);
            }
        }

        // ---------------------------------------------------------------- loading

        private void LoadCell(Vector2Int key)
        {
            ShelterTree tree = null;

            if (Hash01(key.x, key.y, 1) < treeChance)
            {
                // Keep trees away from the cell edges so two neighbours are never on top of each other.
                float px = (key.x + 0.15f + (0.7f * Hash01(key.x, key.y, 2))) * cellSize;
                float py = (key.y + 0.15f + (0.7f * Hash01(key.x, key.y, 3))) * cellSize;
                Vector2 position = new Vector2(px, py);

                if (position.magnitude >= clearRadiusAtOrigin * WorldScale.CharacterHeight)
                {
                    tree = new ShelterTree();
                    tree.position = position;
                    tree.key = (((long)key.x) << 32) ^ (long)(key.y & 0xFFFFFFFF);
                    tree.heightInCharacters = Mathf.Lerp(heightInCharacters.x, heightInCharacters.y, Hash01(key.x, key.y, 4));
                    tree.flip = Hash01(key.x, key.y, 5) < 0.5f;

                    float savedWear;
                    if (wearByKey.TryGetValue(tree.key, out savedWear))
                    {
                        tree.wear = savedWear;
                        tree.collapsed = savedWear >= 0.999f;
                    }

                    tree.renderer = Acquire();
                    SlantedPerspective.SetUpright(tree.renderer, true); // trees stand up like characters
                    ApplyLook(tree);
                }
            }

            loaded[key] = tree; // null = a cell with no tree, remembered so it is not rolled again
        }

        private void UnloadCell(Vector2Int key)
        {
            ShelterTree tree;
            if (loaded.TryGetValue(key, out tree) && tree != null && tree.renderer != null)
            {
                Release(tree.renderer);
                tree.renderer = null;
            }
            loaded.Remove(key);
        }

        private void ApplyLook(ShelterTree tree)
        {
            SpriteRenderer sr = tree.renderer;
            if (sr == null) return;

            Sprite sprite = tree.collapsed ? stumpSprite : treeSprite;
            sr.sprite = sprite;
            sr.flipX = tree.flip;
            sr.sortingOrder = sortingOrder;

            float heightChars = tree.collapsed ? stumpHeightInCharacters : tree.heightInCharacters;
            float worldHeight = heightChars * WorldScale.CharacterHeight;
            float spriteHeight = sprite != null ? sprite.bounds.size.y : 1f;
            float scale = spriteHeight > 0.0001f ? worldHeight / spriteHeight : 1f;

            Transform t = sr.transform;
            t.position = new Vector3(tree.position.x, tree.position.y, 0f);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(scale, scale, 1f);

            ApplyTint(tree);
            sr.gameObject.SetActive(true);
        }

        // A tree turns sickly yellow and dim as the acid eats it.
        private static void ApplyTint(ShelterTree tree)
        {
            if (tree.renderer == null) return;

            if (tree.collapsed)
            {
                tree.renderer.color = new Color(0.55f, 0.5f, 0.35f, 1f);
                return;
            }

            float w = tree.wear;
            Color healthy = Color.white;
            Color burnt = new Color(0.85f, 0.85f, 0.30f, 1f);
            Color c = Color.Lerp(healthy, burnt, w);
            float dim = 1f - (0.25f * w);
            tree.renderer.color = new Color(c.r * dim, c.g * dim, c.b * dim, 1f);
        }

        private SpriteRenderer Acquire()
        {
            while (idle.Count > 0)
            {
                SpriteRenderer reused = idle.Pop();
                if (reused != null) return reused;
            }

            GameObject go = new GameObject("Shelter Tree");
            go.transform.SetParent(transform, false);
            return go.AddComponent<SpriteRenderer>();
        }

        private void Release(SpriteRenderer sr)
        {
            if (sr == null) return;
            sr.gameObject.SetActive(false);
            idle.Push(sr);
        }

        // ---------------------------------------------------------------- art

        private void BuildSprites()
        {
            ArtLibrary library = ArtLibrary.Instance;

            if (library != null && library.shelterTree != null)
            {
                treeSprite = FeetSprite(library.shelterTree);
            }
            else
            {
                treeSprite = MakeTreeSprite();
            }

            if (library != null && library.collapsedTree != null)
            {
                stumpSprite = FeetSprite(library.collapsedTree);
            }
            else
            {
                stumpSprite = MakeStumpSprite();
            }
        }

        // The same picture with its pivot at the bottom centre, so the tree stands on its position.
        private Sprite FeetSprite(Sprite source)
        {
            Sprite result;
            if (feetSprites.TryGetValue(source, out result) && result != null)
            {
                return result;
            }

            result = Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            result.name = source.name + " (feet)";
            feetSprites[source] = result;
            generated.Add(result);
            return result;
        }

        private Sprite MakeTreeSprite()
        {
            const int w = 24;
            const int h = 40;
            Color[] px = new Color[w * h]; // starts fully transparent

            // Trunk
            FillRect(px, w, h, 10, 0, 4, 17, new Color(0.24f, 0.15f, 0.09f, 1f));
            FillRect(px, w, h, 10, 0, 1, 17, new Color(0.36f, 0.24f, 0.14f, 1f));
            FillRect(px, w, h, 8, 0, 8, 2, new Color(0.20f, 0.12f, 0.08f, 1f));

            // Canopy, dark to light
            FillEllipse(px, w, h, 12f, 26f, 11.5f, 12.5f, new Color(0.10f, 0.22f, 0.11f, 1f));
            FillEllipse(px, w, h, 10.5f, 28.5f, 8f, 9f, new Color(0.16f, 0.34f, 0.15f, 1f));
            FillEllipse(px, w, h, 9f, 31f, 4.5f, 5f, new Color(0.26f, 0.46f, 0.20f, 1f));
            FillRect(px, w, h, 15, 23, 2, 2, new Color(0.07f, 0.15f, 0.08f, 1f));
            FillRect(px, w, h, 6, 22, 2, 2, new Color(0.07f, 0.15f, 0.08f, 1f));

            return BuildSprite(px, w, h, "Shelter Tree (generated)");
        }

        private Sprite MakeStumpSprite()
        {
            const int w = 24;
            const int h = 12;
            Color[] px = new Color[w * h];

            FillEllipse(px, w, h, 12f, 3f, 9f, 3.5f, new Color(0.14f, 0.09f, 0.06f, 1f));
            FillRect(px, w, h, 7, 2, 10, 6, new Color(0.22f, 0.14f, 0.09f, 1f));
            FillEllipse(px, w, h, 12f, 8f, 5.5f, 2.5f, new Color(0.38f, 0.28f, 0.17f, 1f));
            FillRect(px, w, h, 11, 7, 1, 1, new Color(0.20f, 0.14f, 0.08f, 1f));

            return BuildSprite(px, w, h, "Collapsed Tree (generated)");
        }

        private Sprite BuildSprite(Color[] px, int w, int h, string spriteName)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = spriteName;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(px);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 16f);
            sprite.name = spriteName;
            generated.Add(tex);
            generated.Add(sprite);
            return sprite;
        }

        private static void FillEllipse(Color[] px, int w, int h, float cx, float cy, float rx, float ry, Color color)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx;
                    float dy = (y + 0.5f - cy) / ry;
                    if ((dx * dx) + (dy * dy) <= 1f)
                    {
                        px[(y * w) + x] = color;
                    }
                }
            }
        }

        private static void FillRect(Color[] px, int w, int h, int startX, int startY, int width, int height, Color color)
        {
            for (int y = startY; y < startY + height; y++)
            {
                for (int x = startX; x < startX + width; x++)
                {
                    if (x >= 0 && x < w && y >= 0 && y < h)
                    {
                        px[(y * w) + x] = color;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- maths helpers

        private static float SmoothEdge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - (2f * t));
        }

        // A repeatable pseudo-random number between 0 and 1 for a cell.
        private float Hash01(int x, int y, int salt)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)x) * 16777619u;
                h = (h ^ (uint)y) * 16777619u;
                h = (h ^ (uint)seed) * 16777619u;
                h = (h ^ (uint)(salt + 9001)) * 16777619u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.6f);
            float radius = canopyRadius * (WorldScale.IsReady ? WorldScale.CharacterHeight : 1f);
            for (int i = 0; i < active.Count; i++)
            {
                if (!active[i].collapsed)
                {
                    Gizmos.DrawWireSphere(active[i].position, radius);
                }
            }
        }
    }
}

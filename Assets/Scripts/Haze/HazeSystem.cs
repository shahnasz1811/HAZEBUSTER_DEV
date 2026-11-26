using UnityEngine;
using UnityEngine.SceneManagement;
using HazeBuster.Utility;

namespace HazeBuster.Haze
{
    /// <summary>
    /// Sets the haze mechanic up by itself, with no scene work.
    ///
    /// When a scene that has a Player loads, a "_HazeSystem" object is created with the zone field,
    /// the shelter trees, the two exposure meters (smog and acid soak), the haze overlay and the small HUD. It also holds the shared enemy
    /// material (enemies fade in the haze, see HazeBusterSpriteBillboardHaze.shader) and keeps the
    /// shader globals neutral while no haze system exists, so nothing is faded by accident.
    ///
    /// To switch the whole thing off, set HazeSystem.Enabled = false, or delete the _HazeSystem
    /// object's components you do not want.
    /// </summary>
    public static class HazeSystem
    {
        public static bool Enabled = true;

        private const string EnemyShaderResource = "HazeBusterSpriteBillboardHaze";
        private const string EnemyShaderName = "HazeBuster/Sprite Billboard Haze";

        private static readonly int MapId = Shader.PropertyToID("_HazeMap");
        private static readonly int MapRectId = Shader.PropertyToID("_HazeMapRect");
        private static readonly int VisionId = Shader.PropertyToID("_HazeVision");
        private static readonly int ParamsId = Shader.PropertyToID("_HazeParams");
        private static readonly int ViewId = Shader.PropertyToID("_HazeView");

        private static Material enemyMaterial;
        private static bool enemyLookupDone;

        /// <summary>The shared material for enemies, or null if its shader could not be found.</summary>
        public static Material EnemyMaterial
        {
            get
            {
                if (enemyMaterial == null && !enemyLookupDone)
                {
                    enemyLookupDone = true;

                    Shader shader = Resources.Load<Shader>(EnemyShaderResource);
                    if (shader == null)
                    {
                        shader = Shader.Find(EnemyShaderName);
                    }

                    if (shader != null && shader.isSupported)
                    {
                        enemyMaterial = new Material(shader);
                        enemyMaterial.name = "HazeBuster Sprite Billboard Haze (runtime)";
                        enemyMaterial.hideFlags = HideFlags.HideAndDontSave;
                    }
                    else
                    {
                        Debug.LogWarning("[HAZEBUSTER] Sprite Billboard Haze shader not found (Assets/Shaders/Resources/HazeBusterSpriteBillboardHaze.shader). Enemies keep the normal sprite look and will not fade in the haze until it compiles.");
                    }
                }
                return enemyMaterial;
            }
        }

        /// <summary>
        /// Gives an enemy (and its child sprites) the haze-fading look. Call it after
        /// SlantedPerspective.MakeUpright. Only sprites that use the upright material are changed.
        /// </summary>
        public static void ApplyEnemyLook(GameObject root)
        {
            if (!Enabled || root == null) return;

            Material look = EnemyMaterial;
            Material billboard = SlantedPerspective.BillboardMaterial;
            if (look == null || billboard == null) return;

            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].sharedMaterial == billboard)
                {
                    renderers[i].sharedMaterial = look;
                }
            }
        }

        /// <summary>No map, no darkness, no haze: shaders that read the globals then change nothing.</summary>
        public static void SetNeutralGlobals()
        {
            Shader.SetGlobalTexture(MapId, Texture2D.blackTexture);
            Shader.SetGlobalVector(MapRectId, new Vector4(0f, 0f, 0.01f, 0.01f));
            Shader.SetGlobalVector(VisionId, new Vector4(0f, 0f, 1000f, 0.5f));
            Shader.SetGlobalVector(ParamsId, Vector4.zero);
            Shader.SetGlobalVector(ViewId, new Vector4(0f, 1f, 0f, 0f)); // (sine, cosine) of the view's turn: no turn
        }

        // ---------------------------------------------------------------- setup

        // Static fields survive a play session when Domain Reload is switched off, so reset them.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Enabled = true;
            enemyMaterial = null;
            enemyLookupDone = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SetNeutralGlobals();
            Ensure();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Ensure();
        }

        private static void Ensure()
        {
            if (!Enabled) return;

            // Menus and empty scenes have no player, so they get no haze.
            if (PlayerLocator.PlayerTransform == null) return;
            if (Object.FindFirstObjectByType<HazeZoneField>() != null) return;

            GameObject go = new GameObject("_HazeSystem");
            go.AddComponent<HazeZoneField>();
            go.AddComponent<ShelterTreeField>();
            go.AddComponent<HazeExposure>();
            go.AddComponent<AcidRainExposure>();
            go.AddComponent<HazeOverlay>();
            go.AddComponent<HazeHud>();
        }
    }
}

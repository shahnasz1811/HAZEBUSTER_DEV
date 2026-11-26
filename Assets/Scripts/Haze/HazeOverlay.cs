using UnityEngine;
using HazeBuster.Player;
using HazeBuster.Utility;

namespace HazeBuster.Haze
{
    /// <summary>
    /// Draws the haze: a flat quad on the ground that follows the camera view, with the procedural
    /// haze shader on it, sitting between the ground and the characters.
    ///
    /// Every frame it asks HazeZoneField for a small density map around the camera (haze thickness
    /// and clean-air glow), uploads it, and sets the shared shader globals (also read by the enemy
    /// shader): the map, the player's vision circle, and the look settings below. All the look
    /// settings can be tuned live in the Inspector while playing.
    ///
    /// The map's texels are locked to a world grid, so the picture never swims when the camera moves.
    /// </summary>
    [DefaultExecutionOrder(1001)] // after CameraFollow and InfiniteGround, so it uses this frame's view
    public class HazeOverlay : MonoBehaviour
    {
        private const string ShaderResourceName = "HazeBusterHaze";
        private const string ShaderName = "HazeBuster/Haze Overlay";

        [Header("Overlay")]
        public bool overlayEnabled = true;
        [Tooltip("Draws above props and ground marks (-5) and below characters (0).")]
        public int sortingOrder = -2;
        [Tooltip("The camera whose view the haze covers. Leave empty to use the main camera.")]
        public Camera viewCamera;

        [Header("Vision (the halo lamp)")]
        [Range(0f, 1f)]
        [Tooltip("How dark the world is outside the vision circle. 0 = no darkness.")]
        public float outsideDarkness = 0.5f;
        [Range(0f, 1f)]
        [Tooltip("How much the vision circle thins the event haze near the player.")]
        public float visionHazeClear = 0.6f;
        [Range(0.05f, 1f)]
        [Tooltip("Softness of the circle's edge. 1 = fades from the middle, 0.05 = hard edge.")]
        public float visionSoftness = 0.45f;

        [Header("Haze look")]
        [Range(0f, 1f)]
        public float hazeMaxOpacity = 0.88f;
        public Color hazeColor = new Color(0.55f, 0.47f, 0.27f, 1f);
        public Color thinHazeColor = new Color(0.30f, 0.25f, 0.15f, 1f);
        public Color darkColor = new Color(0.03f, 0.025f, 0.02f, 1f);
        public Color cleanAirColor = new Color(0.35f, 0.9f, 1f, 1f);
        [Tooltip("Size of the smoke swirls in world units.")]
        public float noiseScale = 7f;
        [Range(0f, 1f)]
        public float noiseStrength = 0.55f;
        [Tooltip("Wind drift of the smoke, in world units per second.")]
        public Vector2 wind = new Vector2(0.4f, 0.15f);
        [Range(0f, 1f)]
        [Tooltip("0 = smooth smoke, 1 = strongly banded, painted look.")]
        public float stylize = 0.45f;
        [Range(2f, 8f)]
        public float bands = 5f;

        [Header("Acid rain look")]
        [Tooltip("Colour of the falling streaks and splash rings.")]
        public Color rainColor = new Color(0.70f, 0.95f, 0.35f, 1f);
        [Tooltip("Colour the sky takes on while it rains.")]
        public Color rainTint = new Color(0.12f, 0.18f, 0.07f, 1f);
        [Range(0f, 1f)]
        public float rainTintStrength = 0.35f;
        [Tooltip("How fast the streaks fall.")]
        public float rainSpeed = 14f;
        [Range(0f, 1f)]
        [Tooltip("How many of the streak columns have a streak. 0.55 = a steady rain.")]
        public float rainDensity = 0.55f;
        [Tooltip("How much the rain leans to the side. 0 = straight down.")]
        public float rainSlant = 0.25f;

        [Header("Density map")]
        [Tooltip("Texels per side of the density map. 64 is plenty: the map only holds smooth shapes.")]
        public int mapResolution = 64;
        [Tooltip("Smallest texel in world units. The texel grows by itself when the camera zooms out.")]
        public float minTexelSize = 0.4f;

        private static readonly int MapId = Shader.PropertyToID("_HazeMap");
        private static readonly int MapRectId = Shader.PropertyToID("_HazeMapRect");
        private static readonly int VisionId = Shader.PropertyToID("_HazeVision");
        private static readonly int ParamsId = Shader.PropertyToID("_HazeParams");
        private static readonly int ViewId = Shader.PropertyToID("_HazeView");

        private static readonly int HazeColorId = Shader.PropertyToID("_HazeColor");
        private static readonly int ThinColorId = Shader.PropertyToID("_HazeColorThin");
        private static readonly int DarkColorId = Shader.PropertyToID("_DarkColor");
        private static readonly int CleanColorId = Shader.PropertyToID("_CleanColor");
        private static readonly int NoiseScaleId = Shader.PropertyToID("_NoiseScale");
        private static readonly int NoiseStrengthId = Shader.PropertyToID("_NoiseStrength");
        private static readonly int WindId = Shader.PropertyToID("_Wind");
        private static readonly int StylizeId = Shader.PropertyToID("_Stylize");
        private static readonly int BandsId = Shader.PropertyToID("_Bands");
        private static readonly int RainColorId = Shader.PropertyToID("_RainColor");
        private static readonly int RainTintId = Shader.PropertyToID("_RainTint");
        private static readonly int RainTintStrengthId = Shader.PropertyToID("_RainTintStrength");
        private static readonly int RainSpeedId = Shader.PropertyToID("_RainSpeed");
        private static readonly int RainDensityId = Shader.PropertyToID("_RainDensity");
        private static readonly int RainSlantId = Shader.PropertyToID("_RainSlant");

        private Material material;
        private Mesh mesh;
        private Transform surface;
        private MeshRenderer surfaceRenderer;
        private Texture2D map;
        private Color32[] pixels;
        private int builtResolution;
        private PlayerVision vision;

        private void Awake()
        {
            Shader shader = Resources.Load<Shader>(ShaderResourceName);
            if (shader == null)
            {
                shader = Shader.Find(ShaderName);
            }
            if (shader == null || !shader.isSupported)
            {
                Debug.LogError("[HAZEBUSTER] Haze Overlay shader not found or not supported (Assets/Shaders/Resources/HazeBusterHaze.shader). Check the Console for a shader error. The haze is switched off.");
                enabled = false;
                return;
            }

            material = new Material(shader);
            material.name = "HazeBuster Haze Overlay (runtime)";
            material.hideFlags = HideFlags.HideAndDontSave;

            BuildSurface();
            BuildMap(Mathf.Clamp(mapResolution, 16, 256));
        }

        private void OnDestroy()
        {
            if (surface != null) Destroy(surface.gameObject);
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (map != null) Destroy(map);

            HazeSystem.SetNeutralGlobals();
        }

        private void LateUpdate()
        {
            if (surface == null) return;

            if (!overlayEnabled)
            {
                surfaceRenderer.enabled = false;
                HazeSystem.SetNeutralGlobals();
                return;
            }

            if (viewCamera == null)
            {
                viewCamera = Camera.main;
            }

            Vector2 center;
            Vector2 half;       // the view's size along the screen's own axes
            Vector2 box;        // the smallest world-axis rectangle around the view
            float yawDegrees = 0f;
            Transform player = PlayerLocator.PlayerTransform;

            if (viewCamera != null && viewCamera.orthographic)
            {
                center = SlantedPerspective.ViewCenterOnGround(viewCamera);
                half = SlantedPerspective.VisibleLocalHalfExtents(viewCamera);
                box = SlantedPerspective.VisibleHalfExtents(viewCamera);
                yawDegrees = SlantedPerspective.ViewYawDegrees(viewCamera);
            }
            else
            {
                center = player != null ? (Vector2)player.position : Vector2.zero;
                half = new Vector2(14f, 10f);
                box = half;
            }

            // The quad covers the whole view, with a margin so a fast camera never shows its edge.
            // It turns with the camera, so it fits the view exactly at any yaw.
            const float margin = 1.5f;
            surface.position = new Vector3(center.x, center.y, 0f);
            surface.rotation = Quaternion.Euler(0f, 0f, yawDegrees);
            surface.localScale = new Vector3((half.x + margin) * 2f, (half.y + margin) * 2f, 1f);
            surfaceRenderer.enabled = true;
            surfaceRenderer.sortingOrder = sortingOrder;

            // The density map is lined up with the world axes, so it covers the turned view's bounding box.
            UpdateMap(center, box);
            UpdateMaterial();
            UpdateVisionGlobals(player);
        }

        // ---------------------------------------------------------------- density map

        private void UpdateMap(Vector2 center, Vector2 half)
        {
            int wanted = Mathf.Clamp(mapResolution, 16, 256);
            if (wanted != builtResolution)
            {
                BuildMap(wanted);
            }

            // The map must cover the whole quad. The texel grows when the camera zooms out, in steps
            // of 0.05, so it hardly ever changes while playing.
            float extent = (Mathf.Max(half.x, half.y) * 2f) + 6f;
            float texel = Mathf.Max(minTexelSize, Mathf.Ceil((extent * 1.1f / builtResolution) / 0.05f) * 0.05f);
            float size = texel * builtResolution;

            // Snapping the corner to the texel grid keeps every texel at a fixed place in the world.
            Vector2 origin = new Vector2(
                Mathf.Floor((center.x - (size * 0.5f)) / texel) * texel,
                Mathf.Floor((center.y - (size * 0.5f)) / texel) * texel);

            HazeZoneField field = HazeZoneField.Instance;
            if (field != null)
            {
                field.FillMap(pixels, builtResolution, origin, texel);
            }
            else
            {
                System.Array.Clear(pixels, 0, pixels.Length);
            }

            map.SetPixels32(pixels);
            map.Apply(false);

            Shader.SetGlobalTexture(MapId, map);
            Shader.SetGlobalVector(MapRectId, new Vector4(origin.x, origin.y, 1f / size, 1f / size));
        }

        private void UpdateMaterial()
        {
            material.SetColor(HazeColorId, hazeColor);
            material.SetColor(ThinColorId, thinHazeColor);
            material.SetColor(DarkColorId, darkColor);
            material.SetColor(CleanColorId, cleanAirColor);
            material.SetFloat(NoiseScaleId, noiseScale);
            material.SetFloat(NoiseStrengthId, noiseStrength);
            material.SetVector(WindId, new Vector4(wind.x, wind.y, 0f, 0f));
            material.SetFloat(StylizeId, stylize);
            material.SetFloat(BandsId, bands);
            material.SetColor(RainColorId, rainColor);
            material.SetColor(RainTintId, rainTint);
            material.SetFloat(RainTintStrengthId, rainTintStrength);
            material.SetFloat(RainSpeedId, rainSpeed);
            material.SetFloat(RainDensityId, rainDensity);
            material.SetFloat(RainSlantId, rainSlant);
        }

        private void UpdateVisionGlobals(Transform player)
        {
            if (vision == null && player != null)
            {
                vision = player.GetComponent<PlayerVision>();
                if (vision == null) vision = player.GetComponentInChildren<PlayerVision>();
            }

            Vector2 position = player != null ? (Vector2)player.position : Vector2.zero;
            float radius = vision != null ? vision.EffectiveRadius : 6f;

            Shader.SetGlobalVector(VisionId, new Vector4(position.x, position.y, radius, visionSoftness));
            Shader.SetGlobalVector(ParamsId, new Vector4(outsideDarkness, hazeMaxOpacity, visionHazeClear, 0f));

            // The view's turn (sine, cosine), so the rain can fall towards the bottom of the screen.
            float yawRadians = SlantedPerspective.ViewYawDegrees(viewCamera) * Mathf.Deg2Rad;
            Shader.SetGlobalVector(ViewId, new Vector4(Mathf.Sin(yawRadians), Mathf.Cos(yawRadians), 0f, 0f));
        }

        // ---------------------------------------------------------------- building

        private void BuildMap(int resolution)
        {
            if (map != null) Destroy(map);

            builtResolution = resolution;
            pixels = new Color32[resolution * resolution];

            // RGBA32 and linear: the map holds data, not colours.
            map = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false, true);
            map.name = "Haze Density Map";
            map.filterMode = FilterMode.Bilinear;
            map.wrapMode = TextureWrapMode.Clamp;
            map.hideFlags = HideFlags.HideAndDontSave;
        }

        // A unit square lying on the ground (z = 0). It is scaled and moved every frame.
        private void BuildSurface()
        {
            mesh = new Mesh();
            mesh.name = "Haze Overlay Quad";
            mesh.vertices = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f)
            };
            mesh.triangles = new int[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();

            GameObject go = new GameObject("Haze Overlay Surface");
            surface = go.transform; // not parented, so nothing can distort it

            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            surfaceRenderer = go.AddComponent<MeshRenderer>();
            surfaceRenderer.sharedMaterial = material;
            surfaceRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surfaceRenderer.receiveShadows = false;
            surfaceRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            surfaceRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            surfaceRenderer.sortingOrder = sortingOrder;
            surfaceRenderer.enabled = false; // shown once the first frame has placed it
        }
    }
}

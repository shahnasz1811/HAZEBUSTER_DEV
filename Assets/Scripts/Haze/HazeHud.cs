using UnityEngine;
using UnityEngine.UI;
using HazeBuster.Utility;

namespace HazeBuster.Haze
{
    /// <summary>
    /// A small haze HUD that builds itself (no UISetupTool step needed):
    ///   * the Smog Exposure bar at the bottom centre,
    ///   * a status line above it ("Haze front approaching", "Heavy haze - find clean air", ...),
    ///   * an arrow around the screen centre that points to the nearest safe point while the player
    ///     is in danger. The arrow follows the slanted ground, so it points the way you must walk.
    /// The bar fades out when there is no event and the meter is empty.
    /// </summary>
    public class HazeHud : MonoBehaviour
    {
        [Header("Layout (canvas units, reference 1920 x 1080)")]
        public Vector2 barSize = new Vector2(440f, 26f);
        public float barBottomOffset = 70f;
        public float arrowDistance = 170f;

        private CanvasGroup group;
        private RectTransform fillRect;
        private Image fillImage;
        private Text statusText;
        private RectTransform arrowRect;
        private Image arrowImage;
        private Sprite arrowSprite;
        private Texture2D arrowTexture;

        private static Font cachedFont;

        private readonly Color calm = new Color(0.30f, 0.85f, 0.90f, 1f);
        private readonly Color warn = new Color(1f, 0.70f, 0.20f, 1f);
        private readonly Color danger = new Color(0.95f, 0.20f, 0.15f, 1f);

        private void Start()
        {
            BuildUi();
        }

        private void OnDestroy()
        {
            if (arrowSprite != null) Destroy(arrowSprite);
            if (arrowTexture != null) Destroy(arrowTexture);
        }

        private void Update()
        {
            if (group == null) return;

            HazeExposure exposure = HazeExposure.Instance;
            HazeZoneField field = HazeZoneField.Instance;
            Transform player = PlayerLocator.PlayerTransform;
            if (exposure == null || field == null || player == null)
            {
                group.alpha = 0f;
                arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector2 playerPosition = player.position;
            HazeZoneEvent ev = field.GetEventAt(playerPosition);
            float e = exposure.exposure;

            // Show the bar while there is something to warn about.
            bool relevant = ev.phase != HazePhase.Quiet || e > 0.01f;
            group.alpha = Mathf.MoveTowards(group.alpha, relevant ? 1f : 0f, Time.unscaledDeltaTime * 2f);

            // Meter fill and colour.
            fillRect.anchorMax = new Vector2(Mathf.Clamp01(e), 1f);
            fillImage.color = e < 0.5f
                ? Color.Lerp(calm, warn, e * 2f)
                : Color.Lerp(warn, danger, (e - 0.5f) * 2f);

            statusText.text = BuildStatus(ev, exposure, e);
            statusText.color = e >= 0.999f ? danger : Color.white;

            UpdateArrow(field, exposure, playerPosition, e);
        }

        private string BuildStatus(HazeZoneEvent ev, HazeExposure exposure, float e)
        {
            if (e >= 0.999f) return "SMOG POISONING - suit losing integrity!";
            if (e > 0.55f) return "Heavy exposure - find clean air";

            int seconds = Mathf.CeilToInt(ev.timeLeft);
            switch (ev.phase)
            {
                case HazePhase.Forecast:
                    return "Haze front approaching (" + seconds + "s)";
                case HazePhase.Active:
                    return exposure.InHaze
                        ? "TRANSBOUNDARY HAZE - find clean air (" + seconds + "s)"
                        : "Transboundary haze nearby";
                case HazePhase.Clearing:
                    return "The haze is clearing (" + seconds + "s)";
                default:
                    return e > 0.01f ? "Recovering..." : string.Empty;
            }
        }

        private void UpdateArrow(HazeZoneField field, HazeExposure exposure, Vector2 playerPosition, float e)
        {
            bool inDanger = e > 0.05f || exposure.InHaze;
            HazeSafePoint safe;
            if (!inDanger || !field.TryGetNearestSafePoint(playerPosition, out safe))
            {
                arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector2 toSafe = safe.position - playerPosition;
            if (toSafe.magnitude < safe.radius * 0.7f)
            {
                arrowRect.gameObject.SetActive(false); // already inside clean air
                return;
            }

            // The ground is foreshortened by the camera tilt, so squash the vertical part the same way.
            float cosTilt = Mathf.Cos(SlantedPerspective.TiltDegrees * Mathf.Deg2Rad);
            Vector2 screenDir = new Vector2(toSafe.x, toSafe.y * cosTilt);
            if (screenDir.sqrMagnitude < 0.0001f)
            {
                arrowRect.gameObject.SetActive(false);
                return;
            }
            screenDir.Normalize();

            arrowRect.gameObject.SetActive(true);
            arrowRect.anchoredPosition = screenDir * arrowDistance;
            arrowRect.localRotation = Quaternion.Euler(0f, 0f, (Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg) - 90f);
            arrowImage.color = new Color(calm.r, calm.g, calm.b, 0.9f);
        }

        // ---------------------------------------------------------------- building

        private void BuildUi()
        {
            GameObject canvasGo = new GameObject("HazeHud_Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            group = canvasGo.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();

            // Bar background, bottom centre.
            RectTransform bar = CreateRect("Exposure Bar", canvasRect);
            bar.anchorMin = new Vector2(0.5f, 0f);
            bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = barSize;
            bar.anchoredPosition = new Vector2(0f, barBottomOffset);
            Image background = bar.gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.55f);
            background.raycastTarget = false;

            // Fill: its right edge follows the meter through anchorMax.x.
            fillRect = CreateRect("Fill", bar);
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);
            fillImage = fillRect.gameObject.AddComponent<Image>();
            fillImage.color = calm;
            fillImage.raycastTarget = false;

            // Label inside the bar.
            RectTransform label = CreateRect("Label", bar);
            Stretch(label);
            Text labelText = MakeText(label, 16, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f));
            labelText.text = "SMOG EXPOSURE";

            // Status line above the bar.
            RectTransform status = CreateRect("Status", bar);
            status.anchorMin = new Vector2(0.5f, 1f);
            status.anchorMax = new Vector2(0.5f, 1f);
            status.pivot = new Vector2(0.5f, 0f);
            status.sizeDelta = new Vector2(900f, 34f);
            status.anchoredPosition = new Vector2(0f, 6f);
            statusText = MakeText(status, 22, TextAnchor.LowerCenter, Color.white);

            // Arrow towards the nearest safe point.
            arrowSprite = BuildArrowSprite();
            arrowRect = CreateRect("Safe Point Arrow", canvasRect);
            arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
            arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRect.pivot = new Vector2(0.5f, 0.5f);
            arrowRect.sizeDelta = new Vector2(36f, 36f);
            arrowImage = arrowRect.gameObject.AddComponent<Image>();
            arrowImage.sprite = arrowSprite;
            arrowImage.color = calm;
            arrowImage.raycastTarget = false;
            arrowRect.gameObject.SetActive(false);
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Text MakeText(RectTransform rect, int size, TextAnchor anchor, Color color)
        {
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = GetFont();
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            Outline outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        private static Font GetFont()
        {
            if (cachedFont == null)
            {
                cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (cachedFont == null)
                {
                    cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
                }
            }
            return cachedFont;
        }

        // A white triangle pointing up, drawn into a small texture so no art is needed.
        private Sprite BuildArrowSprite()
        {
            const int size = 32;
            arrowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            arrowTexture.name = "Haze Arrow (generated)";
            arrowTexture.filterMode = FilterMode.Bilinear;
            arrowTexture.wrapMode = TextureWrapMode.Clamp;

            Color[] px = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float halfWidth = ((size - 1 - y) / (float)(size - 1)) * center;
                for (int x = 0; x < size; x++)
                {
                    float edge = halfWidth - Mathf.Abs(x - center);
                    px[(y * size) + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(edge + 0.5f));
                }
            }
            arrowTexture.SetPixels(px);
            arrowTexture.Apply();

            return Sprite.Create(arrowTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}

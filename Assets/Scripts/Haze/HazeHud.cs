using UnityEngine;
using UnityEngine.UI;
using HazeBuster.Utility;

namespace HazeBuster.Haze
{
    /// <summary>
    /// A small weather HUD that builds itself (no UISetupTool step needed):
    ///   * the Smog Exposure bar and the Acid Soak bar at the bottom centre (each fades in only while
    ///     its event is on or its meter is not empty; when both show, they stack),
    ///   * a status line above them ("Haze front approaching", "ACID RAIN - take cover under a tree",
    ///     "THEY'VE FOUND YOU - break out of cover!", ...),
    ///   * an arrow around the screen centre that points to the nearest safe point (haze) or the
    ///     nearest healthy tree (acid rain) while the player is in danger. The arrow follows the
    ///     slanted ground, so it points the way you must walk.
    /// </summary>
    public class HazeHud : MonoBehaviour
    {
        [Header("Layout (canvas units, reference 1920 x 1080)")]
        public Vector2 barSize = new Vector2(440f, 26f);
        public float barBottomOffset = 70f;
        public float barSpacing = 34f;
        public float arrowDistance = 170f;

        private class Bar
        {
            public RectTransform root;
            public CanvasGroup group;
            public RectTransform fillRect;
            public Image fillImage;
        }

        private Bar smogBar;
        private Bar acidBar;
        private RectTransform statusRect;
        private Text statusText;
        private RectTransform arrowRect;
        private Image arrowImage;
        private Sprite arrowSprite;
        private Texture2D arrowTexture;
        private bool built;

        private static Font cachedFont;

        private readonly Color calm = new Color(0.30f, 0.85f, 0.90f, 1f);
        private readonly Color warn = new Color(1f, 0.70f, 0.20f, 1f);
        private readonly Color danger = new Color(0.95f, 0.20f, 0.15f, 1f);
        private readonly Color acidCalm = new Color(0.60f, 0.92f, 0.30f, 1f);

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
            if (!built) return;

            HazeZoneField field = HazeZoneField.Instance;
            HazeExposure smog = HazeExposure.Instance;
            AcidRainExposure acid = AcidRainExposure.Instance;
            ShelterTreeField trees = ShelterTreeField.Instance;
            Transform player = PlayerLocator.PlayerTransform;

            if (field == null || player == null)
            {
                FadeBar(smogBar, false);
                FadeBar(acidBar, false);
                statusText.text = string.Empty;
                arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector2 playerPosition = player.position;
            HazeZoneEvent ev = field.GetEventAt(playerPosition);

            bool smogRelevant = smog != null &&
                ((ev.phase != HazePhase.Quiet && ev.type == HazeEventType.Haze) || smog.exposure > 0.01f);
            bool acidRelevant = acid != null &&
                ((ev.phase != HazePhase.Quiet && ev.type == HazeEventType.AcidRain) || acid.soak > 0.01f || acid.SiegeActive);

            // Stack the visible bars from the bottom up.
            float y = barBottomOffset;
            if (smogRelevant)
            {
                smogBar.root.anchoredPosition = new Vector2(0f, y);
                y += barSpacing;
            }
            if (acidRelevant)
            {
                acidBar.root.anchoredPosition = new Vector2(0f, y);
                y += barSpacing;
            }
            statusRect.anchoredPosition = new Vector2(0f, y + 4f);

            FadeBar(smogBar, smogRelevant);
            FadeBar(acidBar, acidRelevant);

            if (smog != null)
            {
                SetFill(smogBar, smog.exposure, calm);
            }
            if (acid != null)
            {
                SetFill(acidBar, acid.soak, acidCalm);
            }

            // One status line: the acid rain story first, because it needs a quick decision.
            string status = string.Empty;
            Color statusColor = Color.white;
            if (acidRelevant)
            {
                status = BuildAcidStatus(ev, acid, trees, ref statusColor);
            }
            if (string.IsNullOrEmpty(status) && smogRelevant)
            {
                status = BuildSmogStatus(ev, smog, ref statusColor);
            }
            statusText.text = status;
            statusText.color = statusColor;

            UpdateArrow(field, smog, acid, trees, playerPosition, acidRelevant);
        }

        // ---------------------------------------------------------------- status text

        private string BuildSmogStatus(HazeZoneEvent ev, HazeExposure smog, ref Color color)
        {
            float e = smog.exposure;
            if (e >= 0.999f)
            {
                color = danger;
                return "SMOG POISONING - suit losing integrity!";
            }
            if (e > 0.55f) return "Heavy exposure - find clean air";

            int seconds = Mathf.CeilToInt(ev.timeLeft);
            if (ev.type == HazeEventType.Haze)
            {
                switch (ev.phase)
                {
                    case HazePhase.Forecast:
                        return "Haze front approaching (" + seconds + "s)";
                    case HazePhase.Active:
                        return smog.InHaze
                            ? "TRANSBOUNDARY HAZE - find clean air (" + seconds + "s)"
                            : "Transboundary haze nearby";
                    case HazePhase.Clearing:
                        return "The haze is clearing (" + seconds + "s)";
                }
            }
            return e > 0.01f ? "Recovering..." : string.Empty;
        }

        private string BuildAcidStatus(HazeZoneEvent ev, AcidRainExposure acid, ShelterTreeField trees, ref Color color)
        {
            if (trees != null && Time.time - trees.LastCollapseTime < 3f)
            {
                color = danger;
                return "The shelter collapsed - find another tree!";
            }
            if (acid.SiegeActive)
            {
                color = danger;
                return "THEY'VE FOUND YOU - break out of cover!";
            }
            if (acid.soak >= 0.999f)
            {
                color = danger;
                return "ACID BURN - suit corroding!";
            }
            if (acid.IsSheltered)
            {
                color = warn;
                return "Under cover - the tree is corroding (" + Mathf.RoundToInt(acid.TreeIntegrity * 100f) + "%)";
            }
            if (acid.soak > 0.55f) return "Heavy acid soak - find cover";

            int seconds = Mathf.CeilToInt(ev.timeLeft);
            if (ev.type == HazeEventType.AcidRain)
            {
                switch (ev.phase)
                {
                    case HazePhase.Forecast:
                        return "Acid rain gathering (" + seconds + "s)";
                    case HazePhase.Active:
                        return "ACID RAIN - take cover under a tree (" + seconds + "s)";
                    case HazePhase.Clearing:
                        return "The rain is easing (" + seconds + "s)";
                }
            }
            return acid.soak > 0.01f ? "Drying off..." : string.Empty;
        }

        // ---------------------------------------------------------------- bars and arrow

        private void FadeBar(Bar bar, bool visible)
        {
            bar.group.alpha = Mathf.MoveTowards(bar.group.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * 2f);
        }

        private void SetFill(Bar bar, float value, Color calmColor)
        {
            float e = Mathf.Clamp01(value);
            bar.fillRect.anchorMax = new Vector2(e, 1f);
            bar.fillImage.color = e < 0.5f
                ? Color.Lerp(calmColor, warn, e * 2f)
                : Color.Lerp(warn, danger, (e - 0.5f) * 2f);
        }

        private void UpdateArrow(HazeZoneField field, HazeExposure smog, AcidRainExposure acid, ShelterTreeField trees,
                                 Vector2 playerPosition, bool acidRelevant)
        {
            bool show = false;
            Vector2 target = Vector2.zero;
            float arriveDistance = 1f;
            Color color = calm;

            // Rain: point to the nearest healthy tree, until the player is under it.
            if (acidRelevant && acid != null && trees != null && !acid.IsSheltered && (acid.IsRaining || acid.soak > 0.05f))
            {
                if (trees.TryGetNearestTree(playerPosition, out target))
                {
                    show = true;
                    color = acidCalm;
                    arriveDistance = 1f;
                }
            }

            // Haze: point to the nearest safe point, until the player is inside it.
            if (!show && smog != null && (smog.exposure > 0.05f || smog.InHaze))
            {
                HazeSafePoint safe;
                if (field.TryGetNearestSafePoint(playerPosition, out safe))
                {
                    show = true;
                    target = safe.position;
                    color = calm;
                    arriveDistance = safe.radius * 0.7f;
                }
            }

            if (!show)
            {
                arrowRect.gameObject.SetActive(false);
                return;
            }

            Vector2 toTarget = target - playerPosition;
            if (toTarget.magnitude < arriveDistance)
            {
                arrowRect.gameObject.SetActive(false); // already there
                return;
            }

            // Turn the direction into the camera's own axes (the view may be turned), then squash the
            // vertical part, because the ground is foreshortened by the camera tilt.
            float cosTilt = Mathf.Cos(SlantedPerspective.TiltDegrees * Mathf.Deg2Rad);
            Vector2 local = SlantedPerspective.WorldToScreenDirection(toTarget);
            Vector2 screenDir = new Vector2(local.x, local.y * cosTilt);
            if (screenDir.sqrMagnitude < 0.0001f)
            {
                arrowRect.gameObject.SetActive(false);
                return;
            }
            screenDir.Normalize();

            arrowRect.gameObject.SetActive(true);
            arrowRect.anchoredPosition = screenDir * arrowDistance;
            arrowRect.localRotation = Quaternion.Euler(0f, 0f, (Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg) - 90f);
            arrowImage.color = new Color(color.r, color.g, color.b, 0.9f);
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

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();

            smogBar = CreateBar(canvasRect, "Smog Bar", "SMOG EXPOSURE", calm);
            acidBar = CreateBar(canvasRect, "Acid Bar", "ACID SOAK", acidCalm);

            // Status line above the bars (moved every frame to sit on top of the stack).
            statusRect = CreateRect("Status", canvasRect);
            statusRect.anchorMin = new Vector2(0.5f, 0f);
            statusRect.anchorMax = new Vector2(0.5f, 0f);
            statusRect.pivot = new Vector2(0.5f, 0f);
            statusRect.sizeDelta = new Vector2(900f, 34f);
            statusRect.anchoredPosition = new Vector2(0f, barBottomOffset + barSpacing);
            statusText = MakeText(statusRect, 22, TextAnchor.LowerCenter, Color.white);

            // Arrow towards the nearest safe point or tree.
            arrowSprite = BuildArrowSprite();
            arrowRect = CreateRect("Safe Arrow", canvasRect);
            arrowRect.anchorMin = new Vector2(0.5f, 0.5f);
            arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRect.pivot = new Vector2(0.5f, 0.5f);
            arrowRect.sizeDelta = new Vector2(36f, 36f);
            arrowImage = arrowRect.gameObject.AddComponent<Image>();
            arrowImage.sprite = arrowSprite;
            arrowImage.color = calm;
            arrowImage.raycastTarget = false;
            arrowRect.gameObject.SetActive(false);

            built = true;
        }

        private Bar CreateBar(RectTransform parent, string name, string label, Color fillColor)
        {
            Bar bar = new Bar();

            bar.root = CreateRect(name, parent);
            bar.root.anchorMin = new Vector2(0.5f, 0f);
            bar.root.anchorMax = new Vector2(0.5f, 0f);
            bar.root.pivot = new Vector2(0.5f, 0f);
            bar.root.sizeDelta = barSize;
            bar.root.anchoredPosition = new Vector2(0f, barBottomOffset);

            Image background = bar.root.gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.55f);
            background.raycastTarget = false;

            bar.group = bar.root.gameObject.AddComponent<CanvasGroup>();
            bar.group.alpha = 0f;
            bar.group.interactable = false;
            bar.group.blocksRaycasts = false;

            // Fill: its right edge follows the meter through anchorMax.x.
            bar.fillRect = CreateRect("Fill", bar.root);
            bar.fillRect.anchorMin = new Vector2(0f, 0f);
            bar.fillRect.anchorMax = new Vector2(0f, 1f);
            bar.fillRect.pivot = new Vector2(0f, 0.5f);
            bar.fillRect.offsetMin = new Vector2(3f, 3f);
            bar.fillRect.offsetMax = new Vector2(-3f, -3f);
            bar.fillImage = bar.fillRect.gameObject.AddComponent<Image>();
            bar.fillImage.color = fillColor;
            bar.fillImage.raycastTarget = false;

            RectTransform labelRect = CreateRect("Label", bar.root);
            Stretch(labelRect);
            Text labelText = MakeText(labelRect, 16, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.9f));
            labelText.text = label;

            return bar;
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

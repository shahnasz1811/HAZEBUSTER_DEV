using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using DG.Tweening;
using HazeBuster.Boss;
using HazeBuster.Upgrades;

namespace HazeBuster.UI
{
    /// <summary>
    /// Individual card UI in the 3-choice level-up selection screen.
    /// Shows the card's title, description and icon, and dresses the card in the look of its rank
    /// (background, frame, glow, rank label, text colours and optional decoration). All of that comes from the
    /// rank's UpgradeRankStyle asset, so each rank can be restyled on its own.
    ///
    /// WEAPON cards look different on purpose, so they are never mistaken for an ordinary upgrade: a coloured
    /// banner across the top with the weapon's name ("WEAPON - WATER GUN"), the weapon's own colour for the
    /// frame and glow, a row of level pips (5 upgrades + the Ultimate diamond) and an "UPGRADE 2 / 5" line.
    /// The Ultimate card is gold. Weapon cards do not roll a rank.
    ///
    /// Cards pop in one after another and grow slightly on hover (DOTween, unscaled time because the game is
    /// paused while this menu is open).
    /// </summary>
    public class UpgradeCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("UI Elements")]
        public Text titleText;
        public Text descriptionText;
        public Image iconImage;
        public Button selectButton;

        [Header("Rank Visuals (optional: created automatically when left empty)")]
        [Tooltip("The card's background image. Defaults to the button's image.")]
        public Image backgroundImage;
        [Tooltip("Frame drawn over the card edge when the rank has a frame sprite.")]
        public Image frameImage;
        [Tooltip("Glow behind the texts.")]
        public Image glowImage;
        [Tooltip("The rank name at the top of the card.")]
        public Text rankLabel;

        [Header("Animation")]
        public float popInDuration = 0.25f;
        public float popInStagger = 0.06f;

        private UpgradeOffer assignedOffer;
        private UpgradeRankStyle currentStyle;
        private Outline outline;
        private GameObject currentDecoration;
        private float hoverScale = 1.06f;

        // Weapon card extras (created the first time a weapon card is shown)
        private Image weaponBanner;
        private Text weaponLevelText;
        private RectTransform pipRow;
        private Image[] pips;

        private static readonly Dictionary<int, UpgradeRankStyle> weaponStyles = new Dictionary<int, UpgradeRankStyle>();
        private static readonly Color Gold = new Color(1f, 0.8f, 0.25f, 1f);
        private static readonly Color PipEmpty = new Color(0.25f, 0.28f, 0.32f, 1f);
        private static readonly Color PipEmptyUltimate = new Color(0.38f, 0.3f, 0.12f, 1f);

        // Static fields survive a play session when Domain Reload is switched off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            weaponStyles.Clear();
        }

        private void Awake()
        {
            if (selectButton == null)
            {
                selectButton = GetComponent<Button>();
            }
            if (selectButton != null)
            {
                selectButton.onClick.AddListener(OnCardClicked);
            }
        }

        public void SetupCard(UpgradeOffer offer)
        {
            assignedOffer = offer;

            if (titleText != null)
            {
                titleText.text = offer.Title;
            }
            if (descriptionText != null)
            {
                descriptionText.text = offer.description;
            }
            if (iconImage != null)
            {
                if (offer.data != null && offer.data.icon != null)
                {
                    iconImage.sprite = offer.data.icon;
                    iconImage.gameObject.SetActive(true);
                }
                else
                {
                    iconImage.gameObject.SetActive(false);
                }
            }

            if (offer.IsWeaponCard)
            {
                ApplyWeaponLook(offer);
            }
            else
            {
                SetWeaponExtrasVisible(false);
                ApplyRankStyle(UpgradeRankLibrary.Instance.GetStyle(offer.rank));
            }
            PlayPopIn();
        }

        // ------------------------------------------------------------------ rank look

        private void ApplyRankStyle(UpgradeRankStyle style)
        {
            currentStyle = style;
            hoverScale = style.hoverScale;
            EnsureRankObjects();

            // Background
            if (backgroundImage != null)
            {
                backgroundImage.sprite = style.backgroundSprite;
                backgroundImage.type = style.backgroundSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                backgroundImage.color = style.backgroundColor;
            }

            // Frame: a sprite if the rank has one, otherwise a coloured outline
            bool useFrameSprite = style.frameSprite != null;
            if (frameImage != null)
            {
                frameImage.gameObject.SetActive(useFrameSprite);
                if (useFrameSprite)
                {
                    frameImage.sprite = style.frameSprite;
                    frameImage.type = Image.Type.Sliced;
                    frameImage.color = style.frameColor;
                }
            }
            if (outline != null)
            {
                outline.enabled = !useFrameSprite && style.outlineThickness > 0f;
                outline.effectColor = style.frameColor;
                outline.effectDistance = new Vector2(style.outlineThickness, -style.outlineThickness);
            }

            // Glow
            if (glowImage != null)
            {
                glowImage.DOKill();
                bool showGlow = style.glowColor.a > 0.001f;
                glowImage.gameObject.SetActive(showGlow);
                if (showGlow)
                {
                    glowImage.sprite = style.glowSprite != null ? style.glowSprite : BossEffects.SoftCircle;
                    glowImage.color = style.glowColor;

                    Vector2 cardSize = ((RectTransform)transform).rect.size;
                    Vector2 pad = cardSize * (style.glowSize - 1f) * 0.5f;
                    RectTransform glowRect = glowImage.rectTransform;
                    glowRect.anchorMin = Vector2.zero;
                    glowRect.anchorMax = Vector2.one;
                    glowRect.offsetMin = -pad;
                    glowRect.offsetMax = pad;

                    if (style.pulseGlow)
                    {
                        glowImage.DOFade(style.glowColor.a * 0.35f, 0.5f / Mathf.Max(0.1f, style.pulseSpeed))
                            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
                    }
                }
            }

            // Text
            if (rankLabel != null)
            {
                rankLabel.text = style.displayName;
                rankLabel.color = style.labelColor;
            }
            if (titleText != null) titleText.color = style.titleColor;
            if (descriptionText != null) descriptionText.color = style.descriptionColor;

            // Extra decoration prefab
            if (currentDecoration != null)
            {
                Destroy(currentDecoration);
                currentDecoration = null;
            }
            if (style.decorationPrefab != null)
            {
                currentDecoration = Instantiate(style.decorationPrefab, transform, false);
            }
        }

        /// <summary>Creates the glow, frame and rank label the first time, if the card does not have them.</summary>
        private void EnsureRankObjects()
        {
            if (backgroundImage == null)
            {
                backgroundImage = (selectButton != null ? selectButton.targetGraphic as Image : null);
                if (backgroundImage == null) backgroundImage = GetComponent<Image>();
            }

            if (outline == null && backgroundImage != null)
            {
                outline = backgroundImage.GetComponent<Outline>();
                if (outline == null) outline = backgroundImage.gameObject.AddComponent<Outline>();
            }

            if (glowImage == null)
            {
                glowImage = RuntimeUI.CreateImage(transform, "RankGlow", Color.clear);
                glowImage.raycastTarget = false;
                glowImage.transform.SetSiblingIndex(0); // behind the texts
            }

            if (frameImage == null)
            {
                frameImage = RuntimeUI.CreateImage(transform, "RankFrame", Color.white);
                frameImage.raycastTarget = false;
                RuntimeUI.Stretch(frameImage.rectTransform);
                frameImage.transform.SetSiblingIndex(1);
            }

            if (rankLabel == null)
            {
                rankLabel = RuntimeUI.CreateText(transform, "RankLabel", "", 18, Color.white, TextAnchor.MiddleCenter, false);
                float top = ((RectTransform)transform).rect.height * 0.5f;
                RuntimeUI.Center(rankLabel.rectTransform, new Vector2(270f, 30f), new Vector2(0f, top - 22f));
            }
        }

        // ------------------------------------------------------------------ weapon card look

        private void ApplyWeaponLook(UpgradeOffer offer)
        {
            // Reuse the whole rank look pipeline (background, outline, glow, text colours) with a weapon style.
            ApplyRankStyle(GetWeaponStyle(offer));
            EnsureWeaponExtras();

            bool ultimate = offer.IsUltimate;
            Color accent = ultimate ? Gold : WeaponProgression.AccentColor(offer.weaponKind);
            string weaponName = WeaponProgression.DisplayName(offer.weaponKind).ToUpperInvariant();

            // Banner across the top: tells at a glance that this is a weapon card.
            weaponBanner.gameObject.SetActive(true);
            weaponBanner.color = accent;
            // Sit just behind the label, once. (Moving it every time would swap the two on every other card.)
            if (weaponBanner.transform.GetSiblingIndex() > rankLabel.transform.GetSiblingIndex())
            {
                weaponBanner.transform.SetSiblingIndex(rankLabel.transform.GetSiblingIndex());
            }

            if (offer.IsNewWeapon) rankLabel.text = "NEW WEAPON";
            else if (ultimate) rankLabel.text = "ULTIMATE - " + weaponName;
            else rankLabel.text = "WEAPON - " + weaponName;
            rankLabel.color = new Color(0.05f, 0.06f, 0.08f, 1f);

            // Level line and pips
            weaponLevelText.gameObject.SetActive(true);
            weaponLevelText.color = accent;
            if (offer.IsNewWeapon) weaponLevelText.text = "NEW WEAPON";
            else if (ultimate) weaponLevelText.text = "FINAL FORM";
            else weaponLevelText.text = "UPGRADE " + offer.weaponTier + " / " + WeaponProgression.UpgradeTiers;

            pipRow.gameObject.SetActive(true);
            int owned = ultimate ? WeaponProgression.UpgradeTiers : Mathf.Max(0, offer.weaponTier - 1);
            int next = (offer.IsNewWeapon || ultimate) ? -1 : offer.weaponTier - 1;
            for (int i = 0; i < pips.Length; i++)
            {
                bool isUltimatePip = i == WeaponProgression.UpgradeTiers;
                if (isUltimatePip)
                {
                    pips[i].color = ultimate ? Gold : PipEmptyUltimate;
                }
                else if (i < owned)
                {
                    pips[i].color = accent;
                }
                else if (i == next)
                {
                    pips[i].color = Color.white; // the step this card gives
                }
                else
                {
                    pips[i].color = PipEmpty;
                }
            }
        }

        private static UpgradeRankStyle GetWeaponStyle(UpgradeOffer offer)
        {
            int key = (int)offer.weaponKind * 2 + (offer.IsUltimate ? 1 : 0);
            UpgradeRankStyle style;
            if (weaponStyles.TryGetValue(key, out style) && style != null) return style;

            bool ultimate = offer.IsUltimate;
            Color accent = ultimate ? Gold : WeaponProgression.AccentColor(offer.weaponKind);

            style = UpgradeRankStyle.CreateDefault(UpgradeRank.Common);
            style.hideFlags = HideFlags.HideAndDontSave;
            style.displayName = "WEAPON";
            Color dark = new Color(0.07f, 0.09f, 0.12f, 0.98f);
            Color bg = Color.Lerp(dark, accent, ultimate ? 0.28f : 0.18f);
            bg.a = 0.98f;
            style.backgroundColor = bg;
            style.frameColor = accent;
            style.outlineThickness = ultimate ? 7f : 5f;
            style.labelColor = new Color(0.05f, 0.06f, 0.08f, 1f);
            style.titleColor = ultimate ? new Color(1f, 0.95f, 0.6f) : Color.white;
            style.descriptionColor = new Color(0.92f, 0.95f, 1f);
            style.glowColor = new Color(accent.r, accent.g, accent.b, ultimate ? 0.5f : 0.3f);
            style.pulseGlow = true;
            style.pulseSpeed = ultimate ? 2.4f : 1.6f;
            style.hoverScale = 1.1f;

            weaponStyles[key] = style;
            return style;
        }

        private void EnsureWeaponExtras()
        {
            if (weaponBanner == null)
            {
                weaponBanner = RuntimeUI.CreateImage(transform, "WeaponBanner", Gold);
                weaponBanner.raycastTarget = false;
                RectTransform r = weaponBanner.rectTransform;
                r.anchorMin = new Vector2(0f, 1f);
                r.anchorMax = new Vector2(1f, 1f);
                r.pivot = new Vector2(0.5f, 1f);
                r.sizeDelta = new Vector2(0f, 40f);
                r.anchoredPosition = Vector2.zero;
            }

            if (weaponLevelText == null)
            {
                weaponLevelText = RuntimeUI.CreateText(transform, "WeaponLevel", "", 18, Gold, TextAnchor.MiddleCenter, false);
                RuntimeUI.Center(weaponLevelText.rectTransform, new Vector2(270f, 26f), new Vector2(0f, -98f));
            }

            if (pipRow == null)
            {
                pipRow = RuntimeUI.CreateRect(transform, "WeaponPips");
                RuntimeUI.Center(pipRow, new Vector2(260f, 28f), new Vector2(0f, -130f));

                int count = WeaponProgression.UpgradeTiers + 1; // 5 upgrade pips + the Ultimate diamond
                pips = new Image[count];
                for (int i = 0; i < count; i++)
                {
                    bool diamond = i == count - 1;
                    Image pip = RuntimeUI.CreateImage(pipRow, "Pip" + i, PipEmpty);
                    pip.raycastTarget = false;

                    RectTransform pr = pip.rectTransform;
                    pr.sizeDelta = diamond ? new Vector2(22f, 22f) : new Vector2(24f, 24f);
                    pr.anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * 38f + (diamond ? 8f : 0f), 0f);
                    if (diamond) pr.localRotation = Quaternion.Euler(0f, 0f, 45f);

                    pips[i] = pip;
                }
            }
        }

        private void SetWeaponExtrasVisible(bool visible)
        {
            if (weaponBanner != null) weaponBanner.gameObject.SetActive(visible);
            if (weaponLevelText != null) weaponLevelText.gameObject.SetActive(visible);
            if (pipRow != null) pipRow.gameObject.SetActive(visible);
        }

        // ------------------------------------------------------------------ animation

        private void PlayPopIn()
        {
            transform.DOKill();
            transform.localScale = Vector3.one * 0.8f;
            transform.DOScale(1f, popInDuration)
                .SetEase(Ease.OutBack)
                .SetDelay(transform.GetSiblingIndex() * popInStagger)
                .SetUpdate(true) // the game is paused (timeScale 0) while choosing
                .SetLink(gameObject);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            transform.DOKill();
            transform.DOScale(hoverScale, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            transform.DOKill();
            transform.DOScale(1f, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        private void OnDisable()
        {
            // Never leave a card stuck at a hover or pop-in size when the menu closes.
            transform.DOKill();
            transform.localScale = Vector3.one;
            if (glowImage != null) glowImage.DOKill();
        }

        private void OnCardClicked()
        {
            if (assignedOffer != null)
            {
                UpgradeManager.Instance?.ApplySelectedUpgrade(assignedOffer);
            }
        }
    }
}

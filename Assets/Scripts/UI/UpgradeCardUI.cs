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
                if (offer.data.icon != null)
                {
                    iconImage.sprite = offer.data.icon;
                    iconImage.gameObject.SetActive(true);
                }
                else
                {
                    iconImage.gameObject.SetActive(false);
                }
            }

            ApplyRankStyle(UpgradeRankLibrary.Instance.GetStyle(offer.rank));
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

using System;
using UnityEngine;
using UnityEngine.UI;
using HazeBuster.MetaProgression;

namespace HazeBuster.UI
{
    /// <summary>
    /// One of the three save slot cards on the main menu. Click the card to make it the active slot;
    /// the small X in the corner deletes the save (the menu asks first). An empty slot says so and turns
    /// into a new game when you press START with it selected.
    /// Built from code and not a MonoBehaviour: the main menu owns it and calls Refresh().
    /// </summary>
    public class SaveSlotCard
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);
        private static readonly Color Green = new Color(0.4f, 1f, 0.6f, 1f);
        private static readonly Color Grey = new Color(0.7f, 0.72f, 0.75f, 1f);

        private readonly int slot;
        private Image background;
        private Outline outline;
        private Text header;
        private Text activeBadge;
        private Text line1;
        private Text line2;
        private Text line3;
        private Text line4;
        private Button deleteButton;

        public static SaveSlotCard Create(Transform parent, int slot, Vector2 size, Vector2 position,
                                          Action<int> onSelect, Action<int> onDelete)
        {
            SaveSlotCard card = new SaveSlotCard(slot);
            card.Build(parent, size, position, onSelect, onDelete);
            return card;
        }

        private SaveSlotCard(int slot)
        {
            this.slot = slot;
        }

        private void Build(Transform parent, Vector2 size, Vector2 position, Action<int> onSelect, Action<int> onDelete)
        {
            background = RuntimeUI.CreateImage(parent, "SaveSlot" + (slot + 1), new Color(0.14f, 0.09f, 0.07f, 0.95f));
            RuntimeUI.Center(background.rectTransform, size, position);

            outline = background.gameObject.AddComponent<Outline>();
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(6f, -6f);
            outline.enabled = false;

            Button select = background.gameObject.AddComponent<Button>();
            select.targetGraphic = background;
            select.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = select.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.25f, 1.15f, 1.05f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            select.colors = colors;
            select.onClick.AddListener(() => onSelect(slot));

            header = RuntimeUI.CreateText(background.transform, "Header", "SAVE " + (slot + 1), 46, Gold);
            RuntimeUI.Center(header.rectTransform, new Vector2(300f, 60f), new Vector2(0f, size.y * 0.5f - 45f));

            activeBadge = RuntimeUI.CreateText(background.transform, "ActiveBadge", "SELECTED", 24, Gold, TextAnchor.MiddleLeft, false);
            RuntimeUI.Center(activeBadge.rectTransform, new Vector2(170f, 30f), new Vector2(-size.x * 0.5f + 100f, size.y * 0.5f - 30f));

            line1 = RuntimeUI.CreateText(background.transform, "Line1", "", 38, Green, TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(line1.rectTransform, new Vector2(size.x - 30f, 46f), new Vector2(0f, 28f));

            line2 = RuntimeUI.CreateText(background.transform, "Line2", "", 28, Color.white, TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(line2.rectTransform, new Vector2(size.x - 30f, 36f), new Vector2(0f, -20f));

            line3 = RuntimeUI.CreateText(background.transform, "Line3", "", 28, Color.white, TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(line3.rectTransform, new Vector2(size.x - 30f, 36f), new Vector2(0f, -56f));

            line4 = RuntimeUI.CreateText(background.transform, "Line4", "", 22, Grey, TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(line4.rectTransform, new Vector2(size.x - 30f, 30f), new Vector2(0f, -94f));

            Vector2 deleteSize = new Vector2(60f, 60f);
            deleteButton = RuntimeUI.CreateButton(background.transform, "DeleteButton", "X", deleteSize,
                new Color(0.6f, 0.18f, 0.18f, 1f), () => onDelete(slot));
            RuntimeUI.Center(deleteButton.GetComponent<RectTransform>(), deleteSize,
                new Vector2(size.x * 0.5f - 42f, size.y * 0.5f - 42f));
            deleteButton.GetComponentInChildren<Text>().fontSize = 34;
        }

        /// <summary>Redraws the card from the save. "selected" highlights the active slot.</summary>
        public void Refresh(bool selected)
        {
            SlotInfo info = SaveSlots.GetInfo(slot);

            outline.enabled = selected;
            activeBadge.gameObject.SetActive(selected);
            background.color = selected ? new Color(0.24f, 0.15f, 0.1f, 1f) : new Color(0.14f, 0.09f, 0.07f, 0.95f);
            deleteButton.gameObject.SetActive(info.used);

            if (!info.used)
            {
                line1.text = "EMPTY";
                line1.color = Grey;
                line2.text = "Press START to begin";
                line3.text = "a new game here";
                line4.text = "";
                return;
            }

            line1.color = Green;
            line1.text = "Eco-Credits: " + info.ecoCredits;
            line2.text = "Runs " + info.runs + "    Wins " + info.wins;
            line3.text = info.runs > 0 ? "Best survival " + FormatTime(info.bestTime) : "No runs yet";
            line4.text = string.IsNullOrEmpty(info.lastPlayed)
                ? "Upgrades: " + info.upgradeLevels
                : "Upgrades: " + info.upgradeLevels + "  |  " + info.lastPlayed;
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }
    }
}

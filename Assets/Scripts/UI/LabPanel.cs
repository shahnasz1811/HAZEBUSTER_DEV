using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using HazeBuster.MetaProgression;

namespace HazeBuster.UI
{
    /// <summary>
    /// The upgrade shop: the permanent upgrades you buy with Eco-Credits between runs. Opened from the UPGRADE SHOP
    /// button on the main menu. It is built from code (no scene setup) and reads and saves through
    /// MetaProgressionManager, in the save slot that is selected on the menu, so what you buy here is already
    /// active in the next run of that slot.
    ///
    /// Eco-Credits are earned by collecting dew during runs and are paid out when a run ends.
    /// Lists every permanent upgrade, including the Reroll upgrade (+1 reroll at the start of each run per level).
    /// </summary>
    public class LabPanel : MonoBehaviour
    {
        private struct Entry
        {
            public string key;                 // the name MetaProgressionManager.TryPurchaseUpgrade understands
            public string title;
            public string perLevel;            // "+1 reroll per run"
            public Func<int, string> total;    // the bonus you have at a given level
        }

        private class Row
        {
            public Entry entry;
            public Text levelText;
            public Text effectText;
            public Button buyButton;
            public Text buyLabel;
        }

        private const float RowHeight = 80f;
        private const float RowStep = 90f;

        private readonly List<Row> rows = new List<Row>();
        private Text creditsText;
        private Transform board;

        /// <summary>Raised when the shop closes, so the menu can redraw the save slot cards.</summary>
        public event Action Closed;

        public bool IsOpen
        {
            get { return gameObject.activeSelf; }
        }

        // The numbers here match MetaProgressionManager's Get...Bonus() methods: change both together.
        private static Entry[] BuildEntries()
        {
            return new Entry[]
            {
                new Entry { key = "Rerolls", title = "Reroll Cache", perLevel = "+1 reroll at the start of every run",
                    total = l => l == 0 ? "none" : "+" + l + (l == 1 ? " reroll" : " rerolls") },
                new Entry { key = "MaxHealth", title = "Reinforced Suit", perLevel = "+20 max health",
                    total = l => "+" + (l * 20) + " health" },
                new Entry { key = "MoveSpeed", title = "Pneumatic Boots", perLevel = "+0.35 move speed",
                    total = l => "+" + (l * 0.35f).ToString("0.##") + " speed" },
                new Entry { key = "DashCooldown", title = "Hydraulic Recoil Valve", perLevel = "-15% dash cooldown",
                    total = l => "-" + (l * 15) + "%" },
                new Entry { key = "WaterFireRate", title = "Pressure Pump", perLevel = "+0.4 Water Gun shots per second",
                    total = l => "+" + (l * 0.4f).ToString("0.#") + " /s" },
                new Entry { key = "VisionRadius", title = "Halogen Lamp", perLevel = "+0.8m vision radius",
                    total = l => "+" + (l * 0.8f).ToString("0.#") + "m" },
                new Entry { key = "MagnetRadius", title = "Dew Magnet", perLevel = "+0.8m dew pickup range",
                    total = l => "+" + (l * 0.8f).ToString("0.#") + "m" },
            };
        }

        /// <summary>Builds the (hidden) Lab under the given canvas object. Call Open() to show it.</summary>
        public static LabPanel Create(Transform parent)
        {
            RectTransform rect = RuntimeUI.CreateRect(parent, "LabPanel");
            RuntimeUI.Stretch(rect);

            LabPanel panel = rect.gameObject.AddComponent<LabPanel>();
            panel.Build();
            rect.gameObject.SetActive(false);
            return panel;
        }

        /// <summary>The permanent-upgrade save lives in MetaProgressionManager. The menu scene has none, so make one.</summary>
        public static MetaProgressionManager EnsureMeta()
        {
            if (MetaProgressionManager.Instance == null)
            {
                new GameObject("MetaProgression").AddComponent<MetaProgressionManager>(); // its Awake loads the save
            }
            return MetaProgressionManager.Instance;
        }

        private void Build()
        {
            // Dim backdrop (also blocks clicks on the menu buttons behind it)
            Image dim = RuntimeUI.CreateImage(transform, "Dim", new Color(0f, 0f, 0f, 0.82f));
            RuntimeUI.Stretch(dim.rectTransform);

            Image boardImage = RuntimeUI.CreateImage(transform, "Board", new Color(0.13f, 0.08f, 0.06f, 0.98f));
            RuntimeUI.Center(boardImage.rectTransform, new Vector2(1560f, 940f), Vector2.zero);
            board = boardImage.transform;

            Text title = RuntimeUI.CreateText(board, "Title", "UPGRADE SHOP", 84, new Color(1f, 0.55f, 0.2f));
            RuntimeUI.Center(title.rectTransform, new Vector2(1400f, 100f), new Vector2(0f, 410f));

            creditsText = RuntimeUI.CreateText(board, "Credits", "", 38, new Color(0.4f, 1f, 0.6f));
            RuntimeUI.Center(creditsText.rectTransform, new Vector2(1400f, 50f), new Vector2(0f, 347f));

            Text hint = RuntimeUI.CreateText(board, "Hint", "Collect dew during a run to earn Eco-Credits.", 24, new Color(0.75f, 0.78f, 0.8f), TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(hint.rectTransform, new Vector2(1400f, 30f), new Vector2(0f, 305f));

            Entry[] entries = BuildEntries();
            for (int i = 0; i < entries.Length; i++)
            {
                BuildRow(entries[i], 240f - i * RowStep);
            }

            Button back = RuntimeUI.CreateButton(board, "BackButton", "BACK", new Vector2(320f, 76f),
                new Color(0.45f, 0.2f, 0.2f, 1f), Close);
            RuntimeUI.Center(back.GetComponent<RectTransform>(), new Vector2(320f, 76f), new Vector2(0f, -415f));
            back.GetComponentInChildren<Text>().fontSize = 40;
        }

        private void BuildRow(Entry entry, float y)
        {
            Image bg = RuntimeUI.CreateImage(board, "Row_" + entry.key, new Color(0.22f, 0.13f, 0.1f, 1f));
            RuntimeUI.Center(bg.rectTransform, new Vector2(1440f, RowHeight), new Vector2(0f, y));

            Text nameText = RuntimeUI.CreateText(bg.transform, "Name", entry.title, 34, Color.white, TextAnchor.MiddleLeft, false);
            RuntimeUI.Center(nameText.rectTransform, new Vector2(720f, 40f), new Vector2(-330f, 17f));

            Text effect = RuntimeUI.CreateText(bg.transform, "Effect", "", 24, new Color(0.75f, 0.78f, 0.8f), TextAnchor.MiddleLeft, false);
            RuntimeUI.Center(effect.rectTransform, new Vector2(720f, 30f), new Vector2(-330f, -19f));

            Text level = RuntimeUI.CreateText(bg.transform, "Level", "", 36, new Color(1f, 0.9f, 0.3f), TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(level.rectTransform, new Vector2(220f, 50f), new Vector2(210f, 0f));

            Vector2 buttonSize = new Vector2(300f, 64f);
            string key = entry.key;
            Button buy = RuntimeUI.CreateButton(bg.transform, "BuyButton", "BUY", buttonSize,
                new Color(0.2f, 0.6f, 0.35f, 1f), () => Buy(key));
            RuntimeUI.Center(buy.GetComponent<RectTransform>(), buttonSize, new Vector2(540f, 0f));

            Text buyLabel = buy.GetComponentInChildren<Text>();
            buyLabel.fontSize = 36;

            Row row = new Row();
            row.entry = entry;
            row.levelText = level;
            row.effectText = effect;
            row.buyButton = buy;
            row.buyLabel = buyLabel;
            rows.Add(row);
        }

        public void Open()
        {
            gameObject.SetActive(true);

            // The save slot may have changed on the menu since the last time: read it again.
            MetaProgressionManager meta = EnsureMeta();
            if (meta != null) meta.LoadProgress();
            Refresh();

            board.DOKill();
            board.localScale = Vector3.one * 0.92f;
            board.DOScale(1f, 0.2f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            if (Closed != null) Closed();
        }

        private void Update()
        {
            if (RuntimeUI.ConsumeEscape())
            {
                Close();
            }
        }

        private void Buy(string key)
        {
            MetaProgressionManager meta = EnsureMeta();
            if (meta == null) return;

            if (meta.TryPurchaseUpgrade(key))
            {
                Refresh();
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i].entry.key != key) continue;
                    rows[i].levelText.transform.DOKill(true);
                    rows[i].levelText.transform.DOPunchScale(Vector3.one * 0.35f, 0.3f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
                }
            }
        }

        private void Refresh()
        {
            MetaProgressionManager meta = EnsureMeta();
            if (meta == null) return;

            creditsText.text = "SAVE " + (SaveSlots.ActiveSlot + 1) + "     Eco-Credits: " + meta.totalEcoCredits;

            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                int level = GetLevel(meta, row.entry.key);
                bool maxed = level >= MetaProgressionManager.MAX_META_LEVEL;

                row.levelText.text = "Lv " + level + " / " + MetaProgressionManager.MAX_META_LEVEL;
                row.effectText.text = "Each level: " + row.entry.perLevel + "   (now: " + row.entry.total(level) + ")";

                if (maxed)
                {
                    row.buyButton.interactable = false;
                    row.buyLabel.text = "MAXED";
                }
                else
                {
                    int cost = meta.GetUpgradeCost(level);
                    row.buyButton.interactable = meta.totalEcoCredits >= cost;
                    row.buyLabel.text = "BUY  " + cost;
                }
            }
        }

        private static int GetLevel(MetaProgressionManager meta, string key)
        {
            switch (key)
            {
                case "Rerolls": return meta.rerollLvl;
                case "MaxHealth": return meta.maxHealthLvl;
                case "MoveSpeed": return meta.moveSpeedLvl;
                case "DashCooldown": return meta.dashCdLvl;
                case "WaterFireRate": return meta.waterFrLvl;
                case "VisionRadius": return meta.visionLvl;
                case "MagnetRadius": return meta.magnetLvl;
                default: return 0;
            }
        }
    }
}

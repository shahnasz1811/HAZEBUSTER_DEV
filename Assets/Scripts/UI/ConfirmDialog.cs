using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace HazeBuster.UI
{
    /// <summary>
    /// A small "Are you sure?" window with a Yes and a No button. The main menu uses it for Quit and for
    /// deleting a save slot. It covers the whole screen with a dim backdrop, so nothing behind it can be
    /// clicked, and Escape counts as No. Built from code, no scene setup.
    /// </summary>
    public class ConfirmDialog : MonoBehaviour
    {
        private static ConfirmDialog current;

        /// <summary>True while a confirmation window is on screen.</summary>
        public static bool IsOpen
        {
            get { return current != null; }
        }

        private Action onYes;

        /// <summary>Opens the window under the given canvas object. Returns null if one is already open.</summary>
        public static ConfirmDialog Show(Transform canvasRoot, string title, string message,
                                         string yesLabel, string noLabel, Color yesColor, Action onYes)
        {
            if (IsOpen) return null;

            RectTransform rect = RuntimeUI.CreateRect(canvasRoot, "ConfirmDialog");
            RuntimeUI.Stretch(rect);

            ConfirmDialog dialog = rect.gameObject.AddComponent<ConfirmDialog>();
            dialog.onYes = onYes;
            dialog.Build(title, message, yesLabel, noLabel, yesColor);
            current = dialog;
            return dialog;
        }

        private void Build(string title, string message, string yesLabel, string noLabel, Color yesColor)
        {
            // Dim backdrop: also blocks clicks on everything behind the window.
            Image dim = RuntimeUI.CreateImage(transform, "Dim", new Color(0f, 0f, 0f, 0.78f));
            RuntimeUI.Stretch(dim.rectTransform);

            Image box = RuntimeUI.CreateImage(transform, "Box", new Color(0.14f, 0.09f, 0.07f, 0.99f));
            RuntimeUI.Center(box.rectTransform, new Vector2(1000f, 460f), Vector2.zero);
            Outline frame = box.gameObject.AddComponent<Outline>();
            frame.effectColor = new Color(1f, 0.55f, 0.2f, 1f);
            frame.effectDistance = new Vector2(5f, -5f);

            Text titleText = RuntimeUI.CreateText(box.transform, "Title", title, 68, new Color(1f, 0.55f, 0.2f));
            RuntimeUI.Center(titleText.rectTransform, new Vector2(900f, 90f), new Vector2(0f, 150f));

            Text messageText = RuntimeUI.CreateText(box.transform, "Message", message, 36, new Color(0.95f, 0.95f, 0.95f), TextAnchor.MiddleCenter, false);
            RuntimeUI.Center(messageText.rectTransform, new Vector2(900f, 140f), new Vector2(0f, 30f));

            Vector2 buttonSize = new Vector2(380f, 100f);
            Button yes = RuntimeUI.CreateButton(box.transform, "YesButton", yesLabel, buttonSize, yesColor, () => Choose(true));
            RuntimeUI.Center(yes.GetComponent<RectTransform>(), buttonSize, new Vector2(-210f, -150f));

            Button no = RuntimeUI.CreateButton(box.transform, "NoButton", noLabel, buttonSize, new Color(0.3f, 0.34f, 0.4f, 1f), () => Choose(false));
            RuntimeUI.Center(no.GetComponent<RectTransform>(), buttonSize, new Vector2(210f, -150f));

            box.transform.localScale = Vector3.one * 0.85f;
            box.transform.DOScale(1f, 0.18f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        private void Update()
        {
            if (RuntimeUI.ConsumeEscape())
            {
                Choose(false);
            }
        }

        private void Choose(bool yes)
        {
            if (current != this) return; // already answered

            Action callback = yes ? onYes : null;
            current = null;
            Destroy(gameObject);
            if (callback != null) callback();
        }

        private void OnDestroy()
        {
            if (current == this)
            {
                current = null;
            }
        }

        // Static fields survive a play session when Domain Reload is switched off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
        }
    }
}

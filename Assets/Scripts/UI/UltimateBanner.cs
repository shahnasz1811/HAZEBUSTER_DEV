using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

namespace HazeBuster.UI
{
    /// <summary>
    /// The short "ULTIMATE WEAPON UNLOCKED" banner that slams onto the screen when a weapon's Ultimate card
    /// is picked. Built from code, so it needs no scene setup. It uses unscaled time because the level-up
    /// menu is still pausing the game at that moment, and it removes itself afterwards.
    /// </summary>
    public static class UltimateBanner
    {
        public static void Show(string weaponTitle, string subtitle, Color accent)
        {
            Canvas canvas = RuntimeUI.CreateCanvas("_UltimateBanner", 420);
            GameObject root = canvas.gameObject;
            Transform parent = canvas.transform;

            Image band = RuntimeUI.CreateImage(parent, "Band", new Color(0f, 0f, 0f, 0f));
            RuntimeUI.Center(band.rectTransform, new Vector2(2200f, 250f), new Vector2(0f, 120f));
            band.raycastTarget = false;
            band.DOFade(0.7f, 0.2f).SetUpdate(true).SetLink(root);

            Text title = RuntimeUI.CreateText(parent, "Title", weaponTitle, 120, new Color(accent.r, accent.g, accent.b, 0f));
            RuntimeUI.Center(title.rectTransform, new Vector2(1900f, 160f), new Vector2(0f, 160f));
            title.transform.localScale = Vector3.one * 1.8f;
            title.DOFade(1f, 0.2f).SetUpdate(true).SetLink(root);
            title.transform.DOScale(1f, 0.4f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(root);

            Text sub = RuntimeUI.CreateText(parent, "Subtitle", subtitle, 44, new Color(1f, 1f, 1f, 0f));
            RuntimeUI.Center(sub.rectTransform, new Vector2(1900f, 70f), new Vector2(0f, 75f));
            sub.DOFade(1f, 0.3f).SetDelay(0.25f).SetUpdate(true).SetLink(root);

            // Hold for a moment, fade everything out, then remove the canvas.
            Sequence fade = DOTween.Sequence().SetUpdate(true).SetLink(root);
            fade.AppendInterval(1.8f);
            fade.Append(band.DOFade(0f, 0.5f));
            fade.Join(title.DOFade(0f, 0.5f));
            fade.Join(sub.DOFade(0f, 0.5f));
            fade.OnComplete(() => Object.Destroy(root));
        }
    }
}

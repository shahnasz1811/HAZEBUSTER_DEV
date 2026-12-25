using UnityEngine;
using DG.Tweening;
using HazeBuster.Core;
using HazeBuster.Environment;
using HazeBuster.UI;
using HazeBuster.Utility;

namespace HazeBuster.Boss
{
    /// <summary>
    /// Directs the two boss scenes. Both run while the game is paused (GameState.Cutscene) and use
    /// unscaled DOTween time.
    ///
    /// INTRO: cinema bars slide in, the camera glides to the boss, the ground rumbles, the boss rises,
    /// the name slams onto the screen with a big shake, then control returns. Space or a click skips it.
    ///
    /// DEATH: a chain of explosions with shaking, then a huge blast and white flash, then the fire goes
    /// out: the boss turns to charred grey, steam rises, nearby flames die, and it fades away.
    /// </summary>
    public static class BossCutscene
    {
        private const float IntroLength = 4.25f;
        private const float DeathLength = 4.6f;

        public static void PlayIntro(FireBoss boss, Vector3 finalScale, string title, string subtitle, System.Action onFinished)
        {
            CameraFollow cam = CameraFollow.Instance;
            CutsceneOverlay overlay = CutsceneOverlay.Create(true);
            Transform bossTransform = boss.transform;
            GameObject bossObject = boss.gameObject;
            bool finished = false;

            System.Action finish = () =>
            {
                if (finished) return;
                finished = true;

                // Make sure the boss ends at full size, even if the scene was skipped half way.
                bossTransform.DOKill();
                bossTransform.localScale = finalScale;

                if (cam != null) cam.ReleaseFocus(0.5f);
                overlay.Close();
                if (onFinished != null) onFinished();
            };

            Sequence director = DOTween.Sequence().SetUpdate(true).SetLink(bossObject);
            director.AppendInterval(IntroLength);

            // 0.00 - bars in, camera glides to the boss
            director.InsertCallback(0f, () =>
            {
                overlay.BarsIn(0.45f);
                if (cam != null) cam.FocusOn(bossTransform.position, 0.9f);
            });

            // 0.45 - the ground rumbles and the boss rises
            director.InsertCallback(0.45f, () =>
            {
                bossTransform.DOScale(finalScale, 0.7f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(bossObject);
                if (cam != null) cam.Shake(0.22f, 1.6f);
            });

            // 1.15 - the roar: name on screen, flash, big shake
            director.InsertCallback(1.15f, () =>
            {
                overlay.ShowTitle(title, subtitle, new Color(1f, 0.45f, 0.12f));
                overlay.Flash(new Color(1f, 0.55f, 0.2f), 0.4f, 0.05f, 0.5f);
                bossTransform.DOPunchScale(finalScale * 0.1f, 0.5f, 8, 0.6f).SetUpdate(true).SetLink(bossObject);
                if (cam != null) cam.Shake(0.7f, 0.9f);
                if (SoundManager.Instance != null) SoundManager.Instance.PlayExplosionSound();
            });

            // 3.55 - title away, camera back to the player
            director.InsertCallback(3.55f, () =>
            {
                overlay.HideTitle(0.4f);
                if (cam != null) cam.ReleaseFocus(0.8f);
            });

            // 3.70 - bars out
            director.InsertCallback(3.7f, () => overlay.BarsOut(0.45f));

            director.OnComplete(() => finish());
            overlay.OnSkip = () => director.Complete(true);
        }

        public static void PlayDeath(FireBoss boss, System.Action onFinished)
        {
            CameraFollow cam = CameraFollow.Instance;
            CutsceneOverlay overlay = CutsceneOverlay.Create(false);
            Transform bossTransform = boss.transform;
            GameObject bossObject = boss.gameObject;
            SpriteRenderer sr = boss.spriteRenderer;

            if (cam != null)
            {
                cam.FocusOn(bossTransform.position, 0.5f);
                cam.Shake(0.35f, 2.0f);
            }

            // Hot flicker while it comes apart.
            if (sr != null)
            {
                sr.DOKill();
                sr.DOColor(new Color(1f, 0.5f, 0.2f, 1f), 0.08f).SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true).SetLink(bossObject);
            }

            Sequence director = DOTween.Sequence().SetUpdate(true).SetLink(bossObject);
            director.AppendInterval(DeathLength);

            // 0.10 - 1.90: a chain of blasts all over the body
            for (int i = 0; i < 10; i++)
            {
                int index = i;
                director.InsertCallback(0.1f + (i * 0.18f), () =>
                {
                    Vector3 point = bossTransform.position + (Vector3)(Random.insideUnitCircle * 1.6f) + (Vector3.up * 0.4f);
                    BossEffects.Explosion(point, Random.Range(1.6f, 2.8f));
                    if (cam != null) cam.Shake(0.4f, 0.3f);
                    if (index % 3 == 0 && SoundManager.Instance != null) SoundManager.Instance.PlayExplosionSound();
                });
            }

            // 2.10 - the final blast. The fire is out.
            director.InsertCallback(2.1f, () =>
            {
                BossEffects.Explosion(bossTransform.position + (Vector3.up * 0.5f), 7f);
                overlay.Flash(Color.white, 0.9f, 0.06f, 0.8f);
                if (cam != null) cam.Shake(1.1f, 1.1f);
                if (SoundManager.Instance != null) SoundManager.Instance.PlayExplosionSound();

                // Stop the flicker and turn the boss to charred, cooled grey-blue.
                if (sr != null)
                {
                    sr.DOKill();
                    sr.DOColor(new Color(0.22f, 0.25f, 0.3f, 1f), 0.7f).SetUpdate(true).SetLink(bossObject);
                }

                // Put out the fires and fireballs still burning in the arena.
                BurningGround[] fires = Object.FindObjectsByType<BurningGround>();
                for (int i = 0; i < fires.Length; i++)
                {
                    fires[i].Extinguish();
                }
                FireProjectile[] fireballs = Object.FindObjectsByType<FireProjectile>();
                for (int i = 0; i < fireballs.Length; i++)
                {
                    fireballs[i].Extinguish();
                }
            });

            // 2.20 - 3.64: steam rises as the flames die
            for (int i = 0; i < 12; i++)
            {
                director.InsertCallback(2.2f + (i * 0.13f), () =>
                {
                    Vector3 point = bossTransform.position + (Vector3)(Random.insideUnitCircle * 1.4f);
                    BossEffects.SteamPuff(point);
                });
            }

            // 3.50 - the boss fades away
            director.InsertCallback(3.5f, () =>
            {
                if (sr != null) sr.DOFade(0f, 0.9f).SetUpdate(true).SetLink(bossObject);
            });

            director.OnComplete(() =>
            {
                if (cam != null) cam.ReleaseFocus(0.5f);
                overlay.Close();
                if (onFinished != null) onFinished();
            });
        }
    }
}

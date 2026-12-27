using UnityEngine;
using DG.Tweening;
using HazeBuster.Core;

namespace HazeBuster.Utility
{
    /// <summary>
    /// Follows the player with a SLANTED ORTHOGRAPHIC camera (the "Hell Maiden" look), or with the
    /// old flat top-down camera when Slanted View is off.
    ///
    /// SLANTED VIEW: the camera stays orthographic (no perspective shrinking) but is tilted back by
    /// Tilt Angle and placed Camera Distance away from the point it looks at. The game itself is
    /// unchanged and still plays on the flat XY plane; the ground just appears at a slant. 0 degrees
    /// is straight down (same as the old view), around 50 looks like a 3/4 "isometric" game, and
    /// 60 is a true 2:1 isometric ground.
    ///
    /// The camera follows the point on the GROUND under the player, then steps back along its own
    /// view direction. SmoothDamp removes camera micro-stutter and sprite jitter.
    ///
    /// SETUP: nothing. If the main camera has no CameraFollow, one is added when the scene loads
    /// (see SlantedPerspective). HazeBuster > Camera > Apply Slanted Orthographic View previews it
    /// in the Scene without pressing Play.
    /// </summary>
    [DefaultExecutionOrder(-1000)] // run before other scripts' Awake so they see the right view
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("The player transform to follow. Will auto-find tag 'Player' if left empty.")]
        public Transform target;

        [Header("Slanted Perspective (Hell Maiden style)")]
        [Tooltip("On: tilted orthographic camera with upright sprites. Off: the old flat top-down camera.")]
        public bool slantedView = true;

        [Tooltip("Tilt away from straight-down, in degrees. 0 = flat top-down, ~35 = gentle slant (default), ~50 = 3/4 view, 60 = 2:1 isometric ground.")]
        [Range(0f, 75f)]
        public float tiltAngle = 35f;

        [Tooltip("Turn of the view around the vertical axis, in degrees. 0 = the original view (screen up = world up). Positive turns the camera counter-clockwise seen from above, so the world appears to turn clockwise. Works with Slanted View on (at any tilt, even 0) and is ignored when it is off. WASD follows the screen, so W always moves up the screen.")]
        [Range(-180f, 180f)]
        public float yawAngle = 0f;

        [Tooltip("How far the camera sits from the point it looks at. Only needs to be big enough to keep the scene inside the clip planes.")]
        public float cameraDistance = 20f;

        [Header("Follow Settings")]
        [Tooltip("Smooth follow delay (0.08 - 0.15 is ideal). Set to 0 for instant camera lock.")]
        public float smoothTime = 0.1f;

        [Tooltip("Used only when Slanted View is off.")]
        public Vector3 offset = new Vector3(0f, 0f, -10f);

        [Header("Arena Clamp")]
        [Tooltip("Keeps the camera view inside ArenaBounds so nothing past the arena edge is shown.")]
        public bool clampToArena = true;

        [Header("Fixed Bounds (legacy, off by default)")]
        public bool useBounds = false;
        public Vector2 minBounds = new Vector2(-25f, -25f);
        public Vector2 maxBounds = new Vector2(25f, 25f);

        private Vector3 currentVelocity = Vector3.zero;

        // Cutscene helpers: shake, and a glide to look at something other than the player.
        public static CameraFollow Instance { get; private set; }
        private float shakeStrength;
        private Vector3 lastShakeOffset;
        private Tween shakeTween;
        private float cinematicBlend;
        private Vector3 cinematicFocus;
        private Tween blendTween;
        private Camera cam;

        // The offset from the look-at point to the camera, and the settings it was built from.
        private Vector3 activeOffset = new Vector3(0f, 0f, -10f);
        private bool appliedSlanted;
        private float appliedTilt = -1f;
        private float appliedYaw = 9999f;
        private float appliedDistance = -1f;

        private void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            ApplyPerspective();
        }

        private void Start()
        {
            FindPlayer();
            if (target != null)
            {
                transform.position = GetFocusPoint() + activeOffset;
            }
        }

        /// <summary>
        /// Applies Slanted View / Tilt Angle / Camera Distance to the camera. Runs on Awake, and again
        /// by itself if you change one of them while the game is running.
        /// </summary>
        public void ApplyPerspective()
        {
            if (cam == null)
            {
                cam = GetComponent<Camera>();
            }

            float tilt = slantedView ? Mathf.Clamp(tiltAngle, 0f, SlantedPerspective.MaxTilt) : 0f;
            float distance = Mathf.Max(2f, cameraDistance);

            SlantedPerspective.SetTilt(tilt);
            // The turn only works with the upright-sprite view. The old flat 2D look has no yaw.
            SlantedPerspective.SetYaw(slantedView ? yawAngle : 0f);
            SlantedPerspective.UprightSprites = slantedView;

            if (slantedView)
            {
                Quaternion rotation = SlantedPerspective.CameraRotation;
                transform.rotation = rotation;

                // The camera sits behind the point it looks at, along its own view direction.
                activeOffset = rotation * (Vector3.back * distance);

                if (cam != null)
                {
                    cam.orthographic = true;
                    cam.nearClipPlane = 0.1f;
                    cam.farClipPlane = Mathf.Max(cam.farClipPlane, distance + 100f);
                }
            }
            else
            {
                transform.rotation = Quaternion.identity;
                activeOffset = offset;
            }

            appliedSlanted = slantedView;
            appliedTilt = tiltAngle;
            appliedYaw = yawAngle;
            appliedDistance = cameraDistance;
        }

        /// <summary>
        /// Applies the view and puts the camera straight onto its target (or the world origin if there
        /// is none). Used by the editor menu to preview the view without pressing Play.
        /// </summary>
        public void SnapToTarget()
        {
            ApplyPerspective();
            FindPlayer();

            Vector3 focus = target != null ? GetFocusPoint() : Vector3.zero;
            transform.position = focus + activeOffset;
            currentVelocity = Vector3.zero;
        }

        private void FindPlayer()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    target = player.transform;
                }
            }
        }

        /// <summary>
        /// The point the camera looks at: the target on the ground, kept inside the arena or the
        /// legacy bounds when those are switched on.
        /// </summary>
        private Vector3 GetFocusPoint()
        {
            Vector3 focus = target.position;
            if (slantedView)
            {
                focus.z = 0f; // the look-at point always lies on the ground plane
            }

            if (useBounds)
            {
                focus.x = Mathf.Clamp(focus.x, minBounds.x, maxBounds.x);
                focus.y = Mathf.Clamp(focus.y, minBounds.y, maxBounds.y);
            }

            if (clampToArena && ArenaBounds.enabled)
            {
                focus = ClampToArena(focus);
            }

            return focus;
        }

        /// <summary>
        /// Keeps the whole visible ground inside the arena. If the view is bigger than the arena on
        /// one axis, the view centres on the arena on that axis instead.
        /// </summary>
        private Vector3 ClampToArena(Vector3 p)
        {
            Vector2 half = SlantedPerspective.VisibleHalfExtents(cam);

            float rangeX = ArenaBounds.halfSize - half.x;
            float rangeY = ArenaBounds.halfSize - half.y;

            p.x = rangeX > 0f
                ? Mathf.Clamp(p.x, ArenaBounds.center.x - rangeX, ArenaBounds.center.x + rangeX)
                : ArenaBounds.center.x;
            p.y = rangeY > 0f
                ? Mathf.Clamp(p.y, ArenaBounds.center.y - rangeY, ArenaBounds.center.y + rangeY)
                : ArenaBounds.center.y;
            return p;
        }

        private void OnDestroy()
        {
            if (shakeTween != null) shakeTween.Kill();
            if (blendTween != null) blendTween.Kill();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Shakes the camera. Works while the game is paused. A stronger shake wins over a weaker one.</summary>
        public void Shake(float strength, float duration)
        {
            if (!GameSettings.ScreenShake) return; // the Screen Shake option in the main menu

            shakeStrength = Mathf.Max(shakeStrength, strength);
            if (shakeTween != null) shakeTween.Kill();
            shakeTween = DOTween.To(() => shakeStrength, v => shakeStrength = v, 0f, duration)
                .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Glides the view from the player to this ground point (used by cutscenes).</summary>
        public void FocusOn(Vector2 groundPoint, float duration)
        {
            Vector3 point = new Vector3(groundPoint.x, groundPoint.y, 0f);
            if (clampToArena && ArenaBounds.enabled)
            {
                point = ClampToArena(point);
            }
            cinematicFocus = point;
            BlendTo(1f, duration);
        }

        /// <summary>Glides the view back to the player.</summary>
        public void ReleaseFocus(float duration)
        {
            BlendTo(0f, duration);
        }

        private void BlendTo(float target, float duration)
        {
            if (blendTween != null) blendTween.Kill();
            blendTween = DOTween.To(() => cinematicBlend, v => cinematicBlend = v, target, duration)
                .SetEase(Ease.InOutCubic).SetUpdate(true).SetLink(gameObject);
        }

        private void LateUpdate()
        {
            // Settings changed in the Inspector while playing: rebuild the view.
            if (slantedView != appliedSlanted ||
                !Mathf.Approximately(tiltAngle, appliedTilt) ||
                !Mathf.Approximately(yawAngle, appliedYaw) ||
                !Mathf.Approximately(cameraDistance, appliedDistance))
            {
                ApplyPerspective();
            }

            if (target == null)
            {
                FindPlayer();
                return;
            }

            Vector3 focus = GetFocusPoint();
            if (cinematicBlend > 0.0001f)
            {
                focus = Vector3.Lerp(focus, cinematicFocus, cinematicBlend);
            }
            Vector3 targetPosition = focus + activeOffset;

            // Work from the camera's real path, without last frame's shake.
            Vector3 current = transform.position - lastShakeOffset;
            Vector3 result;

            if (cinematicBlend > 0.0001f || smoothTime <= 0.001f)
            {
                // A cutscene pauses the game (timeScale 0), and SmoothDamp needs game time, so place it directly.
                result = targetPosition;
                currentVelocity = Vector3.zero;
            }
            else
            {
                // SmoothDamp eliminates the micro-stutter caused by Lerp
                result = Vector3.SmoothDamp(current, targetPosition, ref currentVelocity, smoothTime);
            }

            Vector3 shake = Vector3.zero;
            if (shakeStrength > 0.0001f)
            {
                Vector2 r = Random.insideUnitCircle * shakeStrength;
                shake = (transform.right * r.x) + (transform.up * r.y);
            }
            transform.position = result + shake;
            lastShakeOffset = shake;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace HazeBuster.Haze
{
    /// <summary>
    /// Clear pockets: places where the player's water has washed the haze away.
    ///
    /// The Foam Bomb puddle adds a pocket where it lands (AddPocket) and a deployed Peat Sprinkler keeps a
    /// pocket around itself while it is out (SetFollowPocket). The Water Gun does not clear haze.
    /// HazeZoneField reads these when it builds the density map, and for the exposure meter.
    /// Times use Time.time, so pockets freeze while the game is paused.
    /// </summary>
    public static class HazeClearer
    {
        private struct Pocket
        {
            public Vector2 position;
            public float radius;
            public float start;
            public float end;
            public float strength;
        }

        private struct FollowPocket
        {
            public Vector2 position;
            public float radius;
            public float lastSeen;
        }

        private const int MaxPockets = 48;
        private const float FadeIn = 0.35f;
        private const float FadeOut = 1.2f;
        private const float FollowTimeout = 0.25f;
        private const float FollowStrength = 0.85f;

        private static readonly List<Pocket> pockets = new List<Pocket>(MaxPockets);
        private static readonly Dictionary<int, FollowPocket> follows = new Dictionary<int, FollowPocket>();
        private static readonly List<int> staleKeys = new List<int>();

        /// <summary>True while at least one pocket exists.</summary>
        public static bool HasPockets
        {
            get { return pockets.Count > 0 || follows.Count > 0; }
        }

        /// <summary>A pocket that stays where it is for <paramref name="duration"/> seconds (a foam puddle).</summary>
        public static void AddPocket(Vector2 position, float radius, float duration, float strength = 1f)
        {
            if (radius <= 0.01f || duration <= 0f) return;

            if (pockets.Count >= MaxPockets)
            {
                pockets.RemoveAt(0);
            }

            Pocket pocket = new Pocket();
            pocket.position = position;
            pocket.radius = radius;
            pocket.start = Time.time;
            pocket.end = Time.time + duration;
            pocket.strength = Mathf.Clamp01(strength);
            pockets.Add(pocket);
        }

        /// <summary>
        /// A pocket that moves with its owner (the sprinkler). Call it every frame while it is active.
        /// It disappears by itself a moment after the calls stop.
        /// </summary>
        public static void SetFollowPocket(int ownerId, Vector2 position, float radius)
        {
            FollowPocket pocket = new FollowPocket();
            pocket.position = position;
            pocket.radius = radius;
            pocket.lastSeen = Time.time;
            follows[ownerId] = pocket;
        }

        public static void RemoveFollowPocket(int ownerId)
        {
            follows.Remove(ownerId);
        }

        public static void Clear()
        {
            pockets.Clear();
            follows.Clear();
            staleKeys.Clear();
        }

        /// <summary>Removes expired pockets. HazeZoneField calls this once per frame.</summary>
        public static void Prune()
        {
            float now = Time.time;

            for (int i = pockets.Count - 1; i >= 0; i--)
            {
                if (pockets[i].end <= now)
                {
                    pockets.RemoveAt(i);
                }
            }

            if (follows.Count > 0)
            {
                staleKeys.Clear();
                foreach (KeyValuePair<int, FollowPocket> pair in follows)
                {
                    if (now - pair.Value.lastSeen > FollowTimeout)
                    {
                        staleKeys.Add(pair.Key);
                    }
                }
                for (int i = 0; i < staleKeys.Count; i++)
                {
                    follows.Remove(staleKeys[i]);
                }
            }
        }

        /// <summary>How much of the haze is washed away at this point: 0 = none, 1 = all of it.</summary>
        public static float ClearAmount(Vector2 point)
        {
            float best = 0f;
            float now = Time.time;

            for (int i = 0; i < pockets.Count; i++)
            {
                Pocket pocket = pockets[i];
                float age = now - pocket.start;
                float left = pocket.end - now;
                if (left <= 0f) continue;

                float fade = Mathf.Min(Mathf.Clamp01(age / FadeIn), Mathf.Clamp01(left / FadeOut));
                float distance = Vector2.Distance(point, pocket.position);
                float falloff = 1f - SmoothEdge(0.55f * pocket.radius, pocket.radius, distance);
                best = Mathf.Max(best, falloff * fade * pocket.strength);
            }

            if (follows.Count > 0)
            {
                foreach (KeyValuePair<int, FollowPocket> pair in follows)
                {
                    FollowPocket pocket = pair.Value;
                    if (now - pocket.lastSeen > FollowTimeout) continue;

                    float distance = Vector2.Distance(point, pocket.position);
                    float falloff = 1f - SmoothEdge(0.55f * pocket.radius, pocket.radius, distance);
                    best = Mathf.Max(best, falloff * FollowStrength);
                }
            }

            return best;
        }

        private static float SmoothEdge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - (2f * t));
        }

        // Static fields survive a play session when Domain Reload is switched off, so reset them.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Clear();
        }
    }
}

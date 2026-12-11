using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using HazeBuster.Enemies;
using HazeBuster.Utility;

namespace HazeBuster.Weapons
{
    /// <summary>Which weapon made an area on the ground.</summary>
    public enum ZoneKind
    {
        FoamPuddle,
        Sprinkler
    }

    /// <summary>
    /// A shared notice board of the ground areas the Foam Bomb and the Peat Sprinkler are working
    /// right now. Each weapon reads it before choosing a spot, so the two cover DIFFERENT groups of
    /// enemies instead of piling onto the same place.
    /// </summary>
    public static class WeaponZones
    {
        // An enemy already standing in one of these areas counts for less when a weapon picks a spot.
        private const float SameKindFactor = 0.6f;   // already inside one of my own areas
        private const float OtherKindFactor = 0.4f;  // already inside the other weapon's area

        private struct Zone
        {
            public ZoneKind kind;
            public Vector2 center;
            public float radius;
            public float expiresAt;
        }

        private static readonly List<Zone> zones = new List<Zone>();

        /// <summary>Tell the other weapon "I am working here for the next few seconds".</summary>
        public static void Register(ZoneKind kind, Vector2 center, float radius, float duration)
        {
            float now = Time.time;
            for (int i = zones.Count - 1; i >= 0; i--)
            {
                if (zones[i].expiresAt <= now) zones.RemoveAt(i);
            }

            Zone zone = new Zone();
            zone.kind = kind;
            zone.center = center;
            zone.radius = radius;
            zone.expiresAt = now + duration;
            zones.Add(zone);
        }

        /// <summary>
        /// 1 = nobody is working this point. Lower = an area is already there (so it is a worse choice).
        /// </summary>
        public static float CoverageFactor(Vector2 point, ZoneKind mine)
        {
            float now = Time.time;
            bool insideMine = false;
            bool insideOther = false;

            for (int i = 0; i < zones.Count; i++)
            {
                Zone z = zones[i];
                if (z.expiresAt <= now) continue;
                if ((point - z.center).sqrMagnitude > z.radius * z.radius) continue;

                if (z.kind == mine) insideMine = true;
                else insideOther = true;
            }

            float factor = 1f;
            if (insideMine) factor *= SameKindFactor;
            if (insideOther) factor *= OtherKindFactor;
            return factor;
        }

        // Static fields survive a play session when Domain Reload is switched off, and a Retry
        // reloads the scene, so start from an empty board both times.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            zones.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            zones.Clear();
        }
    }

    /// <summary>
    /// Finds the spot on the ground where a weapon will hit the MOST enemies.
    ///
    /// It looks where each enemy WILL BE a moment from now (every enemy walks straight at the
    /// player), scores each of those spots by how many enemies would be inside the weapon's area,
    /// and prefers groups that the other weapon is not already working on. It picks randomly among
    /// the almost-best spots, so the weapon does not land on the exact same place every time.
    /// </summary>
    public static class ClusterFinder
    {
        // Spots scoring at least this share of the best score count as "good enough" to be picked.
        private const float GoodEnoughShare = 0.85f;

        private static readonly List<Vector2> predicted = new List<Vector2>();
        private static readonly List<float> scores = new List<float>();
        private static readonly List<int> goodCandidates = new List<int>();

        /// <param name="origin">Where the weapon is (the player).</param>
        /// <param name="searchRange">How far from the origin the spot may be.</param>
        /// <param name="coverRadius">An enemy inside this distance of the spot is hit.</param>
        /// <param name="lookAhead">Seconds to look into the future (the bomb's flight time).</param>
        /// <param name="mine">Which weapon is asking, so it can avoid the other weapon's area.</param>
        /// <param name="minEnemies">Give up (return false) if fewer enemies than this would be hit.</param>
        /// <param name="pullTowardOrigin">0 to 1. Slides the spot toward the player, so it sits in the enemies' path.</param>
        /// <param name="minDistanceFromOrigin">Keeps the spot at least this far from the player.</param>
        /// <param name="jitter">Random nudge in units, so repeated picks differ a little.</param>
        public static bool TryFindSpot(
            Vector2 origin, float searchRange, float coverRadius, float lookAhead,
            ZoneKind mine, int minEnemies,
            out Vector2 spot, out int enemiesCovered,
            float pullTowardOrigin = 0f, float minDistanceFromOrigin = 0f, float jitter = 0f)
        {
            spot = origin;
            enemiesCovered = 0;

            CollectEnemies(origin, searchRange + coverRadius, lookAhead);
            int count = predicted.Count;
            if (count == 0 || count < minEnemies) return false;

            float coverSqr = coverRadius * coverRadius;
            float rangeSqr = searchRange * searchRange;

            // 1. Score every enemy's future position as a possible centre.
            scores.Clear();
            float best = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector2 centre = predicted[i];
                float score = -1f; // out of reach

                if ((centre - origin).sqrMagnitude <= rangeSqr)
                {
                    score = 0f;
                    for (int j = 0; j < count; j++)
                    {
                        float d2 = (predicted[j] - centre).sqrMagnitude;
                        if (d2 > coverSqr) continue;

                        // An enemy near the middle of the area counts a little more than one at the edge.
                        float closeness = 1f - Mathf.Sqrt(d2) / Mathf.Max(0.01f, coverRadius);
                        score += (1f + 0.5f * closeness) * WeaponZones.CoverageFactor(predicted[j], mine);
                    }
                }

                scores.Add(score);
                if (score > best) best = score;
            }
            if (best <= 0f) return false;

            // 2. Pick one of the almost-best spots at random.
            goodCandidates.Clear();
            float threshold = best * GoodEnoughShare;
            for (int i = 0; i < count; i++)
            {
                if (scores[i] >= threshold) goodCandidates.Add(i);
            }
            Vector2 chosen = predicted[goodCandidates[Random.Range(0, goodCandidates.Count)]];

            // 3. Slide toward the middle of the enemies it covers, so the whole group is inside.
            Vector2 sum = Vector2.zero;
            int inside = 0;
            for (int j = 0; j < count; j++)
            {
                if ((predicted[j] - chosen).sqrMagnitude <= coverSqr)
                {
                    sum += predicted[j];
                    inside++;
                }
            }
            if (inside > 0) chosen = Vector2.Lerp(chosen, sum / inside, 0.6f);

            // 4. Small random nudge, then slide toward the player if asked to.
            if (jitter > 0f) chosen += Random.insideUnitCircle * jitter;
            if (pullTowardOrigin > 0f) chosen = Vector2.Lerp(chosen, origin, pullTowardOrigin);

            // 5. Keep it inside the allowed distance band and inside the arena.
            Vector2 offset = chosen - origin;
            float dist = offset.magnitude;
            if (dist < minDistanceFromOrigin)
            {
                Vector2 dir = dist > 0.01f ? offset / dist : Random.insideUnitCircle.normalized;
                chosen = origin + dir * minDistanceFromOrigin;
            }
            else if (dist > searchRange)
            {
                chosen = origin + offset / dist * searchRange;
            }
            chosen = ArenaBounds.Clamp(chosen, 1f);

            // 6. Final check: how many enemies does this exact spot cover?
            int covered = 0;
            for (int j = 0; j < count; j++)
            {
                if ((predicted[j] - chosen).sqrMagnitude <= coverSqr) covered++;
            }
            if (covered < minEnemies) return false;

            spot = chosen;
            enemiesCovered = covered;
            return true;
        }

        private static void CollectEnemies(Vector2 origin, float radius, float lookAhead)
        {
            predicted.Clear();
            Transform player = PlayerLocator.PlayerTransform;

            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (!col.CompareTag("Enemy")) continue;

                EnemyBase enemy = col.GetComponent<EnemyBase>();
                if (enemy == null) continue;

                predicted.Add(PredictPosition(enemy, player, lookAhead));
            }
        }

        // Every enemy walks straight at the player, so step it that way for lookAhead seconds.
        private static Vector2 PredictPosition(EnemyBase enemy, Transform player, float lookAhead)
        {
            Vector2 pos = enemy.transform.position;
            if (player == null || lookAhead <= 0f) return pos;

            Vector2 toPlayer = (Vector2)player.position - pos;
            float dist = toPlayer.magnitude;
            if (dist < 0.6f) return pos;

            float step = Mathf.Min(enemy.moveSpeed * lookAhead, dist - 0.5f);
            return pos + toPlayer / dist * step;
        }
    }
}

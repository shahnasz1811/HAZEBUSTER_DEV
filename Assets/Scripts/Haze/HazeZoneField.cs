using System.Collections.Generic;
using UnityEngine;
using HazeBuster.Utility;

namespace HazeBuster.Haze
{
    public enum HazePhase
    {
        Quiet,
        Forecast,
        Active,
        Clearing
    }

    /// <summary>Which hazard a zone's event is. A zone hosts one kind per cycle, never both.</summary>
    public enum HazeEventType
    {
        Haze,
        AcidRain
    }

    /// <summary>What one zone's event is doing right now.</summary>
    public struct HazeZoneEvent
    {
        public HazePhase phase;
        public HazeEventType type;
        /// <summary>0 = nothing, 1 = full strength at the middle of the zone.</summary>
        public float intensity;
        /// <summary>Seconds left in the current phase.</summary>
        public float timeLeft;
        public int cycle;
        public bool hasEvent;
    }

    /// <summary>A spot of clean air that shrinks and runs out while the player stands in it.</summary>
    public struct HazeSafePoint
    {
        public Vector2 position;
        public float radius;
        public float strength;
        public float purity;
        public long key;
    }

    /// <summary>
    /// Where and when the weather events happen, and how strong each one is at any point of the world.
    ///
    /// ZONES: the endless world is divided into big zones (Zone Size). Each zone has its own repeating
    /// event cycle, worked out from the world seed and the zone's coordinates, so nothing has to be
    /// stored and a place always behaves the same way for a given seed. Each event is either
    /// TRANSBOUNDARY HAZE or ACID RAIN (a zone never hosts both at once) and goes
    ///     Forecast (a warning, no danger yet) -> Active (the real thing) -> Clearing.
    /// An event is strongest in the middle of its zone and fades smoothly towards the next zone, so
    /// there are no hard edges (next to a zone of the other kind the two fade into each other).
    /// The zone around the world origin always gets a haze at First Event Delay and an acid rain in its
    /// next cycle, so every run meets both.
    ///
    /// HAZE counter-play, folded into one density number per point (0 = clear, 1 = thickest):
    ///   * Safe points: while a haze is active each zone has a few spots of clean air. Standing in
    ///     one uses it up: it shrinks while you stay and is gone after about 10 seconds, so nobody
    ///     can camp one spot. New ones appear in new places every cycle.
    ///   * Wind-blocking terrain: hollows where the haze is thinner, found by reading the smoke.
    ///   * Clear pockets: the Foam Bomb and the Peat Sprinkler wash haze away (see HazeClearer).
    ///
    /// ACID RAIN counter-play lives in ShelterTreeField (trees give cover) and AcidRainExposure.
    ///
    /// HazeOverlay turns this into a picture (FillMap). HazeExposure and AcidRainExposure read
    /// DensityAt / RainAt for the player.
    /// </summary>
    [DefaultExecutionOrder(-50)] // before the exposure scripts, so they always read this frame's numbers
    public class HazeZoneField : MonoBehaviour
    {
        public static HazeZoneField Instance { get; private set; }

        [Header("World")]
        [Tooltip("Off = no weather events at all (the vision darkness stays).")]
        public bool eventsEnabled = true;
        [Tooltip("On = a new random world every run. Off = the same world every run (use Seed).")]
        public bool randomSeed = true;
        public int seed = 12345;
        [Tooltip("Width of one zone in world units. The camera sees about 18 units across, so 48 is about two and a half screens.")]
        public float zoneSize = 48f;

        [Header("Event timing (seconds)")]
        [Tooltip("The zone around the world origin always gets a haze, starting at First Event Delay.")]
        public bool guaranteeFirstEvent = true;
        public float firstEventDelay = 45f;
        [Tooltip("Each zone repeats on a cycle of a random length between these two.")]
        public float cycleMin = 150f;
        public float cycleMax = 210f;
        [Range(0f, 1f)]
        [Tooltip("Chance that a zone has an event in a given cycle.")]
        public float eventChance = 0.75f;

        [Header("Haze")]
        public float forecastSeconds = 14f;
        public float activeMin = 50f;
        public float activeMax = 80f;
        public float clearingSeconds = 22f;
        [Tooltip("Seconds the haze takes to climb from the forecast level to full thickness.")]
        public float rampUpSeconds = 8f;
        [Range(0f, 1f)]
        [Tooltip("How thick the haze already is during the forecast. Stay under the exposure threshold so the forecast is a warning, not a danger.")]
        public float forecastIntensity = 0.3f;

        [Header("Acid rain")]
        [Range(0f, 1f)]
        [Tooltip("Share of events that are acid rain instead of haze.")]
        public float rainShare = 0.4f;
        [Tooltip("The zone around the origin gets an acid rain in its second cycle (about 3 to 6 minutes in).")]
        public bool guaranteeFirstRain = true;
        [Tooltip("Clouds gather and a light drizzle starts. Harmless.")]
        public float rainForecastSeconds = 12f;
        public float rainActiveMin = 45f;
        public float rainActiveMax = 70f;
        public float rainClearingSeconds = 16f;
        [Tooltip("Seconds the rain takes to climb from drizzle to a downpour.")]
        public float rainRampUpSeconds = 6f;
        [Range(0f, 1f)]
        [Tooltip("How hard it already rains during the forecast. Stay under the Acid Soak threshold so the forecast is a warning, not a danger.")]
        public float rainForecastIntensity = 0.3f;

        [Header("Wind-blocking terrain (hollows with thinner haze)")]
        [Range(0f, 1f)]
        public float shelterStrength = 0.6f;
        [Tooltip("Size of the hollows in world units.")]
        public float shelterScale = 16f;
        [Range(0.3f, 0.9f)]
        [Tooltip("Higher = fewer hollows.")]
        public float shelterThreshold = 0.6f;

        [Header("Safe points (haze)")]
        [Tooltip("Spots of clean air per zone while its haze is active. 0 = none.")]
        public int safePointsPerZone = 2;
        [Tooltip("How far from the middle of the zone a safe point can be, as a fraction of Zone Size.")]
        [Range(0.05f, 0.45f)]
        public float safeSpread = 0.28f;
        [Tooltip("Radius of a fresh safe point, in character heights.")]
        public float safeMaxRadius = 5.6f;
        [Tooltip("Radius it has shrunk to just before it runs out, in character heights.")]
        public float safeMinRadius = 1.2f;
        [Range(0f, 1f)]
        public float safeStrength = 0.92f;
        [Tooltip("Fraction of the safe point used up per second while the player stands inside. 0.10 = it lasts about 10 seconds.")]
        public float drainPerSecond = 0.10f;
        [Tooltip("Fraction it recovers per second while nobody is inside. 0 = once used up it stays gone until its event ends.")]
        public float regrowPerSecond = 0f;

        /// <summary>Seconds of play since the run started (does not tick while paused).</summary>
        public float Clock { get; private set; }

        private readonly List<HazeSafePoint> safePoints = new List<HazeSafePoint>(24);
        private readonly Dictionary<long, float> purity = new Dictionary<long, float>();

        // ---------------------------------------------------------------- lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (randomSeed)
            {
                seed = Random.Range(1, 1000000);
            }

            HazeClearer.Clear();
            purity.Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            Clock += Time.deltaTime;
            HazeClearer.Prune();

            Transform player = PlayerLocator.PlayerTransform;
            if (player == null) return;

            Vector2 position = player.position;
            RebuildSafePoints(position);
            UpdatePurity(position, Time.deltaTime);
        }

        // ---------------------------------------------------------------- zone events

        /// <summary>Works out what the event of zone (zx, zy) is doing at the current time.</summary>
        public HazeZoneEvent EvaluateZone(int zx, int zy)
        {
            HazeZoneEvent ev = new HazeZoneEvent();
            ev.phase = HazePhase.Quiet;
            if (!eventsEnabled) return ev;

            bool forced = guaranteeFirstEvent && zx == 0 && zy == 0;
            if (!forced && Clock < firstEventDelay) return ev;

            float cycleLength = Mathf.Max(30f, Mathf.Lerp(cycleMin, cycleMax, H01(zx, zy, seed, 1)));
            float offset = forced ? 0f : H01(zx, zy, seed, 2) * cycleLength;
            float local = Clock + offset;
            int cycle = Mathf.FloorToInt(local / cycleLength);
            float tau = local - (cycle * cycleLength);
            int cycleSalt = seed + (cycle * 7919);

            // Which hazard, and is there one at all this cycle?
            bool has;
            HazeEventType type;
            if (forced && cycle == 0)
            {
                has = true;
                type = HazeEventType.Haze;
            }
            else if (forced && cycle == 1 && guaranteeFirstRain)
            {
                has = true;
                type = HazeEventType.AcidRain;
            }
            else
            {
                has = H01(zx, zy, cycleSalt, 3) < eventChance;
                type = H01(zx, zy, cycleSalt, 6) < rainShare ? HazeEventType.AcidRain : HazeEventType.Haze;
            }
            if (!has) return ev;

            bool rain = type == HazeEventType.AcidRain;
            float forecast = rain ? rainForecastSeconds : forecastSeconds;
            float clearing = rain ? rainClearingSeconds : clearingSeconds;
            float rampUp = rain ? rainRampUpSeconds : rampUpSeconds;
            float forecastLevel = rain ? rainForecastIntensity : forecastIntensity;

            float activeLength = Mathf.Lerp(rain ? rainActiveMin : activeMin, rain ? rainActiveMax : activeMax, H01(zx, zy, cycleSalt, 4));
            // Keep the whole event inside its cycle, so it never gets cut off.
            activeLength = Mathf.Min(activeLength, Mathf.Max(rampUp, cycleLength - forecast - clearing - 1f));
            float total = forecast + activeLength + clearing;

            float start = (forced && cycle == 0)
                ? firstEventDelay
                : H01(zx, zy, cycleSalt, 5) * Mathf.Max(0f, cycleLength - total);

            float rel = tau - start;
            if (rel < 0f || rel >= total) return ev;

            ev.hasEvent = true;
            ev.type = type;
            ev.cycle = cycle;

            if (rel < forecast)
            {
                ev.phase = HazePhase.Forecast;
                ev.intensity = forecastLevel * Smooth01(rel / Mathf.Max(0.01f, forecast));
                ev.timeLeft = forecast - rel;
            }
            else if (rel < forecast + activeLength)
            {
                float r = rel - forecast;
                ev.phase = HazePhase.Active;
                ev.intensity = Mathf.Lerp(forecastLevel, 1f, Smooth01(r / Mathf.Max(0.01f, rampUp)));
                ev.timeLeft = activeLength - r;
            }
            else
            {
                float r = rel - forecast - activeLength;
                ev.phase = HazePhase.Clearing;
                ev.intensity = 1f - Smooth01(r / Mathf.Max(0.01f, clearing));
                ev.timeLeft = clearing - r;
            }

            // The other zones fade in over 12 seconds when the delay ends, so nothing pops in.
            // (The guaranteed zone starts its own forecast at the delay, so it needs no fade.)
            if (!forced)
            {
                ev.intensity *= Smooth01((Clock - firstEventDelay) / 12f);
            }
            return ev;
        }

        /// <summary>The event of the zone that contains this point.</summary>
        public HazeZoneEvent GetEventAt(Vector2 point)
        {
            int zx = Mathf.RoundToInt(point.x / zoneSize);
            int zy = Mathf.RoundToInt(point.y / zoneSize);
            return EvaluateZone(zx, zy);
        }

        // ---------------------------------------------------------------- density and rain

        /// <summary>
        /// How thick the haze is at this point, after safe points, hollows and clear pockets:
        /// 0 = clear air, 1 = the thickest haze. This is what the exposure meter reads.
        /// </summary>
        public float DensityAt(Vector2 point)
        {
            float raw = RawIntensity(point, HazeEventType.Haze);
            if (raw <= 0.0005f) return 0f;

            float density = raw * (1f - Shelter(point));
            return density * (1f - CombinedClear(point));
        }

        /// <summary>
        /// How hard it rains at this point, 0 = dry, 1 = a downpour. This is the rain in the sky: trees
        /// do not change it (AcidRainExposure takes the tree cover off separately).
        /// </summary>
        public float RainAt(Vector2 point)
        {
            return RawIntensity(point, HazeEventType.AcidRain);
        }

        private float RawIntensity(Vector2 point, HazeEventType type)
        {
            float gx = point.x / zoneSize;
            float gy = point.y / zoneSize;
            int ix = Mathf.FloorToInt(gx);
            int iy = Mathf.FloorToInt(gy);
            float fx = Smooth01(gx - ix);
            float fy = Smooth01(gy - iy);

            float n00 = TypedIntensity(ix, iy, type);
            float n10 = TypedIntensity(ix + 1, iy, type);
            float n01 = TypedIntensity(ix, iy + 1, type);
            float n11 = TypedIntensity(ix + 1, iy + 1, type);
            return Mathf.Lerp(Mathf.Lerp(n00, n10, fx), Mathf.Lerp(n01, n11, fx), fy);
        }

        private float TypedIntensity(int zx, int zy, HazeEventType type)
        {
            HazeZoneEvent ev = EvaluateZone(zx, zy);
            return ev.type == type ? ev.intensity : 0f;
        }

        private float CombinedClear(Vector2 point)
        {
            float clear = 0f;
            for (int i = 0; i < safePoints.Count; i++)
            {
                HazeSafePoint sp = safePoints[i];
                float distance = Vector2.Distance(point, sp.position);
                float falloff = 1f - SmoothEdge(0.45f * sp.radius, sp.radius, distance);
                clear = Mathf.Max(clear, falloff * sp.strength);
            }

            if (HazeClearer.HasPockets)
            {
                float pockets = HazeClearer.ClearAmount(point);
                clear = 1f - ((1f - clear) * (1f - pockets));
            }
            return clear;
        }

        // Wind-blocking terrain: hollows where the haze cannot settle as thickly.
        private float Shelter(Vector2 point)
        {
            if (shelterStrength <= 0.001f) return 0f;

            float s = Mathf.Max(1f, shelterScale);
            float n = (ValueNoise(point.x / s, point.y / s, 201) * 0.7f)
                    + (ValueNoise(point.x / (s * 0.4f), point.y / (s * 0.4f), 202) * 0.3f);
            return shelterStrength * SmoothEdge(shelterThreshold, shelterThreshold + 0.15f, n);
        }

        // ---------------------------------------------------------------- safe points

        private void RebuildSafePoints(Vector2 center)
        {
            safePoints.Clear();
            if (!eventsEnabled || safePointsPerZone <= 0) return;

            const float range = 34f;
            int x0 = Mathf.RoundToInt((center.x - range) / zoneSize);
            int x1 = Mathf.RoundToInt((center.x + range) / zoneSize);
            int y0 = Mathf.RoundToInt((center.y - range) / zoneSize);
            int y1 = Mathf.RoundToInt((center.y + range) / zoneSize);
            float scale = WorldScale.CharacterHeight;

            for (int zx = x0; zx <= x1; zx++)
            {
                for (int zy = y0; zy <= y1; zy++)
                {
                    HazeZoneEvent ev = EvaluateZone(zx, zy);
                    if (!ev.hasEvent || ev.type != HazeEventType.Haze || ev.intensity < 0.15f) continue;

                    float appear = SmoothEdge(0.2f, 0.55f, ev.intensity);
                    int salt = seed + (ev.cycle * 7919);

                    for (int i = 0; i < safePointsPerZone; i++)
                    {
                        float ox = (H01(zx, zy, salt, 100 + (i * 2)) - 0.5f) * 2f * safeSpread * zoneSize;
                        float oy = (H01(zx, zy, salt, 101 + (i * 2)) - 0.5f) * 2f * safeSpread * zoneSize;

                        HazeSafePoint sp = new HazeSafePoint();
                        sp.position = new Vector2((zx * zoneSize) + ox, (zy * zoneSize) + oy);
                        sp.key = MakeKey(zx, zy, ev.cycle, i);

                        // "purity" now means how much is used up: 0 = fresh, 1 = gone.
                        float used;
                        purity.TryGetValue(sp.key, out used);
                        float left = 1f - used;
                        sp.purity = used;
                        sp.radius = Mathf.Lerp(safeMinRadius, safeMaxRadius, left) * scale;
                        sp.strength = safeStrength * appear * SmoothEdge(0f, 0.15f, left);
                        safePoints.Add(sp);
                    }
                }
            }
        }

        private void UpdatePurity(Vector2 playerPosition, float dt)
        {
            for (int i = 0; i < safePoints.Count; i++)
            {
                HazeSafePoint sp = safePoints[i];
                bool inside = sp.strength > 0.02f && Vector2.Distance(playerPosition, sp.position) < sp.radius * 0.85f;

                float used = sp.purity + ((inside ? drainPerSecond : -regrowPerSecond) * dt);
                used = Mathf.Clamp01(used);

                if (used > 0.0001f)
                {
                    purity[sp.key] = used;
                }
                else
                {
                    purity.Remove(sp.key);
                }
            }
        }

        /// <summary>The closest active safe point, for the HUD arrow.</summary>
        public bool TryGetNearestSafePoint(Vector2 from, out HazeSafePoint nearest)
        {
            nearest = new HazeSafePoint();
            float best = float.MaxValue;
            bool found = false;

            for (int i = 0; i < safePoints.Count; i++)
            {
                HazeSafePoint sp = safePoints[i];
                if (sp.strength < 0.3f) continue;

                float d = (sp.position - from).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    nearest = sp;
                    found = true;
                }
            }
            return found;
        }

        // ---------------------------------------------------------------- density map for the shader

        /// <summary>
        /// Fills the density map the haze shader reads. Texels are (origin + (x + 0.5, y + 0.5) * texel)
        /// in world units.
        ///   R = haze density      G = clean-air glow around safe points
        ///   B = acid rain         A = tree cover (shade under canopies, and no rain there)
        /// </summary>
        public void FillMap(Color32[] pixels, int resolution, Vector2 origin, float texel)
        {
            float inverseZone = 1f / zoneSize;
            bool anyClear = HazeClearer.HasPockets;
            bool anySafe = safePoints.Count > 0;
            ShelterTreeField trees = ShelterTreeField.Instance;

            int lastIx = int.MinValue;
            int lastIy = int.MinValue;
            float h00 = 0f, h10 = 0f, h01 = 0f, h11 = 0f;
            float r00 = 0f, r10 = 0f, r01 = 0f, r11 = 0f;

            for (int y = 0; y < resolution; y++)
            {
                float wy = origin.y + ((y + 0.5f) * texel);
                for (int x = 0; x < resolution; x++)
                {
                    float wx = origin.x + ((x + 0.5f) * texel);
                    Vector2 point = new Vector2(wx, wy);

                    float gx = wx * inverseZone;
                    float gy = wy * inverseZone;
                    int ix = Mathf.FloorToInt(gx);
                    int iy = Mathf.FloorToInt(gy);

                    // The four zone corners only change when the point enters another cell.
                    if (ix != lastIx || iy != lastIy)
                    {
                        lastIx = ix;
                        lastIy = iy;
                        SplitCorner(EvaluateZone(ix, iy), out h00, out r00);
                        SplitCorner(EvaluateZone(ix + 1, iy), out h10, out r10);
                        SplitCorner(EvaluateZone(ix, iy + 1), out h01, out r01);
                        SplitCorner(EvaluateZone(ix + 1, iy + 1), out h11, out r11);
                    }

                    float fx = Smooth01(gx - ix);
                    float fy = Smooth01(gy - iy);
                    float intensity = Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fy);
                    float rain = Mathf.Lerp(Mathf.Lerp(r00, r10, fx), Mathf.Lerp(r01, r11, fx), fy);

                    float density = 0f;
                    if (intensity > 0.001f)
                    {
                        density = intensity * (1f - Shelter(point));

                        float clear = 0f;
                        if (anySafe)
                        {
                            for (int i = 0; i < safePoints.Count; i++)
                            {
                                HazeSafePoint sp = safePoints[i];
                                float d = Vector2.Distance(point, sp.position);
                                float falloff = 1f - SmoothEdge(0.45f * sp.radius, sp.radius, d);
                                clear = Mathf.Max(clear, falloff * sp.strength);
                            }
                        }
                        if (anyClear)
                        {
                            float pockets = HazeClearer.ClearAmount(point);
                            clear = 1f - ((1f - clear) * (1f - pockets));
                        }
                        density *= 1f - clear;
                    }

                    float glow = 0f;
                    if (anySafe)
                    {
                        for (int i = 0; i < safePoints.Count; i++)
                        {
                            HazeSafePoint sp = safePoints[i];
                            if (sp.strength < 0.05f) continue;

                            float d = Vector2.Distance(point, sp.position);
                            if (d > sp.radius * 1.05f) continue;

                            // A soft disc with a brighter ring at its edge.
                            float disc = (1f - SmoothEdge(0f, sp.radius, d)) * 0.35f;
                            float ring = SmoothEdge(0.78f * sp.radius, 0.92f * sp.radius, d)
                                       * (1f - SmoothEdge(0.92f * sp.radius, sp.radius, d));
                            float g = ((ring * 0.8f) + disc) * (sp.strength / Mathf.Max(0.01f, safeStrength));
                            glow = Mathf.Max(glow, g);
                        }
                    }

                    float cover = trees != null ? trees.CoverageAt(point) : 0f;

                    pixels[(y * resolution) + x] = new Color32(
                        (byte)((Mathf.Clamp01(density) * 255f) + 0.5f),
                        (byte)((Mathf.Clamp01(glow) * 255f) + 0.5f),
                        (byte)((Mathf.Clamp01(rain) * 255f) + 0.5f),
                        (byte)((Mathf.Clamp01(cover) * 255f) + 0.5f));
                }
            }
        }

        private static void SplitCorner(HazeZoneEvent ev, out float haze, out float rain)
        {
            haze = ev.type == HazeEventType.Haze ? ev.intensity : 0f;
            rain = ev.type == HazeEventType.AcidRain ? ev.intensity : 0f;
        }

        // ---------------------------------------------------------------- maths helpers

        private static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - (2f * t));
        }

        private static float SmoothEdge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - (2f * t));
        }

        private static uint Hash(int a, int b, int c, int salt)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)a) * 16777619u;
                h = (h ^ (uint)b) * 16777619u;
                h = (h ^ (uint)c) * 16777619u;
                h = (h ^ (uint)salt) * 16777619u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return h;
            }
        }

        // A repeatable pseudo-random number between 0 and 1.
        private static float H01(int a, int b, int c, int salt)
        {
            return (Hash(a, b, c, salt) & 0xFFFFFF) / 16777216f;
        }

        private float ValueNoise(float x, float y, int salt)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = Smooth01(x - x0);
            float fy = Smooth01(y - y0);

            float a = H01(x0, y0, seed, salt);
            float b = H01(x0 + 1, y0, seed, salt);
            float c = H01(x0, y0 + 1, seed, salt);
            float d = H01(x0 + 1, y0 + 1, seed, salt);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static long MakeKey(int zx, int zy, int cycle, int index)
        {
            unchecked
            {
                return ((long)zx * 73856093L) ^ ((long)zy * 19349663L) ^ ((long)cycle * 83492791L) ^ ((long)index * 2654435761L);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 1f, 1f, 0.6f);
            for (int i = 0; i < safePoints.Count; i++)
            {
                Gizmos.DrawWireSphere(safePoints[i].position, safePoints[i].radius);
            }
        }
    }
}

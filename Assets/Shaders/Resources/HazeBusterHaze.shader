// Procedural weather overlay for HAZEBUSTER (Built-in Render Pipeline).
//
// Drawn on a flat quad lying on the ground (HazeOverlay.cs moves it to cover the camera view), BELOW
// the characters in sorting order. It makes four things:
//   1. Drifting smoke: layered, domain-warped noise, placed by WORLD position so it never slides.
//      How thick it is comes from the density map (_HazeMap, red channel), which HazeZoneField
//      fills from the zone events, wind-blocking terrain, safe points and foam / sprinkler pockets.
//   2. The vision circle: the halo lamp around the player. Inside it the haze is thinner, outside
//      it the world is dark (_HazeParams.x).
//   3. Clean air glow: a soft cyan glow over safe points (_HazeMap, green channel).
//   4. Acid rain (_HazeMap, blue channel): a green-grey tint over the sky, falling streaks and
//      splash rings on the ground. Under a tree canopy (_HazeMap, alpha channel) there is no rain
//      and the ground is shaded, so cover can be seen.
//
// Shared globals (set by HazeOverlay, also read by the "Sprite Billboard Haze" shader):
//   _HazeMap      density map: R = haze density, G = clean-air glow, B = acid rain, A = tree cover
//   _HazeMapRect  xy = world position of the map's corner, zw = 1 / map size in world units
//   _HazeVision   xy = player position, z = vision radius, w = softness of the circle edge (0-1)
//   _HazeParams   x = darkness outside the vision circle, y = max haze opacity, z = how much the
//                 vision circle thins the haze
Shader "HazeBuster/Haze Overlay"
{
    Properties
    {
        _HazeColor ("Thick haze colour", Color) = (0.55, 0.47, 0.27, 1)
        _HazeColorThin ("Thin haze colour", Color) = (0.30, 0.25, 0.15, 1)
        _DarkColor ("Darkness colour", Color) = (0.03, 0.025, 0.02, 1)
        _CleanColor ("Clean air glow colour", Color) = (0.35, 0.9, 1, 1)
        _NoiseScale ("Smoke size (world units)", Float) = 7
        _NoiseStrength ("Smoke wisps strength", Range(0, 1)) = 0.55
        _Wind ("Wind drift (world units per second)", Vector) = (0.4, 0.15, 0, 0)
        _Stylize ("Stylize (soft banding)", Range(0, 1)) = 0.45
        _Bands ("Bands", Range(2, 8)) = 5

        _RainColor ("Acid rain streak colour", Color) = (0.70, 0.95, 0.35, 1)
        _RainTint ("Acid rain sky tint", Color) = (0.12, 0.18, 0.07, 1)
        _RainTintStrength ("Acid rain sky tint strength", Range(0, 1)) = 0.35
        _RainSpeed ("Rain fall speed", Float) = 14
        _RainDensity ("Rain streak density", Range(0, 1)) = 0.55
        _RainSlant ("Rain slant", Float) = 0.25
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha // premultiplied alpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _HazeMap;
            float4 _HazeMapRect;
            float4 _HazeVision;
            float4 _HazeParams;
            float4 _HazeView; // x = sine, y = cosine of the view's turn around the vertical axis

            fixed4 _HazeColor;
            fixed4 _HazeColorThin;
            fixed4 _DarkColor;
            fixed4 _CleanColor;
            float _NoiseScale;
            float _NoiseStrength;
            float4 _Wind;
            float _Stylize;
            float _Bands;

            fixed4 _RainColor;
            fixed4 _RainTint;
            float _RainTintStrength;
            float _RainSpeed;
            float _RainDensity;
            float _RainSlant;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * vnoise(p);
                    p = p * 2.03 + float2(17.1, 9.7);
                    a *= 0.5;
                }
                return v;
            }

            // One layer of falling rain streaks. Each thin column of the ground has its own speed and
            // offset, and some columns stay empty. Columns are slanted a little so it reads as wind.
            float rainLayer(float2 w, float t, float columns, float speed, float seed)
            {
                float u = (w.x + (w.y * _RainSlant)) * columns;
                float col = floor(u);
                float r = hash21(float2(col, seed));

                float present = step(1.0 - _RainDensity, r);

                float width = 1.0 - abs(frac(u) - 0.5) * 2.0;
                width = smoothstep(0.55, 0.95, width);

                float fall = (w.y * 0.8) + (t * speed * (0.8 + r)) + (r * 23.0);
                float seg = frac(fall);
                float len = 0.16 + (0.14 * r);
                float tail = saturate(1.0 - (seg / len));

                return present * width * tail * tail;
            }

            // Expanding rings where drops hit the ground.
            float splashRings(float2 w, float t)
            {
                float2 g = w * 1.6;
                float2 id = floor(g);
                float2 f = frac(g) - 0.5;
                float h = hash21(id + 3.7);
                float phase = frac((t * 0.8) + (h * 3.0));
                float r = length(f);
                float ring = smoothstep(0.05, 0.0, abs(r - (phase * 0.45))) * (1.0 - phase);
                return ring * step(0.55, h);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 w = i.world;

                // Density map: R = haze, G = clean air glow, B = acid rain, A = tree cover.
                float2 uv = (w - _HazeMapRect.xy) * _HazeMapRect.zw;
                fixed4 m = tex2D(_HazeMap, uv);
                float density = m.r;

                // Drifting smoke, warped twice so it curls instead of looking like clouds on rails.
                float t = _Time.y;
                float scale = max(0.1, _NoiseScale);
                float2 p = (w - (_Wind.xy * t)) / scale;
                float2 q = float2(fbm(p), fbm(p + float2(5.2, 1.3)));
                float n = fbm(p + (1.7 * q) + (t * 0.02));

                // Thickness comes from the map; the noise only breaks it into wisps.
                float wisp = lerp(1.0, 0.45 + (n * 1.1), _NoiseStrength);
                float a = saturate(density * wisp);

                // Stylized, softly banded look.
                float bands = max(2.0, _Bands);
                float x = a * bands;
                float banded = (floor(x) + smoothstep(0.30, 0.70, frac(x))) / bands;
                a = lerp(a, banded, _Stylize);

                // The halo lamp: thin haze and no darkness near the player.
                float radius = max(0.01, _HazeVision.z);
                float dist = distance(w, _HazeVision.xy);
                float inside = 1.0 - smoothstep(radius * (1.0 - saturate(_HazeVision.w)), radius, dist);

                float aH = a * _HazeParams.y * (1.0 - (inside * _HazeParams.z));
                float aD = (1.0 - inside) * _HazeParams.x;
                float aTot = 1.0 - ((1.0 - aH) * (1.0 - aD));

                float3 hazeCol = lerp(_HazeColorThin.rgb, _HazeColor.rgb, saturate(density)) * (0.8 + (0.4 * n));
                float3 rgb = (hazeCol * aH * (1.0 - aD)) + (_DarkColor.rgb * aD);

                // Clean air glow adds light without adding opacity.
                rgb += _CleanColor.rgb * (m.g * (0.55 + (0.45 * n)));

                // ---- Acid rain ------------------------------------------------------------------
                float rain = saturate(m.b);
                float cover = m.a;
                float dry = 1.0 - cover;

                // A green-grey tint over the whole sky while it rains.
                float aR = saturate(_RainTintStrength * rain);
                rgb = (_RainTint.rgb * aR) + (rgb * (1.0 - aR));
                aTot = aR + (aTot * (1.0 - aR));

                // Shade under tree canopies: always there, so cover can be seen before it rains.
                float aS = cover * 0.22;
                rgb = rgb * (1.0 - aS);
                aTot = aS + (aTot * (1.0 - aS));

                // Falling streaks (two depths) and splash rings. None of it falls under a tree.
                // The streaks fall towards the bottom of the SCREEN, so they are laid out in the
                // camera's own ground axes (the world turned back by the view's yaw).
                float2 wl = float2((_HazeView.y * w.x) + (_HazeView.x * w.y),
                                   (-_HazeView.x * w.x) + (_HazeView.y * w.y));
                float streaks = rainLayer(wl, t, 5.0, _RainSpeed * 0.1, 7.0)
                              + (0.6 * rainLayer(wl, t, 8.0, _RainSpeed * 0.14, 19.0));
                float splashes = splashRings(w, t);
                float rainFx = ((streaks * 0.55) + (splashes * 0.9)) * rain * dry;

                // Rain only adds light, like the clean air glow.
                rgb += _RainColor.rgb * rainFx;

                return fixed4(rgb, aTot);
            }
            ENDCG
        }
    }
}

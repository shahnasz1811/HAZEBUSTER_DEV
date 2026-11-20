// Procedural haze overlay for HAZEBUSTER (Built-in Render Pipeline).
//
// Drawn on a flat quad lying on the ground (HazeOverlay.cs moves it to cover the camera view), BELOW
// the characters in sorting order. It makes three things:
//   1. Drifting smoke: layered, domain-warped noise, placed by WORLD position so it never slides.
//      How thick it is comes from the density map (_HazeMap, red channel), which HazeZoneField
//      fills from the zone events, wind-blocking terrain, safe points and foam / sprinkler pockets.
//   2. The vision circle: the halo lamp around the player. Inside it the haze is thinner, outside
//      it the world is dark (_HazeParams.x).
//   3. Clean air glow: a soft cyan glow over safe points (_HazeMap, green channel).
//
// Shared globals (set by HazeOverlay, also read by the "Sprite Billboard Haze" shader):
//   _HazeMap      density map: R = haze density, G = clean-air glow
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

            fixed4 _HazeColor;
            fixed4 _HazeColorThin;
            fixed4 _DarkColor;
            fixed4 _CleanColor;
            float _NoiseScale;
            float _NoiseStrength;
            float4 _Wind;
            float _Stylize;
            float _Bands;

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

            fixed4 frag(v2f i) : SV_Target
            {
                float2 w = i.world;

                // Density map: R = haze, G = clean air glow.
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

                return fixed4(rgb, aTot);
            }
            ENDCG
        }
    }
}

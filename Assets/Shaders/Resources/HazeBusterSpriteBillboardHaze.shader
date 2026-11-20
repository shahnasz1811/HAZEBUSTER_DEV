// Enemy sprite shader: the upright "Sprite Billboard" look, plus a haze fade.
//
// Enemies are drawn AFTER the haze overlay, so the overlay cannot hide them. This shader does it
// instead: in thick haze or far outside the vision circle an enemy loses brightness and opacity
// and picks up a faint ember glow, so it is barely seen but still visible. It reads the same
// shared globals as the haze overlay (_HazeMap, _HazeMapRect, _HazeVision, _HazeParams).
//
// With no haze system running the globals are neutral and this looks exactly like the normal
// Sprite Billboard shader.
//
// A copy of HazeBusterSpriteBillboard.shader with the fade added, kept separate so a mistake here
// can only ever affect enemies. See that file for the notes on how the billboard works.
Shader "HazeBuster/Sprite Billboard Haze"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0

        _MinVisibility ("Brightness left in thick haze", Range(0, 1)) = 0.3
        _MinAlpha ("Opacity left in thick haze", Range(0, 1)) = 0.55
        _GlowColor ("Ember glow colour", Color) = (1, 0.45, 0.12, 1)
        _GlowStrength ("Ember glow strength", Range(0, 2)) = 0.6
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
            "DisableBatching" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex HazeBillboardVert
            #pragma fragment HazeBillboardFrag
            #pragma target 3.0
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            sampler2D _HazeMap;
            float4 _HazeMapRect;
            float4 _HazeVision;
            float4 _HazeParams;

            float _MinVisibility;
            float _MinAlpha;
            fixed4 _GlowColor;
            float _GlowStrength;

            struct v2fHaze
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 pivot : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2fHaze HazeBillboardVert(appdata_t IN)
            {
                v2fHaze OUT;

                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_OUTPUT(v2fHaze, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float4 local = UnityFlipSprite(IN.vertex, _Flip);

                float3 pivot = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
                float scaleX = length(float3(unity_ObjectToWorld._m00, unity_ObjectToWorld._m10, unity_ObjectToWorld._m20));
                float scaleY = length(float3(unity_ObjectToWorld._m01, unity_ObjectToWorld._m11, unity_ObjectToWorld._m21));

                float3 camRight = UNITY_MATRIX_V[0].xyz;
                float3 camUp = UNITY_MATRIX_V[1].xyz;

                float3 worldPos = pivot + (camRight * (local.x * scaleX)) + (camUp * (local.y * scaleY));

                OUT.vertex = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color * _Color * _RendererColor;
                OUT.pivot = pivot.xy;

                #ifdef PIXELSNAP_ON
                OUT.vertex = UnityPixelSnap(OUT.vertex);
                #endif

                return OUT;
            }

            fixed4 HazeBillboardFrag(v2fHaze IN) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(IN.texcoord) * IN.color;

                // How foggy is it where this enemy stands? Same maths as the haze overlay.
                float2 uv = (IN.pivot - _HazeMapRect.xy) * _HazeMapRect.zw;
                float density = tex2D(_HazeMap, uv).r;

                float radius = max(0.01, _HazeVision.z);
                float dist = distance(IN.pivot, _HazeVision.xy);
                float inside = 1.0 - smoothstep(radius * (1.0 - saturate(_HazeVision.w)), radius, dist);

                float aH = saturate(density * _HazeParams.y * (1.0 - (inside * _HazeParams.z)));
                float aD = (1.0 - inside) * _HazeParams.x;
                float fog = 1.0 - ((1.0 - aH) * (1.0 - aD));

                float vis = lerp(1.0, _MinVisibility, fog);
                float3 rgb = (c.rgb * vis) + (_GlowColor.rgb * (_GlowStrength * fog));
                float a = c.a * lerp(1.0, _MinAlpha, fog);

                return fixed4(rgb * a, a);
            }
            ENDCG
        }
    }
}

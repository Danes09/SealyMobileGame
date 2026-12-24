// Cartoon level water. Shows what is behind it (the picture made by the Cainos PixelWaterRendererFeature)
// with a gentle wobble, tinted deeper further down, with light rays near the top and a crisp surface line.
// Unlit, so it matches the game's sprites, and cheap enough for phones.
Shader "Sealy/Level Water"
{
    Properties
    {
        _Water ("Water colour (alpha = strength)", Color) = (0.2, 0.7, 1, 0.4)
        _Top ("Surface colour", Color) = (0.85, 0.97, 1, 0.8)
        _Wobble ("Wobble", Float) = 0.006
        _DeepAt ("Fully deep at", Float) = 6
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BehindWaterTex);
            SAMPLER(sampler_BehindWaterTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Water;
                float4 _Top;
                float _Wobble;
                float _DeepAt;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float depth : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                // Small waves that never stop; only the top edge of the mesh moves.
                float top = 1.0 - saturate(v.uv2.y);
                w.y += top * (sin(w.x * 2.1 + _Time.y * 1.7) * 0.025 + sin(w.x * 4.3 - _Time.y * 2.3) * 0.012);
                o.world = w;
                o.depth = v.uv.y;                       // units below the surface
                o.positionCS = TransformWorldToHClip(w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float2 bend;
                bend.x = sin(i.world.y * 3.3 + t * 1.6) * 0.6 + sin(i.world.y * 6.1 - t * 1.2 + i.world.x * 1.4) * 0.4;
                bend.y = sin(i.world.x * 2.7 + t * 1.1) * 0.35;
                half3 col = SAMPLE_TEXTURE2D(_BehindWaterTex, sampler_BehindWaterTex, uv + bend * _Wobble * saturate(i.depth * 2.0)).rgb;

                float deep = saturate(i.depth / _DeepAt);
                col = lerp(col, _Water.rgb * lerp(1.0, 0.72, deep), saturate(_Water.a * lerp(0.75, 1.55, deep)));

                // Light rays slanting down from the surface.
                float ray = sin(i.world.x * 1.7 + i.world.y * 0.7 + t * 0.45) * sin(i.world.x * 0.9 + i.world.y * 0.35 - t * 0.3 + 1.3);
                col += _Top.rgb * smoothstep(0.15, 0.75, ray) * (1.0 - saturate(i.depth / 3.6)) * 0.13;

                // Surface: a bright line and a softer band under it.
                float line1 = 1.0 - smoothstep(0.045, 0.06, i.depth);
                float band = 1.0 - smoothstep(0.13, 0.15, i.depth);
                col = lerp(col, _Top.rgb, band * _Top.a * 0.38);
                col = lerp(col, half3(1, 1, 1), line1 * 0.85);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}

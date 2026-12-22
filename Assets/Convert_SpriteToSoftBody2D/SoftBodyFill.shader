Shader "Custom/SoftBodyFill"
{
    // URP-compatible unlit fill shader for SpriteSoftBody2D.
    // Rotates the fill texture UV around its centre by _Rotation (radians) each frame
    // so the texture follows the body's physics rotation without rotating the SpriteShape
    // child transform — keeping spline triangulation stable.
    Properties
    {
        _MainTex  ("Texture",        2D)    = "white" {}
        _Color    ("Tint",           Color) = (1,1,1,1)
        _Rotation ("UV Rotation (rad)", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType"      = "Transparent"
            "Queue"           = "Transparent"
            "RenderPipeline"  = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull   Off
        ZWrite Off
        ZTest  LEqual

        Pass
        {
            Name "SoftBodyFill"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color;
                float  _Rotation;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                half4  color       : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color       = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Rotate UV around the texture centre (0.5, 0.5).
                // Negate _Rotation so a positive physics angle produces a matching
                // clockwise texture rotation (Unity's Rigidbody2D.rotation is CCW-positive).
                float2 uv = IN.uv - 0.5;
                float  s  = sin(-_Rotation);
                float  c  = cos(-_Rotation);
                uv = float2(uv.x * c - uv.y * s,
                            uv.x * s + uv.y * c);
                uv += 0.5;

                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                col *= _Color * IN.color;
                return col;
            }
            ENDHLSL
        }
    }

    FallBack "Sprites/Default"
}

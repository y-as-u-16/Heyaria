// 家具の足元のやわらかい影。床の光は焼き込みなので、動く家具の影はこの板で描く。
Shader "Heyaria/Contact Shadow"
{
    Properties
    {
        _Color ("Color", Color) = (0.12, 0.08, 0.05, 0.6)
        _Softness ("Softness", Float) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Softness;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 fromCenter : TEXCOORD0;
                nointerpolation float2 halfSize : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // 立方体のメッシュを大きさ 1 の板として使い、拡大率から影の大きさを知る
                float2 size = float2(length(unity_ObjectToWorld._m00_m10_m20), length(unity_ObjectToWorld._m02_m12_m22));
                output.position = TransformObjectToHClip(input.position.xyz);
                output.fromCenter = input.position.xz * size;
                output.halfSize = size * 0.5;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 beyond = max(abs(input.fromCenter) - (input.halfSize - _Softness), 0);
                half fade = saturate(1 - length(beyond) / _Softness);
                return half4(_Color.rgb, _Color.a * fade * fade * (3 - 2 * fade));
            }
            ENDHLSL
        }
    }
}

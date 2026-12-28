// 焼き込んだ床と壁に、動く家具の影を重ねる。床と壁は家具の光を受けないので、同じ形をもう一度描いて影の所だけ暗くする。
Shader "Heyaria/Room Shadow"
{
    Properties
    {
        _Color ("Color", Color) = (0.62, 0.56, 0.52, 1)
    }
    SubShader
    {
        // モバイルの設定では半透明の面に影が届かないので、不透明の最後に描く
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest+40" }
        Pass
        {
            Blend DstColor Zero
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half facing : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                // 光に背を向けた壁には、影を落とさない
                output.facing = saturate(dot(TransformObjectToWorldNormal(input.normal), _MainLightPosition.xyz) * 3);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half shadow = (1 - MainLightRealtimeShadow(TransformWorldToShadowCoord(input.world))) * input.facing;
                return half4(lerp(half3(1, 1, 1), _Color.rgb, shadow), 1);
            }
            ENDHLSL
        }
    }
}

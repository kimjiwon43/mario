// 캐릭터 외곽선: 뒷면만 그리는 부풀린 껍데기. 화면 픽셀 기준으로 굵기가 일정하다.
// 캐릭터(주인공, 적)의 렌더러에 두 번째 머티리얼로 붙이면 초록 배경에서도 윤곽이 또렷하게 읽힌다.
Shader "Mario/CharacterOutline"
{
    Properties
    {
        _Color ("Outline Color", Color) = (0.13, 0.07, 0.05, 1)
        _Width ("Width (px at 900p)", Range(0, 8)) = 2.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Width;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float4 positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 normalVS = mul((float3x3)UNITY_MATRIX_V, normalWS);
                float2 direction = normalize(normalVS.xy + 1e-5);
                float pixels = _Width * (_ScreenParams.y / 900.0);
                float2 offsetNDC = direction * pixels * 2.0 / _ScreenParams.xy;
                positionCS.xy += offsetNDC * positionCS.w;
                output.positionCS = positionCS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
}

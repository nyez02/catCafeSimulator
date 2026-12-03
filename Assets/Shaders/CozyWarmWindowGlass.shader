Shader "CatCafe/CozyWarmWindowGlass"
{
    Properties
    {
        _BaseColor ("Warm Tint Color", Color) = (1.0, 0.90, 0.72, 0.34)
        _RimColor ("Sunlit Fresnel Color", Color) = (1.0, 0.86, 0.56, 0.72)
        _RimPower ("Fresnel Power", Range(0.5, 6.0)) = 2.2
        _GlossStrength ("Soft Specular", Range(0.0, 1.5)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 viewDirWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RimColor;
                half  _RimPower;
                half  _GlossStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);
                half ndotv = saturate(dot(N, V));
                half fresnel = pow(1.0h - ndotv, _RimPower);

                // Soft warm sun glint along diagonal window plane
                half3 sunDir = normalize(half3(0.45h, 0.72h, -0.52h));
                half3 H = normalize(sunDir + V);
                half spec = pow(saturate(dot(N, H)), 24.0h) * _GlossStrength;

                half3 col = lerp(_BaseColor.rgb, _RimColor.rgb, fresnel) + _RimColor.rgb * spec;
                half alpha = saturate(_BaseColor.a + fresnel * _RimColor.a * 0.55h + spec * 0.35h);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}

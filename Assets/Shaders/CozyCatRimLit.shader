Shader "CatCafe/CozyCatRimLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.98, 0.80, 0.56, 1.0)
        _BaseMap ("Albedo", 2D) = "white" {}
        _RimColor ("Warm Rim Color", Color) = (1.0, 0.90, 0.65, 1.0)
        _RimPower ("Rim Power", Range(0.8, 6.0)) = 2.6
        _RimStrength ("Rim Strength", Range(0.0, 1.5)) = 0.65
        _AmbientTint ("Warm Ambient", Color) = (0.42, 0.33, 0.27, 1.0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 viewDirWS   : TEXCOORD1;
                float2 uv          : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4  _BaseColor;
                float4 _BaseMap_ST;
                half4  _RimColor;
                half   _RimPower;
                half   _RimStrength;
                half4  _AmbientTint;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);

                Light mainLight = GetMainLight();
                half ndotl = saturate(dot(N, normalize(mainLight.direction)) * 0.5h + 0.5h); // Soft half-Lambert cozy wrap
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                half3 lit = albedo * (mainLight.color * ndotl + _AmbientTint.rgb);

                // Warm sunlight Fresnel rim highlight
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half3 rim = _RimColor.rgb * (fresnel * _RimStrength);

                return half4(lit + rim, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

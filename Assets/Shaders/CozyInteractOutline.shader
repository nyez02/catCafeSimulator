Shader "CatCafe/CozyInteractOutline"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.95, 0.88, 0.78, 1.0)
        _BaseMap ("Albedo", 2D) = "white" {}
        _OutlineColor ("Highlight Rim Color", Color) = (1.15, 0.82, 0.35, 1.0)
        _RimPower ("Rim Sharpness", Range(1.0, 6.0)) = 2.4
        _HighlightIntensity ("Highlight Intensity", Range(0.0, 1.5)) = 0.0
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
                half4  _OutlineColor;
                half   _RimPower;
                half   _HighlightIntensity;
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

                half ndotl = saturate(dot(N, normalize(mainLight.direction)) * 0.5h + 0.5h);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                half3 lit = albedo * (mainLight.color * ndotl + half3(0.38h, 0.32h, 0.27h));

                // Soft pulsing Fresnel outline highlight when hovered or player is nearby
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half pulse = 0.85h + 0.15h * sin(_Time.y * 4.5h);
                half3 rim = _OutlineColor.rgb * (fresnel * _HighlightIntensity * pulse);

                return half4(lit + rim, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

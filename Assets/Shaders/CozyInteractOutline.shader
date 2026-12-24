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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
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
                float3 posWS       : TEXCOORD3;
                half   fogFactor   : TEXCOORD4;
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
                OUT.posWS = posWS;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                half mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half ndotl = saturate(dot(N, normalize(mainLight.direction)) * 0.5h + 0.5h);
                half shadowSoft = lerp(0.35h, 1.0h, mainAtten);

                half3 shAmbient = SampleSH(N);
                half3 lighting = mainLight.color * (ndotl * shadowSoft) + shAmbient * 0.85h + half3(0.08h, 0.06h, 0.05h);

                #ifdef _ADDITIONAL_LIGHTS
                    uint pixelLightCount = GetAdditionalLightsCount();
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.posWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionHCS);
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.posWS);
                        half addNdotL = saturate(dot(N, normalize(addLight.direction)) * 0.5h + 0.5h);
                        half addAtten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        lighting += addLight.color * (addNdotL * addAtten);
                    LIGHT_LOOP_END
                #endif

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb * _BaseColor.rgb;
                half3 lit = albedo * lighting;

                // Soft pulsing Fresnel outline highlight when hovered or player is nearby
                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half pulse = 0.85h + 0.15h * sin(_Time.y * 4.5h);
                half3 rim = _OutlineColor.rgb * (fresnel * _HighlightIntensity * pulse);

                half3 finalColor = MixFog(lit + rim, IN.fogFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
    FallBack "Universal Render Pipeline/Lit"
}

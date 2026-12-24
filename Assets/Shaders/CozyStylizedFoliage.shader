Shader "CatCafe/CozyStylizedFoliage"
{
    Properties
    {
        _BaseColor ("Shadow/Base Foliage Color", Color) = (0.28, 0.58, 0.32, 1.0)
        _TipColor ("Sunlit Tip Color", Color) = (0.58, 0.86, 0.44, 1.0)
        _RimColor ("Warm Sunlight Rim", Color) = (1.0, 0.94, 0.72, 1.0)
        _RimPower ("Rim Power", Range(1.0, 6.0)) = 2.8
        _RimStrength ("Rim Strength", Range(0.0, 1.2)) = 0.42
        _WindSpeed ("Wind Speed", Range(0.0, 5.0)) = 1.6
        _WindStrength ("Wind Sway Strength", Range(0.0, 0.5)) = 0.08
        _WindFreq ("Wind Spatial Frequency", Range(0.1, 3.0)) = 0.65
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLitFoliage"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 viewDirWS   : TEXCOORD1;
                float  heightLerp  : TEXCOORD2;
                float3 posWS       : TEXCOORD3;
                half   fogFactor   : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half4 _RimColor;
                half  _RimPower;
                half  _RimStrength;
                float _WindSpeed;
                float _WindStrength;
                float _WindFreq;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float heightMask = saturate(IN.positionOS.y + 0.5);
                float phase = (posWS.x + posWS.z) * _WindFreq + _Time.y * _WindSpeed;
                float swayX = sin(phase) * _WindStrength * heightMask;
                float swayZ = cos(phase * 0.77) * (_WindStrength * 0.65) * heightMask;
                posWS.x += swayX;
                posWS.z += swayZ;

                OUT.posWS = posWS;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                OUT.heightLerp = heightMask;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                half mainAtten = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half ndotl = saturate(dot(N, normalize(mainLight.direction)) * 0.5h + 0.5h);
                half shadowSoft = lerp(0.38h, 1.0h, mainAtten);

                half3 shAmbient = SampleSH(N);
                half3 lighting = mainLight.color * (ndotl * shadowSoft) + shAmbient * 0.85h + half3(0.08h, 0.07h, 0.05h);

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

                half3 foliageCol = lerp(_BaseColor.rgb, _TipColor.rgb, (half)IN.heightLerp);
                half3 lit = foliageCol * lighting;

                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half3 rim = _RimColor.rgb * (fresnel * _RimStrength * lerp(0.4h, 1.0h, mainAtten));

                half3 finalColor = MixFog(lit + rim, IN.fogFactor);
                return half4(finalColor, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
    FallBack "Universal Render Pipeline/Lit"
}

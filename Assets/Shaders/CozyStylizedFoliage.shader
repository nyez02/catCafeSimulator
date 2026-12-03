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

                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceViewDir(posWS);
                OUT.heightLerp = heightMask;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);

                Light mainLight = GetMainLight();
                half ndotl = saturate(dot(N, normalize(mainLight.direction)) * 0.5h + 0.5h);
                half3 foliageCol = lerp(_BaseColor.rgb, _TipColor.rgb, (half)IN.heightLerp);
                half3 lit = foliageCol * (mainLight.color * ndotl + half3(0.38h, 0.34h, 0.28h));

                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half3 rim = _RimColor.rgb * (fresnel * _RimStrength);
                return half4(lit + rim, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

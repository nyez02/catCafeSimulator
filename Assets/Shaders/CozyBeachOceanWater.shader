Shader "CatCafe/CozyBeachOceanWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.28, 0.80, 0.86, 0.88)
        _DeepColor ("Deep Ocean Blue", Color) = (0.08, 0.42, 0.68, 0.94)
        _FoamColor ("Shore Foam", Color) = (0.98, 0.97, 0.94, 0.95)
        _WaveSpeed ("Wave Speed", Range(0.1, 3.0)) = 0.85
        _WaveHeight ("Wave Height", Range(0.0, 0.3)) = 0.06
        _FoamWidth ("Shore Foam Width", Range(0.02, 0.35)) = 0.14
        _SparkleStrength ("Sun Sparkle", Range(0.0, 1.5)) = 0.55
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 posWS       : TEXCOORD1;
                half   fogFactor   : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half  _WaveSpeed;
                half  _WaveHeight;
                half  _FoamWidth;
                half  _SparkleStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float wave = sin(posWS.x * 0.65 + t * 1.6) * 0.5 + cos(posWS.z * 0.55 - t * 1.2) * 0.5;
                posWS.y += wave * _WaveHeight;
                OUT.posWS = posWS;
                OUT.positionHCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionHCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;

                // Dual layered organic ripple waves
                half r1 = sin(IN.posWS.x * 1.3 + t * 2.1 + sin(IN.posWS.z * 0.9)) * 0.5h + 0.5h;
                half r2 = cos(IN.posWS.z * 1.5 - t * 1.7 + cos(IN.posWS.x * 0.8)) * 0.5h + 0.5h;
                half ripple = (r1 + r2) * 0.5h;

                // One-sided shoreline gradient (uv.y = 0 is shore, uv.y = 1 is open sea)
                // Avoids harsh 4-edge rectangular picture-frame border
                half shoreProgress = saturate(IN.uv.y * 1.35h + (ripple - 0.5h) * 0.12h);
                half4 waterCol = lerp(_ShallowColor, _DeepColor, smoothstep(0.0h, 0.85h, shoreProgress));

                // Soft animated shoreline foam waves + subtle open-water crest foam
                half shoreWave = sin(IN.uv.y * 18.0h - t * 2.6h + sin(IN.posWS.x * 0.75h) * 1.8h) * 0.5h + 0.5h;
                half shoreBand = (1.0h - smoothstep(0.0h, _FoamWidth * 1.6h, IN.uv.y)) * smoothstep(0.32h, 0.82h, shoreWave);
                half crestFoam = smoothstep(0.78h, 0.96h, ripple) * 0.22h;
                half foamMask = saturate(shoreBand * 0.82h + crestFoam);

                // Shallow underwater caustics shimmer (pure math, WebGL 2.0 safe)
                half c1 = sin(IN.posWS.x * 2.4 + t * 1.9 + cos(IN.posWS.z * 2.1 - t * 1.3));
                half c2 = cos(IN.posWS.z * 2.6 - t * 1.5 + sin(IN.posWS.x * 1.9 + t * 1.1));
                half caustic = smoothstep(0.55h, 0.98h, (c1 * c2) * 0.5h + 0.5h) * (1.0h - shoreProgress * 0.65h) * 0.28h;

                // Soft sunlight sparkles on crests
                half sparkle = smoothstep(0.84h, 0.98h, r1 * r2) * _SparkleStrength;

                // Smooth edge fade so the water plane melts into the beach & horizon without seams
                half sideFade = smoothstep(0.0h, 0.14h, IN.uv.x) * smoothstep(0.0h, 0.14h, 1.0h - IN.uv.x);
                half shoreFade = smoothstep(0.0h, 0.08h, IN.uv.y) * smoothstep(0.0h, 0.16h, 1.0h - IN.uv.y);
                half edgeAlpha = sideFade * shoreFade;

                half3 finalRgb = lerp(waterCol.rgb, _FoamColor.rgb, foamMask)
                    + half3(0.72h, 0.96h, 1.0h) * caustic
                    + half3(1.0h, 0.96h, 0.82h) * sparkle;
                finalRgb = MixFog(finalRgb, IN.fogFactor);

                half finalAlpha = saturate(lerp(waterCol.a, _FoamColor.a, foamMask)) * edgeAlpha;
                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}

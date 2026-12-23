Shader "CatCafe/CozyVFXScrollGlow"
{
    Properties
    {
        [HDR] _BaseColor ("Base Color (HDR)", Color) = (1, 0.88, 0.55, 0.55)
        _MainTex ("Pattern Texture", 2D) = "white" {}
        _ScrollSpeed ("Scroll Speed (XY)", Vector) = (0.15, 0.25, 0, 0)
        _PulseSpeed ("Pulse Speed", Range(0.0, 8.0)) = 1.8
        _EdgeSoftness ("Edge Softness", Range(0.05, 4.0)) = 1.4
        _BlendSrc ("Blend Src", Float) = 5
        _BlendDst ("Blend Dst", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Blend [_BlendSrc] [_BlendDst]
        ZWrite Off
        Cull Off

        Pass
        {
            Name "CozyVFXScrollGlow"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                half4  color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4  _BaseColor;
                float4 _MainTex_ST;
                float4 _ScrollSpeed;
                half   _PulseSpeed;
                half   _EdgeSoftness;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float2 scrolledUv = IN.uv + _ScrollSpeed.xy * _Time.y;
                half4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, scrolledUv);

                // Vertical / radial edge fade so cones and rings never show hard quad edges
                half edgeV = saturate(sin(IN.uv.y * 3.14159265h));
                edgeV = pow(edgeV, _EdgeSoftness);

                half pulse = 0.85h + 0.15h * sin(_Time.y * _PulseSpeed + IN.uv.x * 6.28318h);
                half4 col = _BaseColor * IN.color * texCol;
                col.a *= edgeV * pulse;
                col.rgb *= col.a;
                return col;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}

Shader "Abu/PPE/Transparent POV Lens"
{
    Properties
    {
        _BaseColor ("Neutral Lens Tint", Color) = (0.025, 0.025, 0.025, 0.10)
        _POVIntensity ("POV Intensity", Range(0, 2)) = 1
        _RimOpacity ("Peripheral Rim Opacity", Range(0, 0.5)) = 0.22
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Pass
        {
            Name "POVLens"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _POVIntensity;
                half _RimOpacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPosition : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.screenPosition = ComputeScreenPos(output.positionCS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Per-eye projected coordinates: no texture, reflections, or scene-color sampling.
                float2 uv = input.screenPosition.xy / max(input.screenPosition.w, 0.00001);
                float2 p = abs(uv * 2.0 - 1.0);
                float radius = pow(dot(p * p, p * p), 0.25);
                float rim = 1.0 - smoothstep(0.008, 0.022, abs(radius - 0.94));
                float outerEdge = smoothstep(0.94, 1.05, radius);
                half edge = saturate(rim + outerEdge * 0.3);
                half alpha = min(0.45, (_BaseColor.a + edge * _RimOpacity) * _POVIntensity);
                return half4(lerp(_BaseColor.rgb, half3(0.008, 0.008, 0.008), edge), alpha);
            }
            ENDHLSL
        }
    }
}

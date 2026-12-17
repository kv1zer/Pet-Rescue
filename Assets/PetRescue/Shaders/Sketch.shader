// Textured toon-ish lit shader whose _Saturation fades a model between a
// grey pencil sketch (0) and its painted colours (1). Works on skinned meshes.
Shader "PetRescue/Sketch"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Saturation ("Saturation", Range(0, 1)) = 1
        _Paper ("Sketch Paper Colour", Color) = (0.8, 0.82, 0.88, 1)
        _Rim ("Rim Light", Range(0, 1)) = 0.35
        _Mono ("Recolour (greyscale before tint)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Saturation;
                half4 _Paper;
                half _Rim;
                half _Mono;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 texel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half texelLuminance = dot(texel, half3(0.3, 0.59, 0.11));
                half3 albedo = lerp(texel, texelLuminance.xxx * 1.6, _Mono) * _BaseColor.rgb;
                half luminance = dot(albedo, half3(0.3, 0.59, 0.11));
                half3 sketch = lerp(luminance.xxx, _Paper.rgb, 0.45);
                albedo = lerp(sketch, albedo, _Saturation);

                float3 normal = normalize(input.normalWS);
                Light light = GetMainLight();
                half wrap = saturate(dot(normal, light.direction)) * 0.6 + 0.4;
                half3 color = albedo * (light.color * wrap + SampleSH(normal) * 0.6);

                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(1.0 - saturate(dot(normal, view)), 3.0) * _Rim;
                color += rim * lerp(half3(0.6, 0.65, 0.8), half3(1.0, 1.0, 1.0), _Saturation) * 0.6;
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}

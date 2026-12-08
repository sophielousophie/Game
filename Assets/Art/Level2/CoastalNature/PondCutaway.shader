Shader "Ponyo/Level2/PondCutaway"
{
    Properties
    {
        _BaseMap ("Original pond palette", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _CutBounds ("Front bank bounds XZ", Vector) = (2,5.35,-4,-0.7)
        _CutHeight ("Front bank height", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _CutBounds;
                float _CutHeight;
            CBUFFER_END
            struct Input { float3 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Output { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; float2 uv:TEXCOORD2; half fog:TEXCOORD3; };
            Output Vert(Input input)
            {
                Output output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Frag(Output input):SV_Target
            {
                // Open only the front lip of the shallow starting basin. The
                // supplied mesh stays intact and the water hides the cut edge.
                bool frontBank = input.positionWS.x > _CutBounds.x && input.positionWS.x < _CutBounds.y
                    && input.positionWS.z > _CutBounds.z && input.positionWS.z < _CutBounds.w;
                clip(frontBank && input.positionWS.y > _CutHeight ? -1 : 1);
                half3 normal = normalize(input.normalWS);
                Light sun = GetMainLight();
                half3 lighting = SampleSH(normal) + sun.color * saturate(dot(normal, sun.direction));
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                return half4(MixFog(color * lighting, input.fog), 1);
            }
            ENDHLSL
        }
    }
}

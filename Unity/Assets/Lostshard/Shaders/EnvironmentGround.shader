Shader "Lostshard/Environment Ground"
{
    Properties
    {
        _GrassTex ("Grass", 2D) = "white" {}
        _RockTex ("Rock", 2D) = "white" {}
        _GrassTint ("Grass tint", Color) = (1,1,1,1)
        _AshTint ("Ash tint", Color) = (0.46,0.43,0.43,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "GroundForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _GrassTint;
                half4 _AshTint;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                float2 xz = input.positionWS.xz;
                half ash = 1 - smoothstep(28, 45, distance(xz, float2(30,-42)));
                half slope = smoothstep(0.18, 0.52, 1 - n.y);
                half blend = max(ash, slope * 0.8);
                half3 grass = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, xz * 0.25).rgb * _GrassTint.rgb;
                half3 rock = SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, xz * 0.20).rgb * _AshTint.rgb;
                half3 albedo = lerp(grass, rock, blend);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 light = SampleSH(n) + mainLight.color * saturate(dot(n, mainLight.direction)) * mainLight.shadowAttenuation;
                return half4(MixFog(albedo * light, input.fog), 1);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}

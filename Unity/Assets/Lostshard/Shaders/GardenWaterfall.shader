Shader "Lostshard/Garden Waterfall"
{
    Properties { _Color("Water", Color) = (.25,.63,.76,.72) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float fog:TEXCOORD1; };
            Varyings vert(Attributes v) { Varyings o; float3 p=TransformObjectToWorld(v.positionOS.xyz); o.positionCS=TransformWorldToHClip(p); o.uv=v.uv; o.fog=ComputeFogFactor(o.positionCS.z); return o; }
            half4 frag(Varyings i):SV_Target { float streams=pow(abs(sin(i.uv.x*65+sin(i.uv.y*25+_Time.y*3)*.6)),16); float ripples=pow(abs(sin(i.uv.y*70+_Time.y*9+i.uv.x*4)),20); half3 c=lerp(_Color.rgb,half3(.8,.95,1),streams*.45+ripples*.25); return half4(MixFog(c,i.fog),_Color.a); }
            ENDHLSL
        }
    }
}

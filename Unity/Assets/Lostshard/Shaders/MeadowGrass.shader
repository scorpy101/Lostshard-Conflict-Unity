Shader "Lostshard/Meadow Grass"
{
    Properties { _Color("Tint", Color) = (.40,.57,.19,1) _Wind("Wind strength", Range(0,.3)) = .06 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Color; float _Wind; CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float4 color:COLOR; float fog:TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; float3 p=TransformObjectToWorld(v.positionOS.xyz); p.xz+=float2(sin(_Time.y*1.7+p.x*.36+p.z*.24),cos(_Time.y+p.z*.4))*_Wind*v.uv.y*v.uv.y; o.positionCS=TransformWorldToHClip(p); Light sun=GetMainLight(); o.color=float4(v.color.rgb*_Color.rgb*(.55+sun.color*.48),1); o.fog=ComputeFogFactor(o.positionCS.z); return o; }
            half4 frag(Varyings i):SV_Target { return half4(MixFog(i.color.rgb,i.fog),1); }
            ENDHLSL
        }
    }
}

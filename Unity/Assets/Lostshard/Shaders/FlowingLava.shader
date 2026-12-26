Shader "Lostshard/Flowing Lava"
{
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
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float fog:TEXCOORD1; float3 world:TEXCOORD2; };
            V vert(A a)
            {
                V o;
                o.world = TransformObjectToWorld(a.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.uv = a.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float hash(float2 p)
            {
                p = frac(p * float2(123.34,456.21));
                p += dot(p,p+45.32);
                return frac(p.x*p.y);
            }
            float noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            half4 frag(V i):SV_Target
            {
                float2 p=float2(i.uv.x*4, i.uv.y*2.5-_Time.y*.58);
                float n=noise(p*2+float2(0,_Time.y*.15));
                float fine=noise(p*6+float2(n*1.4,0));
                float veins=1-smoothstep(.025,.15,abs(n-.53));
                float heat=saturate(n*.65+fine*.35);
                float3 col=lerp(float3(.25,.014,.002),float3(1,.13,.005),smoothstep(.19,.74,heat));
                col=lerp(col,float3(1,.65,.055),veins*.88);
                return half4(MixFog(col*1.35,i.fog),1);
            }
            ENDHLSL
        }
    }
}

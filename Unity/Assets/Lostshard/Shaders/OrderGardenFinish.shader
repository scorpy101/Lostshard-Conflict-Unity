Shader "Lostshard/Order Garden Finish"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.35
        _Metallic("Metallic", Range(0,1)) = 0
        _GardenMode("Garden Mode", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            float _GardenMode;
            void InitializeGardenSurface(float2 uv, out SurfaceData data)
            {
                InitializeStandardLitSurfaceData(uv, data);
                half3 c = data.albedo;
                half lum = dot(c, half3(0.2126,0.7152,0.0722));
                if (_GardenMode < 0.5)
                {
                    half hi = max(c.r,max(c.g,c.b));
                    half lo = min(c.r,min(c.g,c.b));
                    half sat = (hi-lo)/max(hi,0.001h);
                    half gold = smoothstep(0.35h,0.65h,sat) *
                        smoothstep(0.02h,0.10h,c.g-c.b) * smoothstep(0.04h,0.14h,c.r-c.b);
                    half3 azure = saturate(sqrt(lum) * half3(0.24h,0.78h,1.30h));
                    data.albedo = lerp(azure,c,gold);
                }
                else
                {
                    half dark = 1.0h-smoothstep(0.10h,0.32h,lum);
                    half greenish = smoothstep(-0.045h,0.015h,c.g-c.r*0.85h);
                    half3 leaf = half3(0.12h,0.80h,0.08h) * (0.55h+lum*5.0h);
                    data.albedo = lerp(c,leaf,dark*greenish);
                }
            }
            #define InitializeStandardLitSurfaceData InitializeGardenSurface
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

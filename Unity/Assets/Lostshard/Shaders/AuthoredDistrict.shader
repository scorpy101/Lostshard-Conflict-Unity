Shader "Lostshard/Authored District"
{
    Properties { _BaseMap ("Surface texture", 2D) = "white" {} _Terrain ("Terrain", Float) = 0 _TownPaving ("Town paving", 2D) = "black" {} }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _Terrain;
            TEXTURE2D(_TownPaving); SAMPLER(sampler_TownPaving);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 color : COLOR; float fog : TEXCOORD2; float2 uv : TEXCOORD3; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            float noise(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 view = GetWorldSpaceViewDir(i.positionWS);
                n *= dot(n, view) < 0 ? -1 : 1;
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half diffuse = saturate(dot(n, light.direction));
                half3 ambient = max(SampleSH(n), half3(0.23, 0.23, 0.23));
                float pixel = max(length(ddx(i.positionWS)), length(ddy(i.positionWS)));
                float grain = (noise(floor(i.positionWS * 12)) - 0.5) * 0.13 * saturate(1 - pixel * 10);
                float broad = (noise(floor(i.positionWS * 2)) - 0.5) * 0.055 * saturate(1 - pixel * 2);
                half3 albedo = SRGBToLinear(i.color.rgb) * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                if (_Terrain > 0.5)
                {
                    float x = i.positionWS.x, z = i.positionWS.z;
                    float meadow = sin(x * 0.28 + z * 0.16) + cos(z * 0.32 - x * 0.20);
                    float ax = (x-30.8)/27, az = (z+42.4)/25;
                    float ash = smoothstep(0, 1, saturate((1.24 - ax*ax - az*az)/0.90));
                    float3 grass = lerp(float3(122,145,75), float3(165,163,80), smoothstep(-0.22,1.15,meadow));
                    grass = lerp(grass, float3(115,119,78), smoothstep(0.23,0.52,ash));
                    float slope = 1 - abs(n.y);
                    float3 stone = lerp(float3(140,127,106), float3(108,104,120), max(smoothstep(0.16,0.52,slope),ash));
                    float3 ground = lerp(grass, stone, max(smoothstep(0.16,0.52,slope)*0.84,smoothstep(0.42,0.90,ash)));
                    float edge = 0.12*sin(x*2.7+z*3.8)+0.07*cos(x*5.3-z*2.9);
                    float silt = 1-smoothstep(1.62,2.48,abs(z-(13+1.8*sin(x*0.16)))+edge);
                    ground = lerp(ground,float3(169,160,112),silt);
                    float road = (1-smoothstep(0.61,1.22,abs(x-(2.6+sin(z*0.13)*2))+edge))*(1-smoothstep(15.4,16.6,z));
                    ground = lerp(ground,lerp(float3(188,146,103),float3(149,123,113),ash),road*(1-silt*0.85));
                    albedo = SRGBToLinear(ground/255);
                    float2 townUV = float2((x + 80) / 160, (z + 80) / 200);
                    if (all(townUV > 0) && all(townUV < 1))
                    {
                        half4 paving = SAMPLE_TEXTURE2D(_TownPaving, sampler_TownPaving, townUV);
                        float row = floor(z / 0.58);
                        float2 tile = frac(float2(x / 0.78 + fmod(abs(row), 2) * 0.5, z / 0.58));
                        float joint = min(min(tile.x, 1-tile.x), min(tile.y, 1-tile.y));
                        float seam = (1-smoothstep(0.012,0.040,joint)) * saturate(1-pixel*4);
                        half3 stoneTile = paving.rgb * (1 - seam * 0.25);
                        albedo = lerp(albedo, stoneTile, paving.a);
                    }
                    broad += (sin(x*4.4-z*4.3)*cos(z*7.1+x*2.6)*0.071 +
                        sin(x*15.1+z*13.4)*cos(z*12.6-x*14.2)*0.052) * saturate(1-pixel*3);
                }
                albedo *= 1 + grain + broad;
                half3 rgb = albedo * (ambient + light.color * diffuse * light.shadowAttenuation);
                return half4(MixFog(rgb, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
// Ciel du monde : dégradé, soleil, lune et étoiles. Les couleurs viennent de DayNightCycle.
Shader "Custom/WorldSky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _SkyZenith, _SkyHorizon, _SkySunColor;
            float4 _SkySun; // direction du soleil, part du jour

            struct Varyings { float4 positionCS : SV_POSITION; float3 way : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.way = positionOS.xyz;
                return o;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float3 Stars(float3 way)
            {
                float3 p = way * 90.0, cell = floor(p);
                float chance = Hash(cell);
                float size = lerp(0.06, 0.2, frac(chance * 731.0));
                float spark = smoothstep(size, 0.0, length(frac(p) - 0.5)) * step(0.985, chance);
                return spark * (0.7 + 0.3 * sin(_Time.y * 2.0 + chance * 900.0)) * lerp(float3(0.7, 0.82, 1), float3(1, 0.88, 0.75), frac(chance * 97.0));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 way = normalize(i.way);
                float up = saturate(way.y);
                float3 color = lerp(_SkyHorizon.rgb, _SkyZenith.rgb, pow(up, 0.55));

                float toSun = dot(way, _SkySun.xyz), day = _SkySun.w;
                float shown = smoothstep(-0.02, 0.05, way.y);
                color += _SkySunColor.rgb * (pow(saturate(toSun), 6.0) * 0.12 + pow(saturate(toSun), 90.0) * 0.3) * day;
                color += _SkySunColor.rgb * 2.5 * smoothstep(0.9985, 0.9991, toSun) * day * shown;

                float night = 1.0 - day;
                float moon = smoothstep(0.9988, 0.9992, -toSun);
                float shade = smoothstep(0.9984, 0.9992, dot(way, normalize(-_SkySun.xyz + float3(0.022, 0.012, 0))));
                color += (Stars(way) * smoothstep(0.02, 0.3, way.y) * (1.0 - moon)
                    + float3(0.9, 0.95, 1.1) * moon * (1.0 - 0.9 * shade) * shown
                    + float3(0.16, 0.22, 0.4) * pow(saturate(-toSun), 60.0) * 0.6) * night;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}

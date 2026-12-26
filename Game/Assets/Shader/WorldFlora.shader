// Petites plantes, cristaux et ailes : couleur par sommet, vent, lueur, et brins qui s'écartent au passage du héros.
Shader "Custom/WorldFlora"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _HeroPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 motion : TEXCOORD0; // souplesse au vent (négative : flotte sur place), lueur
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : COLOR;
                float2 glowFog : TEXCOORD2;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                float bend = max(v.motion.x, 0), hover = max(-v.motion.x, 0);
                float wave = sin(_Time.y * 1.9 + dot(w.xz, float2(0.45, 0.3))) + 0.4 * sin(_Time.y * 4.3 + w.x * 1.7);
                w.xz += float2(0.09, 0.05) * wave * bend;
                float2 away = w.xz - _HeroPosition.xz;
                float reach = saturate(1.0 - length(away) / 1.3) * step(abs(w.y - _HeroPosition.y), 2.0);
                w.xz += normalize(away + 0.001) * reach * bend * 0.45;
                w.y -= reach * bend * 0.2;
                w.y += sin(_Time.y * 1.1 + dot(w.xz, float2(0.13, 0.17))) * 0.18 * hover;
                o.positionWS = w;
                o.positionCS = TransformWorldToHClip(w);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color;
                o.glowFog = float2(v.motion.y, ComputeFogFactorZ0ToFar(-TransformWorldToView(w).z));
                return o;
            }

            float4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 normal = normalize(i.normalWS) * (front ? 1 : -1);
                normal = normalize(normal + float3(0, 0.8, 0)); // lumière douce, sans face noire
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 light = SampleSH(normal) + sun.color * (saturate(dot(normal, sun.direction)) * sun.shadowAttenuation);
                float pulse = 0.8 + 0.2 * sin(_Time.y * 1.6 + i.positionWS.x + i.positionWS.z);
                float3 color = i.color.rgb * (light + i.glowFog.x * pulse);
                return float4(MixFog(color, i.glowFog.y), 1);
            }
            ENDHLSL
        }
    }
}

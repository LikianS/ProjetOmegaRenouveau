// Eau stylisée : transparente au bord, profonde au large, éclairée par le soleil ou la lune et reflétant le ciel.
Shader "Custom/ToonWaterComplete"
{
    Properties
    {
        [Header(Colors)]
        _ShallowColor ("Shallow Color", Color) = (0.3, 0.7, 1, 0.5)
        _DeepColor ("Deep Color", Color) = (0.0, 0.2, 0.5, 0.9)
        _FoamColor ("Foam Color", Color) = (1, 1, 1, 1)

        [Header(Depth and Transparency)]
        _DepthFactor ("Depth Factor", Range(0.01, 4)) = 1.0
        _FoamSize ("Foam Shore Size", Range(0, 1)) = 0.5
        _SurfaceNoiseCutoff ("Surface Foam Amount", Range(0, 1)) = 0.75

        [Header(Movement)]
        _Speed ("Flow Speed", Float) = 0.8
        _NoiseScale ("Ripple Scale", Float) = 0.6
        _Relief ("Ripple Relief", Range(0, 1)) = 0.35

        [Header(Waves)]
        _WaveHeight ("Wave Height", Float) = 0.3
        _WaveFrequency ("Wave Frequency", Float) = 1.0
        _WaveSpeed ("Wave Speed", Float) = 1.5
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor, _DeepColor, _FoamColor;
                float _DepthFactor, _FoamSize, _SurfaceNoiseCutoff;
                float _Speed, _NoiseScale, _Relief;
                float _WaveHeight, _WaveFrequency, _WaveSpeed;
            CBUFFER_END
            float4 _SkyZenith, _SkyHorizon;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            float2 Hash(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return -1.0 + 2.0 * frac(sin(p) * 43758.5453123);
            }

            float Noise(float2 p)
            {
                const float K1 = 0.366025404, K2 = 0.211324865;
                float2 i = floor(p + (p.x + p.y) * K1);
                float2 a = p - i + (i.x + i.y) * K2;
                float2 o = a.x > a.y ? float2(1, 0) : float2(0, 1);
                float2 b = a - o + K2, c = a - 1.0 + 2.0 * K2;
                float3 h = max(0.5 - float3(dot(a, a), dot(b, b), dot(c, c)), 0.0);
                float3 n = h * h * h * h * float3(dot(a, Hash(i)), dot(b, Hash(i + o)), dot(c, Hash(i + 1.0)));
                return dot(n, float3(70, 70, 70));
            }

            float Ripples(float2 p)
            {
                float2 drift = _Time.y * _Speed * float2(0.35, 0.18);
                return 0.6 * Noise(p * _NoiseScale + drift) + 0.4 * Noise(p * _NoiseScale * 2.3 - drift * 1.6);
            }

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionWS.y += _WaveHeight * sin(o.positionWS.x * _WaveFrequency + _Time.y * _WaveSpeed)
                    * cos(o.positionWS.z * _WaveFrequency * 0.8 + _Time.y * _WaveSpeed * 1.2);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fog = ComputeFogFactorZ0ToFar(-TransformWorldToView(o.positionWS).z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float away = distance(i.positionWS, _WorldSpaceCameraPos);
                float closeUp = 1.0 - smoothstep(25.0, 90.0, away);

                float ripple = Ripples(p);
                float2 slope = float2(Ripples(p + float2(0.15, 0)) - ripple, Ripples(p + float2(0, 0.15)) - ripple) / 0.15;
                float3 normal = normalize(float3(-slope.x, 1.0 / max(_Relief * lerp(0.15, 1, closeUp), 0.01), -slope.y));

                // Hauteur d'eau réelle sous ce point, quel que soit l'angle de vue.
                float rawZ = SampleSceneDepth(i.screenPos.xy / i.screenPos.w);
                float3 bed;
                if (unity_OrthoParams.w > 0.5)
                {
                    // La mini-carte regarde sans perspective : la profondeur y est déjà linéaire.
                    #if UNITY_REVERSED_Z
                        rawZ = 1.0 - rawZ;
                    #endif
                    float sceneZ = lerp(_ProjectionParams.y, _ProjectionParams.z, rawZ);
                    bed = i.positionWS - UNITY_MATRIX_V[2].xyz * (sceneZ + TransformWorldToView(i.positionWS).z);
                }
                else
                    bed = _WorldSpaceCameraPos + (i.positionWS - _WorldSpaceCameraPos) * (LinearEyeDepth(rawZ, _ZBufferParams) / i.screenPos.w);
                float depth = max(0, i.positionWS.y - bed.y);

                float4 water = lerp(_ShallowColor, _DeepColor, 1.0 - exp(-depth / _DepthFactor));

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 light = SampleSH(float3(0, 1, 0)) + sun.color * sun.shadowAttenuation * saturate(sun.direction.y * 0.7 + 0.3);
                float3 color = water.rgb * light * (1.0 + ripple * 0.25 * closeUp);

                float3 view = normalize(_WorldSpaceCameraPos - i.positionWS);
                float3 bounce = reflect(-view, normal);
                float mirror = 0.03 + 0.72 * pow(1.0 - saturate(dot(normal, view)), 4.0);
                color = lerp(color, lerp(_SkyHorizon.rgb, _SkyZenith.rgb, sqrt(saturate(bounce.y))), mirror);
                float glint = pow(saturate(dot(normal, normalize(view + sun.direction))), 380.0);
                float3 sparkle = sun.color * smoothstep(0.35, 0.6, glint) * sun.shadowAttenuation * 1.2;

                // Écume : un liseré vivant au bord, puis une vague qui s'en éloigne.
                float ragged = ripple * 0.35;
                float edge = 1.0 - smoothstep(_FoamSize * 0.5, _FoamSize * 0.75, depth + ragged * _FoamSize);
                float roll = frac(depth / (_FoamSize * 3.0) - _Time.y * 0.12 + ragged * 0.4);
                float lap = smoothstep(0.86, 0.93, roll) * (1.0 - smoothstep(_FoamSize, _FoamSize * 3.0, depth));
                float crest = smoothstep(_SurfaceNoiseCutoff, _SurfaceNoiseCutoff + 0.08, ripple) * 0.45 * closeUp;
                float foam = saturate(max(edge, lap * 0.6) + crest);

                color = lerp(color, _FoamColor.rgb * light * 0.85, foam) + sparkle;
                float alpha = saturate(max(max(water.a, mirror), foam) + dot(sparkle, 0.33));
                return half4(MixFog(color, i.fog), alpha);
            }
            ENDHLSL
        }
    }
}

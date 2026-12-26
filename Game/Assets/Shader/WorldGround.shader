// Sol des terres générées : la couleur vient du plan du monde, les motifs de deux images à quatre calques.
Shader "Custom/WorldGround"
{
    Properties
    {
        _Motifs ("Fissures, dalles, brins, feuilles", 2D) = "gray" {}
        _Grains ("Grain, rides, galets, craquelures", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            float4 data : TEXCOORD0; // distances au sentier, au donjon, au campement ; numéro de la terre
        };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Motifs); SAMPLER(sampler_Motifs);
            TEXTURE2D(_Grains); SAMPLER(sampler_Grains);

            // Terres dans l'ordre Eau, Feu, Forêts, Air. Écrits par WorldPalette.
            float4 _LandGlow[4];
            float _LandLife[4];

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 data : TEXCOORD2;
                float4 color : COLOR;
                float fog : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.data = v.data;
                o.color = v.color;
                o.fog = ComputeFogFactorZ0ToFar(-TransformWorldToView(o.positionWS).z);
                return o;
            }

            float Luma(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float y = i.positionWS.y;
                float3 normal = normalize(i.normalWS);
                float2 q = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8); // tourné, pour casser la répétition

                float4 motif = SAMPLE_TEXTURE2D(_Motifs, sampler_Motifs, p / 8.0);
                float4 motif2 = SAMPLE_TEXTURE2D(_Motifs, sampler_Motifs, q / 6.1);
                float4 grain = SAMPLE_TEXTURE2D(_Grains, sampler_Grains, p / 5.0);
                float broad = SAMPLE_TEXTURE2D(_Grains, sampler_Grains, q / 47.0).r;

                int land = (int)round(i.data.w);
                float life = _LandLife[land];
                float3 glow = _LandGlow[land].rgb;
                float closeUp = 1.0 - smoothstep(35.0, 110.0, distance(i.positionWS, _WorldSpaceCameraPos));
                float flat01 = smoothstep(0.62, 0.8, normal.y);
                float pulse = 0.75 + 0.25 * sin(_Time.y * 1.3 + broad * 14.0);

                // Roche brûlée : la teinte rouge du plan est assombrie, pour que les braises ressortent.
                float3 base = land == 1 ? lerp(i.color.rgb, float3(0.075, 0.055, 0.06), 0.62 * i.color.a) : i.color.rgb;
                float3 color = base;
                float3 light = 0;
                float blades = lerp(0.55, 1.5, motif.b);
                float crack = 1.0 - smoothstep(0.03, 0.14, motif.r);

                if (land == 0) // Eau : prairies fleuries, plages ridées, écume
                {
                    float sand = smoothstep(1.55, 1.15, y + (grain.r - 0.5) * 0.5);
                    float petal = step(0.05, motif2.a) * smoothstep(0.5, 0.62, broad) * life;
                    float3 meadow = color * lerp(1, blades, closeUp);
                    meadow = lerp(meadow, lerp(float3(0.75, 0.72, 0.8), float3(0.62, 0.3, 0.5), step(0.6, motif2.a)) * 0.75, petal * closeUp);
                    float3 beach = color * lerp(1.0, lerp(0.86, 1.1, grain.g), smoothstep(0.8, 0.97, normal.y) * closeUp) * lerp(1, 0.85 + 0.5 * grain.b, step(0.05, grain.b) * smoothstep(0.55, 0.7, broad));
                    float wet = smoothstep(-0.9, -2.2, y);
                    beach *= lerp(1, 0.6, wet);
                    float shore = -2.3 + 0.14 * sin(_Time.y * 0.9 + broad * 20.0) + (grain.r - 0.5) * 0.25;
                    float foam = smoothstep(0.13, 0.02, abs(y - shore));
                    beach = lerp(beach, 0.75, foam * 0.8);
                    float caustic = pow(saturate(1.0 - motif2.r * 2.2), 3.0) * smoothstep(-2.5, -3.2, y);
                    color = lerp(meadow, beach, sand) + float3(0.1, 0.35, 0.38) * caustic * 0.6;
                }
                else if (land == 1) // Feu : basalte craquelé, veines de braise, cendre
                {
                    color *= lerp(0.7, 1.25, motif.g);
                    color = lerp(color, 0.11, smoothstep(0.55, 0.8, grain.r * 0.5 + broad * 0.6) * 0.55);
                    color *= 1.0 - 0.75 * crack;
                    float hot = smoothstep(0.5, 0.66, broad) + smoothstep(1.2, -1.5, y);
                    light = glow * pow(abs(crack), 1.6) * saturate(hot) * pulse * lerp(1.3, 2.4, life);
                    light += glow * smoothstep(0.25, 0.0, grain.a) * smoothstep(-0.6, -2.2, y) * 1.2;
                }
                else if (land == 2) // Forêts : herbe, feuilles tombées, terre nue
                {
                    float soil = smoothstep(0.42, 0.3, broad + (grain.r - 0.5) * 0.25);
                    float3 grass = lerp(color, Luma(color) * float3(0.62, 1.3, 0.3), 0.6 + 0.3 * life) * lerp(1, blades, closeUp);
                    color = lerp(grass, color * lerp(0.75, 1.1, grain.r), soil);
                    float fallen = max(step(0.05, motif.a), step(0.05, motif2.a) * step(0.5, broad));
                    float tone = max(motif.a, motif2.a);
                    float3 leaf = lerp(float3(0.42, 0.13, 0.03), float3(0.66, 0.42, 0.06), saturate(tone * 1.4 - 0.4));
                    color = lerp(color, leaf, fallen * closeUp * 0.85);
                }
                else // Air : prairie pâle parcourue de vent, fractures qui s'apaisent
                {
                    float gust = sin(dot(p, float2(0.16, 0.11)) + broad * 7.0 - _Time.y * lerp(2.2, 0.9, life));
                    color = lerp(color, Luma(color) * float3(0.82, 0.92, 1.45), 0.5) * lerp(1, blades, closeUp * 0.85);
                    color *= 1.0 + 0.22 * smoothstep(0.35, 1.0, gust);
                    float fracture = pow(abs(1.0 - smoothstep(0.0, 0.07, motif2.r)), 2.0) * smoothstep(0.52, 0.66, broad);
                    color *= 1.0 - 0.6 * fracture;
                    light = glow * fracture * pulse * lerp(1.1, 0.35, life);
                }

                // Parois : des strates, sans herbe ni motif de sol.
                                // Vues de face, elles lisent leur grain à la verticale : sinon il s'étire en rideaux.
                float rough = SAMPLE_TEXTURE2D(_Grains, sampler_Grains, float2(p.x + p.y, y * 1.4) / 7.0).r;
                // La pierre a sa teinte propre : celle du sol, étirée sur la hauteur, y ferait des rideaux.
                float3 stone = land == 0 ? float3(0.17, 0.19, 0.21) : land == 1 ? float3(0.13, 0.075, 0.07) : land == 2 ? float3(0.24, 0.2, 0.145) : float3(0.17, 0.165, 0.25);
                float3 rock = stone * lerp(0.45, 1.0, saturate(Luma(base) * 6.0)) * lerp(0.85, 1.1, broad);
                color = lerp(rock * lerp(0.95, lerp(0.75, 1.15, 0.5 + 0.5 * sin(y * 2.2 + rough * 5.0)), closeUp) * lerp(0.75, 1.25, rough), color, flat01);
                light *= lerp(0.5, 1.0, flat01);

                float ragged = (broad - 0.5) * 2.2 + (grain.r - 0.5) * 1.3;

                // Sentier, propre à chaque terre : gravier, dalles brûlées, terre battue, dalles claires.
                float path = smoothstep(3.3, 2.5, i.data.x + ragged) * step(-2.0, y);
                float3 soilTone = land == 1 ? float3(0.1, 0.085, 0.085) : land == 3 ? float3(0.3, 0.31, 0.38) : float3(0.235, 0.135, 0.055);
                float3 trail = soilTone * lerp(0.8, 1.2, grain.r);
                float slab = smoothstep(0.05, 0.13, motif.r);
                if (land == 1 || land == 3)
                    trail = lerp(trail * 0.45, soilTone * lerp(0.85, 1.5, motif.g), slab);
                else
                    trail = lerp(trail * (1.0 - 0.2 * step(0.05, grain.b)), lerp(0.1, 0.3, grain.b) * float3(1.0, 0.88, 0.74), smoothstep(0.62, 0.72, grain.b) * 0.8);
                float verge = path * (1.0 - path) * 4.0;
                color = lerp(color, trail, path) * (1.0 - 0.3 * verge);
                light *= 1.0 - path * 0.65;

                // Campement : sol piétiné, noirci autour du feu.
                float camp = smoothstep(7.6, 6.2, i.data.z + ragged);
                float3 trodden = soilTone * lerp(0.7, 1.15, grain.r) * lerp(0.45, 1.0, smoothstep(0.8, 3.0, i.data.z));
                color = lerp(color, trodden, camp);
                light *= 1.0 - camp;

                // Parvis des donjons : dallage et anneaux de runes à la couleur de l'émotion.
                float court = smoothstep(16.8, 15.6, i.data.y + ragged * 0.6);
                float3 paving = lerp(0.055, lerp(0.15, 0.26, motif.g), slab) * lerp(float3(1, 1, 1), 0.55 + glow, 0.45);
                color = lerp(color, paving * lerp(0.9, 1.1, grain.r), court);
                float ring = smoothstep(0.16, 0.05, abs(i.data.y - 12.6)) + smoothstep(0.12, 0.04, abs(i.data.y - 14.0))
                    + smoothstep(0.55, 0.45, abs(i.data.y - 13.3)) * step(0.72, motif.g) * (1.0 - slab);
                light = lerp(light, glow * saturate(ring) * pulse * 1.6, court);

                // Une terre endormie est plus terne ; son Cœur ranimé lui rend ses couleurs.
                color = lerp(Luma(color).xxx, color, lerp(0.9, 1.2, life));

                // Eau et lave vues de loin : unies.
                float plain = step(i.color.a, 0.5);
                color = lerp(color, i.color.rgb, plain);
                light = lerp(light, land == 1 ? i.color.rgb * 0.7 : 0, plain);

                InputData inputs = (InputData)0;
                inputs.positionWS = i.positionWS;
                inputs.normalWS = normal;
                inputs.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputs.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputs.bakedGI = SampleSH(normal);
                inputs.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputs.shadowMask = 1;
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = max(color, 0);
                surface.emission = light;
                surface.smoothness = 0.12;
                surface.occlusion = 1;
                surface.alpha = 1;
                float4 lit = UniversalFragmentPBR(inputs, surface);
                lit.rgb = MixFog(lit.rgb, i.fog);
                return float4(lit.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}

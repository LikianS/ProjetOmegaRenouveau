Shader "Custom/ToonLavaComplete" {
    Properties {
        [Header(Colors)]
        _CrustColor ("Crust Color", Color) = (0.09, 0.02, 0.02, 1)
        _DeepColor ("Deep Color (Red)", Color) = (0.7, 0.1, 0, 1)
        _OutlineColor ("Outline Color (White)", Color) = (1, 1, 0.8, 1)
        _SurfaceColor ("Surface Color (Orange)", Color) = (1, 0.6, 0.0, 1)
        _FoamColor ("Impact Foam Color", Color) = (1, 1, 0.8, 1)
        _ExplosionColor ("Explosion Color", Color) = (1, 0.9, 0.5, 1) // AJOUT EXPLOSION

        [Header(Movement)]
        _FlowDirection ("Flow Direction (X, Y)", Vector) = (0, 1, 0, 0)
        _Speed ("Flow Speed", Float) = 0.5
        _NoiseScale ("Pattern Scale", Float) = 0.5
        
        [Header(Explosions)] // AJOUT EXPLOSION
        _ExplosionScale ("Explosion Grid Size", Float) = 3.0
        _ExplosionSpeed ("Explosion Speed", Float) = 2.0
        _ExplosionFrequency ("Explosion Frequency", Range(0,1)) = 0.7
        _ExplosionHeight ("Explosion Height Impact", Float) = 0.5

        [Header(Wave)]
        _WaveHeight ("Global Wave Height", Float) = 0.2
        _WaveSpeed ("Global Wave Speed", Float) = 1.0

        [Header(Style)]
        _Threshold ("Lava Fill Amount", Range(0,1)) = 0.55
        _OutlineWidth ("Outline Width", Range(0, 0.2)) = 0.05
        _Smoothness ("Edge Softness", Range(0.001, 0.1)) = 0.01
        _ImpactSize ("Impact Width", Range(0, 1)) = 0.3
    }
    SubShader {
        // Dessinée après les solides : elle lit leur profondeur pour son liseré.
        Tags { "RenderType"="Opaque" "Queue"="Transparent-300" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float4 screenPos : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _CrustColor, _DeepColor, _SurfaceColor, _FoamColor, _OutlineColor, _ExplosionColor;
            float2 _FlowDirection;
            float _Speed, _NoiseScale, _Threshold, _Smoothness, _ImpactSize, _OutlineWidth;
            float _WaveHeight, _WaveSpeed;
            float _ExplosionScale, _ExplosionSpeed, _ExplosionFrequency, _ExplosionHeight;
            CBUFFER_END

            // -- OUTILS MATHS (Pour les explosions) --
            float2 hash2(float2 p) {
                return frac(sin(float2(dot(p,float2(127.1,311.7)),dot(p,float2(269.5,183.3))))*43758.5453);
            }
            float rand(float2 p) {
                return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);
            }

            // -- BRUIT SIMPLEX (Pour la lave) --
            float2 hash( float2 p ) {
                p = float2( dot(p,float2(127.1,311.7)), dot(p,float2(269.5,183.3)) );
                return -1.0 + 2.0*frac(sin(p)*43758.5453123);
            }

            float noise( in float2 p ) {
                const float K1 = 0.366025404; 
                const float K2 = 0.211324865; 
                float2 i = floor( p + (p.x+p.y)*K1 );
                float2 a = p - i + (i.x+i.y)*K2;
                float2 o = (a.x>a.y) ? float2(1.0,0.0) : float2(0.0,1.0);
                float2 b = a - o + K2;
                float2 c = a - 1.0 + 2.0*K2;
                float3 h = max( 0.5-float3(dot(a,a), dot(b,b), dot(c,c) ), 0.0 );
                float3 n = h*h*h*h*float3( dot(a,hash(i+0.0)), dot(b,hash(i+o)), dot(c,hash(i+1.0)));
                return dot( n, float3(70.0, 70.0, 70.0) );
            }

            // -- LOGIQUE EXPLOSION --
            float explosionLayer(float2 uv) {
                float2 gridID = floor(uv);
                float2 gridUV = frac(uv);
                float totalExplosion = 0;

                for(int y=-1; y<=1; y++) {
                    for(int x=-1; x<=1; x++) {
                        float2 neighbor = float2(x, y);
                        float2 id = gridID + neighbor;
                        float2 p = hash2(id); 
                        float timeOffset = p.x * 10.0;
                        float t = frac(_Time.y * _ExplosionSpeed * 0.5 + timeOffset);
                        float cycleRand = rand(id + floor(_Time.y * _ExplosionSpeed * 0.5));
                        
                        if(cycleRand > _ExplosionFrequency) {
                            float2 center = neighbor + p; 
                            float dist = length(center - gridUV);
                            float radius = t * 1.5; 
                            float thickness = 0.1 * (1.0 - t); 
                            float ring = smoothstep(radius, radius - thickness, dist);
                            float hole = smoothstep(radius - thickness * 2.0, radius - thickness * 3.0, dist);
                            ring *= (1.0 - hole);
                            ring *= smoothstep(1.0, 0.5, t);
                            totalExplosion += ring;
                        }
                    }
                }
                return totalExplosion;
            }

            v2f vert (appdata v) {
                v2f o;
                o.worldPos = TransformObjectToWorld(v.vertex.xyz);

                // 1. Calcul de l'explosion (Hauteur)
                float2 explodeUV = o.worldPos.xz * _ExplosionScale * 0.2;
                float boom = explosionLayer(explodeUV);

                // 2. Calcul des vagues (Hauteur)
                float wave = sin(o.worldPos.x * 0.9 + _Time.y * _WaveSpeed) * cos(o.worldPos.z * 0.7 + _Time.y * _WaveSpeed * 0.8);
                
                // 3. Application de la hauteur totale (Vague + Explosion)
                v.vertex.y += wave * _WaveHeight + (boom * _ExplosionHeight);

                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.screenPos = ComputeScreenPos(o.pos);
                o.fog = ComputeFogFactorZ0ToFar(-TransformWorldToView(o.worldPos).z);
                return o;
            }

            half4 frag (v2f i) : SV_Target {
                // Croûte sombre qui dérive, fendue de veines : plus la fente est proche, plus elle brûle.
                float2 flow = normalize(_FlowDirection) * _Time.y * _Speed;
                float2 p = i.worldPos.xz * _NoiseScale;
                float2 warp = float2(noise(p * 0.7 + flow * 0.2), noise(p * 0.7 + 17.0 - flow * 0.2)) * 0.35;
                float n = noise(p + warp + flow * 0.35) * 0.7 + noise(p * 2.1 + warp - flow * 0.25) * 0.3;
                float vein = 1.0 - abs(n);
                float broad = noise(p * 0.35 - flow * 0.1) * 0.12;

                float3 col = lerp(_CrustColor.rgb, _DeepColor.rgb, smoothstep(_Threshold - 0.15, _Threshold + 0.1, vein + broad));
                col = lerp(col, _SurfaceColor.rgb * 1.5, smoothstep(_Threshold + 0.1, _Threshold + 0.24, vein + broad));
                col = lerp(col, _OutlineColor.rgb * 1.7, smoothstep(0.93, 1.03, vein + broad) * 0.55);
                col *= 0.9 + 0.1 * sin(_Time.y * 1.4 + n * 6.0);

                // Bulles qui crèvent à la surface.
                float boom = saturate(explosionLayer(i.worldPos.xz * _ExplosionScale * 0.2));
                col = lerp(col, _ExplosionColor.rgb * 1.3, boom * 0.25);

                // Liseré brûlant au contact des roches.
                float sceneZ = LinearEyeDepth(SampleSceneDepth(i.screenPos.xy / i.screenPos.w), _ZBufferParams);
                float diff = sceneZ - i.screenPos.w;
                float edge = step(0.0, diff) * (1.0 - smoothstep(_ImpactSize * 0.4, _ImpactSize * 1.6, diff + n * 0.2));
                col = lerp(col, _FoamColor.rgb * 1.6, edge);

                return half4(MixFog(col, i.fog), 1.0);
            }
            ENDHLSL
        }
    }
}
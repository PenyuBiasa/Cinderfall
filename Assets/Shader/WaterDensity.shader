Shader "Unlit/WaterDensity"
{
    Properties
    {
        _NoiseScale  ("Noise Scale", Float) = 1.4
        _Warp        ("Noise Warp", Float) = 0.6
        _Threshold   ("Threshold", Float) = 0
        _ScrollSpeed ("Noise Scroll Speed", Float) = 1.6
        _Dissolve    ("Dissolve", Float) = 0.3
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "WaterDensity"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _NoiseScale, _Warp, _Threshold, _ScrollSpeed, _Dissolve;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float4 uv  : TEXCOORD0;   // xy = sudut quad, z = umur 0..1, w = seed
                float2 ty  : TEXCOORD1;   // x = tipe (0 aliran, 1 tetes, 3 asap)
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float4 uv  : TEXCOORD0;
                float  ty  : TEXCOORD1;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(i.pos);
                o.uv = i.uv;
                o.ty = i.ty.x;
                return o;
            }

            float h(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vn(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(h(i), h(i + float2(1, 0)), f.x),
                            lerp(h(i + float2(0, 1)), h(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float a = 0.5, s = 0.0;
                for (int k = 0; k < 3; k++) { s += a * vn(p); p *= 2.03; a *= 0.5; }
                return s;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float t = i.uv.z, seed = i.uv.w, ty = i.ty;
                float2 p = i.uv.xy;
                float cut = step(length(p), 1.49);
                float time = _Time.y;

                if (ty < 1.5)
                {
                    // ===== air: untaian memanjang (R = density, G = garis aliran) =====
                    float up = -p.y;
                    p.x *= 1.0 + 0.45 * up;
                    float d = length(float2(p.x, max(abs(p.y) - 0.25, 0.0)));
                    float2 np = float2(p.x * _NoiseScale * 1.4 + seed * 13.0,
                                       p.y * _NoiseScale * 0.35 - time * _ScrollSpeed + seed * 7.0);
                    float n = fbm(np);
                    float wp = ty < 0.5 ? _Warp : _Warp * 0.3;
                    float v = (1.0 - d) + (n - 0.5) * wp - t * _Dissolve + _Threshold;
                    float peak = ty < 0.5 ? 0.2 : 1.2;
                    float dens = clamp(v * 2.5, 0.0, 1.0) * peak * cut;
                    float stk = step(0.8, vn(float2(p.x * 3.0 + seed * 20.0, p.y * 0.35 - time * _ScrollSpeed * 3.0 + seed * 30.0)))
                              * step(seed, 0.12) * step(0.3, v) * (ty < 0.5 ? 1.0 : 0.0);
                    return float4(dens, stk * 0.5 * cut, 0, 0);
                }
                else
                {
                    // ===== asap (B = density) =====
                    float ang = atan2(p.y, p.x);
                    float d = length(p) * (1.0 + 0.2 * sin(ang * 4.0 + seed * 9.0) + 0.1 * sin(ang * 7.0 - seed * 5.0));
                    float n = fbm(p * 1.7 + float2(seed * 10.0, seed * 4.0 - time * 0.6));
                    float v = (1.0 - d) + (n - 0.5) * 0.9 - t * 0.9;
                    float dens = clamp(v * 2.0, 0.0, 1.0) * 0.5 * cut * (1.0 - smoothstep(0.8, 1.0, t));
                    return float4(0, 0, dens, 0);
                }
            }
            ENDHLSL
        }
    }
}
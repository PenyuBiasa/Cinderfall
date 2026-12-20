Shader "Unlit/FireVFX"
{
    Properties
    {
        [HDR] _RimColor   ("Rim",   Color) = (0.9, 0.24, 0.04, 1)
        [HDR] _BodyColor  ("Body",  Color) = (0.8, 0.5, 0.12, 1)
        [HDR] _CoreColor  ("Core",  Color) = (0.55, 0.5, 0.28, 1)
        [HDR] _SparkColor ("Spark", Color) = (1, 0.5, 0.15, 1)
        [HDR] _FlashColor ("Flash", Color) = (1, 0.95, 0.8, 1)

        _NoiseScale  ("Noise Scale", Float)  = 1.6
        _Warp        ("Noise Warp", Float)   = 0.9
        _Threshold   ("Threshold", Float)    = 0
        _Dissolve    ("Dissolve Speed", Float) = 0.85
        _ScrollSpeed ("Noise Scroll Speed", Float) = 1.2

        _Flash   ("Flash (0-1)", Range(0,1)) = 0
        _IsSpark ("Is Spark", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One One      // additive
        ZWrite Off
        Cull Off

        Pass
        {
            Name "FireUnlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _RimColor, _BodyColor, _CoreColor, _SparkColor, _FlashColor;
                float _NoiseScale, _Warp, _Threshold, _Dissolve, _ScrollSpeed, _Flash, _IsSpark;
            CBUFFER_END

            struct Attributes { float4 pos : POSITION; float4 uv : TEXCOORD0; }; // xy=uv, z=age01, w=seed
            struct Varyings   { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.uv = i.uv;
                return o;
            }

            float h(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vn(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(h(i), h(i + float2(1,0)), f.x),
                            lerp(h(i + float2(0,1)), h(i + float2(1,1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float a = 0.5, s = 0.0;
                for (int k = 0; k < 3; k++) { s += a * vn(p); p *= 2.03; a *= 0.5; }
                return s;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = i.uv.z;      // umur 0..1
                float seed = i.uv.w;   // acak per partikel

                // ---- percikan: elips, berkedip, memudar ----
                if (_IsSpark > 0.5)
                {
                    float2 q = (i.uv.xy - 0.5) * 2.0;
                    float e  = step(length(q), 1.0);
                    float fl = step(0.3, frac(seed * 7.0 + _Time.y * 9.0));
                    float3 c = _SparkColor.rgb * e * fl * (1.0 - t * 0.7) * step(t, 0.92) * 1.3;
                    c *= 1.0 + _Flash * 1.5;
                    return half4(c, 1);
                }

                // ---- badan api ----
                float2 p = (i.uv.xy - 0.5) * 3.2;          // -1.6 .. 1.6
                float outer = step(length(p), 1.55);

                p.x *= 1.0 + 0.45 * p.y;                    // bentuk tetesan: menyempit ke atas
                float d = length(p), ang = atan2(p.y, p.x);
                d *= 1.0 + 0.22 * sin(ang * 3.0 + seed * 7.0) + 0.12 * sin(ang * 5.0 - seed * 3.0);

                // noise di-scroll ke atas
                float n = fbm(p * _NoiseScale + float2(seed * 13.0, seed * 7.0 - _Time.y * _ScrollSpeed));

                // bentuk + noise - umur (dissolve) ; flash membuat api sedikit membengkak
                float v = (1.0 - d) + (n - 0.5) * _Warp - t * _Dissolve + _Threshold + _Flash * 0.12;

                float rim  = step(0.0,  v);
                float body = step(0.16, v);
                float core = step(0.34, v);

                float3 col = rim * _RimColor.rgb + body * _BodyColor.rgb + core * _CoreColor.rgb;

                // ---- flash terang saat kena air (HDR -> ikut bloom) ----
                col += (rim * 0.5 + core * 1.0) * _FlashColor.rgb * _Flash;
                col *= 1.0 + _Flash * 1.5;

                return half4(col * outer, 1);
            }
            ENDHLSL
        }
    }
}
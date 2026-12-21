// Tahap 1: tiap partikel menulis density (R = air, G = garis aliran, B = asap)
Shader "Hidden/Cinderfall/WaterDensity"
{
    SubShader
    {
        Pass
        {
            Blend One One
            Cull Off ZWrite Off ZTest Always

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _T, _Ns, _Warp, _Th, _Scr, _Dis;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float3 p : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 p : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.p = v.p;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float vn(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            float fbm(float2 p)
            {
                float a = 0.5, s = 0;
                for (int i = 0; i < 3; i++) { s += a * vn(p); p *= 2.03; a *= 0.5; }
                return s;
            }

            float4 frag(v2f i) : SV_Target
            {
                float t = i.p.x, seed = i.p.y, ty = i.p.z;
                float2 p = i.uv;
                float cut = step(length(i.uv), 1.49);

                if (ty < 1.5) // air
                {
                    float up = -p.y;
                    p.x *= 1 + 0.45 * up;
                    float d = length(float2(p.x, max(abs(p.y) - 0.25, 0)));
                    float2 np = float2(p.x * _Ns * 1.4 + seed * 13, p.y * _Ns * 0.35 - _T * _Scr + seed * 7);
                    float wp = ty < 0.5 ? _Warp : _Warp * 0.3;
                    float v = (1 - d) + (fbm(np) - 0.5) * wp - t * _Dis + _Th;
                    float peak = ty < 0.5 ? 0.2 : 1.2;
                    float dens = saturate(v * 2.5) * peak * cut;
                    float stk = step(0.8, vn(float2(p.x * 3 + seed * 20, p.y * 0.35 - _T * _Scr * 3 + seed * 30)))
                              * step(seed, 0.12) * step(0.3, v) * (ty < 0.5 ? 1 : 0);
                    return float4(dens, stk * 0.5 * cut, 0, 0);
                }

                // asap
                float ang = atan2(p.y, p.x);
                float ds = length(p) * (1 + 0.2 * sin(ang * 4 + seed * 9) + 0.1 * sin(ang * 7 - seed * 5));
                float n = fbm(p * 1.7 + float2(seed * 10, seed * 4 - _T * 0.6));
                float vs = (1 - ds) + (n - 0.5) * 0.9 - t * 0.9;
                float smoke = saturate(vs * 2) * 0.5 * cut * (1 - smoothstep(0.8, 1, t));
                return float4(0, 0, smoke, 0);
            }
            ENDCG
        }
    }
}

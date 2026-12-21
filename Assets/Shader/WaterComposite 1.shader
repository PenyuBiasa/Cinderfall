// Tahap 2: density -> threshold, pita cel, spekular (output premultiplied alpha)
Shader "Hidden/Cinderfall/WaterComposite"
{
    Properties { _MainTex ("Density", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _C0, _C1, _C2;
            float _Ot;

            float3 ToTarget(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return GammaToLinearSpace(c);
                #endif
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, o = _MainTex_TexelSize.xy * 2;
                float4 s = tex2D(_MainTex, uv);
                float4 x1 = tex2D(_MainTex, uv + float2(o.x, 0)), x0 = tex2D(_MainTex, uv - float2(o.x, 0));
                float4 y1 = tex2D(_MainTex, uv + float2(0, o.y)), y0 = tex2D(_MainTex, uv - float2(0, o.y));

                // air (warna dari Inspector dipakai apa adanya dalam ruang sRGB)
                float3 c0 = _C0.rgb, c1 = _C1.rgb, c2 = _C2.rgb;
                float dn = s.r;
                float3 nw = normalize(float3(-float2(x1.r - x0.r, y1.r - y0.r) * 6, 0.35));
                float3 H = normalize(float3(-0.49, 0.59, 1.64));
                float th = 0.42;
                float inside = smoothstep(th, th + 0.015, dn);
                float body = smoothstep(th + _Ot, th + _Ot + 0.015, dn);
                float rimE = smoothstep(th + _Ot + 0.2, th + _Ot + 0.215, dn);
                float deep = smoothstep(0.9, 0.92, dn);
                float3 bc = lerp(lerp(c2, c1, rimE), c1 * 0.8, deep);
                float3 col = lerp(c0, bc, body);
                float a = lerp(0.9 * inside, lerp(0.72, 0.58, rimE), body);
                float hl = max(step(0.97, dot(nw, H)), step(0.3, s.g)) * body;
                col = lerp(col, float3(1, 1, 1), hl);
                a = lerp(a, 0.95, hl);
                float4 water = float4(ToTarget(col) * a, a);

                // asap
                float sd = s.b;
                float3 ns = normalize(float3(-float2(x1.b - x0.b, y1.b - y0.b) * 6, 0.35));
                float sIn = smoothstep(0.3, 0.315, sd);
                float sBody = smoothstep(0.35, 0.365, sd);
                float shade = step(0.35, dot(ns.xy, float2(0.6, -0.8)));
                float shl = step(0.5, dot(ns.xy, float2(-0.6, 0.8)));
                float3 sOut = lerp(c0, float3(0.6, 0.7, 0.88), 0.6);
                float3 sBod = lerp(c2, float3(0.93, 0.97, 1), 0.6);
                float3 sShd = lerp(c1, float3(0.75, 0.84, 0.96), 0.65);
                float3 sc = lerp(sOut, lerp(sBod, sShd, shade), sBody);
                sc = lerp(sc, float3(1, 1, 1), shl * sBody * (1 - shade));
                float sa = sIn * 0.96;
                float4 smk = float4(ToTarget(sc) * sa, sa);

                return smk + water * (1 - smk.a);
            }
            ENDCG
        }
    }
}

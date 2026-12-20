Shader "Unlit/WaterComposite"
{
    Properties
    {
        _DensityTex ("Density", 2D) = "black" {}
        _Px ("Texel", Vector) = (0.001, 0.001, 0, 0)
        _C0 ("Outline", Color) = (0.07, 0.25, 0.55, 1)
        _C1 ("Body", Color) = (0.2, 0.58, 0.95, 1)
        _C2 ("Rim", Color) = (0.62, 0.9, 1, 1)
        _Outline ("Outline Width", Float) = 0.06
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One OneMinusSrcAlpha   // premultiplied
        ZWrite Off
        Cull Off

        Pass
        {
            Name "WaterComposite"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_DensityTex);
            SAMPLER(sampler_DensityTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _Px;
                float4 _C0, _C1, _C2;
                float _Outline;
            CBUFFER_END

            struct Attributes { float3 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings  { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(i.pos);
                o.uv = i.uv;
                return o;
            }

            float4 Samp(float2 uv)
            {
                return saturate(SAMPLE_TEXTURE2D(_DensityTex, sampler_DensityTex, uv));
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float2 o = _Px.xy * 2.0;
                float4 s   = Samp(uv);
                float4 sx1 = Samp(uv + float2(o.x, 0));
                float4 sx0 = Samp(uv - float2(o.x, 0));
                float4 sy1 = Samp(uv + float2(0, o.y));
                float4 sy0 = Samp(uv - float2(0, o.y));

                // ---- air ----
                float dn = s.r;
                float2 gw = float2(sx1.r - sx0.r, sy1.r - sy0.r);
                float3 nw = normalize(float3(-gw * 6.0, 0.35));
                float3 H = normalize(float3(-0.49, 0.59, 0.64) + float3(0, 0, 1));
                float th = 0.42;
                float inside = smoothstep(th, th + 0.015, dn);
                float body   = smoothstep(th + _Outline, th + _Outline + 0.015, dn);
                float rimE   = smoothstep(th + _Outline + 0.2, th + _Outline + 0.215, dn);
                float deep   = smoothstep(0.9, 0.92, dn);
                float3 bc = lerp(_C2.rgb, _C1.rgb, rimE);
                bc = lerp(bc, _C1.rgb * 0.8, deep);
                float3 col = _C0.rgb;
                float a = 0.9 * inside;
                col = lerp(col, bc, body);
                a = lerp(a, lerp(0.72, 0.58, rimE), body);
                float hl = max(step(0.97, dot(nw, H)), step(0.3, s.g)) * body;
                col = lerp(col, float3(1, 1, 1), hl);
                a = lerp(a, 0.95, hl);
                float4 wc = float4(col * a, a);

                // ---- asap ----
                float sd = s.b;
                float2 gs = float2(sx1.b - sx0.b, sy1.b - sy0.b);
                float3 ns = normalize(float3(-gs * 6.0, 0.35));
                float sth = 0.3;
                float sIn = smoothstep(sth, sth + 0.015, sd);
                float sBody = smoothstep(sth + 0.05, sth + 0.065, sd);
                float shade = step(0.35, dot(ns.xy, float2(0.6, -0.8)));
                float shl = step(0.5, dot(ns.xy, float2(-0.6, 0.8)));
                float3 sOut = lerp(_C0.rgb, float3(0.6, 0.7, 0.88), 0.6);
                float3 sBod = lerp(_C2.rgb, float3(0.93, 0.97, 1.0), 0.6);
                float3 sShd = lerp(_C1.rgb, float3(0.75, 0.84, 0.96), 0.65);
                float3 sc = lerp(sOut, lerp(sBod, sShd, shade), sBody);
                sc = lerp(sc, float3(1, 1, 1), shl * sBody * (1.0 - shade));
                float sa = sIn * 0.96;
                float4 smk = float4(sc * sa, sa);

                return smk + wc * (1.0 - smk.a);   // asap di depan air
            }
            ENDHLSL
        }
    }
}
// Procedural sky: gradient, sun and soft clouds. Also lights the world and fills the reflections.
Shader "Game5D/Sky"
{
    Properties
    {
        _Top("Top", Color) = (0.1,0.3,0.7,1) _Horizon("Horizon", Color) = (0.7,0.8,0.9,1) _Ground("Ground", Color) = (0.3,0.35,0.25,1)
        _Sun("Sun colour", Color) = (1,0.9,0.7,1) _Clouds("Clouds", Float) = 1
        _CloudDark("Cloud shade", Color) = (0.52,0.58,0.68,1) _CloudLit("Cloud light", Color) = (1.12,1.08,1.02,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Top, _Horizon, _Ground, _Sun, _CloudDark, _CloudLit; float _Clouds; CBUFFER_END
            float _GameTime;
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float Fbm(float2 p) { float a = 0.5, s = 0; for (int i = 0; i < 7; i++) { s += a * Noise(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 3.1; a *= 0.5; } return s; }
            float4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float h = d.y, sd = saturate(dot(d, _SunDir));
                float3 c = lerp(_Horizon.rgb, _Top.rgb, 1 - pow(1 - saturate(h), 2.6));
                if (_Air.x > 0) c = AirGlow(d, c); else c += _Sun.rgb * (pow(sd, 6) * 0.10 + pow(sd, 90) * 0.35);
                if (_Clouds > 0 && h > 0.01)
                {
                    float2 uv = d.xz / (h + 0.13) * 0.85 + float2(_GameTime * 0.004, 7); float warp = Fbm(uv * 0.7 + 4);
                    float n = Fbm(uv + warp * 0.7), m = smoothstep(0.50, 0.72, n) * smoothstep(0.01, 0.12, h) * _Clouds;
                    float lit = saturate((n - Fbm(uv + warp * 0.7 + _SunDir.xz * 0.16)) * 4 + 0.62);
                    float3 cloud = lerp(_CloudDark.rgb, _CloudLit.rgb, lit) * lerp(1, 0.86, smoothstep(0.7, 0.95, n)) + _Sun.rgb * pow(sd, 8) * 0.35;
                    c = lerp(c, cloud, m * 0.94);
                }
                c += _Sun.rgb * smoothstep(0.99975, 0.99988, sd) * 14 * step(0, h);
                c = lerp(c, _Ground.rgb, smoothstep(0.0, -0.12, h));
                return float4(lerp(c, c * 0.4 + _SkyTint.rgb * 0.6, _SkyTint.a), 1);
            }
            ENDHLSL
        }
    }
}

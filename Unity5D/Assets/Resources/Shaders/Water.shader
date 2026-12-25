// Water with moving ripples, refraction, depth colour, sky reflection and foam at the shore. It moves with the game's time.
Shader "Game5D/Water"
{
    Properties { _Shallow("Shallow", Color) = (0.2,0.7,0.8,1) _Deep("Deep", Color) = (0,0.2,0.35,1) _Foam("Foam", Float) = 0.5 _Ripple("Ripple", Float) = 0.12 _Clear("Clear depth", Float) = 1.6 _NormalMap("Ripples", 2D) = "bump" {} _Mirror("Reflect the scene", Float) = 0 _Puddle("Puddles on a floor", Float) = 0 _Fire("Glow like lava", Float) = 0 _Ice("Frozen", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" } ZWrite On ColorMask RGB Blend One SrcAlpha   // alpha = how much of the floor stays visible (0 for open water)
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Air.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Shallow, _Deep, _NormalMap_ST; float _Foam, _Ripple, _Clear, _Mirror, _Puddle, _Fire, _Ice; CBUFFER_END
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap); float _GameTime;
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float fog : TEXCOORD1; };
            V Vert(float4 p : POSITION) { V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws); o.fog = ComputeFogFactor(o.cs.z); return o; }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float SceneDepth(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r; }
            /// The sky, or what is on the screen in that direction.
            float3 Mirror(float3 ws, float3 r, float noise)
            {
                float3 sky = GlossyEnvironmentReflection(r, 0.06, 1); if (_Mirror <= 0) return sky;
                float len = 0.25, at = 0.1 + noise * 0.25, before = 0;
                [loop] for (int k = 0; k < 18; k++)
                {
                    float3 q = ws + r * at; float2 uv = ComputeNormalizedDeviceCoordinates(q, UNITY_MATRIX_VP); if (any(abs(uv - 0.5) > 0.5)) break;
                    float eye = -TransformWorldToView(q).z, there = LinearEyeDepth(SceneDepth(uv), _ZBufferParams);
                    if (eye > there && eye - there < len * 1.6 + 0.3)
                    {
                        float lo = before, hi = at; [loop] for (int j = 0; j < 4; j++) { float mid = (lo + hi) * 0.5; float3 m = ws + r * mid; float2 u = ComputeNormalizedDeviceCoordinates(m, UNITY_MATRIX_VP); if (-TransformWorldToView(m).z > LinearEyeDepth(SceneDepth(u), _ZBufferParams)) { hi = mid; uv = u; } else lo = mid; }
                        float2 e = smoothstep(0.5, 0.38, abs(uv - 0.5)); return lerp(sky, SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, uv, 0).rgb, e.x * e.y);
                    }
                    before = at; at += len; len *= 1.32;
                }
                return sky;
            }
            float4 Puddles(V i)
            {
                float2 p = i.ws.xz; float m = Noise(p * 0.42) * 0.62 + Noise(p * 1.3) * 0.26 + Noise(p * 5) * 0.12, damp = smoothstep(0.5, 0.6, m), pool = smoothstep(0.6, 0.635, m); clip(damp - 0.004);
                float2 r = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, p * 0.35 + _GameTime * float2(0.02, 0.013))).xy * _Ripple;
                float3 n = normalize(float3(r.x, 1, r.y)), v = GetWorldSpaceNormalizeViewDir(i.ws); float f = (0.02 + 0.98 * pow(1 - saturate(dot(n, v)), 5)) * pool; float3 c = 0;
                [branch] if (f > 0.01) c = Mirror(i.ws, reflect(-v, n), InterleavedGradientNoise(i.cs.xy, 0)) * f;
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws)); c += l.color * l.shadowAttenuation * pow(saturate(dot(n, normalize(l.direction + v))), 700) * 6 * pool;
                float a = AirAt(i.ws, i.fog).a; return float4(c * (1 - a), lerp(lerp(1, 0.55, damp) * (1 - f), 1, a));
            }
            float4 Frag(V i) : SV_Target
            {
                if (_Puddle > 0) return Puddles(i);
                float t = _GameTime; float2 p = i.ws.xz;
                float2 r = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, p * 0.11 + t * float2(0.02, 0.013))).xy + UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, p.yx * 0.27 - t * float2(0.03, 0.021))).xy;
                float3 n = normalize(float3(r.x * _Ripple, 1, r.y * _Ripple)), v = GetWorldSpaceNormalizeViewDir(i.ws);
                float2 uv = GetNormalizedScreenSpaceUV(i.cs); float eye = i.cs.w;
                float2 uv2 = uv + r * 0.02; float d2 = LinearEyeDepth(SampleSceneDepth(uv2), _ZBufferParams); if (d2 < eye) uv2 = uv;
                float depth = max(0, LinearEyeDepth(SampleSceneDepth(uv2), _ZBufferParams) - eye) * max(0.15, v.y), edge = max(0, LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - eye) * max(0.15, v.y);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 light = SampleSH(float3(0, 1, 0)) + l.color * l.shadowAttenuation * saturate(l.direction.y);
                float k = 1 - exp(-depth / _Clear);
                float3 c = lerp(SampleSceneColor(uv2) * lerp(1, _Shallow.rgb, 0.45), lerp(_Shallow.rgb, _Deep.rgb, k) * light * 0.6, saturate(k * 1.25));
                float f = 0.02 + 0.98 * pow(1 - saturate(dot(n, v)), 5);
                c = lerp(c, Mirror(i.ws, reflect(-v, n), InterleavedGradientNoise(i.cs.xy, 0)), saturate(f));
                c += l.color * l.shadowAttenuation * pow(saturate(dot(n, normalize(l.direction + v))), 500) * 5;
                if (_Fire > 0)
                {   // Lava: dark crusts with bright cracks between them.
                    float2 q = p * 0.35 + r * 0.25 + t * float2(0.012, 0.008); float crust = smoothstep(0.25, 0.62, Noise(q) * 0.7 + Noise(q * 3.1) * 0.3);
                    c = lerp(c, lerp(_Shallow.rgb * 1.7, _Deep.rgb * 0.35, crust), _Fire);
                }
                if (_Ice > 0)
                {   // Ice: pale and still, with cracks.
                    float crack = 1 - smoothstep(0.0, 0.05, abs(Noise(p * 0.55) - 0.5)); float3 ice = lerp(float3(0.72, 0.86, 0.95), float3(0.9, 0.96, 1), Noise(p * 1.7)) * light * 0.75 + crack * 0.12 * light;
                    c = lerp(c, ice + Mirror(i.ws, reflect(-v, float3(0, 1, 0)), 0.5) * 0.12, _Ice * 0.94);
                }
                float foam = smoothstep(0.32, 0.05, edge + r.x * 0.25 + 0.06 * sin(t * 1.5 + p.x)) * _Foam * (1 - _Fire) * (1 - _Ice); c = lerp(c, light * 0.85, foam);
                return float4(Air(c, i.ws, i.fog), 0);
            }
            ENDHLSL
        }
    }
}

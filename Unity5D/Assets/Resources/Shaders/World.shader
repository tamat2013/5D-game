// One lit shader for everything solid, in both graphics styles.
// Textures are projected from three sides, so meshes need no UVs. Texture alpha = smoothness (or opacity for leaves).
Shader "Game5D/World"
{
    Properties
    {
        _BaseColor("Color", Color) = (1,1,1,1)
        _BaseMap("Color map", 2D) = "white" {}
        [Normal] _NormalMap("Normal map", 2D) = "bump" {}
        _SandMap("Sand", 2D) = "white" {}
        _RockMap("Rock", 2D) = "white" {}
        _SandColor("Sand colour", Color) = (1,1,1,1)
        _RockColor("Rock colour", Color) = (1,1,1,1)
        _EmissionColor("Emission", Color) = (0,0,0,1)
        _Smoothness("Smoothness", Float) = 0.5
        _Metallic("Metallic", Float) = 0
        _Scale("Texture scale", Vector) = (0.5,0.5,0.5,0)
        _Bump("Normal strength", Float) = 1
        _Rim("Rim light", Float) = 0
        _Local("Object space", Float) = 0
        _Land("Landscape blend", Float) = 0
        _UseUV("Use UVs", Float) = 0
        _Cutoff("Alpha cutoff", Float) = 0
        _Wind("Wind", Float) = 0
        _Trans("Light through leaves", Float) = 0
        _Blade("Grass blade gradient", Float) = 0
        _Reach("Distance where grass shrinks to nothing", Float) = 0
        _Fine("Fine detail up close", Float) = 0
        _Through("Seen through from outside our space", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Air.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST, _EmissionColor, _Scale, _SandColor, _RockColor;
            float _Smoothness, _Metallic, _Bump, _Rim, _Local, _Land, _UseUV, _Cutoff, _Wind, _Trans, _Blade, _Cull, _Reach, _Fine, _Through;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NormalMap); TEXTURE2D(_SandMap); TEXTURE2D(_RockMap);
        float _GameTime, _Shore, _Tide, _Phase, _Veil, _DryW, _DryE, _SideX, _Snow;

        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 tp : TEXCOORD2; float3 tn : TEXCOORD3; float3 uvh : TEXCOORD4; float fog : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };

        V Vert(A v)
        {
            V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
            float3 origin = TransformObjectToWorld(float3(0, 0, 0)); o.ws = TransformObjectToWorld(v.p.xyz); o.n = TransformObjectToWorldNormal(v.n);
            if (_Reach > 0) o.ws = lerp(origin, o.ws, saturate((_Reach - distance(origin, _WorldSpaceCameraPos)) / (_Reach * 0.35)));
            float h = max(0, o.ws.y - origin.y);
            if (_Wind > 0)
            {
                float t = _GameTime * 1.6 + dot(o.ws.xz, float2(0.31, 0.23));
                o.ws.xz += (float2(sin(t), 0.6 * cos(t * 0.8)) + 0.25 * sin(t * 4.3 + o.ws.yz * 3)) * _Wind * h;
            }
            float3x3 m = (float3x3)GetObjectToWorldMatrix(); float3 size = float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
            o.tp = _Local > 0.5 ? v.p.xyz * size : o.ws; o.tn = _Local > 0.5 ? v.n : o.n;
            o.uvh = float3(v.uv, h); o.cs = TransformWorldToHClip(o.ws); o.fog = ComputeFogFactor(o.cs.z);
            return o;
        }

        float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float Noise(float2 p)
        {
            float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
            return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
        }
        /// Reads only the sides that matter: on flat ground that is one read instead of three.
        float4 Tri(TEXTURE2D_PARAM(t, s), float3 p, float3 w)
        {
            float3 dx = ddx(p), dy = ddy(p); float4 c = 0;
            [branch] if (w.x > 0.02) c += SAMPLE_TEXTURE2D_GRAD(t, s, p.zy, dx.zy, dy.zy) * w.x;
            [branch] if (w.y > 0.02) c += SAMPLE_TEXTURE2D_GRAD(t, s, p.xz, dx.xz, dy.xz) * w.y;
            [branch] if (w.z > 0.02) c += SAMPLE_TEXTURE2D_GRAD(t, s, p.xy, dx.xy, dy.xy) * w.z;
            return c;
        }
        float3 TriNormal(float3 p, float3 w, float3 n, float power)
        {
            float3 dx = ddx(p), dy = ddy(p), b = 0;
            [branch] if (w.x > 0.02) { float3 x = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_NormalMap, sampler_BaseMap, p.zy, dx.zy, dy.zy), power); x = float3(x.xy + n.zy, x.z * n.x); b += x.zyx * w.x; }
            [branch] if (w.y > 0.02) { float3 y = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_NormalMap, sampler_BaseMap, p.xz, dx.xz, dy.xz), power); y = float3(y.xy + n.xz, y.z * n.y); b += y.xzy * w.y; }
            [branch] if (w.z > 0.02) { float3 z = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_NormalMap, sampler_BaseMap, p.xy, dx.xy, dy.xy), power); z = float3(z.xy + n.xy, z.z * n.z); b += z.xyz * w.z; }
            return normalize(b);
        }

        /// Leaves only a part of the pixels while the visitor from 4D is outside our space, more of them at the edges.
        void SeeThrough(V i)
        {
            float grain = frac(52.9829189 * frac(dot(floor(i.cs.xy), float2(0.06711056, 0.00583715)))) * 0.999;
            if (_Veil > 0 && _Trans > 0 && _Blade <= 0) clip((distance(i.ws, _WorldSpaceCameraPos) - _Veil) / 1.5 - grain);
            if (_Through * _Phase <= 0) return;
            float edge = 1 - abs(dot(normalize(i.n), GetWorldSpaceNormalizeViewDir(i.ws)));
            clip(lerp(1, 0.16 + 0.6 * edge * edge, _Phase) - grain);
        }

        float4 Colour(V i, out float3 normal)
        {
            normal = normalize(i.n);
            if (_UseUV > 0.5) { float4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvh.xy); clip(c.a - _Cutoff); c.rgb *= _BaseColor.rgb; if (_Fine > 0 && _Blade <= 0) c.rgb *= lerp(float3(0.62, 0.7, 0.72), float3(1.3, 1.18, 0.95), Noise(i.ws.xz * 1.3 + i.ws.y * 1.9)); if (_Blade > 0) c.rgb *= lerp(0.45, 1.25, saturate(i.uvh.y)) * lerp(0.8, 1.2, Noise(i.ws.xz * 0.6)) * lerp(float3(1, 1, 1), float3(1.75, 1.2, 0.9), i.uvh.x); return float4(c.rgb, 1); }
            float3 n = normalize(i.tn), w = pow(abs(n), 6), p = i.tp * _Scale.xyz; w /= w.x + w.y + w.z; w = max(0, w - 0.02); w /= w.x + w.y + w.z;
            float4 c = Tri(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), p, w) * float4(_BaseColor.rgb, 1); float close = _Fine * saturate(1.3 - distance(i.ws, _WorldSpaceCameraPos) / 9);
            if (_Fine > 0) c.rgb *= lerp(0.78, 1.2, Noise(i.tp.xz * 0.9 + i.tp.y * 1.3) * 0.6 + Noise(i.tp.xz * 0.23 + i.tp.y * 0.4) * 0.4);
            [branch] if (close > 0) { float4 grit = Tri(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), p * 5.7, w); c.rgb *= lerp(1, clamp(dot(grit.rgb, float3(0.3, 0.6, 0.1)) * 1.9 + 0.35, 0.55, 1.5), close * 0.55); }
            if (_Bump > 0)
            {
                float3 b = TriNormal(p, w, n, _Bump); [branch] if (close > 0) b = normalize(b + (TriNormal(p * 5.7, w, n, _Bump) - n) * close * 0.6);
                normal = _Local > 0.5 ? TransformObjectToWorldNormal(b) : b;
            }
            if (_Land > 0)
            {
                // Meadow with worn patches, a sandy shore and bare rock on steep slopes.
                float big = Noise(i.ws.xz * 0.07) * 0.6 + Noise(i.ws.xz * 0.31) * 0.4, small = Noise(i.ws.xz * 2.7);
                float4 far = Tri(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), p * 0.21, w) * float4(_BaseColor.rgb, 1);
                c = lerp(c, far, 0.45); c.rgb *= lerp(1, lerp(0.72, 1.25, big), _Land);
                c.rgb = lerp(c.rgb, c.rgb * float3(1.35, 1.12, 0.7), smoothstep(0.55, 0.85, big) * 0.6 * _Land);
                float4 rock = Tri(TEXTURE2D_ARGS(_RockMap, sampler_BaseMap), i.ws * 0.16, w) * float4(_RockColor.rgb, 1), sand = Tri(TEXTURE2D_ARGS(_SandMap, sampler_BaseMap), i.ws * 0.4, w) * float4(_SandColor.rgb, 1);
                float band = Noise(float2(i.ws.y * 0.6 + big * 4, i.ws.y * 0.13)); rock.rgb *= lerp(0.7, 1.12, band) * lerp(0.85, 1.1, Noise(i.ws.xz * 0.19 + i.ws.y * 0.1));
                c = lerp(c, rock, smoothstep(0.86, 0.76, normalize(i.n).y + (small - 0.5) * 0.1) * smoothstep(0.1, 0.6, i.ws.y));
                float4 earth = sand * lerp(float4(0.62, 0.5, 0.38, 1), float4(0.82, 0.7, 0.56, 1), small); c = lerp(c, earth, smoothstep(0.35, 0.65, i.uvh.x + (small - 0.5) * 0.5));
                float shore = smoothstep(_Shore + 0.36, _Shore + 0.12, i.ws.y + (small - 0.5) * 0.2); c = lerp(c, sand, shore);
                float dry = lerp(_DryW, _DryE, smoothstep(-8, 8, i.ws.x - _SideX + (big - 0.5) * 8)); c = lerp(c, sand * float4(0.92, 0.82, 0.7, 1), saturate(dry * 1.25 - (small - 0.5) * 0.4 * dry) * 0.9);
                float wet = smoothstep(_Tide + 0.3, _Tide + 0.03, i.ws.y); c.rgb *= lerp(1, 0.55, wet); c.a = max(c.a, wet);
            }
            return c;
        }
        ENDHLSL

        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            float4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); SeeThrough(i);
                float3 n; float4 c = Colour(i, n); n = normalize(n);
                // In the ice age snow lies on everything that looks up, but not on living things.
                if (_Snow > 0 && (_Local < 0.5 || _Trans > 0)) { float lie = saturate(_Snow * 1.6 - Noise(i.ws.xz * 0.23) * 0.6) * (_Trans > 0 ? 0.72 : smoothstep(0.35, 0.7, n.y + (Noise(i.ws.xz * 1.9) - 0.5) * 0.35)); c = lerp(c, float4(0.86, 0.91, 0.98, 0.35), lie * 0.94); }
                InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.fogCoord = i.fog; d.bakedGI = SampleSH(n); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0; s.albedo = c.rgb; s.alpha = 1; s.occlusion = 1; s.metallic = _Metallic; s.smoothness = saturate(_Smoothness * c.a); s.normalTS = float3(0, 0, 1);
                float rim = pow(1 - saturate(dot(n, d.viewDirectionWS)), 3);
                s.emission = _EmissionColor.rgb + rim * _Rim * (d.bakedGI + 0.15) * lerp(1, c.rgb, 0.5);
                float4 o = UniversalFragmentPBR(d, s);
                if (_Trans > 0)
                {
                    Light l = GetMainLight(d.shadowCoord);
                    o.rgb += c.rgb * float3(1.1, 1.15, 0.5) * l.color * l.shadowAttenuation * _Trans * (0.35 * saturate(-dot(n, l.direction)) + pow(saturate(-dot(d.viewDirectionWS, l.direction)), 3));
                }
                o.rgb = Air(o.rgb, i.ws, i.fog); return float4(o.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Shadow" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertS
            #pragma fragment FragS
            #pragma multi_compile_instancing
            float3 _LightDirection;
            V VertS(A v) { V o = Vert(v); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, _LightDirection))); return o; }
            float4 FragS(V i) : SV_Target { if (_UseUV > 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvh.xy).a - _Cutoff); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Depth" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragD
            #pragma multi_compile_instancing
            float4 FragD(V i) : SV_Target { SeeThrough(i); if (_UseUV > 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvh.xy).a - _Cutoff); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragN
            #pragma multi_compile_instancing
            float4 FragN(V i) : SV_Target { SeeThrough(i); if (_UseUV > 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvh.xy).a - _Cutoff); return float4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
}

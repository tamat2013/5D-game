// Sunbeams between the trees (realistic style): one full-screen triangle that gathers open sky on the way to the sun.
Shader "Game5D/Shafts"
{
    Properties { _Power("Power", Float) = 0.4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+50" "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off Blend One One ColorMask RGB
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Air.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Power; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 sun : TEXCOORD0; };
            V Vert(float4 p : POSITION)
            {
                V o; float ahead = saturate(dot(_SunDir, -UNITY_MATRIX_V[2].xyz) * 1.6 - 0.35);
                o.sun = float3(ComputeNormalizedDeviceCoordinates(_WorldSpaceCameraPos + _SunDir * 100, UNITY_MATRIX_VP), ahead);
                o.cs = ahead > 0 ? float4(p.xy, 0.5, 1) : float4(0, 0, 0, -1); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.cs), to = i.sun.xy - uv; float aspect = _ScreenParams.x / _ScreenParams.y, away = length(to * float2(aspect, 1));
                float near = saturate(1 - away / 1.15); if (near <= 0) return 0;
                to *= min(1, 0.75 / max(away, 1e-3)); float sum = 0, jitter = InterleavedGradientNoise(i.cs.xy, 0);
                [loop] for (int k = 0; k < 14; k++) { float2 q = uv + to * (k + jitter) / 14; sum += (1 - k / 20.0) * step(0.985, 1 - SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, q, 0).r * 4) * step(abs(q.x - 0.5), 0.5) * step(abs(q.y - 0.5), 0.5); }
                return float4(_AirSun.rgb * (sum / 14) * near * near * i.sun.z * _Power, 0);
            }
            ENDHLSL
        }
    }
}

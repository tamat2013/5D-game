// Air between the camera and things: plain fog in the fun style; in the realistic style a haze that lies low and glows towards the sun.
#ifndef GAME5D_AIR
#define GAME5D_AIR
float4 _Air, _AirColor, _AirSun, _SkyTint; float3 _SunDir;   // _Air: density at the ground (0 = plain fog), falloff with height, glow
float3 AirGlow(float3 dir, float3 base) { float s = saturate(dot(dir, _SunDir)); return base + _AirSun.rgb * (pow(s, 5) * 0.42 + pow(s, 60) * 0.5) * _Air.z; }
/// rgb = colour of the air, a = how much of it covers the thing
float4 AirAt(float3 ws, float fog)
{
    if (_Air.x <= 0) return float4(unity_FogColor.rgb, 1 - saturate(ComputeFogIntensity(fog)));
    float3 v = ws - _WorldSpaceCameraPos; float d = length(v), y = v.y * _Air.y; v /= max(d, 1e-4);
    float thick = _Air.x * exp(-max(0, _WorldSpaceCameraPos.y) * _Air.y) * d * (abs(y) < 0.01 ? 1 : (1 - exp(-y)) / y);
    float3 c = AirGlow(v, _AirColor.rgb); return float4(lerp(c, c * 0.4 + _SkyTint.rgb * 0.6, _SkyTint.a), 1 - exp(-thick));
}
float3 Air(float3 c, float3 ws, float fog) { float4 a = AirAt(ws, fog); return lerp(c, a.rgb, a.a); }
#endif

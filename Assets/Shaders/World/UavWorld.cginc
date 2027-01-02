// Shared by all shaders of the world: sun, sky, haze, rain and snow.
// The values come from Assets/Scripts/Environment/SkyLighting.cs (light) and WeatherEffects.cs (weather).
#ifndef UAV_WORLD_INCLUDED
#define UAV_WORLD_INCLUDED
#include "UnityCG.cginc"

half4 _UavSkyColor, _UavHorizonColor, _UavGroundColor, _UavSunColor, _UavHazeSun;
half4 _UavAmbientUp, _UavAmbientDown, _UavShadowColor;
float4 _UavSunDirection;    // towards the sun
float4 _UavHaze;            // x = haze per metre
half4 _UavWeather;          // x = wet, y = snow, z = night lights, w = falling rain
float4 _UavWorldOrigin;     // xz = place of this scene in the world
float4 _UavWindMove;        // xz = wind (m/s), w = time
float4 _UavCloudOffset;     // x = way of the clouds in the sky, y = strength of the cloud shadows, zw = place of the cloud shadows
half4 _UavCloudColor;       // a = how much of the sky is covered
sampler2D _UavDetail;       // r = grass, g = earth, b = rock, a = clouds

// Colour of the sky just above the horizon in this direction. The haze has the same colour, so land and sky meet softly.
half3 UavHorizon(half3 direction) {
    half towards = saturate(dot(normalize(half3(direction.x, 0.08, direction.z)), _UavSunDirection.xyz) * 0.5 + 0.5);
    towards *= towards; towards *= towards;
    return lerp(_UavHorizonColor.rgb, _UavHazeSun.rgb, towards * towards * _UavHazeSun.a);
}
half3 UavSky(half3 direction) {
    half up = saturate(direction.y);
    half clear = 1 - up; clear *= clear; clear *= clear;
    return lerp(_UavSkyColor.rgb, UavHorizon(direction), clear);
}
// What a window or water shows: sky, and below the horizon dark land. "Edge" is the height of far buildings and trees.
half3 UavMirror(half3 direction, half edge) {
    half3 sky = UavSky(direction);
    half land = saturate((edge - direction.y) * 14);
    half3 dark = lerp(_UavGroundColor.rgb * 0.62, _UavHorizonColor.rgb, 0.22);
    return lerp(sky, dark, land * 0.85);
}
half3 UavSun(half3 normal) { return _UavSunColor.rgb * saturate(dot(normal, _UavSunDirection.xyz)); }
half3 UavAmbient(half3 normal) { return lerp(_UavAmbientDown.rgb, _UavAmbientUp.rgb, normal.y * 0.5 + 0.5); }
half3 UavLight(half3 normal) { return UavSun(normal) + UavAmbient(normal); }
half3 UavLight(half3 normal, half sunShade) { return UavSun(normal) * sunShade + UavAmbient(normal); }
// Large soft shadows of the clouds that move over the land. 1 = full sun. Only for fragment programs.
half UavSunShade(float2 place) {
    half cloud = tex2D(_UavDetail, place * 0.00042 + _UavCloudOffset.zw).a;
    return 1 - _UavCloudOffset.y * saturate((cloud - 0.50) * 5);
}
half UavHazeAmount(float3 world) {
    float3 way = world - _WorldSpaceCameraPos;
    // The haze is thinner high above the ground.
    float height = max(0, (world.y + _WorldSpaceCameraPos.y) * 0.5);
    return 1 - exp(-length(way) * _UavHaze.x / (1 + height * _UavHaze.y));
}
half3 UavHazed(half3 colour, float3 world) {
    return lerp(colour, UavHorizon(normalize(world - _WorldSpaceCameraPos)), UavHazeAmount(world));
}
float2 UavPlace(float3 world) { return world.xz + _UavWorldOrigin.xz; }
half UavCloudNoise(float2 place) { return tex2D(_UavDetail, place).a; }
// Snow lies on everything that looks upwards; the noise makes a natural edge.
half UavSnow(half3 normal, half noise) {
    return saturate(_UavWeather.y * 2.2 - noise * 1.1) * saturate(normal.y * 3 - 1.35);
}
half3 UavSnowColour(half3 normal) { return half3(0.86, 0.89, 0.94) * UavLight(normal); }
// Windows at night. "lamp" is the value of the room in the wall picture; every floor of every house switches on another part of its rooms.
half UavLitRoom(half lamp, float3 world) {
    float3 house = float3(floor((world.y - 4) / 3.2), floor(UavPlace(world) / 80 + 0.5));
    half off = 0.24 + 0.56 * frac(sin(dot(house, float3(12.9898, 78.233, 37.719))) * 43758.5453);
    return saturate((lamp - off) * 5) * (0.45 + 0.55 * lamp);
}
// Trees: real models near the camera, pictures farther away, and nothing beyond the range.
float _UavTreeNear, _UavTreeRange;
float _UavTreesLess;        // share of the trees that TREES in the settings file takes away
// high: height above the foot, way to the trunk (x, z), mark (0 to 0.5 real tree, 1 to 1.5 picture, see TreeShapes.Mark). Returns 0 for a tree that is not shown.
float UavTree(inout float3 world, float4 high, float own, out float way) {
    float3 foot = world - mul((float3x3)unity_ObjectToWorld, float3(high.y, high.x, high.z));
    way = distance(foot, _WorldSpaceCameraPos);
    float range = _UavTreeRange > 0 ? _UavTreeRange : 100000, near = own > 0 ? own : _UavTreeNear > 0 ? _UavTreeNear : 90000;
    world.y = lerp(world.y, foot.y, saturate((way / range - 0.80) * 5));
    return high.w > 0.5 ? step(near, way) * step(way, range) : step(way, near) * (high.w * 2 < 1 - _UavTreesLess ? 1 : 0);
}
#endif

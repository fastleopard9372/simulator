// Simple crowns of trees far away, behind the pictures of trees. Everything is calculated in the points, so they cost very little.
// They grow out of the ground where the pictures of trees end, and sink into it at the end of their own range.
Shader "UAV Simulator/World/Far Trees" {
    Properties { _Tint ("Tint", Color) = (1, 1, 1, 1) }
    SubShader {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            half4 _Tint;
            float _UavCrownRange;           // from WorldStreamer.cs
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 high : TEXCOORD0; fixed4 color : COLOR; };       // high.x = height above the ground
            struct v2f { float4 position : SV_POSITION; half4 colour : TEXCOORD0; };
            v2f vert (appdata v) {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float way = distance(world, _WorldSpaceCameraPos);
                float pictures = _UavTreeRange > 0 ? _UavTreeRange : 600, end = _UavCrownRange > 0 ? _UavCrownRange : 100000;
                float grown = saturate((way / pictures - 0.70) * 4) * saturate((1 - way / end) * 8);
                world.y -= (1 - grown) * (v.high.x + 6);               // 6 m under the ground is also under the river
                half3 normal = normalize(UnityObjectToWorldNormal(v.normal)), view = normalize(world - _WorldSpaceCameraPos);
                half sun = saturate(dot(normal, _UavSunDirection.xyz) * 0.62 + 0.38), through = saturate(dot(view, _UavSunDirection.xyz));
                half3 light = _UavSunColor.rgb * (sun + through * through * 0.35) + UavAmbient(normal);
                half3 colour = v.color.rgb * _Tint.rgb * light * (1 - _UavWeather.x * 0.18);
                colour = lerp(colour, UavSnowColour(half3(0, 1, 0)) * lerp(0.62, 1, v.color.g * 2), saturate(_UavWeather.y * 1.5) * saturate(normal.y * 0.8 + 0.30));
                o.position = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.colour = half4(lerp(colour, UavHorizon(view), UavHazeAmount(world)), 1);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return i.colour; }
            ENDCG
        }
    }
}

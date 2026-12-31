// Rain and snow. All drops are one mesh; this program moves them in a box around the camera and
// stretches them along their way, so fast flight makes long lines that come from the front.
Shader "UAV Simulator/World/Falling" {
    Properties {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Width ("Radius in metres", Float) = 0.004
        _Strength ("Strength", Range(0, 1)) = 0.35
        _Exposure ("Exposure time in seconds", Float) = 0.02
        _Swirl ("Sideways movement in metres", Float) = 0
        [HideInInspector] _Box ("Box", Vector) = (20, 14, 20, 0)
    }
    SubShader {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+50" "IgnoreProjector" = "True" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            half4 _Color;
            float _Width, _Strength, _Exposure, _Swirl, _Amount;
            float4 _Box, _Moved, _Speed;
            struct appdata { float4 vertex : POSITION; float2 corner : TEXCOORD0; float2 number : TEXCOORD1; };
            struct v2f { float4 position : SV_POSITION; half2 corner : TEXCOORD0; half4 color : COLOR; };
            v2f vert (appdata v) {
                v2f o;
                float3 place = frac(v.vertex.xyz + (_Moved.xyz - _WorldSpaceCameraPos) / _Box.xyz) * _Box.xyz - _Box.xyz * 0.5;
                float turn = _UavWindMove.w * (0.8 + v.number.y) + v.number.y * 40;
                place.xz += float2(sin(turn), cos(turn * 0.83)) * _Swirl;
                float way = length(place);
                float size = max(_Width * (0.7 + 0.6 * v.number.y), way * 0.0011);         // never thinner than a pixel
                float3 along = _Speed.xyz * _Exposure * 0.5; float far = max(0.0001, length(along));
                float3 direction = along / far;
                float3 side = cross(direction, place / max(0.01, way)); side /= max(0.05, length(side));
                place += (along + direction * size) * v.corner.y + side * size * v.corner.x;
                o.position = mul(UNITY_MATRIX_VP, float4(place + _WorldSpaceCameraPos, 1));
                o.corner = v.corner;
                float3 room = abs(place) / (_Box.xyz * 0.5);
                float seen = saturate((way - 0.35) * 2) * saturate((1 - max(room.x, max(room.y, room.z))) * 5) * step(v.number.x, _Amount);
                // Light from the sky; a thin drop far away covers only a part of the pixel.
                half3 light = _UavAmbientUp.rgb * 0.75 + _UavHorizonColor.rgb * 0.45;
                o.color = half4(light * _Color.rgb, seen * _Strength * saturate(_Width / size + 0.25));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                half2 c = i.corner * i.corner;
                return fixed4(i.color.rgb, i.color.a * saturate(1.25 * (1 - c.x)) * saturate(1.5 * (1 - c.y)));
            }
            ENDCG
        }
    }
}

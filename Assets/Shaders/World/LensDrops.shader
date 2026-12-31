// Drops of water on the lens of the aircraft camera. Each one shows the surroundings upside down, out of focus.
Shader "UAV Simulator/World/Lens Drops" {
    Properties {
        _Size ("Radius (part of the picture height)", Float) = 0.022
        _Strength ("Strength", Range(0, 1)) = 0.5
    }
    SubShader {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+80" "IgnoreProjector" = "True" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Always
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            float _Size, _Strength;
            float4 _Stream;         // x = time, y = speed ahead, z = amount, w = width / height of the screen
            struct appdata { float4 vertex : POSITION; float2 corner : TEXCOORD0; float2 number : TEXCOORD1; };
            struct v2f { float4 position : SV_POSITION; half2 corner : TEXCOORD0; half alpha : TEXCOORD1; };
            v2f vert (appdata v) {
                v2f o;
                float life = _Stream.x * (0.6 + 0.8 * v.number.y) + v.vertex.z * 17;
                float round = floor(life), age = life - round;
                // A new place for every new drop.
                float2 start = frac(v.vertex.xy + round * float2(0.618, 0.414)) * 2 - 1;
                float2 way = lerp(float2(0, -0.12 - 0.35 * v.number.y), start * 0.55, saturate(_Stream.y)) * age * age * (0.5 + saturate(_Stream.y) * 1.6);
                float size = _Size * (0.35 + 1.1 * v.number.y * v.number.y) * saturate(age * 30);
                float2 stretch = 1 + abs(way) * 0.6;
                float2 place = start * 1.05 + way + v.corner * size * stretch * float2(2 / _Stream.w, 2);
                o.position = float4(place.x, place.y * _ProjectionParams.x, UNITY_NEAR_CLIP_VALUE * 0.5 + 0.25, 1);
                if (v.number.x > _Stream.z) o.position = float4(9, 9, 0, 1);
                o.corner = v.corner;
                o.alpha = _Strength * saturate((1 - age) * 3);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                half r = dot(i.corner, i.corner);
                // The lower part of a drop shows the sky, the upper part the ground.
                half3 colour = lerp(_UavSkyColor.rgb * 0.5 + _UavHorizonColor.rgb * 0.5, _UavGroundColor.rgb * 0.75, saturate(i.corner.y * 0.9 + 0.5));
                colour *= 1.1 - 0.55 * r * r;
                return fixed4(colour, i.alpha * saturate((1 - r) * 2.2));
            }
            ENDCG
        }
    }
}

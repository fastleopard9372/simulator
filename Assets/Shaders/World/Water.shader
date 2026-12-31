// River, lake, ponds and pools: mirrors sky and the dark edge of the land, with small waves from the wind.
Shader "UAV Simulator/World/Water" {
    Properties {
        _Deep ("Colour of the water", Color) = (0.055, 0.135, 0.145, 1)
        _Waves ("Waves", Range(0, 1)) = 0.35
    }
    SubShader {
        Tags { "RenderType" = "Water" "Queue" = "Geometry+2" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            half4 _Deep;
            half _Waves;
            struct v2f { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert (float4 vertex : POSITION) {
                v2f o;
                o.position = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                float2 place = UavPlace(i.world);
                float3 way = i.world - _WorldSpaceCameraPos;
                half3 view = normalize(way);
                half calm = saturate(1.2 - length(way) * 0.0009);
                float time = _UavWindMove.w;
                half2 a = tex2D(_UavDetail, place * 0.021 + time * float2(0.011, 0.007)).ga - 0.5;
                half2 b = tex2D(_UavDetail, place * 0.083 - time * float2(0.017, -0.013)).ag - 0.5;
                half2 c = tex2D(_UavDetail, place * 0.61 + time * float2(0.21, 0.17)).gb - 0.5;
                half strength = _Waves * (0.35 + 0.16 * min(length(_UavWindMove.xz), 6));
                half2 slope = (a * 0.35 + b * 0.42) * strength * calm + c * _UavWeather.w * 0.16 * saturate(1.2 - length(way) * 0.02);
                half3 normal = normalize(half3(slope.x, 1, slope.y));
                half3 mirror = reflect(view, normal); mirror.y = abs(mirror.y);
                half facing = saturate(1 + dot(view, normal));
                half fresnel = 0.04 + 0.96 * facing * facing * facing * facing * facing;
                half edge = 0.10 + UavCloudNoise(normalize(mirror.xz + 0.0001) * 0.9 + place * 0.0004) * 0.24;
                half3 colour = lerp(_Deep.rgb * (UavLight(half3(0, 1, 0)) + 0.15), UavMirror(mirror, edge), saturate(fresnel + 0.10));
                half glint = saturate(dot(mirror, _UavSunDirection.xyz)); glint *= glint; glint *= glint; glint *= glint; glint *= glint; glint *= glint; glint *= glint;
                colour += _UavSunColor.rgb * glint * 1.2;
                return fixed4(UavHazed(colour, i.world), 1);
            }
            ENDCG
        }
    }
}

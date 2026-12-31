// Streets, pavements, lawns, roofs and the airfield. Rain makes the ground dark and fills puddles; snow leaves the road lanes thinner.
Shader "UAV Simulator/World/City Ground" {
    Properties {
        _MainTex ("Colour", 2D) = "white" {}
        _Grain ("Fine grain", Range(0, 1)) = 0.5
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Pass {
            Offset -1, -8               // streets lie only a few centimetres above the land
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            sampler2D _MainTex;
            half _Grain;
            half4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half4 normal : TEXCOORD2;      // w = 1 on the road
                fixed4 color : COLOR;
            };
            v2f vert (appdata v) {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = half4(UnityObjectToWorldNormal(v.normal), step(abs(v.vertex.y - 0.03), 0.06));
                o.color = v.color * _Tint;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                float2 place = UavPlace(i.world);
                half3 normal = normalize(i.normal.xyz);
                half large = UavCloudNoise(place * 0.011);
                half3 grain = tex2D(_UavDetail, place * 0.31).rgb;
                half way = distance(i.world, _WorldSpaceCameraPos);
                half pores = tex2D(_UavDetail, place * 1.7).g - 0.5;            // for a camera standing on the ground
                half3 albedo = tex2D(_MainTex, i.uv).rgb * i.color.rgb;
                albedo *= 0.88 + 0.24 * large;
                albedo *= 1 + _Grain * ((grain.b - 0.5) * saturate(1 - way * 0.02) + pores * 1.5 * saturate(1.25 - way * 0.3));
                half flat = saturate(normal.y * 4 - 3);
                half wet = _UavWeather.x * flat;
                half pool = saturate((UavCloudNoise(place * 0.031) - 0.60) * 4.5 + wet * 1.2 - 1) * wet;
                albedo *= 1 - _UavWeather.x * 0.38;
                half3 colour = albedo * UavLight(normal, UavSunShade(place));
                half3 view = normalize(i.world - _WorldSpaceCameraPos);
                half ripple = (tex2D(_UavDetail, place * 0.9 + _UavWindMove.w * float2(0.31, 0.23)).g - 0.5) * _UavWeather.w;
                half3 mirror = reflect(view, normalize(normal + half3(ripple, 0, ripple) * 0.10));
                half facing = saturate(1 + dot(view, normal));
                half fresnel = facing * facing; fresnel *= fresnel;
                half amount = wet * (0.04 + 0.50 * fresnel) + pool * (0.07 + 0.48 * fresnel);
                colour = lerp(colour, UavMirror(mirror, 0.05 + large * 0.2), saturate(amount));
                half snow = UavSnow(normal, lerp(large, grain.g, 0.35)) * (1 - i.normal.w * saturate(1.05 - _UavWeather.y * 0.45 + (grain.g - 0.5)));
                colour = lerp(colour, UavSnowColour(normal) * (0.93 + 0.14 * large), snow);
                return fixed4(UavHazed(colour, i.world), 1);
            }
            ENDCG
        }
    }
}

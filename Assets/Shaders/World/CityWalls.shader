// Buildings, cars and street furniture. Colour picture + data picture (red/green = relief, blue = glass and window lights).
Shader "UAV Simulator/World/City Walls" {
    Properties {
        _MainTex ("Colour", 2D) = "white" {}
        [NoScaleOffset] _DataTex ("Relief (RG), glass and light (B)", 2D) = "gray" {}
        _Relief ("Relief", Range(0, 2)) = 1
        _Mirror ("Glass reflection", Range(0, 1)) = 0.42
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            sampler2D _MainTex, _DataTex;
            half _Relief, _Mirror;
            half4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                fixed4 color : COLOR;
            };
            v2f vert (appdata v) {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color * _Tint;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                half3 albedo = tex2D(_MainTex, i.uv).rgb * i.color.rgb;
                half3 data = tex2D(_DataTex, i.uv).rgb;
                half glass = saturate(data.b * 2.2);
                half lamp = saturate(data.b * 2 - 1);
                // A facade has 4 x 4 rooms of 3.2 m. Below it in the picture are shops, signs and cars, which are always lit.
                float inFloor = frac((frac(i.uv.y * 4) * 1024 - 32) / 240);
                half shine = i.uv.y < 0.25 ? lamp : UavLitRoom(lamp, i.world + float3(0, 1.6 - inFloor * 3.2, 0));
                half3 normal = normalize(i.normal);
                half3 side = half3(-normal.z, 0, normal.x);
                normal = normalize(normal + (side * (data.r - 0.5) + half3(0, data.g - 0.5, 0)) * 2 * _Relief * saturate(1.2 - abs(normal.y) * 1.2));
                half noise = UavCloudNoise(UavPlace(i.world) * 0.06 + i.world.y * 0.03);
                half wet = _UavWeather.x * (1 - glass);
                albedo *= 1 - wet * 0.28;
                half3 colour = albedo * UavLight(normal, UavSunShade(UavPlace(i.world)));
                half3 view = normalize(i.world - _WorldSpaceCameraPos);
                half3 mirror = reflect(view, normal + (noise - 0.5) * 0.05);
                half facing = saturate(1 + dot(view, normal));
                half fresnel = facing * facing; fresnel *= fresnel;
                half amount = glass * lerp(_Mirror, 0.95, fresnel) * (1 - shine * 0.55);
                amount = max(amount, wet * saturate(normal.y * 2 - 0.9) * (0.10 + 0.6 * fresnel));
                colour = lerp(colour, UavMirror(mirror, 0.02 + noise * 0.16), amount);
                half glint = saturate(dot(mirror, _UavSunDirection.xyz)); glint *= glint; glint *= glint; glint *= glint; glint *= glint; glint *= glint; glint *= glint;
                colour += _UavSunColor.rgb * glint * amount * 1.6;
                half snow = UavSnow(normal, noise);
                colour = lerp(colour, UavSnowColour(normal), snow);
                colour += shine * _UavWeather.z * (albedo * 1.6 + half3(0.42, 0.33, 0.20)) * (0.55 + noise * 0.7);
                return fixed4(UavHazed(colour, i.world), 1);
            }
            ENDCG
        }
    }
}

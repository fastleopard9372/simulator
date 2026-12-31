// Fields, forests and mountains: one large colour picture of the land, fine detail close by, relief for the far mountains.
Shader "UAV Simulator/World/Land" {
    Properties {
        _MainTex ("Colour of the land from above", 2D) = "white" {}
        [NoScaleOffset] _ReliefTex ("Relief of the whole world", 2D) = "gray" {}
        _Area ("Picture area: west, south, size", Vector) = (-10200, -10200, 20480, 0)
        _World ("World area: west, south, size", Vector) = (-10200, -10200, 20480, 0)
    }
    SubShader {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            sampler2D _MainTex, _ReliefTex;
            float4 _Area, _World;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f {
                float4 position : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 haze : TEXCOORD3;
            };
            v2f vert (appdata v) {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float2 place = UavPlace(o.world);
                o.uv = float4((place - _Area.xy) / _Area.z, (place - _World.xy) / _World.z);
                o.normal = v.normal;
                o.haze = half4(UavHorizon(normalize(o.world - _WorldSpaceCameraPos)), UavHazeAmount(o.world));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                float2 place = UavPlace(i.world);
                half way = distance(i.world, _WorldSpaceCameraPos);
                half3 relief = tex2D(_ReliefTex, i.uv.zw).rgb * 2 - 1;
                half3 normal = normalize(lerp(normalize(i.normal), relief.xzy, saturate(way * 0.0011 - 0.25)));
                half3 albedo = tex2D(_MainTex, i.uv.xy).rgb;
                half4 close = tex2D(_UavDetail, place * 0.23);
                half4 middle = tex2D(_UavDetail, place * 0.029 + 0.37);
                half3 blades = tex2D(_UavDetail, place * 1.13 + 0.61).rgb;        // for a camera standing on the ground
                half steep = saturate((0.86 - normal.y) * 6);
                half earth = saturate((albedo.r - albedo.g) * 14 + 0.25);
                half fine = lerp(lerp(close.r, close.g, earth), close.b, steep) - 0.5;
                half finest = lerp(lerp(blades.r, blades.g, earth), blades.b, steep) - 0.5;
                half broad = lerp(lerp(middle.r, middle.g, earth), middle.b, steep) - 0.5;
                albedo *= 1 + finest * 0.75 * saturate(1.2 - way * 0.25) + fine * 1.25 * saturate(1.15 - way * 0.007) + broad * 0.75 * saturate(1.3 - way * 0.0012);
                albedo *= 1 - _UavWeather.x * 0.26;
                half3 colour = albedo * UavLight(normal, UavSunShade(place));
                half cover = saturate(_UavWeather.y * 2.1 - middle.a * 0.9 - close.a * 0.25) * saturate(normal.y * 3.4 - 1.9);
                colour = lerp(colour, UavSnowColour(normal) * (0.95 + 0.10 * middle.a), cover);
                return fixed4(lerp(colour, i.haze.rgb, i.haze.a), 1);
            }
            ENDCG
        }
    }
}

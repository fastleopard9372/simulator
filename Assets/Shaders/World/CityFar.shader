// Simple city blocks far away: wall strips and the picture of the block from above. Opacity of the picture = glass and window lights.
Shader "UAV Simulator/World/City Far" {
    Properties { _MainTex ("Colour (RGB) Glass and light (A)", 2D) = "white" {} }
    SubShader {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass {
            Offset -1, -8               // streets lie only a few centimetres above the land
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 sun : TEXCOORD1;
                half3 sky : TEXCOORD6;
                half4 haze : TEXCOORD2;        // colour and amount
                half4 mirror : TEXCOORD3;      // colour and amount
                half4 cover : TEXCOORD4;       // snow colour and amount
                float4 place : TEXCOORD5;      // w = 1 where the windows are too small to be seen one by one
                fixed4 color : COLOR;
            };
            v2f vert (appdata v) {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                half3 normal = UnityObjectToWorldNormal(v.normal);
                half3 view = normalize(world - _WorldSpaceCameraPos);
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                half dark = 1 - _UavWeather.x * 0.25;
                o.sun = UavSun(normal) * dark;
                o.sky = UavAmbient(normal) * dark;
                o.haze = half4(UavHorizon(view), UavHazeAmount(world));
                half facing = saturate(1 + dot(view, normal));
                // The river looks like in Water.shader: dark blue green, a mirror only at a low angle. Windows mirror always.
                half water = step(0.5, normal.y) * v.color.a, low = facing * facing * facing;
                o.mirror = half4(UavMirror(reflect(view, normal), 0.10 + 0.14 * water), lerp(lerp(0.42, 0.9, low), 0.14 + 0.96 * low * facing * facing, water));
                o.cover = half4(UavSnowColour(normal), saturate(_UavWeather.y * 1.7 - 0.25) * saturate(normal.y * 3 - 1.35));
                o.place = float4(world, (1 - water) * saturate(distance(world, _WorldSpaceCameraPos) * 0.0011 - 0.6));
                o.color = v.color; o.color.rgb *= lerp(half3(1, 1, 1), half3(0.30, 0.55, 0.61), water);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                fixed4 picture = tex2D(_MainTex, i.uv);
                half noise = UavCloudNoise(UavPlace(i.place.xyz) * 0.006);
                half3 colour = picture.rgb * i.color.rgb * (i.sun * UavSunShade(UavPlace(i.place.xyz)) + i.sky) * (0.92 + 0.16 * noise);
                // Walls and the river: 0.5 = glass, 1 = light at night. Pictures from above (vertex opacity 0): light of the street lamps.
                half rooms = lerp(UavLitRoom(saturate(picture.a * 2 - 1), i.place.xyz), saturate(picture.a - 0.12) * 0.55, i.place.w);
                half shine = lerp(picture.a, rooms, i.color.a);
                colour = lerp(colour, i.mirror.rgb, i.color.a * saturate(picture.a * 2.2) * i.mirror.a * (1 - shine * 0.55));
                colour = lerp(colour, i.cover.rgb, i.cover.a * saturate(0.55 + noise));
                colour += shine * _UavWeather.z * half3(0.62, 0.48, 0.30);
                return fixed4(lerp(colour, i.haze.rgb, i.haze.a), 1);
            }
            ENDCG
        }
    }
}

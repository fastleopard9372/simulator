// Trees, bushes, hedges and grass. They move in the wind and get white in snow.
// Trees far away are pictures; they grow out of the ground at the edge of the visible range, so they never jump into view.
Shader "UAV Simulator/World/Foliage" {
    Properties {
        _MainTex ("Leaves (RGB) Opacity (A)", 2D) = "white" {}
        _Cutoff ("Opacity limit", Range(0.05, 0.9)) = 0.42
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Near ("Real trees up to this distance (0 = from the graphics level)", Float) = 0
    }
    SubShader {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "DisableBatching" = "True" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UavWorld.cginc"
            sampler2D _MainTex;
            half _Cutoff;
            float _Near;
            half4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 high : TEXCOORD1; fixed4 color : COLOR; };
            struct v2f {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 light : TEXCOORD1;       // w = opacity limit
                half4 haze : TEXCOORD2;
                half4 cover : TEXCOORD3;
                float3 way : TEXCOORD4;        // from the camera
            };
            v2f vert (appdata v) {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                float way, shown = UavTree(world, v.high, _Near, way);
                float swing = sin(_UavWindMove.w * 1.7 + world.x * 0.21 + world.z * 0.17) + 0.45 * sin(_UavWindMove.w * 4.3 + world.x * 0.9 + world.y * 0.6);
                world.xz += _UavWindMove.xz * v.color.a * v.color.a * (0.020 + 0.016 * swing);
                half3 normal = normalize(UnityObjectToWorldNormal(v.normal));
                o.way = world - _WorldSpaceCameraPos;
                half3 view = normalize(o.way);
                o.position = shown > 0.5 ? mul(UNITY_MATRIX_VP, float4(world, 1)) : float4(2, 2, 2, 1);
                o.uv = v.uv;
                half sun = saturate(dot(normal, _UavSunDirection.xyz) * 0.62 + 0.38);
                half through = saturate(dot(view, _UavSunDirection.xyz)); through *= through;
                half3 light = _UavSunColor.rgb * (sun + through * 0.35) + lerp(_UavAmbientDown.rgb, _UavAmbientUp.rgb, normal.y * 0.5 + 0.5);
                o.light = half4(v.color.rgb * _Tint.rgb * light * (1 - _UavWeather.x * 0.18), lerp(_Cutoff, 0.22, saturate(way / 160)));
                o.haze = half4(UavHorizon(view), UavHazeAmount(world));
                o.cover = half4(UavSnowColour(half3(0, 1, 0)) * lerp(0.55, 1, v.color.r), saturate(_UavWeather.y * 1.5) * saturate(normal.y * 0.8 + 0.30));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                fixed4 leaf = tex2D(_MainTex, i.uv);
                // Branches are flat pictures (upper quarter of the sheet). Seen from the side they would look like long stripes, so they disappear there.
                half facing = abs(dot(normalize(cross(ddx(i.way), ddy(i.way))), normalize(i.way)));
                half side = i.uv.y > 0.75 ? 1 - smoothstep(0.20, 0.50, facing) : 0;
                clip(leaf.a - i.light.w - side * 0.6);
                half bright = dot(leaf.rgb, half3(0.4, 0.5, 0.1));
                half3 colour = leaf.rgb * i.light.rgb * 1.12;
                colour = lerp(colour, i.cover.rgb * (0.80 + bright * 0.5), i.cover.a * saturate(0.25 + bright * 2.4));
                return fixed4(lerp(colour, i.haze.rgb, i.haze.a), 1);
            }
            ENDCG
        }
    }
}

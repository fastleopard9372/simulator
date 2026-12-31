// Light of the lamps at night: a shine that always faces the camera, and a soft circle on the ground.
Shader "UAV Simulator/World/Lamp Glow" {
    Properties { _Strength ("Strength", Range(0, 2)) = 1 }
    SubShader {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass {
            Blend One One
            ZWrite Off
            Cull Off
            Offset -2, -30
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            half _Strength;
            struct v2f { float4 position : SV_POSITION; half2 corner : TEXCOORD0; half3 color : COLOR; };
            v2f vert (float4 vertex : POSITION, float2 corner : TEXCOORD0, float4 size : TEXCOORD1, fixed4 color : COLOR) {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                float way = distance(world, _WorldSpaceCameraPos);
                // Distant lamps keep a visible size, but get weaker.
                float wide = max(size.x, step(0.01, size.x) * way * 0.0035);
                float4 view = mul(UNITY_MATRIX_V, float4(world, 1));
                view.xy += corner * wide;
                o.position = mul(UNITY_MATRIX_P, view);
                o.corner = corner;
                half weaker = size.x > 0.01 ? saturate(size.x / wide) : 1;
                o.color = color.rgb * color.a * _Strength * _UavWeather.z * weaker * (1 - UavHazeAmount(world));
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                half r = saturate(1 - dot(i.corner, i.corner));
                return fixed4(i.color * (r * r * 0.55 + r * r * r * r * r * r * 0.75), 1);
            }
            ENDCG
        }
    }
}

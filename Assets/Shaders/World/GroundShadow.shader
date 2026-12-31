// Flat shadows on the ground: the vertex program lays the object down along the sunlight. The stencil makes sure no place gets dark twice.
Shader "UAV Simulator/World/Ground Shadow" {
    Properties { _Lift ("Height above the ground", Float) = 0.17 }
    SubShader {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "DisableBatching" = "True" }
        Pass {
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -4, -40
            Stencil { Ref 128 ReadMask 128 WriteMask 128 Comp NotEqual Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            float _Lift;
            struct v2f { float4 position : SV_POSITION; half haze : TEXCOORD0; };
            v2f vert (float4 vertex : POSITION) {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                float ground = unity_ObjectToWorld[1][3] + _Lift;
                world.xz -= _UavSunDirection.xz / max(0.12, _UavSunDirection.y) * max(0, world.y - ground);
                world.y = ground;
                o.position = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.haze = UavHazeAmount(world);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return fixed4(lerp(_UavShadowColor.rgb, half3(1, 1, 1), i.haze), 1); }
            ENDCG
        }
    }
}

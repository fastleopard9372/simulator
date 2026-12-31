// Flat shadows of trees, made from the pictures of the trees.
Shader "UAV Simulator/World/Leaf Shadow" {
    Properties {
        _MainTex ("Leaves (RGB) Opacity (A)", 2D) = "white" {}
        _Lift ("Height above the ground", Float) = 0.19
    }
    SubShader {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "Geometry+11" "DisableBatching" = "True" }
        Pass {
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -4, -44
            Stencil { Ref 128 ReadMask 128 WriteMask 128 Comp NotEqual Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            sampler2D _MainTex;
            float _Lift;
            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half haze : TEXCOORD1; };
            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0, float4 high : TEXCOORD1) {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                float tall = mul((float3x3)unity_ObjectToWorld, float3(high.y, high.x, high.z)).y;
                world.xz -= _UavSunDirection.xz / max(0.12, _UavSunDirection.y) * tall;
                world.y -= tall - _Lift;
                o.position = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.uv = uv;
                o.haze = saturate(UavHazeAmount(world) + distance(world, _WorldSpaceCameraPos) * 0.0016 - 0.45);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                clip(tex2D(_MainTex, i.uv).a - 0.4);
                return fixed4(lerp(_UavShadowColor.rgb, half3(1, 1, 1), i.haze), 1);
            }
            ENDCG
        }
    }
}

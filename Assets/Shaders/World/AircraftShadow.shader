// Shadow of the aircraft. AircraftShadow.cs already lays the parts flat on the ground.
// The stencil keeps places from getting dark twice, also in the shadow of a house.
Shader "UAV Simulator/World/Aircraft Shadow" {
    Properties { _Color ("Colour", Color) = (0.4, 0.45, 0.55, 1) }
    SubShader {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+12" "DisableBatching" = "True" }
        Pass {
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -4, -40
            Stencil { Ref 128 ReadMask 128 WriteMask 128 Comp NotEqual Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float4 vert (float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            fixed4 frag () : SV_Target { return _Color; }
            ENDCG
        }
    }
}

// Paints the pictures of the land and the city blocks into the map (WorldPicture.cs).
Shader "UAV Simulator/World/Map" {
    Properties { _MainTex ("Picture", 2D) = "white" {} }
    SubShader {
        Tags { "RenderType" = "Opaque" }
        Pass {
            ZTest Always
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0, fixed4 color : COLOR) {
                v2f o;
                o.position = UnityObjectToClipPos(vertex);
                o.uv = uv;
                o.color = color;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return fixed4(tex2D(_MainTex, i.uv).rgb * i.color.rgb * 1.25, 1); }
            ENDCG
        }
    }
}

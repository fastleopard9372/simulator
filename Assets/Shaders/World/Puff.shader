// Dust, spray and smoke around the aircraft. The sky lights it. It fades away close to the camera, so that it never fills the picture,
// and close to the ground, so that no hard line shows where the pictures meet the ground.
Shader "UAV Simulator/World/Puff" {
    Properties {
        _MainTex ("Picture (RGB) Opacity (A)", 2D) = "white" {}
        _Near ("Full strength from this distance (m)", Float) = 3
    }
    SubShader {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UavWorld.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Near;
            float _UavPuffGround;               // height of the ground under the aircraft, from AircraftEffects.cs
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float height : TEXCOORD1; };
            v2f vert (appdata v) {
                v2f o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                float depth = -UnityObjectToViewPos(v.vertex.xyz).z;
                o.height = mul(unity_ObjectToWorld, v.vertex).y - _UavPuffGround;
                o.color = v.color;
                o.color.rgb *= saturate(_UavAmbientUp.rgb * 0.9 + _UavSunColor.rgb * 0.55);
                o.color.a *= saturate(depth / _Near * 1.4 - 0.4);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                fixed4 puff = tex2D(_MainTex, i.uv) * i.color;
                puff.a *= saturate(i.height * 2.5);
                return puff;
            }
            ENDCG
        }
    }
}

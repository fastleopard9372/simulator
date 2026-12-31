// Used only by the menu Bake Blocks: colours without light (RGB) and height above the ground (A), seen from above.
Shader "Hidden/UAV Simulator/Top View" {
    Properties { _Tint ("Tint", Color) = (1, 1, 1, 1) }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    half4 _Tint;
    struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float height : TEXCOORD1; };
    v2f vert (appdata_full v) {
        v2f o;
        o.position = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord.xy;
        o.color = v.color * _Tint;
        o.height = mul(unity_ObjectToWorld, v.vertex).y / 100;
        return o;
    }
    ENDCG
    SubShader {
        Tags { "RenderType" = "Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target { return fixed4(tex2D(_MainTex, i.uv).rgb * i.color.rgb, saturate(i.height)); }
            ENDCG
        }
    }
    SubShader {
        Tags { "RenderType" = "TransparentCutout" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target {
                fixed4 leaf = tex2D(_MainTex, i.uv);
                clip(leaf.a - 0.4);
                return fixed4(leaf.rgb * i.color.rgb, saturate(i.height));
            }
            ENDCG
        }
    }
    SubShader {
        Tags { "RenderType" = "Water" }
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target { return fixed4(0.20, 0.27, 0.26, 0); }
            ENDCG
        }
    }
}

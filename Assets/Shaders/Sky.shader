// Photographed sky. The haze at the horizon has the same colour as the haze of the land, so both meet softly.
// Picture and colours are set by SkyLighting.cs from Assets/World/Weather.asset
Shader "UAV Simulator/Sky" {
    SubShader {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "World/UavWorld.cginc"
            sampler2D _UavSkyPicture;
            half4 _UavSkyTint;
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            v2f vert (float4 vertex : POSITION) {
                v2f o;
                o.position = UnityObjectToClipPos(vertex);
                o.direction = vertex.xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                float3 direction = normalize(i.direction);
                float up = saturate(direction.y);
                float2 place = direction.xz * (0.49 / (1 + up)) + 0.5;
                half3 colour = tex2D(_UavSkyPicture, place).rgb * _UavSkyTint.rgb;
                half clear = saturate(up / _UavHaze.z);
                return fixed4(lerp(UavHorizon(direction), colour, clear * clear * (3 - 2 * clear)), 1);
            }
            ENDCG
        }
    }
}

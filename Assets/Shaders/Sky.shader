// Gradient sky with one cloud layer. Uses the same colours as fog, so the ground fades into the horizon.
// The _Uav globals are set by EnvironmentWeather.
Shader "UAV Simulator/Sky" {
    Properties {
        [NoScaleOffset] _MainTex ("Clouds (RGB) Coverage (A)", 2D) = "black" {}
        _CloudScale ("Cloud scale", Float) = 0.16
    }
    SubShader {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _CloudScale;
            fixed4 _UavSkyColor, _UavHorizonColor, _UavSunColor, _UavCloudColor;
            float4 _UavSunDirection, _UavCloudOffset;
            struct v2f {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };
            v2f vert (float4 vertex : POSITION) {
                v2f o;
                o.position = UnityObjectToClipPos(vertex);
                o.direction = vertex.xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target {
                float3 direction = normalize(i.direction);
                float up = saturate(direction.y);
                fixed3 colour = lerp(_UavHorizonColor.rgb, _UavSkyColor.rgb, 1 - pow(1 - up, 2.6));
                float sun = saturate(dot(direction, _UavSunDirection.xyz));
                colour += _UavSunColor.rgb * (pow(sun, 10) * 0.16 + pow(sun, 1400) * 2);
                float2 uv = direction.xz / (up + 0.16) * _CloudScale + _UavCloudOffset.xy;
                fixed4 cloud = tex2D(_MainTex, uv);
                fixed cover = cloud.a * _UavCloudColor.a * smoothstep(0.03, 0.30, direction.y);
                colour = lerp(colour, cloud.rgb * _UavCloudColor.rgb, cover);
                return fixed4(colour, 1);
            }
            ENDCG
        }
    }
}

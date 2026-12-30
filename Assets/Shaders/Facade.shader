// Building walls for mobile: lit colour and normal, sky-tinted glass, and windows that light up at night.
// The _Uav globals are set by EnvironmentWeather.
Shader "UAV Simulator/Facade" {
    Properties {
        _MainTex ("Colour", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Normal", 2D) = "bump" {}
        [NoScaleOffset] _GlowMap ("Lit windows (RGB) Glass (A)", 2D) = "black" {}
    }
    SubShader {
        Tags { "RenderType" = "Opaque" }
        LOD 250
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd nolightmap nodynlightmap
        sampler2D _MainTex, _BumpMap, _GlowMap;
        fixed4 _UavSkyColor, _UavHorizonColor, _UavGroundColor;
        half _UavNightGlow;
        struct Input {
            float2 uv_MainTex;
            float3 viewDir;
            float3 worldRefl;
            INTERNAL_DATA
        };
        void surf (Input IN, inout SurfaceOutput o) {
            fixed3 colour = tex2D(_MainTex, IN.uv_MainTex).rgb;
            fixed4 glow = tex2D(_GlowMap, IN.uv_MainTex);
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            half facing = saturate(dot(normalize(IN.viewDir), o.Normal));
            half mirror = glow.a * (0.28 + 0.62 * (1 - facing) * (1 - facing));
            half up = WorldReflectionVector(IN, o.Normal).y;
            fixed3 sky = lerp(_UavHorizonColor.rgb, _UavSkyColor.rgb, saturate(up * 1.5));
            sky = lerp(_UavGroundColor.rgb, sky, saturate(up * 6 + 0.5));
            o.Albedo = colour * (1 - mirror);
            o.Emission = sky * mirror + glow.rgb * _UavNightGlow;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Mobile/Diffuse"
}

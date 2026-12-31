// Makes the picture of the world look like the picture of a real camera on an aircraft. Used by CameraPicture.cs with the
// materials OnboardPicture and FpvPicture in Assets/Resources/Effects. Everything is done in one pass, because phones are slow.
Shader "UAV Simulator/Camera Picture" {
    Properties {
        [HideInInspector] _MainTex ("Picture", 2D) = "black" {}
        [Header(Lens)]
        _Bend ("Bent lines at the edge", Range(0, 0.6)) = 0.06
        _Edge ("Dark corners", Range(0, 1)) = 0.22
        _Fringe ("Colour fringes at the edge", Range(0, 0.02)) = 0.0009
        _Glare ("Glare and reflections of the sun", Range(0, 2)) = 1
        [Header(Sensor)]
        _Contrast ("Contrast", Range(0, 1)) = 0.12
        _Colour ("Strength of the colours", Range(0, 2)) = 1.08
        _Grain ("Noise in good light", Range(0, 0.2)) = 0.012
        _Exposure ("How much the brightness adapts", Range(0, 1)) = 0.5
        _Night ("How much brighter the night gets", Range(0, 2)) = 0.8
        _Shutter ("Motion blur", Range(0, 3)) = 1
        _Rolling ("Leaning picture in fast turns", Range(0, 3)) = 1
        _Jello ("Wobble from the motors", Range(0, 3)) = 0.35
        [Header(Video link to the pilot)]
        _Range ("Good picture up to (metres from the launch pad)", Float) = 5000
        _Analog ("0 = digital blocks, 1 = lines and snow of an analog link", Range(0, 1)) = 0
    }
    SubShader {
        Pass {
            ZTest Always
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma multi_compile __ DETAIL
            #pragma multi_compile __ GLARE
            #pragma multi_compile __ BLUR
            #pragma multi_compile __ LINK
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Noise;
            float _Bend, _Edge, _Fringe, _Contrast, _Colour, _Analog;
            float4 _Camera;         // x = width / height, y = brightness, z = noise, w = weak link 0 to 1
            float4 _Motion;         // xy = blur, z = lean, w = wobble
            float4 _Random;         // xy = place in the noise, z = the same for a few pictures, w = time
            float4 _SunPlace;       // xy = place in the picture, z = strength
            float4 _SunLight;

            #if GLARE
            half Ghost (float2 place, float2 sun, float along, float size) {
                float d = length((place - sun * along) * float2(_Camera.x, 1)) / size;
                return smoothstep(1, 0.86, d) * (0.45 + 0.55 * d * d);
            }
            #endif

            fixed4 frag (v2f_img i) : SV_Target {
                float2 place = i.uv * 2 - 1;
                float r = (place.x * place.x * _Camera.x * _Camera.x + place.y * place.y) / (_Camera.x * _Camera.x + 1);      // 0 in the middle, 1 in the corners
                // Lens: the corners stay in the corners, the middle is a little larger.
                float2 from = place * (1 + _Bend * r) / (1 + _Bend);
                // The sensor is read line by line, so a moving picture leans and wobbles.
                from.x += from.y * _Motion.z + sin(from.y * 19 + _Random.w * 71) * _Motion.w;
                from.y += sin(from.y * 13 + _Random.w * 53) * _Motion.w * 0.6;
                #if LINK
                float4 row = tex2D(_Noise, float2(_Random.z, place.y * 0.6 + _Random.y));
                float torn = step(1 - _Camera.w * 0.35, row.r) * _Analog;
                from.x += (row.g - 0.5) * (torn * 0.35 + _Camera.w * _Analog * 0.02);
                float2 cells = float2(32, 18), cell = floor(i.uv * cells);
                float bad = step(1 - _Camera.w * 0.55, tex2D(_Noise, cell / 128 + _Random.z).b) * (1 - _Analog);
                from = lerp(from, (floor((from * 0.5 + 0.5) * cells * 4) + 0.5) / (cells * 4) * 2 - 1, bad);
                #endif
                float2 uv = from * 0.5 + 0.5;
                half3 colour;
                #if BLUR
                colour = (tex2D(_MainTex, uv - _Motion.xy * 0.5).rgb + tex2D(_MainTex, uv - _Motion.xy * 0.25).rgb + tex2D(_MainTex, uv).rgb +
                    tex2D(_MainTex, uv + _Motion.xy * 0.25).rgb + tex2D(_MainTex, uv + _Motion.xy * 0.5).rgb) * 0.2;
                #elif DETAIL
                float2 fringe = place * r * _Fringe;
                colour = half3(tex2D(_MainTex, uv + fringe).r, tex2D(_MainTex, uv).g, tex2D(_MainTex, uv - fringe).b);
                #else
                colour = tex2D(_MainTex, uv).rgb;
                #endif
                #if GLARE
                float2 toSun = (from - _SunPlace.xy) * float2(_Camera.x, 1);
                float far = dot(toSun, toSun);
                half veil = 0.16 / (1 + far * 1.6) + 0.55 * pow(saturate(1 - far * 2.2), 4);
                half3 ghosts = half3(0.5, 0.9, 0.6) * Ghost(from, _SunPlace.xy, -0.38, 0.13) + half3(0.9, 0.55, 0.35) * Ghost(from, _SunPlace.xy, -0.72, 0.24) +
                    half3(0.4, 0.6, 1.0) * Ghost(from, _SunPlace.xy, 0.42, 0.07);
                colour += _SunLight.rgb * _SunPlace.z * (veil + ghosts * 0.055);
                #endif
                colour *= _Camera.y * (1 - _Edge * r * (0.35 + 0.65 * r));
                half bright = dot(colour, half3(0.3, 0.59, 0.11));
                colour = saturate(lerp(bright.xxx, colour, _Colour));
                colour = lerp(colour, colour * colour * (3 - 2 * colour), _Contrast);
                #if DETAIL
                half4 noise = tex2D(_Noise, i.uv * _ScreenParams.xy / 192 + _Random.xy) - 0.5;
                colour += (noise.rrr * 0.75 + noise.gba * 0.5) * _Camera.z * (1.25 - bright);
                #endif
                #if LINK
                half snow = tex2D(_Noise, i.uv * float2(2.1, 3.3) + _Random.yx).a;
                colour = lerp(colour, snow.xxx, _Analog * saturate(_Camera.w * 0.35 + torn * 0.6) * step(0.45, snow));
                #endif
                return fixed4(colour, 1);
            }
            ENDCG
        }
    }
}

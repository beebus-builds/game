Shader "FormulaRacer/RacePostFX"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _BloomThreshold ("Bloom threshold", Float) = 0.9
        _BloomIntensity ("Bloom intensity", Float) = 0.45
        _BloomBlurSize ("Bloom blur size", Float) = 2.0
        _Vignette ("Vignette", Float) = 0.22
        _Exposure ("Exposure", Float) = 1.05
        _Saturation ("Saturation", Float) = 1.08
        _Contrast ("Contrast", Float) = 1.06
        _MotionBlur ("Motion blur", Float) = 0.35
        _DOF ("Depth of field", Float) = 0.18
        _DOFFocus ("DOF focus distance", Float) = 12.0
        _DOFRamp ("DOF ramp", Float) = 0.5
        _SSR ("Screen-space reflections", Float) = 0.35
        _SSRMaxDist ("SSR max distance", Float) = 60.0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "Base"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _BloomThreshold;
            float _BloomIntensity;
            float _BloomBlurSize;
            float _Vignette;
            float _Exposure;
            float _Saturation;
            float _Contrast;
            float _MotionBlur;
            float _DOF;
            float _DOFFocus;
            float _DOFRamp;
            float _SSR;
            float _SSRMaxDist;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float3 ACES(float3 x)
            {
                const float a = 2.51, b = 0.03, c = 2.43, d = 0.59, e = 0.14;
                return saturate((x * (a * x + b)) / (x * (c * x + d) + e));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 col = tex2D(_MainTex, i.uv).rgb;

                // Bright-pass bloom
                float3 bloom = 0.0;
                const int TAPS = 16;
                for (int k = 0; k < TAPS; k++)
                {
                    float a = 6.2831853 * k / TAPS;
                    float2 off = float2(cos(a), sin(a)) * _MainTex_TexelSize.xy * _BloomBlurSize;
                    float3 s = tex2D(_MainTex, i.uv + off).rgb;
                    float l = max(max(s.r, s.g), s.b);
                    bloom += s * max(0.0, l - _BloomThreshold);
                }
                col += bloom * (_BloomIntensity / TAPS);

                // Simple motion blur hint: blend a blurred sample based on speed uniform
                if (_MotionBlur > 0.001)
                {
                    float2 dir = float2(cos(_Time.y * 1.7), sin(_Time.y * 1.3));
                    float3 mb = tex2D(_MainTex, i.uv + dir * _MainTex_TexelSize.xy * _MotionBlur * 4.0).rgb;
                    col = lerp(col, mb, _MotionBlur * 0.5);
                }

                col *= _Exposure;
                col = ACES(col);
                float lum = dot(col, float3(0.2126, 0.7152, 0.0722));
                col = lerp(float3(lum, lum, lum), col, _Saturation);
                col = lerp(float3(0.5, 0.5, 0.5), col, _Contrast);

                // Vignette
                float2 dv = i.uv - 0.5;
                col *= saturate(1.0 - dot(dv, dv) * _Vignette * 2.4);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}

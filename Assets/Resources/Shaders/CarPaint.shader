Shader "FormulaRacer/CarPaint"
{
    Properties
    {
        _Color ("Base Color", Color) = (1,1,1,1)
        _FlakeScale ("Flake Scale", Float) = 55
        _FlakeSparkle ("Flake Sparkle", Float) = 0.22
        _ClearCoatGloss ("Clear Coat Gloss", Range(0, 1)) = 0.85
        _Glossiness ("Smoothness", Range(0, 1)) = 0.85
        _Metallic ("Metallic", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf StandardSpecular fullforwardshadows addshadow
        #pragma target 3.0

        fixed4 _Color;
        float _FlakeScale;
        float _FlakeSparkle;
        float _ClearCoatGloss;
        float _Glossiness;
        float _Metallic;

        struct Input
        {
            float3 viewDir;
            float3 worldPos;
        };

        // Cheap hash noise for metallic flakes
        float hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            o.Albedo = _Color.rgb;

            float sparkle = hash21(floor(IN.worldPos.xz * _FlakeScale) + floor(IN.worldPos.yy * _FlakeScale));
            float flake = step(1.0 - _FlakeSparkle * 0.05, sparkle);
            float3 flakeColor = lerp(o.Albedo, float3(1, 1, 1), flake * 0.4);

            o.Albedo = flakeColor;
            o.Specular = lerp(float3(0.08, 0.08, 0.08), _Color.rgb * 0.9, _Metallic);
            o.Smoothness = _Glossiness * lerp(1.0, _ClearCoatGloss, 0.55) + flake * 0.25;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

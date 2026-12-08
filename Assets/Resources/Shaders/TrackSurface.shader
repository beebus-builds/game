Shader "FormulaRacer/TrackSurface"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
        _Smoothness ("Smoothness (dry)", Range(0, 1)) = 0.12
        _Wetness ("Wetness 0=dry 1=soaked", Range(0, 1)) = 0.0
        _WetSmoothness ("Smoothness (wet)", Range(0, 1)) = 0.72
        _GlossMap ("Roughness Map", 2D) = "white" {}
        _Tiling ("Tiling (xy) / Offset (zw)", Vector) = (1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf StandardSpecular fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _GlossMap;
        float4 _Tiling;
        float4 _Color;
        float _BumpScale;
        float _Smoothness;
        float _Wetness;
        float _WetSmoothness;

        struct Input
        {
            float2 uv_MainTex;
        };

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            float2 uv = IN.uv_MainTex * _Tiling.xy + _Tiling.zw;
            float4 albedo = tex2D(_MainTex, uv) * _Color;
            float3 normal = UnpackNormal(tex2D(_BumpMap, uv));
            normal.xy *= _BumpScale;
            normal = normalize(normal);

            float rough = tex2D(_GlossMap, uv).r;
            float wet = _Wetness;

            // Wet asphalt: darker albedo, stronger gloss
            o.Albedo = albedo.rgb * lerp(1.0, 0.45, wet);
            o.Normal = normal;
            o.Specular = lerp(float3(0.02, 0.02, 0.02), float3(0.18, 0.19, 0.2), wet);
            o.Smoothness = lerp(_Smoothness * (1.0 - rough * 0.6), _WetSmoothness, wet);
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}

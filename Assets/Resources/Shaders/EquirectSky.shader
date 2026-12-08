Shader "FormulaRacer/EquirectSky"
{
    Properties
    {
        _MainTex ("HDRI (equirectangular)", 2D) = "white" {}
        _Exposure ("Exposure", Float) = 1.0
        _Rotation ("Rotation (degrees)", Float) = 0.0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Exposure;
            float _Rotation;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float u = atan2(d.z, d.x) / 6.28318530718 + 0.5 + _Rotation / 360.0;
                float vv = asin(saturate(d.y)) / 3.14159265359 + 0.5;
                float3 c = tex2D(_MainTex, float2(fmod(u, 1.0), vv)).rgb;
                return fixed4(c * _Exposure, 1.0);
            }
            ENDCG
        }
    }
}

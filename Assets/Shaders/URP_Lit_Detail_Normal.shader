Shader "Custom/URP_Lit_Detail_Normal"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.45, 0.42, 0.34, 1)
        _BaseMap ("Base Albedo", 2D) = "white" {}
        _DetailNormalMap ("Detail Normal Map", 2D) = "bump" {}
        _DetailScale ("Detail Tiling", Float) = 6.0
        _DetailStrength ("Detail Normal Strength", Range(0, 2)) = 0.85
        _Smoothness ("Smoothness", Range(0, 1)) = 0.18
        _Metallic ("Metallic", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _BaseMap;
        sampler2D _DetailNormalMap;
        fixed4 _BaseColor;
        float _DetailScale;
        float _DetailStrength;
        half _Smoothness;
        half _Metallic;

        struct Input
        {
            float2 uv_BaseMap;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_BaseMap, IN.uv_BaseMap) * _BaseColor;
            o.Albedo = c.rgb;
            fixed3 detailN = UnpackNormal(tex2D(_DetailNormalMap, IN.uv_BaseMap * _DetailScale));
            detailN.xy *= _DetailStrength;
            o.Normal = normalize(detailN);
            o.Metallic = _Metallic;
            o.Smoothness = _Smoothness;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Standard"
}

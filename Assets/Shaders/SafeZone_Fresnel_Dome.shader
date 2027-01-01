Shader "Custom/SafeZone_Fresnel_Dome"
{
    Properties
    {
        _Color ("Base Tint", Color) = (0.35, 0.55, 0.95, 0.14)
        _RimColor ("Fresnel Rim Color", Color) = (0.55, 0.45, 1.0, 0.85)
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 2.6
        _PulseSpeed ("Pulse Speed", Range(0.0, 6.0)) = 1.8
        _Alpha ("Master Alpha", Range(0.0, 1.0)) = 0.75
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            fixed4 _Color;
            fixed4 _RimColor;
            float _FresnelPower;
            float _PulseSpeed;
            float _Alpha;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(_WorldSpaceCameraPos - worldPos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal);
                float3 v = normalize(i.viewDir);
                float fresnel = pow(1.0 - saturate(abs(dot(n, v))), _FresnelPower);
                float pulse = 0.85 + 0.15 * sin(_Time.y * _PulseSpeed);
                fixed4 col = lerp(_Color, _RimColor, fresnel);
                col.a = saturate((_Color.a + fresnel * _RimColor.a) * pulse * _Alpha);
                return col;
            }
            ENDCG
        }
    }
}

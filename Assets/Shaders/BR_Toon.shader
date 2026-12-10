// BRAINROT RUN - cartoon lit shader (2-band toon lighting, rim light, curved world, fog).
// Unlit-style pass without LightMode tag: rendered by URP (SRPDefaultUnlit) and by the Built-in pipeline.
Shader "BrainrotRun/Toon"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Tint ("Tint (runtime)", Color) = (1,1,1,1)
        _ShadeColor ("Shade Multiplier", Color) = (0.62,0.58,0.78,1)
        _ShadeSoftness ("Shade Softness", Range(0.001,0.5)) = 0.06
        _RimColor ("Rim Color", Color) = (1,1,1,1)
        _RimStrength ("Rim Strength", Range(0,1)) = 0.25
        _RimPower ("Rim Power", Range(0.5,8)) = 3
        _Emission ("Emission", Range(0,1)) = 0
        _CurveFactor ("Curve Factor", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Name "BRToon"
            Cull Back
            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "BRCommon.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _ShadeColor;
            half _ShadeSoftness;
            fixed4 _RimColor;
            half _RimStrength;
            half _RimPower;
            half _Emission;
            float _CurveFactor;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(fixed4, _Tint)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldPos = world;
                world = BR_CurveWorld(world, _CurveFactor);
                o.pos = UnityWorldToClipPos(world);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                fixed4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint);
                fixed4 albedo = tex2D(_MainTex, i.uv) * _Color * tint;
                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_BR_LightDir.xyz + float3(0, 1e-4, 0));
                float ndl = dot(n, l);
                float band = smoothstep(-_ShadeSoftness, _ShadeSoftness, ndl);
                float3 light = lerp(_ShadeColor.rgb, float3(1, 1, 1), band) * _BR_LightColor.rgb + _BR_AmbientColor.rgb;
                float3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float rim = pow(1.0 - saturate(dot(n, v)), _RimPower) * _RimStrength * (0.35 + 0.65 * band);
                float3 col = albedo.rgb * lerp(light, float3(1, 1, 1), _Emission) + rim * _RimColor.rgb;
                col = BR_ApplyFog(col, BR_FogFactor(i.worldPos));
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}

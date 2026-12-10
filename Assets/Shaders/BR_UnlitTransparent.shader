// BRAINROT RUN - unlit transparent shader for particles, blob shadows, shield and speed lines.
// Blend mode, culling and depth write are material properties. Optional fresnel (shield bubble).
Shader "BrainrotRun/UnlitTransparent"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
        [Enum(Off,0,On,1)] _ZWrite ("ZWrite", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        _Fresnel ("Fresnel Amount", Range(0,1)) = 0
        _FresnelPower ("Fresnel Power", Range(0.5,8)) = 2
        _FogAmount ("Fog Amount", Range(0,1)) = 1
        _CurveFactor ("Curve Factor", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        LOD 100

        Pass
        {
            Name "BRUnlitTransparent"
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull [_Cull]

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 3.0
            #include "BRCommon.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            half _Fresnel;
            half _FresnelPower;
            half _FogAmount;
            float _CurveFactor;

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
                float3 worldPos : TEXCOORD1;
                float3 worldNormal : TEXCOORD2;
                fixed4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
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
                fixed4 col = tex2D(_MainTex, i.uv) * _Color * i.color;
                if (_Fresnel > 0.001)
                {
                    float3 n = normalize(i.worldNormal);
                    float3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                    float f = pow(1.0 - abs(dot(n, v)), _FresnelPower);
                    col.a *= lerp(1.0, saturate(0.15 + f * 1.4), _Fresnel);
                }
                float fog = BR_FogFactor(i.worldPos) * _FogAmount;
                col.rgb = BR_ApplyFog(col.rgb, fog);
                col.a *= 1.0 - fog * 0.85;
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}

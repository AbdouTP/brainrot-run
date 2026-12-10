// BRAINROT RUN - gradient sky dome (colors from ShaderGlobals, smooth biome transitions).
Shader "BrainrotRun/Sky"
{
    Properties
    {
        _HorizonSharpness ("Horizon Sharpness", Range(0.5,6)) = 1.6
        _SunStrength ("Sun Glow", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "IgnoreProjector"="True" "PreviewType"="Skybox" }
        LOD 100

        Pass
        {
            Name "BRSky"
            Cull Off
            ZWrite Off
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "BRCommon.cginc"

            half _HorizonSharpness;
            half _SunStrength;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = mul((float3x3)unity_ObjectToWorld, v.vertex.xyz);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = saturate(pow(saturate(d.y * 1.2 + 0.05), 1.0 / _HorizonSharpness));
                float3 col = lerp(_BR_SkyHorizon.rgb, _BR_SkyTop.rgb, t);
                float3 sunDir = normalize(float3(-_BR_LightDir.x, max(_BR_LightDir.y, 0.15), abs(_BR_LightDir.z) + 0.6));
                float sun = pow(saturate(dot(d, sunDir)), 24.0) * _SunStrength;
                col += sun * float3(1.0, 0.95, 0.8);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}

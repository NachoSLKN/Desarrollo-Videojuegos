Shader "Rockwell/Plasma Print"
{
    Properties { _Power("Light", Range(0,2))=1 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct View {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            CBUFFER_START(UnityPerMaterial)
            float _Power;
            CBUFFER_END
            View vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                View o;
                float3 center=TransformObjectToWorld(float3(0,0,0));
                float3 v=TransformWorldToView(center);
                float size=length(float3(UNITY_MATRIX_M._m00,UNITY_MATRIX_M._m10,UNITY_MATRIX_M._m20));
                v.xy+=p.xy*size;
                o.pos=mul(UNITY_MATRIX_P,float4(v,1));
                o.uv=uv*2-1;
                return o;
            }
            half4 frag(View i):SV_Target
            {
                float d=length(i.uv);
                half3 green=half3(.24,1,.28)*exp2(-7*d*d)*.68;
                half3 yellow=half3(1,.89,.26)*exp2(-19*d*d);
                half3 core=half3(1,.98,.79)*(1-smoothstep(.15,.24,d));
                return half4((core+yellow+green)*_Power*(1-smoothstep(.78,1,d)),0);
            }
            ENDHLSL
        }
    }
}

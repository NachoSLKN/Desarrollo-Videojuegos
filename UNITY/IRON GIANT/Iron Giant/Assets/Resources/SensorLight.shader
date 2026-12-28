Shader "Rockwell/Sensor light"
{
    Properties { _Strength("Strength",Float)=1 }
    SubShader {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Blend One One
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Strength;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(float4 p:POSITION,float2 uv:TEXCOORD0){
                V o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;return o;
            }
            half4 frag(V i):SV_Target{
                float d=abs(i.uv.y*2-1);
                float fade=pow(saturate(1-i.uv.x),2);
                float beam=(1-smoothstep(.15,1,d))*.45+exp2(-24*d*d)*.34;
                return half4(half3(.24,.54,1)*beam*fade*_Strength,0);
            }
            ENDHLSL
        }
    }
}
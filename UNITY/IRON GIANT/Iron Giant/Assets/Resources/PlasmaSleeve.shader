Shader "Rockwell/Plasma sleeve"
{
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float3 _ArmorTravel;
            struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1;};
            V vert(float4 p:POSITION,float3 n:NORMAL){
                V o;
                o.normal=TransformObjectToWorldNormal(n);
                o.world=TransformObjectToWorld(p.xyz)+_ArmorTravel+o.normal*.008;
                o.pos=TransformWorldToHClip(o.world);
                return o;
            }
            half4 frag(V i):SV_Target{
                float3 n=normalize(i.normal);
                float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float rim=pow(1-saturate(abs(dot(n,v))),2);
                float shine=smoothstep(.86,.99,dot(reflect(-v,n),normalize(float3(.45,.82,-.36))));
                return half4(lerp(half3(.39,.73,.77),half3(.88,1,1),rim)+shine*.4,saturate(.28+.55*rim+.42*shine));
            }
            ENDHLSL
        }
    }
}
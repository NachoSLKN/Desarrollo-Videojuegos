Shader "Hidden/Rockwell/SnowPrint" {
SubShader { Pass {
 ZTest Always ZWrite Off Cull Off Blend One One BlendOp Max
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float _Weight;
 struct V {float4 pos:SV_POSITION;float2 xy:TEXCOORD0;};
 V vert(float4 p:POSITION){
 V o;o.xy=p.xy;
 float2 clip=mul(unity_ObjectToWorld,p).xy*2-1;
 #if UNITY_UV_STARTS_AT_TOP
 clip.y=-clip.y;
 #endif
 o.pos=float4(clip,0,1);return o;
 }
 half4 frag(V i):SV_Target {return _Weight*(1-smoothstep(.35,1,length(i.xy)));}
 ENDHLSL
} } }

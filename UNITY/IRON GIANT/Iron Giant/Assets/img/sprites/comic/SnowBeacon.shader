Shader "Rockwell/Snow pass beacon"
{
 Properties { _MainTex("Snowflake",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Overlay" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "DisableBatching"="True" }
 Pass {
 ZWrite Off ZTest Always Cull Off Blend One OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 V vert(float4 vertex:POSITION,float2 uv:TEXCOORD0){
 V o;
 float3 center=TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
 center.xy+=vertex.xy*float2(1.5,1)*clamp(-center.z*.012,.4,9);
 o.pos=mul(UNITY_MATRIX_P,float4(center,1));o.uv=uv;return o;
 }
 half4 frag(V i):SV_Target{
 half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
 half a=smoothstep(.04,.44,max(c.b,max(c.g,c.r)))*c.a;
 return half4(c.rgb*a,a);
 }
 ENDHLSL
 }
 }
}

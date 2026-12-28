Shader "Rockwell/Comic snowfall" {
 Properties { _MainTex("Snowflake",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 float4 _BaseColor;
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR;};
 V vert(float4 vertex:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR){
 V o;o.pos=TransformObjectToHClip(vertex.xyz);o.uv=uv;o.color=color;return o;
 }
 half4 frag(V i):SV_Target{
 half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
 half core=1-smoothstep(.04,.31,length((i.uv-.5)*float2(1.38,1)));
 half a=max(core,smoothstep(.04,.44,c.b)*c.a);
 return half4(lerp(c.rgb,half3(.85,.95,1),.6),a)*_BaseColor*i.color;
 }
 ENDHLSL
 }
 }
}

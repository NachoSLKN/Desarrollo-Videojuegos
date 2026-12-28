Shader "Rockwell/Plume edge" {
 Properties { [PerRendererData] _MainTex("Artwork",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 V vert(float4 vertex:POSITION,float2 uv:TEXCOORD0){
 V o;o.pos=TransformObjectToHClip(vertex.xyz);o.uv=uv;return o;
 }
 half4 frag(V i):SV_Target{
 float2 p=i.uv;
 float t=_Time.y*.86;
 float fade=smoothstep(.45,.94,p.x);
 float2 wave=float2(sin(p.y*38+t)+.5*sin(p.y*71-t),sin(p.x*45-t)+.55*cos(p.x*72+t));
 float2 uv=p+.012*fade*wave;
 half4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,saturate(uv));
 float edge=min(1-p.y,1-p.x);
 float scallop=.06+.033*wave.x+.026*wave.y;
 c.a*=smoothstep(.012,.14+scallop,edge)*smoothstep(.01,.06,p.x);
 c.a*=1-smoothstep(.70,1.02,p.x+.032*wave.y);
 return c;
 }
 ENDHLSL
 }
 }
}

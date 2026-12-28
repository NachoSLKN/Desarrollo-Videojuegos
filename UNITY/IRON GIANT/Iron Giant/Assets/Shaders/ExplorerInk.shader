Shader "Iron Giant/Explorer Ink"
{
 Properties
 {
  _BaseMap("Clothing atlas",2D)="white"{}
  _StrokeWidth("Ink width",Range(0,1))=.003
  [HideInInspector] _SurfaceCull("Ink culling",Float)=2
  [HideInInspector] _StrokeColor("Ink",Color)=(0,0,0,1)
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   Tags { "LightMode"="UniversalForwardOnly" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   float4 _ShirtAxis;
   struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;float3 world:TEXCOORD2;};
   V vert(float4 p:POSITION,float2 uv:TEXCOORD0,float3 n:NORMAL)
   {
    V o;o.world=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.world);
    o.uv=uv;o.normal=TransformObjectToWorldNormal(n);return o;
   }
   half4 frag(V i):SV_Target
   {
    half3 a=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    half jacket=smoothstep(.22,.42,a.r)*smoothstep(.045,.09,a.g-a.b)*(1-smoothstep(.06,.13,a.b));
    half denim=smoothstep(.025,.08,a.b-a.r);
    float height=dot(float4(i.world,1),_ShirtAxis);
    float band=frac((height+.035)*1.6)*3;
    half3 yarn=band<1 ? half3(.71,.036,.027) : (band<2 ? half3(.91,.87,.75) : half3(.025,.17,.59));
    half torso = smoothstep(.02,.13,height)*(1-smoothstep(.83,.94,height));
    half darkCloth = 1-smoothstep(.045,.15,max(a.r,max(a.g,a.b)));
    jacket=max(jacket,torso*darkCloth);
    a=lerp(a,yarn*(.82+.31*a.r),jacket);
    a=lerp(a,a*half3(.68,1.05,1.65),denim);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    half3 n=normalize(i.normal);
    half light=smoothstep(.05,.18,dot(n,sun.direction))*sun.shadowAttenuation;
    return half4(a*(max(SampleSH(n),.28)+sun.color*(.18+.63*light)),1);
   }
   ENDHLSL
  }
  UsePass "TheVayuputra/ToonShader/OutlinePass"
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}

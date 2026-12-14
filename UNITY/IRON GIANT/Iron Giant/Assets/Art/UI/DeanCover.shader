Shader "Comic/Dean Cover"
{
    Properties { [PerRendererData] _MainTex ("Print", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            V vert(appdata_full v)
            {
                V o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.color=v.color;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 c=tex2D(_MainTex,i.uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb=LinearToGammaSpace(c.rgb);
                #endif
                float l=dot(c.rgb,float3(.27,.59,.14));
                float3 ink=float3(.118,.15,.164);
                float3 paper=float3(.98,.90,.74);
                float3 teal=float3(.61,.71,.70);
                float3 rust=float3(.92,.56,.27);
                float3 cool=lerp(ink,teal,saturate((l-.09)*1.34));
                float3 warm=lerp(ink,rust,saturate((l-.09)*2.1));
                warm=lerp(warm,paper,smoothstep(.55,.83,l));
                float3 printColor=lerp(cool,warm,smoothstep(.03,.34,c.r-c.b));
                c.rgb=lerp(printColor,paper,smoothstep(.82,.96,l));
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb=GammaToLinearSpace(c.rgb);
                #endif
                return c*i.color;
            }
            ENDCG
        }
    }
}

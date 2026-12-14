Shader "Comic/Road Pines"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct V {float4 position:SV_POSITION; float3 color:COLOR;};
            V vert(appdata_full v)
            {
                V o;
                o.position=UnityObjectToClipPos(v.vertex);
                float band=step(.24,dot(UnityObjectToWorldNormal(v.normal),normalize(float3(-.6,.45,.4))));
                o.color=v.color.rgb*lerp(.84,1.14,band);
                #ifndef UNITY_COLORSPACE_GAMMA
                o.color=GammaToLinearSpace(o.color);
                #endif
                return o;
            }
            half4 frag(V i):SV_Target {return half4(i.color,1);}
            ENDCG
        }
    }
}

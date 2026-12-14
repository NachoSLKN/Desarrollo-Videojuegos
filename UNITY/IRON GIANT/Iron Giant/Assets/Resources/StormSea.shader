Shader "Comic/Storm Sea"
{
    Properties { _Mist("Mist",Color)=(.08,.12,.17,1) _StormTime("Clock",Float)=0 }
    SubShader
    {
        Tags {"RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _StormTime;
            float4 _Mist;
            struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float crest:TEXCOORD1;};
            V vert(appdata_base v)
            {
                V o;
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                float t=_StormTime;
                o.crest=.33*sin(p.x*.62+p.z*.34-t*2.52)+.17*sin(p.z*1.27-p.x*.47-t*3.48)+.09*cos(p.x*2.6+t*4.1);
                p.y+=o.crest;
                o.world=p;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(cross(ddy(i.world),ddx(i.world)));
                float3 eye=_WorldSpaceCameraPos-i.world;
                float edge=pow(1-saturate(abs(dot(n,normalize(eye)))),3);
                float foam=smoothstep(.35,.47,i.crest+.045*sin(i.world.z*8+i.world.x*2));
                float3 c=lerp(float3(.005,.016,.034),float3(.033,.087,.13),saturate(.38+edge+i.crest));
                c+=foam*float3(.22,.31,.38)+_Mist.rgb*edge;
                return float4(lerp(_Mist.rgb,c,exp(-dot(eye,eye)*.0011)),1);
            }
            ENDCG
        }
    }
}

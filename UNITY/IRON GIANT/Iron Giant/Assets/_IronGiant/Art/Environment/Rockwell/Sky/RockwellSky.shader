Shader "IronGiant/Rockwell Sky"
{
    Properties
    {
        _Top ("Zenith", Color) = (.4,.3,.3,1)
        _Horizon ("Horizon", Color) = (1,.54,.3,1)
        _SunVector ("Sun", Vector) = (0,1,0,0)
        _MoonVector ("Moon", Vector) = (0,1,0,0)
        _Night ("Night", Float) = 0
        _Atmosphere ("Atmosphere", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            float4 _Top, _Horizon, _SunVector, _MoonVector;
            float _Night, _Atmosphere;
            float4 _MeteorHead, _MeteorAxis;
            float _Storm;
            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(float4 position : POSITION)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(position);
                o.direction = position.xyz;
                return o;
            }
            float4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float3 col = lerp(_Horizon.rgb, _Top.rgb, smoothstep(-.08,.77,d.y));
                float sun = smoothstep(.993,.995,dot(d,normalize(_SunVector.xyz))) * (1-_Night);
                float moon = smoothstep(.994,.996,dot(d,normalize(_MoonVector.xyz))) * _Night;
                float2 grid = float2(atan2(d.z,d.x)*96,d.y*110);
                float spark = frac(sin(dot(floor(grid),float2(91.7,127.1)))*43758.5453);
                float2 cell = frac(grid)-.5;
                float size = lerp(.12,.25,frac(spark*143.2));
                float dotMask = (1-smoothstep(.04,size,length(cell))) * step(.965,spark);
                float dusk = smoothstep(.08,.88,_Night)*smoothstep(0,.19,d.y)*(1-.65*_Storm);
                col += float3(.84,.9,1)*dotMask*dusk;
                float3 beacon = normalize(float3(-.44,.64,.78));
                float3 east = normalize(cross(float3(0,1,0),beacon));
                float2 st = float2(dot(d,east),dot(d,cross(beacon,east)));
                float radius = length(st);
                float rays = exp(-min(abs(st.x),abs(st.y))*680-radius*47);
                float star = exp(-radius*230)*2 + .75*rays + .22*exp(-radius*24);
                col += float3(1,.92,.72)*star*dusk*step(.95,dot(d,beacon));
                if (_MeteorHead.w > 0) {
                    float3 v = d-_MeteorHead.xyz;
                    float trail = saturate(dot(v,_MeteorAxis.xyz)/_MeteorAxis.w);
                    float dist = length(v-_MeteorAxis.xyz*trail*_MeteorAxis.w);
                    float glow = 1-smoothstep(.001,.006,dist);
                    col += float3(.77,.89,1)*dusk*_MeteorHead.w*glow*(1-trail);
                }
                col = lerp(col,float3(1,.83,.53),sun);
                col = lerp(col,float3(.9,.87,1),moon);
                return float4(col,1);
            }
            ENDCG
        }
    }
}
Shader "IronGiant/DeanPreviewComposite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Preview", 2D) = "white" {}
        _InkPixels ("Black outline (preview pixels)", Range(0,12)) = 6
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _InkPixels;

            float Mask(float3 rgb)
            {
                return 1.0 - smoothstep(.2, .65, min(rgb.r,rgb.b)-rgb.g);
            }

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings result;
                result.position = UnityObjectToClipPos(position);
                result.uv = uv;
                return result;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float3 rgb = tex2D(_MainTex, input.uv).rgb;
                // The dedicated camera clears to magenta. Remove it from the UI layer.
                float interior = Mask(rgb);
                if (interior > .999) return float4(rgb, 1);
                float2 d = abs(_MainTex_TexelSize.xy) * _InkPixels;
                float ink = 0;
                [unroll] for (int j=0; j<8; ++j)
                {
                    float angle = j * .78539816;
                    float2 uv = input.uv + float2(cos(angle),sin(angle)) * d;
                    ink = max(ink,Mask(tex2D(_MainTex,uv).rgb));
                }
                return float4(rgb * interior, max(ink,interior));
            }
            ENDHLSL
        }
    }
}
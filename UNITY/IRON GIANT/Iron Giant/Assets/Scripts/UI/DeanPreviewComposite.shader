Shader "IronGiant/DeanPreviewComposite"
{
    Properties { [PerRendererData] _MainTex ("Preview", 2D) = "white" {} }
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
                float key = saturate(min(rgb.r, rgb.b) - rgb.g);
                return float4(rgb, 1.0 - smoothstep(0.2, 0.65, key));
            }
            ENDHLSL
        }
    }
}
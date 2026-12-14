Shader "Rockwell/Beacon"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };
            Varyings Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings result;
                result.position = TransformObjectToHClip(pos);
                result.uv = uv;
                result.color = color;
                return result;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half edge = 1 - smoothstep(.18, .5, abs(input.uv.y - .5));
                half fade = 1 - smoothstep(0, 1, input.uv.x);
                return half4(input.color.rgb, input.color.a * edge * fade);
            }
            ENDHLSL
        }
    }
}

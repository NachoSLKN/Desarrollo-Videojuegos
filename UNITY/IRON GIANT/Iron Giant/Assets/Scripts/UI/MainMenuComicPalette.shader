Shader "IronGiant/MainMenuComicPalette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Illustration", 2D) = "white" {}
        _Ink ("Ink", Color) = (0.105, 0.102, 0.113, 1)
        _Steel ("Steel", Color) = (0.49, 0.47, 0.46, 1)
        _Paper ("Paper", Color) = (0.88, 0.76, 0.62, 1)
        _PrintStrength ("Print strength", Range(0, 0.12)) = 0.045
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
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
            float4 _Ink, _Steel, _Paper;
            float _PrintStrength;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(position);
                output.uv = uv;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float4 art = tex2D(_MainTex, input.uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                art.rgb = LinearToGammaSpace(art.rgb);
                #endif
                float luminance = dot(art.rgb, float3(.2126, .7152, .0722));
                float3 shade = lerp(_Ink.rgb, _Steel.rgb, smoothstep(.12, .55, luminance));
                shade = lerp(shade, _Paper.rgb, smoothstep(.48, .84, luminance));
                shade = lerp(shade, float3(1, .88, .73), smoothstep(.84, 1, luminance));

                // A low-contrast print screen stays within the light paper areas.
                float2 grid = input.uv * float2(163, 82);
                float2 rotated = float2(grid.x + grid.y * .48, grid.y - grid.x * .48);
                float radius = length(frac(rotated) - .5);
                float aa = max(fwidth(radius), .05);
                float dots = 1 - smoothstep(.18 - aa, .18 + aa, radius);
                return float4(shade * (1 - dots * _PrintStrength * smoothstep(.64, .82, luminance)), art.a);
            }
            ENDHLSL
        }
    }
}
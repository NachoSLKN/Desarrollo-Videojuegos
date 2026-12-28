Shader "TheVayuputra/ToonShader"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (0.5,0.5,0.5,1)
        _PineBands ("Forest vertex tints", Range(0,1)) = 0
        _PrintMap ("Surface Print", 2D) = "white" {}
        _PrintStrength ("Surface Print Strength", Range(0, 1)) = 0

        _ShadeThreshold ("Shade Threshold", Range(0, 1)) = 0.5
        _MinimumShade ("Minimum Shade", Range(0, 1)) = 0
        _ShadeSoftness ("Shade Softness", Range(0, 1)) = 0.04

        _GlossThreshold ("Gloss Threshold", Range(0, 1)) = 0.6
        _GlossSoftness ("Gloss Softness", Range(0, 1)) = 0.05
        [HDR]_GlossTint ("Gloss Tint", Color) = (1,1,1,1)

        _EdgeThreshold ("Edge Threshold", Range(0, 1)) = 0.65
        _EdgeSoftness ("Edge Softness", Range(0,1)) = 0.4
        _EdgeColor ("Edge Color", Color) = (1,1,1,1)

        _StrokeWidth ("Stroke Width", Range(0.0, 1.0)) = 0.15
        _StrokeColor ("Stroke Color", Color) = (0,0,0,1)
        [Enum(UnityEngine.Rendering.CullMode)] _SurfaceCull ("Surface culling", Float) = 2
        _ScenePointLighting ("Scene Point Lighting", Range(0, 1)) = 0
    }

    HLSLINCLUDE
    float3 _ArmorTravel;
    float4 _WristPlane, _WristCenter;
    void HidePalm(float3 p)
    {
        if (_WristCenter.w>0 && distance(p,_WristCenter.xyz)<_WristCenter.w)
            clip(-dot(float4(p,1),_WristPlane));
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardPass"
            Cull [_SurfaceCull]
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_PrintMap); SAMPLER(sampler_PrintMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _ShadeThreshold;
                float _ShadeSoftness;
                float _MinimumShade;
                float _SurfaceCull;
                float _GlossThreshold;
                float _GlossSoftness;
                float4 _GlossTint;
                float _EdgeThreshold;
                float _EdgeSoftness;
                float4 _EdgeColor;
                float _ScenePointLighting;
                float _PrintStrength;
                float _PineBands;
            CBUFFER_END

            float4x4 _CastFace;
            float4 _CastEyes, _CastLook, _CastLid;
            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 tint : COLOR;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                
                half fogCoord : TEXCOORD4;
                float3 positionWS : TEXCOORD5;
                half3 tint : TEXCOORD6;
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                posInput.positionWS += _ArmorTravel;
                posInput.positionCS = TransformWorldToHClip(posInput.positionWS);
                output.positionCS = posInput.positionCS;
                output.positionWS = posInput.positionWS;
                output.normalWS = normInput.normalWS;
                output.viewDirWS = GetCameraPositionWS() - posInput.positionWS;
                output.uv = input.uv;
                output.tint = input.tint.rgb;

                
                output.fogCoord = ComputeFogFactor(posInput.positionCS.z);

                return output;
            }

            float4 _SiegePort;
            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                if (_SiegePort.w > 0) clip(distance(input.positionWS,_SiegePort.xyz)-_SiegePort.w);
                HidePalm(input.positionWS);
                float3 N = normalize(input.normalWS);
                // Mirrored panels on the single-mesh character can face inward.
                if (_SurfaceCull < 0.5 && dot(N,input.viewDirWS) < 0) N = -N;
                float3 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                if (_CastEyes.z > 0){
                    float3 face=mul(_CastFace,float4(input.positionWS,1)).xyz;
                    float2 p=float2(face.x-sign(face.x)*_CastEyes.y,face.y-_CastEyes.x)/_CastEyes.zw;
                    float mask=(1-smoothstep(.86,1.22,length(p)))*step(.024,face.z);
                    float curve=p.y+.15*(1-p.x*p.x);
                    float opening=1-_CastLook.z;
                    float2 pupil=(p-_CastLook.xy)/float2(.52,max(.08,.72*opening));
                    float ink=1-smoothstep(.75,1.05,length(pupil));
                    float white=1-smoothstep(.72,1,length(p/float2(.94,max(.07,.82*opening))));
                    float eyelidInk=(1-smoothstep(.08,.23,abs(curve)))*_CastLook.z;
                    float3 paint=lerp(_CastLid.rgb,float3(.84,.77,.65),white*opening);
                    paint=lerp(paint,float3(.028,.016,.013),max(ink*opening,eyelidInk));
                    baseMap=lerp(baseMap,paint,mask);
                }
                if (_PrintStrength > 0.001)
                    baseMap *= lerp(1, SAMPLE_TEXTURE2D(_PrintMap, sampler_PrintMap, input.uv).rgb, _PrintStrength);

                // Keep the authored albedo and print. Only the silhouette receives ink.
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 albedo = baseMap * _BaseColor.rgb;
                float3 finalColor = albedo * (SampleSH(N) + sun.color *
                    saturate(dot(N, sun.direction)) * sun.shadowAttenuation);
                if (_PineBands > .01)
                {
                    half3 pigment=input.tint;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    pigment=SRGBToLinear(saturate(pigment));
                    #endif
                    float light=dot(N,sun.direction)*.5+.5;
                    float band=.64+.44*step(.42,light)+.37*step(.73,light);
                    finalColor=pigment*band*lerp(.75,1,sun.shadowAttenuation);
                }
                #if defined(_ADDITIONAL_LIGHTS)
                if (_ScenePointLighting > 0.001)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                        float softDiffuse = saturate(dot(N, lamp.direction) * 0.82 + 0.18);
                        finalColor += baseMap * _BaseColor.rgb * lamp.color * softDiffuse *
                                      lamp.distanceAttenuation * _ScenePointLighting;
                    LIGHT_LOOP_END
                }
                #endif
                if (_SurfaceCull < 0.5)
                {
                    float facing = saturate(dot(N, normalize(input.viewDirWS)));
                    float ink = smoothstep(.025, .14, facing);
                    finalColor = max(finalColor, albedo * _MinimumShade) * lerp(.18, 1, ink);
                }
                finalColor = MixFog(finalColor, input.fogCoord);

                return float4(finalColor, 1.0);
            }

            ENDHLSL
        }

        // Outline Pass
        Pass
        {
            Name "OutlinePass"
            Cull Front
            Tags { "LightMode"="SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                half fogCoord : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            float _SurfaceCull;
            float _StrokeWidth;
            float4 _StrokeColor;

            v2f vert(appdata v)
            {
                v2f o;

                o.world = TransformObjectToWorld(v.vertex.xyz)+_ArmorTravel;
                o.pos = TransformWorldToHClip(o.world);
                float3 normal = TransformWorldToViewDir(TransformObjectToWorldNormal(v.normal));
                float2 edge = normal.xy / max(.35, length(normal.xy));
                float width = _StrokeWidth > 0 ? clamp(3 + 25 * _StrokeWidth, 3, 6) : 0;
                // Let fine comic outlines taper as the character recedes.
                if (_StrokeWidth <= .006)
                    width = min(width, clamp(.006 * _ScaledScreenParams.y * abs(UNITY_MATRIX_P._m11) / max(.1,o.pos.w), .68, 2.4));
                o.pos.xy += edge * (2 * width / _ScaledScreenParams.xy) * o.pos.w;
                VertexPositionInputs posInput = GetVertexPositionInputs(v.vertex.xyz);
                // Keep the ink hull behind the two-sided metal, including mirrored faces.
                if (_SurfaceCull < 0.5 || _StrokeWidth <= .006)
                {
                    float3 behind = TransformWorldToView(o.world);
                    behind.z -= min(.18, abs(behind.z) * .005);
                    float4 ink = mul(UNITY_MATRIX_P, float4(behind, 1));
                    o.pos.z = (ink.z / max(.001, ink.w)) * o.pos.w;
                }
                o.fogCoord = ComputeFogFactor(posInput.positionCS.z);

                return o;
            }

            float4 _SiegePort;
            float4 frag(v2f i) : SV_Target
            {
                if (_StrokeWidth <= 0) discard;
                if (_SiegePort.w > 0) clip(distance(i.world,_SiegePort.xyz)-_SiegePort.w);
                HidePalm(i.world);
                float3 col = MixFog(float3(0,0,0), i.fogCoord);
                return float4(col, 1.0);
            }

            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}

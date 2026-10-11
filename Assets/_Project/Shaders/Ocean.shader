// Night ocean for URP: dark water with procedural ripples, moon glints and a fresnel sky reflection.
// No textures; the ripples are the slope of a few travelling sine waves, so a flat low-poly plane is enough.
Shader "BreakOut08/Ocean"
{
    Properties
    {
        _DeepColor ("Deep Colour", Color) = (0.008, 0.02, 0.032, 1)
        _ReflectionColor ("Sky Reflection Colour", Color) = (0.05, 0.075, 0.11, 1)
        [HDR] _GlintColor ("Moon Glint Colour", Color) = (1.6, 1.7, 1.9, 1)
        _GlintSharpness ("Moon Glint Sharpness", Range(16, 2048)) = 600
        _WaveScale ("Wave Scale", Float) = 0.12
        _WaveSpeed ("Wave Speed", Float) = 0.7
        _WaveStrength ("Wave Strength", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "Ocean"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ReflectionColor;
                half4 _GlintColor;
                float _GlintSharpness;
                float _WaveScale;
                float _WaveSpeed;
                float _WaveStrength;
            CBUFFER_END

            // Direction (xy), relative frequency (z) and relative amplitude (w) of each wave.
            static const float4 kWaves[4] =
            {
                float4( 0.94,  0.34, 1.00, 1.00),
                float4(-0.42,  0.91, 1.73, 0.55),
                float4( 0.17, -0.99, 2.61, 0.35),
                float4(-0.81, -0.59, 4.13, 0.20),
            };

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                return output;
            }

            float2 WaveSlope(float2 position, float time)
            {
                float2 slope = 0;
                for (int i = 0; i < 4; i++)
                {
                    float2 direction = kWaves[i].xy;
                    float frequency = _WaveScale * kWaves[i].z;
                    float phase = dot(direction, position) * frequency + time * _WaveSpeed * sqrt(kWaves[i].z);
                    slope += direction * kWaves[i].w * cos(phase);
                }
                return slope;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 slope = WaveSlope(input.positionWS.xz, _Time.y) * _WaveStrength;
                float3 normalWS = normalize(float3(-slope.x, 1.0, -slope.y));
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                half fresnel = pow(1.0 - saturate(dot(normalWS, viewWS)), 5.0);
                half3 colour = lerp(_DeepColor.rgb, _ReflectionColor.rgb, saturate(0.15 + fresnel));

                Light moon = GetMainLight();
                float3 halfVector = normalize(moon.direction + viewWS);
                half glint = pow(saturate(dot(normalWS, halfVector)), _GlintSharpness);
                colour += glint * _GlintColor.rgb * moon.color;

                // Fog per pixel: the plane is huge and coarse, so per-vertex fog would be visibly wrong.
                float4 positionCS = TransformWorldToHClip(input.positionWS);
                colour = MixFog(colour, ComputeFogFactor(positionCS.z));
                return half4(colour, 1.0);
            }
            ENDHLSL
        }
    }
}

// Night ocean for URP. Rolling Gerstner waves move the vertices of the dense OceanSurface mesh (fading out far
// from the island, where fog hides the sea); small travelling ripples add detail to the lighting; crests get a
// lighter, foamy colour; the moon adds glints and the sky a fresnel reflection. No textures.
Shader "BreakOut08/Ocean"
{
    Properties
    {
        _DeepColor ("Deep Colour", Color) = (0.008, 0.02, 0.032, 1)
        _ReflectionColor ("Sky Reflection Colour", Color) = (0.05, 0.075, 0.11, 1)
        _CrestColor ("Wave Crest Colour", Color) = (0.12, 0.17, 0.21, 1)
        [HDR] _GlintColor ("Moon Glint Colour", Color) = (1.6, 1.7, 1.9, 1)
        _GlintSharpness ("Moon Glint Sharpness", Range(16, 2048)) = 600

        [Header(Rolling waves)]
        _WaveHeight ("Wave Height (m)", Float) = 0.7
        _WaveLength ("Main Wave Length (m)", Float) = 38
        _WaveSteepness ("Wave Steepness", Range(0, 1)) = 0.55
        _WaveSpeedScale ("Wave Speed", Float) = 1
        _WaveFadeStart ("Waves Fade From (m)", Float) = 400
        _WaveFadeEnd ("Waves Gone At (m)", Float) = 650

        [Header(Ripples)]
        _WaveScale ("Ripple Scale", Float) = 0.12
        _WaveSpeed ("Ripple Speed", Float) = 0.7
        _WaveStrength ("Ripple Strength", Range(0, 1)) = 0.3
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
                half4 _CrestColor;
                half4 _GlintColor;
                float _GlintSharpness;
                float _WaveHeight;
                float _WaveLength;
                float _WaveSteepness;
                float _WaveSpeedScale;
                float _WaveFadeStart;
                float _WaveFadeEnd;
                float _WaveScale;
                float _WaveSpeed;
                float _WaveStrength;
            CBUFFER_END

            // Direction (xy), wavelength factor (z) and amplitude factor (w) of each rolling wave.
            static const float4 kSwell[4] =
            {
                float4( 0.94,  0.34, 1.00, 1.00),
                float4( 0.62,  0.78, 0.62, 0.55),
                float4( 0.97, -0.24, 0.41, 0.32),
                float4( 0.30,  0.95, 0.27, 0.18),
            };

            // Direction (xy), relative frequency (z) and relative amplitude (w) of each ripple.
            static const float4 kRipples[4] =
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
                float3 normalWS : TEXCOORD1;
                float height : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 centreWS = TransformObjectToWorld(float3(0, 0, 0));
                float fade = 1.0 - saturate((distance(positionWS.xz, centreWS.xz) - _WaveFadeStart) / max(_WaveFadeEnd - _WaveFadeStart, 1.0));

                float3 offset = 0;
                float3 normal = float3(0, 1, 0);
                for (int i = 0; i < 4; i++)
                {
                    float2 direction = kSwell[i].xy;
                    float wavelength = max(_WaveLength * kSwell[i].z, 0.5);
                    float k = 6.2831853 / wavelength;
                    float amplitude = _WaveHeight * kSwell[i].w * fade;
                    float speed = sqrt(9.81 / k) * _WaveSpeedScale;
                    float steepness = _WaveSteepness / max(k * _WaveHeight * 4.0, 0.001);
                    float phase = k * (dot(direction, positionWS.xz) - speed * _Time.y);
                    float s = sin(phase);
                    float c = cos(phase);

                    offset.xz += direction * (steepness * amplitude * c);
                    offset.y += amplitude * s;
                    normal.xz -= direction * (k * amplitude * c);
                    normal.y -= steepness * k * amplitude * s;
                }

                positionWS += offset;
                Varyings output;
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = normalize(normal);
                output.height = offset.y;
                return output;
            }

            float2 RippleSlope(float2 position, float time)
            {
                float2 slope = 0;
                for (int i = 0; i < 4; i++)
                {
                    float2 direction = kRipples[i].xy;
                    float frequency = _WaveScale * kRipples[i].z;
                    float phase = dot(direction, position) * frequency + time * _WaveSpeed * sqrt(kRipples[i].z);
                    slope += direction * kRipples[i].w * cos(phase);
                }
                return slope;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 ripple = RippleSlope(input.positionWS.xz, _Time.y) * _WaveStrength;
                float3 normalWS = normalize(input.normalWS + float3(-ripple.x, 0.0, -ripple.y));
                float3 viewWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                half fresnel = pow(1.0 - saturate(dot(normalWS, viewWS)), 5.0);
                half3 colour = lerp(_DeepColor.rgb, _ReflectionColor.rgb, saturate(0.15 + fresnel));

                // Lighter, foamy colour on the tops of the waves.
                half crest = saturate((input.height / max(_WaveHeight, 0.01) - 0.35) / 0.65);
                colour = lerp(colour, _CrestColor.rgb, crest * crest);

                Light moon = GetMainLight();
                float3 halfVector = normalize(moon.direction + viewWS);
                half glint = pow(saturate(dot(normalWS, halfVector)), _GlintSharpness);
                colour += glint * _GlintColor.rgb * moon.color;

                // Fog per pixel: far from the island the mesh is coarse, so per-vertex fog would be visibly wrong.
                float4 positionCS = TransformWorldToHClip(input.positionWS);
                colour = MixFog(colour, ComputeFogFactor(positionCS.z));
                return half4(colour, 1.0);
            }
            ENDHLSL
        }
    }
}

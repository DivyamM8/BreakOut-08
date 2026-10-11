// Night skybox for URP: dark gradient, procedural stars and a full moon placed in the direction of the
// scene's main (moon) light, so the moon in the sky always matches the moonlight.
Shader "BreakOut08/NightSky"
{
    Properties
    {
        _ZenithColor ("Zenith Colour", Color) = (0.004, 0.007, 0.016, 1)
        _HorizonColor ("Horizon Colour (match the fog)", Color) = (0.02, 0.03, 0.045, 1)
        _HorizonBlend ("Horizon Blend", Range(0.01, 1)) = 0.25
        _StarDensity ("Star Density", Range(0, 0.2)) = 0.06
        _StarBrightness ("Star Brightness", Float) = 1.2
        _StarGrid ("Star Grid", Float) = 220
        [HDR] _MoonColor ("Moon Colour", Color) = (2.4, 2.45, 2.6, 1)
        _MoonSize ("Moon Size (degrees)", Range(0.3, 5)) = 1.8
        [HDR] _MoonGlowColor ("Moon Glow Colour", Color) = (0.12, 0.16, 0.24, 1)
        _MoonGlowSize ("Moon Glow Spread", Range(1, 2000)) = 90
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "NightSky"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            // Core.hlsl includes Input.hlsl, which declares _MainLightPosition (set by URP every frame).
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                float _HorizonBlend;
                float _StarDensity;
                float _StarBrightness;
                float _StarGrid;
                half4 _MoonColor;
                float _MoonSize;
                half4 _MoonGlowColor;
                float _MoonGlowSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            half Stars(float3 direction)
            {
                float3 grid = direction * _StarGrid;
                float3 cell = floor(grid);
                float chance = Hash(cell);
                if (chance > _StarDensity)
                    return 0;

                float3 starPosition = cell + float3(Hash(cell + 11.1), Hash(cell + 23.7), Hash(cell + 37.3));
                float distanceToStar = length(grid - starPosition);
                float twinkle = 0.75 + 0.25 * sin(_Time.y * (1.5 + 3.0 * Hash(cell + 5.0)) + chance * 60.0);
                return saturate(1.0 - distanceToStar * 2.2) * (0.3 + 0.7 * Hash(cell + 3.0)) * twinkle;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float height = direction.y;

                half3 colour = lerp(_HorizonColor.rgb, _ZenithColor.rgb, saturate(height / _HorizonBlend));

                // Stars fade out towards the horizon, where the fog colour takes over.
                colour += Stars(direction) * _StarBrightness * saturate(height * 4.0);

                float3 moonDirection = normalize(_MainLightPosition.xyz);
                float moonCos = dot(direction, moonDirection);
                float diskCos = cos(radians(_MoonSize * 0.5));
                float edge = (1.0 - diskCos) * 0.15;
                half disk = smoothstep(diskCos - edge, diskCos + edge, moonCos);

                // Faint darker patches on the disk, so it reads as a moon rather than a lamp.
                float3 diskPoint = (direction - moonDirection) / max(1.0 - diskCos, 1e-4);
                half patches = 0.82 + 0.18 * sin(diskPoint.x * 3.1 + 1.3) * sin(diskPoint.y * 2.7 + 0.4) * sin(diskPoint.z * 2.3 + 2.1);

                half glow = pow(saturate(moonCos), _MoonGlowSize);
                colour += _MoonGlowColor.rgb * glow;
                colour = lerp(colour, _MoonColor.rgb * patches, disk * step(0.0, height));

                return half4(colour, 1.0);
            }
            ENDHLSL
        }
    }
}

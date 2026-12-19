Shader "DLMTP/PonyMagic/ScreenEdge"
{
    Properties
    {
        [HDR] _MagicColor ("Magic Color", Color) = (0.92, 0.20, 1.0, 1.0)
        [HDR] _HotColor ("Hot Filament Color", Color) = (1.0, 0.68, 0.95, 1.0)
        _Intensity ("Intensity", Range(0, 8)) = 2.8
        _EdgeWidth ("Screen Edge Width", Range(0.002, 0.12)) = 0.035
        _EdgeSoftness ("Screen Edge Softness", Range(0.001, 0.08)) = 0.018
        _NoiseScale ("Noise Scale", Range(0.2, 20)) = 7.0
        _Speed ("Animation Speed", Range(0, 8)) = 1.25
        _Breakup ("Torn Edge Breakup", Range(0, 1)) = 0.52
        _FilamentWidth ("Filament Width", Range(0.005, 0.3)) = 0.055
        _FilamentDensity ("Filament Density", Range(1, 32)) = 8
        _Spill ("Sparse Energy Spill", Range(0, 1)) = 0.28
        _Seed ("Seed", Float) = 0
        _Alpha ("Overall Opacity", Range(0, 1)) = 1
        _BodyOpacity ("Body Coverage Opacity", Range(0, 1)) = 0.28
        _BodyIntensity ("Body Inner Glow", Range(0, 2)) = 0.35
        _MagicMask ("Magic Mask", 2D) = "black" {}
        _DepthBias ("Mask Depth Bias", Float) = 0.0005
    }

    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One One

        Pass
        {
            Name "MASK"
            Cull Off
            ZWrite On
            ZTest LEqual
            Blend Off
            ColorMask RG

            CGPROGRAM
            #pragma vertex maskVert
            #pragma fragment maskFrag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 positionCS : SV_POSITION;
                float linearEyeDepth : TEXCOORD0;
            };

            v2f maskVert(appdata v)
            {
                v2f o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.linearEyeDepth = -mul(UNITY_MATRIX_MV, v.vertex).z;
                return o;
            }

            float4 maskFrag(v2f i) : SV_Target
            {
                // R marks coverage; G stores linear eye-space depth for the
                // composite pass. The runtime owns the matching depth RT.
                // This is the same linear-eye-depth unit consumed by
                // LinearEyeDepth on _CameraDepthTexture.
                return float4(1.0, i.linearEyeDepth, 0.0, 0.0);
            }
            ENDCG
        }

        Pass
        {
            Name "COMPOSITE"
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _MagicMask;
            float4 _MagicMask_TexelSize;
            sampler2D _CameraDepthTexture;
            float4 _MagicColor;
            float4 _HotColor;
            float _Intensity;
            float _EdgeWidth;
            float _EdgeSoftness;
            float _NoiseScale;
            float _Speed;
            float _Breakup;
            float _FilamentWidth;
            float _FilamentDensity;
            float _Spill;
            float _Seed;
            float _Alpha;
            float _BodyOpacity;
            float _BodyIntensity;
            float _DepthBias;
            float _PonyMagicPreviewTime;
            float _PonyMagicUsePreview;

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise21(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                            lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x),
                            f.y);
            }

            float Fbm(float2 p)
            {
                float value = 0.0;
                float amplitude = 0.56;
                for (int i = 0; i < 4; i++)
                {
                    value += Noise21(p) * amplitude;
                    p = p * 2.03 + float2(7.1, 3.4);
                    amplitude *= 0.49;
                }
                return value;
            }

            float MaskAlpha(float2 uv)
            {
                return saturate(tex2D(_MagicMask, uv).r);
            }

            float MaskDepth(float2 uv)
            {
                // Bilinear filtering blends the empty background's G=0 into
                // the mask edge. Normalize by coverage so target depth stays
                // in the same linear-eye-depth unit as the camera depth.
                float4 sample = tex2D(_MagicMask, uv);
                return sample.g / max(sample.r, 0.001);
            }

            float SceneLinearEyeDepth(float2 uv)
            {
                float rawDepth = tex2D(_CameraDepthTexture, uv).r;
                // Unity's LinearEyeDepth handles perspective and reversed-Z.
                // Explicitly handle orthographic projection instead of
                // assuming the macro does it.
                float perspectiveDepth = LinearEyeDepth(rawDepth);
                #if defined(UNITY_REVERSED_Z)
                    rawDepth = 1.0 - rawDepth;
                #endif
                float orthoDepth = lerp(_ProjectionParams.y, _ProjectionParams.z,
                                        rawDepth);
                return unity_OrthoParams.w > 0.5
                    ? orthoDepth
                    : perspectiveDepth;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = (_PonyMagicUsePreview > 0.5
                    ? _PonyMagicPreviewTime
                    : _Time.y) * _Speed;
                float coarse = Fbm(uv * _NoiseScale + float2(t * 0.19, _Seed));
                float fine = Fbm(uv * (_NoiseScale * 2.7) +
                                 float2(-t * 0.31, _Seed * 2.1));
                float warped = Fbm(uv * (_NoiseScale * 1.4) +
                                   coarse * 2.2 + t * 0.11);

                float2 texel = _MagicMask_TexelSize.xy;
                float radiusPixels = max(1.0, _EdgeWidth /
                    max(texel.x, 0.000001));
                // The previous shader expanded the full radius as a solid
                // band. Use a narrower core and let _EdgeSoftness fade out.
                float bandPixels = max(1.0, radiusPixels * 0.5);
                float softnessPixels = max(1.0, _EdgeSoftness /
                    max(texel.x, 0.000001));
                float outerPixels = bandPixels + softnessPixels * 0.5;

                // Warp the mask lookup so the edge is not a mechanically
                // dilated polygon. This is deliberately low-frequency.
                // A second, independent noise field keeps the outer edge from
                // following the same polygon as the mask. This is roughly
                // twice the previous displacement.
                float warpNoiseA = Fbm(uv * (_NoiseScale * 0.63) +
                                       float2(t * 0.07, -_Seed * 1.3));
                float warpNoiseB = Fbm(uv * (_NoiseScale * 1.73) +
                                       float2(-t * 0.13, _Seed * 2.7));
                float2 warp = (float2(warpNoiseA, warpNoiseB) - 0.5) *
                    texel * (bandPixels * 0.56 * _Breakup);
                float2 sampleBase = uv + warp;
                const float coverageThreshold = 0.08;
                float centerMask = MaskAlpha(sampleBase);

                // Start invalid so background pixels with an empty mask cannot
                // introduce a zero-depth hit. Only covered neighbors contribute.
                float targetDepth = 1.0e20;
                if (centerMask > coverageThreshold)
                    targetDepth = MaskDepth(sampleBase);

                // 16 directions x 6 uniform radii estimate distance to the
                // nearest covered mask sample instead of taking max coverage.
                // This avoids the 12-corner dilation copy in the old composite.
                float nearestDistance = 1.0e6;
                const int directions = 16;
                const int radii = 6;
                float stepPixels = outerPixels / (float)radii;
                for (int d = 0; d < directions; d++)
                {
                    float angle = (d + 0.5) * 6.2831853 / directions;
                    float2 direction = float2(cos(angle), sin(angle));
                    for (int r = 0; r < radii; r++)
                    {
                        float sampleRadius = stepPixels * (r + 1.0);
                        float2 sampleUv = sampleBase +
                            direction * texel * sampleRadius;
                        float coverage = MaskAlpha(sampleUv);
                        if (coverage > coverageThreshold)
                        {
                            // Use the midpoint of the sampled shell; the outer
                            // shell therefore still has nonzero halo energy.
                            nearestDistance = min(nearestDistance,
                                max(0.0, sampleRadius - stepPixels * 0.5));
                            targetDepth = min(targetDepth, MaskDepth(sampleUv));
                        }
                    }
                }

                // The camera depth is also linear eye-space. The edge and body
                // use separate target depths so warped/nearest-edge samples can
                // never punch holes in the interior or borrow a foreground
                // neighbor's depth.
                float sceneDepth = SceneLinearEyeDepth(uv);
                float depthGate = step(targetDepth, sceneDepth + _DepthBias);

                float bodyCoverage = MaskAlpha(uv);
                float bodyTargetDepth = 1.0e20;
                if (bodyCoverage > 0.001)
                    bodyTargetDepth = MaskDepth(uv);
                float bodyDepthGate = step(bodyTargetDepth, sceneDepth + _DepthBias);

                // The body reads only the unwarped mask. A high floor keeps a
                // soft purple wash over every covered surface while the slow
                // field varies the visible source underneath it.
                float bodyField = Fbm(uv * max(1.0, _NoiseScale * 0.28) +
                                      float2(t * 0.035, -_Seed * 0.37));
                float bodyTexture = lerp(0.72, 1.0,
                    smoothstep(0.20, 0.78, bodyField));
                float bodyIntensityGate = saturate(_Intensity * 0.5);
                float bodyAlpha = bodyCoverage * _BodyOpacity * _Alpha *
                                  bodyIntensityGate * bodyTexture *
                                  bodyDepthGate;

                float outside = 1.0 - saturate(centerMask);
                float distanceFade = 0.0;
                if (nearestDistance < 1.0e5 && outside > 0.001)
                {
                    distanceFade = 1.0 - smoothstep(
                        bandPixels * 0.30, outerPixels, nearestDistance);
                }

                float core = 0.0;
                if (nearestDistance < 1.0e5)
                {
                    core = 1.0 - smoothstep(
                        0.0, max(1.0, bandPixels * 0.32), nearestDistance);
                }
                core *= outside;
                float halo = max(0.0, distanceFade - core);

                // Keep the edge irregular without letting the threshold cut
                // large holes through the outer turbulence.
                float gate = lerp(0.48, 1.0,
                    smoothstep(0.22 + _Breakup * 0.10,
                               0.68 + _Breakup * 0.08,
                               warped + coarse * 0.14));
                float gapNoise = Fbm(uv * (_NoiseScale * 1.9) +
                                     float2(-t * 0.37, _Seed * 3.1));
                float gapMask = lerp(0.72, 1.0,
                    smoothstep(0.16, 0.72, gapNoise));
                // Lower frequency than the old ~1 filamentWidth-period
                // striation. fwidth keeps the bright filament from aliasing
                // into moire at 900px review size.
                float phase = (uv.x * 14.0 + uv.y * 8.0) *
                    (0.55 + max(_FilamentDensity, 1.0) * 0.045) +
                    fine * 3.0 + t * 0.18;
                float aa = max(fwidth(phase), 0.0001);
                float lineHalfWidth = clamp(_FilamentWidth * 1.3,
                                            0.012, 0.12);
                float stripe = abs(frac(phase) - 0.5);
                float filament = (1.0 - smoothstep(lineHalfWidth,
                                                   lineHalfWidth + aa * 2.0,
                                                   stripe)) *
                                 distanceFade * gate;
                float spill = smoothstep(0.92, 0.995, fine + coarse * 0.10) *
                              distanceFade * gate * _Spill;
                float pulse = 0.78 + 0.22 * sin(t * 2.0 + coarse * 9.0 + _Seed * 3.7);
                float coreEnergy = core * (0.18 + 0.82 * gate);
                float haloEnergy = halo * gate * 0.52;
                float brightness = saturate(
                    (coreEnergy + haloEnergy + filament * 0.24 +
                     spill * 0.10) * pulse * gapMask);
                float3 edgeColor = lerp(_MagicColor.rgb, _HotColor.rgb,
                                        saturate(core * 0.30 + filament * 0.35 +
                                                 fine * 0.08));
                float edgeEmission = brightness * _Intensity * _Alpha *
                                     depthGate * 0.18;

                // One/OneMinusSrcAlpha receives bodyAlpha for the source
                // transmission term. Edge energy remains additive RGB and does
                // not reduce the visibility of the source model.
                float3 bodyTint = _MagicColor.rgb *
                    (1.0 + _BodyIntensity * bodyTexture * 0.75);
                float3 color = bodyTint * bodyAlpha + edgeColor * edgeEmission;
                return float4(color, bodyAlpha);
            }
            ENDCG
        }
    }
    FallBack Off
}

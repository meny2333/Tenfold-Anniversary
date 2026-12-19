Shader "DLMTP/PonyMagic/RoBorgBridge"
{
    Properties
    {
        _MainTex ("Legacy Mask (R coverage, G linear eye depth)", 2D) = "black" {}
        _MagicMask ("Magic Mask (R coverage, G linear eye depth)", 2D) = "black" {}
        _GlowTex ("Upstream Glow", 2D) = "black" {}
        [HDR] _MagicColor ("Magic Color", Color) = (0.92, 0.20, 1.0, 1.0)
        _BodyOpacity ("Body Opacity", Range(0, 1)) = 0.28
        _BodyIntensity ("Body Intensity", Range(0, 2)) = 0.35
        _Intensity ("Intensity", Range(0, 8)) = 2.8
        _Alpha ("Overall Opacity", Range(0, 1)) = 1
        _DepthBias ("Depth Bias", Range(0, 0.1)) = 0.0005
        _MaskThreshold ("Mask Threshold", Range(0, 1)) = 0.5
        _UseMainTex ("Use Legacy MainTex", Float) = 0
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            Name "MASK_TO_BINARY"
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _MagicMask;
            float _MaskThreshold;
            float _UseMainTex;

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

            float4 SampleMask(float2 uv)
            {
                float4 legacyMask = tex2D(_MainTex, uv);
                float4 magicMask = tex2D(_MagicMask, uv);
                return lerp(magicMask, legacyMask, saturate(_UseMainTex));
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float coverage = step(_MaskThreshold, SampleMask(i.uv).r);
                return float4(coverage.xxx, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Name "MASK_DEPTH_TO_RAW"
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _MagicMask;
            float _MaskThreshold;
            float _UseMainTex;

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

            float4 SampleMask(float2 uv)
            {
                float4 legacyMask = tex2D(_MainTex, uv);
                float4 magicMask = tex2D(_MagicMask, uv);
                return lerp(magicMask, legacyMask, saturate(_UseMainTex));
            }

            float RecoverMaskEyeDepth(float4 mask)
            {
                return max(mask.g / max(mask.r, 0.001), 0.0);
            }

            float RawDepthFromEye(float linearEyeDepth)
            {
                const float epsilon = 0.000001;
                float nearPlane = max(_ProjectionParams.y, epsilon);
                float farPlane = max(_ProjectionParams.z, nearPlane + epsilon);
                float orthographic = step(0.5, unity_OrthoParams.w);

                float safeEye = clamp(linearEyeDepth, nearPlane, farPlane);
                float perspectiveRaw =
                    (1.0 / safeEye - _ZBufferParams.w) / _ZBufferParams.z;
                float orthographicRaw =
                    (safeEye - nearPlane) / (farPlane - nearPlane);

#if defined(UNITY_REVERSED_Z)
                orthographicRaw = 1.0 - orthographicRaw;
#endif
                return saturate(lerp(perspectiveRaw, orthographicRaw, orthographic));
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
                float4 mask = SampleMask(i.uv);
                float coverage = step(_MaskThreshold, mask.r);
                float farRaw = RawDepthFromEye(_ProjectionParams.z);
                float maskEyeDepth = RecoverMaskEyeDepth(mask);
                float maskRaw = RawDepthFromEye(maskEyeDepth);
                float rawDepth =
                    lerp(farRaw, maskRaw, coverage * step(0.0, maskEyeDepth));
                return float4(rawDepth.xxx, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Name "SCENE_DEPTH_TO_RAW"
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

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

            v2f vert(appdata v)
            {
                v2f o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float rawDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);
                return float4(rawDepth.xxx, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Name "PREMULT_BODY_AND_GLOW"
            Blend One OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _MagicMask;
            sampler2D _GlowTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            float4 _MagicColor;
            float _BodyOpacity;
            float _BodyIntensity;
            float _Intensity;
            float _Alpha;
            float _DepthBias;
            float _MaskThreshold;
            float _UseMainTex;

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

            float4 SampleMask(float2 uv)
            {
                float4 legacyMask = tex2D(_MainTex, uv);
                float4 magicMask = tex2D(_MagicMask, uv);
                return lerp(magicMask, legacyMask, saturate(_UseMainTex));
            }

            float RecoverMaskEyeDepth(float4 mask)
            {
                return max(mask.g / max(mask.r, 0.001), 0.0);
            }

            float SceneEyeDepthFromRaw(float rawDepth)
            {
                float perspectiveEyeDepth = LinearEyeDepth(rawDepth);
                float orthographicRawDepth = saturate(rawDepth);
#if defined(UNITY_REVERSED_Z)
                orthographicRawDepth = 1.0 - orthographicRawDepth;
#endif
                float orthographicEyeDepth = lerp(
                    _ProjectionParams.y,
                    _ProjectionParams.z,
                    orthographicRawDepth);
                return lerp(
                    perspectiveEyeDepth,
                    orthographicEyeDepth,
                    step(0.5, unity_OrthoParams.w));
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.positionCS = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float4 mask = SampleMask(i.uv);
                float coverage = step(_MaskThreshold, mask.r);

                float sceneRaw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);
                float sceneEyeDepth = SceneEyeDepthFromRaw(sceneRaw);
                float maskEyeDepth = RecoverMaskEyeDepth(mask);
                float bodyVisible =
                    step(maskEyeDepth - _DepthBias, sceneEyeDepth);
                float visibleCoverage = coverage * bodyVisible;

                // Upstream Glow performs its own depth test. This second guard
                // prevents a body/glow fragment from surviving on top of a
                // nearer scene surface after the upstream mask was distorted.
                float glowGuard = lerp(1.0, bodyVisible, coverage);

                float4 glow = tex2D(_GlowTex, i.uv);
                float glowAlpha =
                    saturate(glow.a * _Intensity * _Alpha * glowGuard);
                float3 glowPremultiplied = glow.rgb * glowAlpha;

                float bodyAlpha =
                    saturate(visibleCoverage * _BodyOpacity * _Alpha);
                float3 bodyPremultiplied =
                    _MagicColor.rgb * (_BodyIntensity * _Intensity) * bodyAlpha;

                float outputAlpha = saturate(bodyAlpha + glowAlpha);
                float3 outputColor = bodyPremultiplied + glowPremultiplied;
                return float4(outputColor, outputAlpha);
            }
            ENDCG
        }
    }

    FallBack Off
}

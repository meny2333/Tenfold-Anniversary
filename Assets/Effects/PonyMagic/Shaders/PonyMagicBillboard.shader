Shader "DLMTP/PonyMagic/Billboard"
{
    Properties
    {
        [HDR] _MagicColor ("Magic Color", Color) = (0.92, 0.20, 1.0, 1.0)
        [HDR] _HotColor ("Hot Filament Color", Color) = (1.0, 0.68, 0.95, 1.0)
        _Intensity ("Intensity", Range(0, 8)) = 2.8
        _Seed ("Seed", Float) = 0
        _Alpha ("Opacity", Range(0, 1)) = 1
        _Speed ("Speed", Range(0, 8)) = 1.25
        _BillboardSpill ("Billboard Spill", Range(0, 1)) = 0.28
        _DepthBias ("Depth Bias", Float) = 0.0005
        [HideInInspector] _BillboardCenter ("Billboard Center", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BillboardRight ("Billboard Right", Vector) = (1, 0, 0, 0)
        [HideInInspector] _BillboardUp ("Billboard Up", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One One

        Pass
        {
            Name "BILLBOARD"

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
                float3 color : TEXCOORD1;
                float intensity : TEXCOORD2;
                float seed : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
                float linearEyeDepth : TEXCOORD5;
            };

            float4 _MagicColor;
            float4 _HotColor;
            float _Intensity;
            float _Seed;
            float _Alpha;
            float _Speed;
            float _BillboardSpill;
            float _DepthBias;
            float4 _BillboardCenter;
            float4 _BillboardRight;
            float4 _BillboardUp;
            sampler2D _CameraDepthTexture;
            float _PonyMagicPreviewTime;
            float _PonyMagicUsePreview;
            float4x4 _PonyMagicViewProjection;
            float4x4 _PonyMagicWorldToCamera;

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float SceneLinearEyeDepth(float2 uv)
            {
                float rawDepth = tex2D(_CameraDepthTexture, uv).r;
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
                // The runtime supplies a centered XY quad and per-camera
                // world-space basis. Right/Up include the requested size.
                float3 worldPosition = _BillboardCenter.xyz
                    + _BillboardRight.xyz * v.vertex.x
                    + _BillboardUp.xyz * v.vertex.y;
                o.positionCS = mul(_PonyMagicViewProjection, float4(worldPosition, 1.0));
                o.uv = v.uv * 2.0 - 1.0;
                o.color = _MagicColor.rgb;
                o.intensity = _Intensity;
                o.seed = _Seed;
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.linearEyeDepth = -mul(_PonyMagicWorldToCamera,
                                        float4(worldPosition, 1.0)).z;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float radius = length(i.uv);
                if (radius > 1.0) discard;
                float2 screenUv = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                float sceneDepth = SceneLinearEyeDepth(screenUv);
                // Bias is a tolerance for coplanar/quantized depth. A nearer
                // foreground surface still blocks the billboard.
                float depthGate = step(i.linearEyeDepth,
                                       sceneDepth + _DepthBias);
                float t = (_PonyMagicUsePreview > 0.5 ? _PonyMagicPreviewTime : _Time.y) * _Speed;
                float noise = Hash21(float2(floor(i.uv * 7.0) + i.seed * 17.0));
                float pulse = 0.72 + 0.28 * sin(t * 2.2 + i.seed * 9.0);
                float streak = pow(saturate(1.0 - abs(i.uv.y) * (5.0 + noise * 8.0)), 2.0);
                float core = pow(saturate(1.0 - radius), 3.2);
                float spill = smoothstep(0.84, 0.98, noise + streak * 0.12) *
                               _BillboardSpill;
                float alpha = (core * 0.7 + streak * 0.45 + spill * 0.35) *
                              _Alpha * pulse * depthGate;
                float3 color = lerp(i.color, _HotColor.rgb, streak * 0.55);
                color *= i.intensity * alpha * 0.75;
                return float4(color, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}

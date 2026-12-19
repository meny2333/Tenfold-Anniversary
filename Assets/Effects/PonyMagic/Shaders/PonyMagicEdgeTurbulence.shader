Shader "DLMTP/PonyMagic/EdgeTurbulence"
{
    Properties
    {
        [HDR] _MagicColor ("Magic Color", Color) = (0.92, 0.20, 1.0, 1.0)
        [HDR] _HotColor ("Hot Filament Color", Color) = (1.0, 0.68, 0.95, 1.0)
        _Intensity ("Intensity", Range(0, 8)) = 2.8
        _EdgeWidth ("Edge Width", Range(0.01, 1.0)) = 0.34
        _NoiseScale ("Noise Scale", Range(0.2, 12.0)) = 3.6
        _Speed ("Animation Speed", Range(0, 8)) = 1.25
        _Breakup ("Torn Edge Breakup", Range(0, 1)) = 0.46
        _FilamentWidth ("Filament Width", Range(0.005, 0.3)) = 0.055
        _Spill ("Sparse Energy Spill", Range(0, 1)) = 0.24
        _Seed ("Seed", Float) = 0
        _Alpha ("Overall Opacity", Range(0, 1)) = 1
        _BoundsCenter ("Mesh Bounds Center", Vector) = (0,0,0,0)
        _BoundsSize ("Mesh Bounds Size", Vector) = (1,1,1,0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        LOD 100
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One

        Pass
        {
            Name "MAGIC"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            float4 _MagicColor;
            float4 _HotColor;
            float _Intensity;
            float _EdgeWidth;
            float _NoiseScale;
            float _Speed;
            float _Breakup;
            float _FilamentWidth;
            float _Spill;
            float _Seed;
            float _Alpha;
            float4 _BoundsCenter;
            float4 _BoundsSize;
            float _PonyMagicPreviewTime;
            float _PonyMagicUsePreview;

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise31(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(lerp(Hash31(i + float3(0,0,0)), Hash31(i + float3(1,0,0)), f.x),
                         lerp(Hash31(i + float3(0,1,0)), Hash31(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(Hash31(i + float3(0,0,1)), Hash31(i + float3(1,0,1)), f.x),
                         lerp(Hash31(i + float3(0,1,1)), Hash31(i + float3(1,1,1)), f.x), f.y),
                    f.z);
            }

            float Fbm(float3 p)
            {
                float value = 0.0;
                float amplitude = 0.56;
                for (int i = 0; i < 4; i++)
                {
                    value += Noise31(p) * amplitude;
                    p = p * 2.03 + float3(7.1, 3.4, 9.7);
                    amplitude *= 0.49;
                }
                return value;
            }

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                float3 normalizedPosition = (p - _BoundsCenter.xyz) /
                    max(_BoundsSize.xyz, float3(0.0001, 0.0001, 0.0001));
                float t = _PonyMagicUsePreview > 0.5 ? _PonyMagicPreviewTime : _Time.y;
                float3 noisePosition = normalizedPosition * _NoiseScale;
                float n0 = Fbm(noisePosition * 0.32 + float3(_Seed * 1.73, _Seed, 4.7) + t * _Speed * 0.18);
                float n1 = Fbm(noisePosition * 1.31 + float3(9.3, _Seed * 0.71, 2.1) - t * _Speed * 0.31);
                float wave = (n0 - 0.5) * 2.0;
                float fracture = pow(saturate((n1 - 0.34) / 0.66), 2.0);
                float amount = _EdgeWidth * (0.055 + _Breakup * 0.12);
                p += normalize(v.normal + float3(0.0001, 0, 0)) *
                     wave * amount * (0.38 + fracture * 1.35);
                o.positionCS = UnityObjectToClipPos(float4(p, 1.0));
                o.positionOS = p;
                float3 positionWS = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz;
                o.normalWS = UnityObjectToWorldNormal(v.normal);
                o.viewWS = UnityWorldSpaceViewDir(positionWS);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float facing = abs(dot(normalize(i.normalWS), normalize(i.viewWS)));
                float edge = pow(1.0 - smoothstep(0.015, max(0.06, _EdgeWidth * 0.82), facing), 1.35);

                float3 normalizedPosition = (i.positionOS - _BoundsCenter.xyz) /
                                            max(_BoundsSize.xyz, float3(0.0001, 0.0001, 0.0001));
                float3 q = normalizedPosition * _NoiseScale;
                float t = (_PonyMagicUsePreview > 0.5 ? _PonyMagicPreviewTime : _Time.y) * _Speed;
                float coarse = Fbm(q * 0.62 + float3(t * 0.21, -t * 0.14, _Seed));
                float fine = Fbm(q * 2.43 + float3(-t * 0.34, t * 0.29, _Seed * 2.1));
                float warped = Fbm(q * 1.1 + coarse * 2.6 + float3(t * 0.17, t * 0.09, 0));
                float gate = smoothstep(0.40 + _Breakup * 0.15,
                                        0.62 + _Breakup * 0.15,
                                        warped + coarse * 0.12);
                float tear = pow(edge, 1.4) * gate * (0.42 + fine * 0.58);

                float angle = atan2(normalizedPosition.y, normalizedPosition.x);
                float striation = abs(frac((angle * 3.8197186 + normalizedPosition.z * 2.7 + fine * 0.85 + t * 0.18) / 0.16) - 0.5);
                float filament = 1.0 - smoothstep(_FilamentWidth * 0.3, _FilamentWidth, striation);
                filament *= edge * gate * smoothstep(0.48, 0.80, fine + warped * 0.28);

                float spill = smoothstep(0.84 - _Spill * 0.18, 0.97,
                                         fine + warped * 0.24) * _Spill * edge * gate;
                float pulse = 0.78 + 0.22 * sin(t * 2.1 + coarse * 10.0 + _Seed * 3.7);
                float brightness = saturate((tear * 0.58 + filament * 1.02 + spill * 0.58) * pulse);

                float3 color = lerp(_MagicColor.rgb, _HotColor.rgb,
                                    saturate(filament * 0.62 + fine * 0.16));
                color *= _Intensity * brightness * 0.65 * _Alpha * edge;
                float alpha = saturate(brightness * _Alpha * edge);
                return float4(color, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}

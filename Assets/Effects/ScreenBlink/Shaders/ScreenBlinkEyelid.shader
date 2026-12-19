// Adapted from Sajmon101/Eye-Shader (MIT, commit 26be11b6970a520d3ba5c1c2b20181dd18b78f04).
// The source's Wirl.shader established the normalized UV field
//   arg = 1.2 * (uv - 0.5); fig = (arg.x^2 + (arg.y * closing)^2) * 0.4;
// and a 3x3 box blur around the sampled image. This version keeps that
// derivation for the corner falloff and blur, but replaces the radial
// subtractive mask with explicit upper/lower curved lid boundaries so the
// result can be fully open (identity) and fully closed (opaque black).
Shader "Hidden/ScreenBlink/WirlAdapted"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Closure ("Closure", Range(0, 1)) = 0
        _Softness ("Softness", Range(0.001, 0.2)) = 0.035
        _UpperArc ("Upper Arc", Range(0, 0.2)) = 0.06
        _LowerArc ("Lower Arc", Range(0, 0.2)) = 0.05
        _BlurPixels ("Blur Pixels", Range(0, 8)) = 2.5
        _Vignette ("Vignette", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Closure;
            float _Softness;
            float _UpperArc;
            float _LowerArc;
            float _BlurPixels;
            float _Vignette;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float c = saturate(_Closure);
                float2 uv = i.uv;
                float3 source = tex2D(_MainTex, uv).rgb;

                // Hard guarantees: open is identity, closed is opaque black.
                if (c <= 0.0001)
                    return fixed4(source, 1.0);
                if (c >= 0.9999)
                    return fixed4(0.0, 0.0, 0.0, 1.0);

                // Source-derived normalized field (Wirl.shader).
                float2 arg = 1.2 * (uv - 0.5);
                float fig = (arg.x * arg.x + (arg.y * c) * (arg.y * c)) * 0.4;

                // Lens-shaped lid aperture. The arcs peak mid-blink and meet
                // on the seam at c = 1.
                float arcMix = 4.0 * c * (1.0 - c);
                float x = uv.x * 2.0 - 1.0;
                float lens = saturate(1.0 - x * x);
                float seam = 0.54 + 0.02 * lens;
                const float openMargin = 0.08;
                float yUpper = lerp(1.0 + openMargin, seam, c)
                    + _UpperArc * arcMix * lens;
                float yLower = lerp(-openMargin, seam, c)
                    - _LowerArc * arcMix * lens;
                float soft = _Softness * (0.65 + 0.7 * c);

                // uv.y grows upward: the upper lid owns y > yUpper and the
                // lower lid owns y < yLower. Both terms are 1 inside black.
                float above = smoothstep(-soft, soft, uv.y - yUpper);
                float below = smoothstep(-soft, soft, yLower - uv.y);
                float alpha = saturate(max(above, below));
                float seal = smoothstep(0.965, 1.0, c);
                alpha = lerp(alpha, 1.0, seal);

                // Source 3x3 box blur, faded in only during the moving phase.
                float blurPixels = _BlurPixels * arcMix;
                float3 blurred = float3(0.0, 0.0, 0.0);
                [unroll] for (int bx = -1; bx <= 1; ++bx)
                {
                    [unroll] for (int by = -1; by <= 1; ++by)
                    {
                        float2 offset = float2(bx, by)
                            * _MainTex_TexelSize.xy * blurPixels;
                        blurred += tex2D(_MainTex, uv + offset).rgb;
                    }
                }
                blurred /= 9.0;

                // Keep the source's subtractive fig term as a restrained
                // corner falloff; the lid itself is the alpha mask above.
                float3 color = blurred
                    * (1.0 - saturate(fig * _Vignette * arcMix * 2.0));
                color *= (1.0 - alpha);
                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}

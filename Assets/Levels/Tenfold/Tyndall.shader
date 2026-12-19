Shader "Tenfold/Tyndall" {
 Properties {
  _Color ("Beam Color", Color) = (1.0, 0.96, 0.84, 0.24)
  _Speed ("Shimmer Speed", Float) = 0.55
 }
 SubShader {
  Tags { "Queue"="Transparent+5" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   ZWrite Off
   Cull Off
   Blend SrcAlpha One
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"

   fixed4 _Color;
   float _Speed;
   float _LetterTime;

   struct appdata {
    float4 vertex : POSITION;
    float2 uv     : TEXCOORD0;
    fixed4 color  : COLOR;
   };
   struct v2f {
    float4 pos   : SV_POSITION;
    float2 uv    : TEXCOORD0;
    fixed4 color : COLOR;
   };

   v2f vert(appdata v) {
    v2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = v.uv;
    o.color = v.color;
    return o;
   }

   fixed4 frag(v2f i) : SV_Target {
    // Soft feathered lateral cross-section (u in [0,1]) + gentle vertical top/bottom falloff (v in [0,1])
    float across = sin(saturate(i.uv.x) * 3.14159265);
    across = pow(across, 2.2);
    float topFade = smoothstep(0.0, 0.20, 1.0 - i.uv.y);
    float botFade = smoothstep(0.0, 0.45, i.uv.y);
    // Subtle sun-dappled Tyndall striations slowly breathing through the canopy
    float t = _LetterTime * _Speed;
    float striation = 0.72
        + 0.18 * sin(i.uv.x * 16.0 + t * 1.1 + i.color.a * 6.28318)
        + 0.10 * sin(i.uv.x * 29.0 - t * 0.7 + i.uv.y * 3.0);
    float a = _Color.a * across * topFade * botFade * striation;
    return fixed4(_Color.rgb * i.color.rgb, saturate(a));
   }
   ENDCG
  }
 }
}

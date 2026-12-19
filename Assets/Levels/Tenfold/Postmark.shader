Shader "Tenfold/Postmark" {
 Properties { _MainTex ("Letterpress", 2D) = "white" {} }
 SubShader {
 Tags { "Queue"="Overlay" "RenderType"="Transparent" }
 Pass {
  ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 _Stamp;
  struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
  v2f vert(float4 vertex:POSITION) {
    v2f o;
    float w=min(1.78,1.61/max(.4,_Stamp.w));
    o.pos=float4(-.963+vertex.x*w, .91+(vertex.y-1)*w*_Stamp.w*.203125-.05*_Stamp.z,0,1);
    o.pos.y*=_ProjectionParams.x;
    o.uv=float2(vertex.x,(7.-_Stamp.x+vertex.y)/8.); return o;
  }
  float4 frag(v2f i):SV_Target { float4 c=tex2D(_MainTex,i.uv); c.a*=_Stamp.y;return c; }
  ENDCG
 }
 }
}

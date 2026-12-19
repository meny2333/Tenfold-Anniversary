Shader "Tenfold/Undertow" {
 SubShader {
 Pass {
  Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float _LetterTime;
  struct v2f {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 data:TEXCOORD1;};
  v2f vert(float4 p:POSITION,float4 tint:COLOR) {
    v2f o; o.pos=UnityObjectToClipPos(p);o.uv=p.xz;
    o.data=float2(tint.r,-UnityObjectToViewPos(p).z);return o;
  }
  float4 frag(v2f i):SV_Target {
    float t=_LetterTime;
    float2 uv=i.uv*.21;
    uv+=.193*sin(2.31*uv.yx+t*.84)+.116*sin(4.12*uv-t*.8);
    float2 index=floor(uv), delta=frac(uv);
    float first=8., second=8.;
    for(int a=-1;a<=1;a++) for(int b=-1;b<=1;b++) {
      float2 g=float2(a,b),p=index+g;
      float2 r=frac(sin(float2(dot(p,float2(28.74,8.36)),dot(p,float2(17.47,34.23))))*6123.14);
      float l=length(g+.5+.4*sin(6.28*r+t*.63)-delta);
      second=min(second,max(l,first));first=min(first,l);
    }
    float edge=second-first;
    float3 hot=lerp(float3(.27,.008,.038),float3(1.,.08,.008),exp(-4*edge)) + float3(1.,.62,.09)*exp(-21*edge);
    float3 sea=lerp(float3(.015,.25,.59),float3(.033,.56,.79),.5+.35*sin(uv.y+uv.x*.83)) + float3(.38,.51,.44)*exp(-38*edge);
    return float4(lerp(lerp(sea,hot,i.data.x),unity_FogColor.rgb,smoothstep(37,74,i.data.y)),1.);
  }
  ENDCG
 }
 }
}

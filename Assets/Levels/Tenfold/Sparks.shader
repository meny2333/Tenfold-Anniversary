Shader "Tenfold/Sparks" {
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Pass {
  ZWrite Off Blend One One Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float _LetterTime;
  struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 rgb:COLOR0; float kind:TEXCOORD1; };
  v2f vert(float4 pos:POSITION,float3 vel:NORMAL,float4 tint:COLOR,float2 corner:TEXCOORD0,float4 seed:TEXCOORD1) {
    v2f o;
    float t=(_LetterTime-seed.x)/seed.y;
    float dt=saturate(t)*seed.y;
    float flash=smoothstep(0,.067,t)*(1.-smoothstep(.23,1.,t));
    if (seed.w>4.5) flash=smoothstep(0,.16,t)*(1.-smoothstep(.65,1.,t));
    float ballistic=seed.w==0||seed.w==2;
    pos.xyz+=vel*lerp(dt,(1.-exp(-1.6*dt))*1.07,ballistic);
    pos.y-=ballistic*2.*dt*dt;
    pos.x+=sin(seed.x*32+dt*2.)*.37;
    float3 view=UnityObjectToViewPos(pos);
    float angle=seed.w>4.5 ? sin(seed.x*17+dt*1.8)*.16 : seed.x*11+dt*.85;
    float2 q=float2(cos(angle),sin(angle));
    float2 aspect=seed.w>4.5 ? float2(.82,1.22) : float2(1.,1.1);
    view.xy+=corner*seed.z*aspect*flash;
    o.pos=mul(UNITY_MATRIX_P,float4(view,1));
    o.rgb=tint.rgb*flash*(1.-smoothstep(42.,78.,-view.z))*(1.2+.48*sin(dt*11+seed.x*45));
    o.kind=seed.w; o.uv=mul(float2x2(q.x,q.y,-q.y,q.x),corner);return o;
  }
  float4 frag(v2f i):SV_Target {
    float r=length(i.uv);float2 q=abs(i.uv);
    float glint=exp(-54*min(q.x,q.y))*(1.-smoothstep(.08,.84,r));
    float bloom=1.53*exp(-75*r*r)+.24*exp(-5*r*r);
    if (i.kind>4.5) {
      // Style 5: Rising Kongming sky lantern / glowing aura orb
      float body=smoothstep(.68,.38,max(q.x*1.18,q.y*.92));
      float core=exp(-14.*(i.uv.x*i.uv.x+(i.uv.y+.18)*(i.uv.y+.18)));
      return float4(i.rgb*(.52*body+1.25*core+.22*exp(-3.5*r*r)),1.);
    }
    if (i.kind>3.5) return float4(i.rgb*(1.5*exp(-76*r*r)+.32*exp(-6*r*r)),1.);
    if (i.kind>2.5) return float4(i.rgb*.34*exp(-6*r*r),1.);
    if (i.kind>1.5) return float4(i.rgb*(.42*(1.-smoothstep(.12,.19,q.x+q.y))+.24*bloom),1.);
    return float4(i.rgb*(bloom+.61*glint),1.);
  }
  ENDCG
 }
 }
}

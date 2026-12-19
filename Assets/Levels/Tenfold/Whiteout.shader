Shader "Tenfold/Whiteout" {
 SubShader {
  Tags { "Queue"="Overlay-1" "RenderType"="Transparent" }
  Pass {
   ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Flash; // x: flash alpha, yzw: tint rgb
   float4 _Focus; // xy: player viewport uv, z: aspect, w: unused (0 — zero upper-screen white mist!)
   struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   v2f vert(float4 vertex:POSITION) {
    v2f o;
    o.pos=float4(vertex.xy*2.-1.,0.,1.);
    o.pos.y*=_ProjectionParams.x;
    o.uv=vertex.xy;
    return o;
   }
   float4 frag(v2f i):SV_Target {
    if (_Flash.x<=.001) return float4(0.,0.,0.,0.);
    float2 d=(i.uv-_Focus.xy)*float2(_Focus.z,1.);
    float r=length(d);
    float angle=atan2(d.y,d.x+.0001);
    float rays=.94+.06*cos(angle*12.+_Flash.x*4.);
    float flash=_Flash.x*rays;
    float shield=smoothstep(.022,.085,r);
    float flashAlpha=saturate(lerp(min(flash,.31),flash,shield));
    float3 col=lerp(_Flash.yzw,float3(1.,1.,1.),saturate(_Flash.x*.82));
    return float4(col,flashAlpha);
   }
   ENDCG
  }
 }
}

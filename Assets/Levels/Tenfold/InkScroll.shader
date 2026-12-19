Shader "Tenfold/InkScroll" {
 Properties {
  _MainTex("Shuimohua Handscroll",2D)="white" {}
 }
 SubShader {
  Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
  Pass {
   ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _InkWave; // x: phase time, y: unroll reveal (0..1)
   struct appdata {
    float4 vertex:POSITION;
    float2 uv:TEXCOORD0;
   };
   struct v2f {
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
   };
   v2f vert(appdata v) {
    // Subtle living Xuan-paper scroll breeze in the clouds, zero 3D dragon mesh
    float breeze=sin(_InkWave.x*.75+v.uv.x*4.2)*.18;
    v.vertex.y+=breeze*smoothstep(.08,.92,v.uv.x);
    v.vertex.z+=cos(_InkWave.x*.6+v.uv.x*3.4)*.14;
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    return o;
   }
   float4 frag(v2f i):SV_Target {
    // Smooth Chinese handscroll unrolling from left (head & seal) to right (tail) as player enters!
    float unroll=smoothstep(i.uv.x-.18,i.uv.x+.06,_InkWave.y*1.18);
    float2 uv=i.uv;
    uv.y+=.006*sin(_InkWave.x*1.1+uv.x*7.5);
    float4 col=tex2D(_MainTex,saturate(uv));
    col.a*=unroll;
    return col;
   }
   ENDCG
  }
 }
}

Shader "Tenfold/Vermilion" {
 Properties {
  _Color("Color",Color)=(.918,.153,.259,1)
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase
   #pragma target 3.0
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   float4 _Color;
   struct v2f {
    float4 pos:SV_POSITION;
    float3 normal:TEXCOORD0;
    SHADOW_COORDS(1)
   };
   v2f vert(appdata_base v) {
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.normal=UnityObjectToWorldNormal(v.normal);
    TRANSFER_SHADOW(o);
    return o;
   }
   float4 frag(v2f i):SV_Target {
    float3 n=normalize(i.normal);
    float3 key=dot(_WorldSpaceLightPos0.xyz,_WorldSpaceLightPos0.xyz)>.01
     ? normalize(_WorldSpaceLightPos0.xyz) : normalize(float3(-.33,.72,-.61));
    float ndl=saturate(dot(n,key)*.5+.5);
    float shade=lerp(.86,1.05,ndl)*lerp(.88,1.,SHADOW_ATTENUATION(i));
    return float4(_Color.rgb*shade,1.);
   }
   ENDCG
  }
  Pass {
   Name "ShadowCaster"
   Tags { "LightMode"="ShadowCaster" }
   ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma vertex vertShadow
   #pragma fragment fragShadow
   #pragma multi_compile_shadowcaster
   #include "UnityCG.cginc"
   struct v2fShadow { V2F_SHADOW_CASTER; };
   v2fShadow vertShadow(appdata_base v) {
    v2fShadow o;
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
   }
   float4 fragShadow(v2fShadow i):SV_Target {
    SHADOW_CASTER_FRAGMENT(i)
   }
   ENDCG
  }
 }
}

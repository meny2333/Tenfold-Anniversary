Shader "Tenfold/Lacquer" {
 Properties {
  _Color("Enamel",Color)=(1,1,1,1)
  _MainTex("Palette",2D)="white" {}
  _Glow("Glow",Float)=0
 }
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase
   #pragma target 3.0
   #include "UnityCG.cginc"
   #include "AutoLight.cginc"
   float4 _Color;
   sampler2D _MainTex;
   float _Glow;
   float4 _TenfoldFog;
   struct Output {
    float4 pos:SV_POSITION;
    float3 normal:TEXCOORD0;
    float3 view:TEXCOORD1;
    float2 uv:TEXCOORD2;
    float4 worldDepth:TEXCOORD3;
    SHADOW_COORDS(4)
   };
   Output vert(appdata_base v) {
    Output o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.view=WorldSpaceViewDir(v.vertex);
    o.uv=v.texcoord.xy;
    float3 wp=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.worldDepth=float4(wp,-UnityObjectToViewPos(v.vertex).z);
    TRANSFER_SHADOW(o);
    return o;
   }
   float4 frag(Output i):SV_Target {
    float lenN=length(i.normal);
    float3 n=lenN>.01 ? i.normal/lenN : float3(.38,.9,-.23);
    float3 key=dot(_WorldSpaceLightPos0.xyz,_WorldSpaceLightPos0.xyz)>.01
     ? normalize(_WorldSpaceLightPos0.xyz) : normalize(float3(.38,.9,-.23));
    float ndl=saturate(dot(n,key)*.8+.2);
    float3 diffuse=lerp(float3(.44,.40,.46),float3(1.03,1.01,.99),ndl);
    float gleam=pow(saturate(dot(n,normalize(normalize(i.view)+key))),38.);
    float3 albedo=tex2D(_MainTex,i.uv).rgb*_Color.rgb;
    float shadow=lerp(.58,1.,SHADOW_ATTENUATION(i));
    float3 body=(albedo*diffuse+gleam*.15)*shadow+albedo*_Glow;
    float distFog=smoothstep(_TenfoldFog.x,_TenfoldFog.y,i.worldDepth.w);
    float valleyFog=_TenfoldFog.w*smoothstep(_TenfoldFog.z,_TenfoldFog.z-15.,i.worldDepth.y)*smoothstep(6.,42.,i.worldDepth.w);
    float fogAmt=saturate(max(distFog,valleyFog));
    return float4(lerp(body,unity_FogColor.rgb,fogAmt),1);
   }
   ENDCG
  }
  Pass {
   Name "ShadowCaster"
   Tags { "LightMode"="ShadowCaster" }
   Cull Off ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma vertex vertShadow
   #pragma fragment fragShadow
   #pragma multi_compile_shadowcaster
   #include "UnityCG.cginc"
   struct appdataShadow { float4 vertex:POSITION; };
   struct v2fShadow { V2F_SHADOW_CASTER; };
   v2fShadow vertShadow(appdataShadow v) {
    v2fShadow o;
    TRANSFER_SHADOW_CASTER(o)
    return o;
   }
   float4 fragShadow(v2fShadow i):SV_Target {
    SHADOW_CASTER_FRAGMENT(i)
   }
   ENDCG
  }
 }
}

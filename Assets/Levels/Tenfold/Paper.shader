Shader "Tenfold/Paper" {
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
   #include "Enamel.cginc"
   float4 _InkWave;
   float4 _TenfoldFog; // x: start, y: end, z: valleyY, w: valleyStrength
   struct appdata {
    float4 vertex:POSITION;
    float3 normal:NORMAL;
    float4 color:COLOR;
   };
   struct v2f {
    float4 pos:SV_POSITION;
    float4 color:COLOR0;
    float depth:TEXCOORD0;
    float3 world:TEXCOORD1;
    SHADOW_COORDS(2)
   };
   v2f vert(appdata v) {
    float along=max(-v.vertex.z,v.vertex.x+3.6);
    float motion=smoothstep(.5,16.,along)*_InkWave.y;
    float phase=_InkWave.x-along*.46;
    v.vertex.yz+=motion*float2(1.05*sin(phase),.65*cos(phase));
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.color=v.color;
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.depth=-UnityObjectToViewPos(v.vertex).z;
    TRANSFER_SHADOW(o);
    return o;
   }
   float4 frag(v2f i):SV_Target {
    float3 body=i.color.rgb;
    int kind=i.color.a>.02?(int)round(i.color.a*20.):0;
    if (kind>0) body=inkSurface(body,kind,i.world.xz);
    float pool=saturate(1-length(i.world.xz-_WorldSpaceCameraPos.xz)*.012);
    float sh=kind==19?1.:lerp(.60,1.,SHADOW_ATTENUATION(i));
    body*=(.82+.24*pool)*sh;
    float distFog=smoothstep(_TenfoldFog.x,_TenfoldFog.y,i.depth);
    float valleyFog=_TenfoldFog.w*smoothstep(_TenfoldFog.z,_TenfoldFog.z-15.,i.world.y)*smoothstep(6.,42.,i.depth);
    float fogAmt=saturate(max(distFog,valleyFog))*(kind==19?.35:1.);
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
   float4 _InkWave;
   struct appdataShadow {
    float4 vertex:POSITION;
   };
   struct v2fShadow {
    V2F_SHADOW_CASTER;
   };
   v2fShadow vertShadow(appdataShadow v) {
    float along=max(-v.vertex.z,v.vertex.x+3.6);
    float motion=smoothstep(.5,16.,along)*_InkWave.y;
    float phase=_InkWave.x-along*.46;
    v.vertex.yz+=motion*float2(1.05*sin(phase),.65*cos(phase));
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

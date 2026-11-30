Shader "FarmWalk/PondWater"
{
 Properties { _SourcePhoto("Blender water texture", 2D) = "gray" {} }
 SubShader { Tags { "RenderType"="Opaque" "Queue"="Geometry+5" }
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _SourcePhoto;
  float4 _PhotoU, _PhotoV;
  struct V {float4 pos:SV_POSITION; float3 wp:TEXCOORD0;};
  V vert(float4 v:POSITION){V o;o.pos=UnityObjectToClipPos(v);o.wp=mul(unity_ObjectToWorld,v).xyz;return o;}
  fixed4 frag(V i):SV_Target {
    float2 p=i.wp.xz;float t=_Time.y;
    float a=sin(dot(p,float2(1.4,2.1))+t*.75);
    float b=sin(dot(p,float2(-3.1,1.5))-t*.58);
    float c=sin(dot(p,float2(.25,.56))+a*.18-t*.18);
    float3 n=normalize(float3(.041*a+.022*b,1,.038*b+.018*c));
    float3 vd=normalize(_WorldSpaceCameraPos-i.wp);
    float f=pow(1-saturate(dot(n,vd)),4)*.54;
    float glint=pow(saturate(dot(reflect(-vd,n),normalize(float3(-.25,.6,.65)))),66)*.16;
    float4 pos=float4(i.wp,1);
    float2 uv=saturate(float2(dot(pos,_PhotoU),dot(pos,_PhotoV)));
    float3 photo=tex2D(_SourcePhoto,uv).rgb;
    float3 water=lerp(photo * .83, float3(.21,.29,.245), .26);
    float3 col=lerp(water,float3(.45,.55,.60),f);
    col += (a*.003+b*.004+c*.012)+glint;
    return fixed4(col,1);
  }
  ENDCG
 }
 }
}

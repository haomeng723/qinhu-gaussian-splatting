Shader "FarmWalk/CentralSurveyGround"
{
 Properties { _SourcePhoto("Blender orthophoto", 2D) = "gray" {} }
 SubShader { Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _SourcePhoto;
  float4 _PhotoU, _PhotoV;
  struct Input { float4 vertex:POSITION; fixed4 color:COLOR; };
  struct V {float4 pos:SV_POSITION; float3 wp:TEXCOORD0; fixed4 color:COLOR;};
  V vert(Input i){ V o; i.vertex.y-=0.11; o.pos=UnityObjectToClipPos(i.vertex); o.wp=mul(unity_ObjectToWorld,i.vertex).xyz; o.color=i.color;return o; }
  fixed4 frag(V i):SV_Target {
    float a=frac(sin(dot(floor(i.wp.xz*23.0),float2(27.579,67.39)))*42518.3);
    float4 pos=float4(i.wp,1);
    float2 uv=float2(dot(pos,_PhotoU),dot(pos,_PhotoV));
    float2 distanceToEdge=min(uv,1-uv);
    float weight=saturate(min(distanceToEdge.x,distanceToEdge.y)*28)*.85;
    float3 photo=tex2D(_SourcePhoto,saturate(uv)).rgb;
    float3 fill=lerp(i.color.rgb,photo,weight);
    return fixed4(fill*(.97+(a-.5)*.034),1);
  }
  ENDCG
 }
 }
}

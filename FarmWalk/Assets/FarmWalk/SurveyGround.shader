Shader "FarmWalk/SurveyGround"
{
 SubShader { Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  struct Input { float4 vertex:POSITION; fixed4 color:COLOR; };
  struct V {float4 pos:SV_POSITION; float3 wp:TEXCOORD0; fixed4 color:COLOR;};
  V vert(Input i){ V o; i.vertex.y-=0.11; o.pos=UnityObjectToClipPos(i.vertex); o.wp=mul(unity_ObjectToWorld,i.vertex).xyz; o.color=i.color;return o; }
  fixed4 frag(V i):SV_Target {
    float a=frac(sin(dot(floor(i.wp.xz*23.0),float2(27.579,67.39)))*42518.3);
    return fixed4(i.color.rgb*(.94+(a-.5)*.06),1);
  }
  ENDCG
 }
 }
}

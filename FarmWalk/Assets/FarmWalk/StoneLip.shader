Shader "FarmWalk/StoneLip"
{
 SubShader { Tags { "RenderType"="Opaque" "Queue"="Geometry+6" }
 Cull Off
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0;fixed4 c:COLOR;};
  V vert(float4 p:POSITION,fixed4 c:COLOR){V o;o.p=UnityObjectToClipPos(p);o.w=mul(unity_ObjectToWorld,p).xyz;o.c=c;return o;}
  fixed4 frag(V i):SV_Target {
     float h=frac(sin(dot(floor(i.w.xz*86),float2(12.989,78.23)))*9137.23);
     return fixed4(i.c.rgb*(.88+h*.16),1);
  }
  ENDCG
 }
 }
}

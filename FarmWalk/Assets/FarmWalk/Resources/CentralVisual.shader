Shader "FarmWalk/CentralVisual"
{
    Properties
    {
        _MainTex ("Photographic color", 2D) = "white" {}
        _Vegetation ("Vegetation shading", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" }
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half _Vegetation;

            struct Attributes
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                float2 uv : TEXCOORD1;
                fixed3 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.uv = input.uv;
                output.color = input.color.rgb;
                return output;
            }

            fixed4 Frag(Varyings input) : SV_Target
            {
                half3 sunlight = half3(-.42, .81, .41);
                half sky = .72 + .28 * abs(dot(input.normal, sunlight));
                return fixed4(tex2D(_MainTex, input.uv).rgb * input.color * lerp(1, sky, _Vegetation), 1);
            }
            ENDCG
        }
    }
}

// Zeigt das fertig gemalte Ölgemälde an der Wand, siehe Painting.shader.
Shader "Fernlicht/PaintingShow" {
 Properties {
  _MainTex ("Picture",2D) = "black" {}
  _Tint ("Light",Color) = (1,1,1,1)
 }
 SubShader {
  Tags {"RenderType"="Opaque"}
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _Tint;
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
   v2f vert(appdata_base v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;}
   float4 frag(v2f i):SV_Target{return float4(tex2D(_MainTex,i.uv).rgb*_Tint.rgb,1);}
   ENDCG
  }
 }
 Fallback Off
}

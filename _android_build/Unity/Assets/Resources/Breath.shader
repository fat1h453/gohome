Shader "Fernlicht/Breath" {
 Properties {
  _Tint ("Breath mist",Color) = (.78,.88,1,.5)
  _Opacity ("Opacity",Range(0,1)) = 1
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   ZTest LEqual
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Tint;
   float _Opacity;
   struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
   fixed4 frag(v2f i):SV_Target{
    float2 p=(i.uv-.5)*2.0;
    float d=length(p);
    float core=exp(-5.4*dot(p,p));
    float edge=1.0-smoothstep(.56,1.0,d);
    float lobes=.72+.12*sin((p.x+p.y)*9.0)+.09*sin((p.x-p.y)*13.0);
    float alpha=saturate(core*edge*lobes*_Tint.a*_Opacity);
    return fixed4(_Tint.rgb,alpha);
   }
   ENDCG
  }
 }
 Fallback Off
}

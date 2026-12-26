// Sichtbarer Blitz: heller Kern mit weichem Schein, addiert sich zum Bild. Die Form baut Fernlicht.Storm.cs.
Shader "Fernlicht/Lightning" {
 SubShader {
  Tags {"Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass {
   Blend One OneMinusSrcColor
   ZWrite Off
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _Glow;
   struct appdata { float4 vertex:POSITION; float3 uv:TEXCOORD0; };
   struct v2f { float4 vertex:SV_POSITION; float3 uv:TEXCOORD0; };
   v2f vert(appdata v){ v2f o; o.vertex=mul(UNITY_MATRIX_VP,float4(v.vertex.xyz,1)); o.uv=v.uv; return o; }
   fixed4 frag(v2f i):SV_Target{
    float d=abs(i.uv.x);
    float core=smoothstep(.17,.07,d), halo=exp(-9.0*d*d)*smoothstep(1.0,.5,d);
    // Oben verschwindet er in den Wolken, unten im Dunst
    float fade=smoothstep(1.0,.82,i.uv.y)*smoothstep(-.03,.08,i.uv.y);
    float3 c=float3(.93,.97,1.0)*core*(.35+.65*i.uv.z)+float3(.36,.50,.95)*halo*.55*i.uv.z;
    return fixed4(saturate(c*fade*min(_Glow*1.4,1.6)),1);
   }
   ENDCG
  }
 }
}

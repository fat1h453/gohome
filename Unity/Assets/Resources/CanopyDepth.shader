Shader "Fernlicht/CanopyDepth" {
 SubShader {
  Pass {
   Cull Off ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_instancing
   #pragma instancing_options assumeuniformscaling
   #include "UnityCG.cginc"
   float4 _Centre;
   float _Phase;
   struct Varyings { float4 position:SV_POSITION; float height:TEXCOORD0; };
   struct Corner { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
   Varyings vert(Corner v){
    Varyings o;
    UNITY_SETUP_INSTANCE_ID(v);
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float2 proj=(p.xz+float2(.55,-.62)*p.y-_Centre.xy)/42.0;
    #if UNITY_UV_STARTS_AT_TOP
       proj.y=-proj.y;
    #endif
    float h=(p.y+16.0)/80.0;
    #if defined(UNITY_REVERSED_Z)
       float depth=h;
    #else
       float depth=lerp(1.0,UNITY_NEAR_CLIP_VALUE,h);
    #endif
    o.position=float4(proj,depth,1);
    o.height=h;
    return o;
   }
   float4 frag(Varyings i):SV_Target{
    float h=saturate(i.height)*255;
    return float4(floor(h)/255.0,frac(h),0,1);
   }
   ENDCG
  }
 }
}

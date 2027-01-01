Shader "Fernlicht/ClubPrint" {
 Properties { _MainTex ("Image", 2D) = "white" {} _Gain ("Light",Float) = 1 }
 SubShader {
  Tags { "Queue"="Geometry+10" }
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Gain, _Oval, _NormalGlass;
   struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 ray:TEXCOORD1; };
   V vert(appdata_base input) {
    V o;
    o.pos=UnityObjectToClipPos(input.vertex);
    o.uv=input.texcoord.xy;
    float3 world=mul(unity_ObjectToWorld,input.vertex).xyz;
    float3 normal=normalize(mul((float3x3)unity_ObjectToWorld,float3(0,0,1)));
    o.ray=reflect(world-_WorldSpaceCameraPos,normal);
    return o;
   }
   fixed4 frag(V i):SV_Target {
    if (_Oval>.5)
    {
     float2 p = 2*i.uv-1;
     float2 cube = p*p*p;
     clip(1-dot(cube,cube));
    }
    if (_NormalGlass>.5) {
     // Blickabhängiger Horizont und zwei breite Glanzkanten ohne zweite Kamera.
     float3 ray=normalize(i.ray);
     float3 tint=lerp(float3(.17,.22,.33),float3(.56,.82,.89),smoothstep(-.23,.23,ray.y));
     float glint=dot(ray,float3(.82,.48,.31));
     tint+=.21*(1-smoothstep(.02,.11,abs(glint-.35)));
     tint+=.11*(1-smoothstep(.01,.035,abs(glint-.51)));
     return fixed4(tint*_Gain,1);
    }
    return fixed4(tex2D(_MainTex,i.uv).rgb*_Gain,1);
   }
   ENDCG
  }
 }
}

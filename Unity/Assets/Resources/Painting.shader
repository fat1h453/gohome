// Ölgemälde im Gorillatempel, siehe Story/Fernlicht.Portrait.cs. Es wird einmal in eine Textur gemalt und danach nur
// noch als eine Fläche gezeigt. So können sich die hauchdünn gestapelten Pinselstriche nicht mehr überdecken und flackern.
Shader "Fernlicht/Painting" {
 Properties {
  _MainTex ("Picture",2D) = "black" {}
  _Tint ("Light",Color) = (1,1,1,1)
  _Brush ("Brush radius",Float) = 3
 }
 CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 _MainTex_TexelSize;
  float4 _Tint;
  float _Brush;
  struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
  struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
  v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
  float noise(float2 p){return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);}
 ENDCG
 SubShader {
  // 0: Pinselstriche des Hintergrunds, nur ihre Farbe
  Pass {
   Cull Off ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   fixed4 frag(v2f i):SV_Target{return fixed4(i.color.rgb,1);}
   ENDCG
  }
  // 1: Figur. Der Kuwahara-Filter fasst sie zu Farbflecken zusammen, wie mit breitem Pinsel getupft
  Pass {
   Cull Off ZWrite Off ZTest Always
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   float4 frag(v2f i):SV_Target{
    float2 px=_MainTex_TexelSize.xy;
    // Ein leichtes Wackeln der Ränder wie bei Handarbeit
    float2 cell=floor(i.uv/px/7.0);
    float2 uv=i.uv+(float2(noise(cell),noise(cell+9.0))-.5)*px*2.2;
    int r=clamp((int)round(_Brush),1,6);
    float4 best=0;
    float least=1e9;
    for(int q=0;q<4;q++){
     float2 way=float2((q==0 || q==2)?-1:1,q<2?-1:1);
     float4 sum=0;
     float3 sq=0;
     float n=0;
     [loop] for(int a=0;a<=r;a++)
     [loop] for(int b=0;b<=r;b++){
      float4 c=tex2Dlod(_MainTex,float4(uv+way*float2(a,b)*px,0,0));
      sum+=c;
      sq+=c.rgb*c.rgb;
      n+=1;
     }
     sum/=n;
     sq=abs(sq/n-sum.rgb*sum.rgb);
     float spread=sq.r+sq.g+sq.b;
     if(spread<least){least=spread;best=sum;}
    }
    float cover=smoothstep(.35,.6,best.a);
    float3 col=best.rgb/max(best.a,.05);
    // Abendlicht wie im Hintergrund: heller, wärmer, farbiger, dazu Borstenspuren
    col=pow(saturate(col),.72);
    float grey=dot(col,float3(.333,.333,.333));
    col=grey+(col-grey)*1.35;
    col*=float3(1.14,1.04,.86);
    float bristle=noise(floor((i.uv/px)*float2(.35,1.1)+col.rg*9.0));
    col*=.95+.1*bristle;
    return float4(saturate(col),cover);
   }
   ENDCG
  }
 }
 Fallback Off
}

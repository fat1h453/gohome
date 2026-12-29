// Optionen als Hologramm in der Spielwelt, siehe UI/Fernlicht.MenuHologram.cs.
// uv1.x: 0 = Bild der Optionen, 1 = Seitenflaeche, 2 = Lichtstrahl aus dem Display. Farben sind vormultipliziert.
Shader "Fernlicht/MenuHologram" {
 Properties {
  _MainTex ("Options",2D) = "black" {}
  _Power ("Brightness",Float) = 1
  _Glass ("Opacity of dark areas",Range(0,1)) = .7
  _Scan ("Scan lines",Float) = .1
  _Phase ("Time",Float) = 0
  _Jitter ("Picture shift",Float) = 0
  _Edge ("Edge light",Float) = 1
  _Tint ("Edge color",Color) = (.2,.9,1,1)
  _Window ("Window: left, bottom, right, top",Vector) = (0,0,1,1)
  _Touch ("Ripple: u, v, age, strength",Vector) = (0,0,0,0)
  _Aspect ("Aspect",Float) = 1.6
 }
 SubShader {
  Tags {"Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass {
   Blend One OneMinusSrcAlpha
   ZWrite Off
   ZTest LEqual
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Power,_Glass,_Scan,_Phase,_Jitter,_Edge,_Aspect; float4 _Tint,_Window,_Touch;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float2 kind:TEXCOORD1; };
   struct v2f { float4 vertex:SV_POSITION; float4 col:COLOR; float2 uv:TEXCOORD0; float2 kind:TEXCOORD1; };
   v2f vert(appdata v){ v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.col=v.color; o.uv=v.uv; o.kind=v.kind; return o; }
   float hash(float p){return frac(sin(p*127.1)*43758.5453);}
   float4 frag(v2f i):SV_Target{
    float lines_=.5+.5*sin((i.uv.y*150.0-_Phase*.6)*6.2832);
    if(i.kind.x>1.5){ // Lichtstrahl, nur dazu
     float grain=.8+.2*sin(i.uv.x*40.0+_Phase*1.9)*sin(i.uv.x*17.0-_Phase);
     return float4(_Tint.rgb*i.col.a*grain*_Power,0);
    }
    if(i.kind.x>.5){ // Seitenflaeche
     float a=i.col.a*(1.0-_Scan*lines_);
     return float4(i.col.rgb*a*_Power,a*.85);
    }
    float2 uv=i.uv;
    // Schlag: Zeilen springen seitlich
    float row=floor(uv.y*46.0);
    uv.x+=_Jitter*.035*(hash(row+floor(_Phase*31.0))-.5)*step(.45,hash(row*3.1+floor(_Phase*17.0)));
    float4 c=tex2D(_MainTex,uv);
    float light=max(c.r,max(c.g,c.b))/max(c.a,.002);
    float solid=lerp(_Glass,1.0,smoothstep(.10,.34,light));
    c*=solid;
    c.rgb*=1.0-_Scan*lines_;
    // Leuchtender Saum innen am Fenster
    float2 low=uv-_Window.xy, high=_Window.zw-uv;
    float rim=min(min(low.x,high.x)*_Aspect,min(low.y,high.y));
    float seam=step(0.0,rim)*exp(-rim*90.0);
    c.rgb+=_Tint.rgb*seam*.30*_Edge*i.kind.y;
    // Welle vom Finger
    float2 away=(uv-_Touch.xy)*float2(_Aspect,1);
    float ring=exp(-pow((length(away)-_Touch.z*.16)*60.0,2.0))*saturate(1.0-_Touch.z)*_Touch.w;
    c.rgb+=_Tint.rgb*ring*.9*c.a;
    return float4(c.rgb*_Power*i.col.rgb,c.a*min(1.0,_Power))*i.col.a;
   }
   ENDCG
  }
 }
 Fallback Off
}

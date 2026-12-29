// Leuchtende Teile des Speicherterminals: Projektion, Schrift, Lichtkegel, Knopf, Schein und Funken.
// Sie leuchten selbst, Tageszeit und Schatten wirken deshalb nicht auf sie, nur der Nebel schwaecht sie ab.
Shader "Fernlicht/Hologram" {
 Properties {
  _MainTex ("Digits",2D) = "black" {}
  _Mode ("0 screen, 1 text, 2 light cone, 3 button, 4 glow, 5 spark, 6 steam, 7 shell",Float) = 0
  _Power ("Brightness",Range(0,4)) = 1
  _Phase ("Time",Float) = 0
  _Flicker ("Flicker",Range(0,3)) = 1
  _Press ("Button pressed",Range(0,1)) = 0
  _FogScale ("Fog density",Float) = 1
  _Tint ("Tint",Color) = (1,1,1,1)
  _Size ("Screen size",Vector) = (2,1.2,0,0)
  [HideInInspector] _Depth ("Depth test",Float) = 4
  [HideInInspector] _To ("To",Float) = 10
  [HideInInspector] _Write ("Write",Float) = 0
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass {
   Blend One [_To]
   ZWrite [_Write]
   ZTest [_Depth]
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _Mode, _Power, _Phase, _Flicker, _Press, _FogScale; float4 _Tint, _Size;
   struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
   struct v2f { float4 vertex:SV_POSITION; float4 col:COLOR; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float2 flat:TEXCOORD2; };
   v2f vert(appdata v){
    v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.col=v.color; o.uv=v.uv;
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz; o.flat=v.vertex.xy; return o;
   }
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   // Zeilen laufen ueber Projektion und Schrift gemeinsam, in der Ferne verschwinden sie, statt zu flimmern
   float scan(float y){
    float line_=y*46.0-_Phase*1.3; float wide=fwidth(line_);
    return .5+.5*sin(line_*6.2832)*saturate(1.2-wide*1.6);
   }
   float4 frag(v2f i):SV_Target{
    float dist=length(i.world-_WorldSpaceCameraPos);
    float fog=exp(-max(0.0,dist-8.0)*.016*_FogScale);
    float power=_Power*fog;
    float2 p=i.flat;
    if(_Mode<.5){ // Projektion: sattgruene Flaeche mit Zeilen, Rand und Stoerungen an der Bruchstelle
     float2 half_=_Size.xy*.5, q=abs(p);
     float2 toEdge=half_-q;
     float corner=(half_.x+half_.y-.17-q.x-q.y)*.7071; // abgeschraegte Ecken
     float inside=min(min(toEdge.x,toEdge.y),corner);
     float aa=max(fwidth(inside),.0005);
     float shape=smoothstep(0.0,aa*1.5,inside);
     float rim=smoothstep(.030+aa,.018,abs(inside-.026))*.9+.35*exp(-inside*14.0);
     float lines_=scan(p.y);
     float band=exp(-26.0*pow(frac(p.y*.55+_Phase*.11)-.5,2.0));
     // Stoerung: Bloecke fallen aus, je naeher an der abgerissenen Ecke, desto oefter
     float2 cell=floor(float2(p.x*9.0,p.y*30.0));
     float beat=floor(_Phase*9.0);
     float hurt=exp(-2.6*length((p-float2(half_.x,half_.y))*float2(1.0,1.25)));
     float hole=step(hash(cell+beat*.37),hurt*.85*saturate(_Flicker));
     float noise_=(hash(floor(p*170.0)+beat)-.5)*.10*saturate(1.5-dist*.12);
     float3 c=float3(.012,.52,.10)*(.62+.38*lines_+.22*band+noise_)+float3(.10,1.0,.24)*rim;
     float cover=(.74+.12*lines_)*shape*(1.0-.8*hole);
     return float4(c*power*shape*(1.0-.8*hole),saturate(cover*min(1.0,power)));
    }
    if(_Mode<1.5){ // Schrift aus dem Abstandsbild
     float d=tex2D(_MainTex,i.uv).r;
     float aa=max(fwidth(d)*.75,.01);
     float ink=smoothstep(.5-aa,.5+aa,d);
     float shine=smoothstep(.02,.5,d)*(1.0-ink);
     float soft=.86+.14*scan(p.y);
     // Weiss bleibt weiss, sein Schein faerbt sich gruen. Mit _Press=1 leuchtet auch der Schein in der Farbe _Tint
     i.col.rgb*=_Tint.rgb;
     float3 glow=lerp(i.col.rgb,float3(.10,.95,.30),.75*(1.0-_Press));
     float light=min(power,1.6);
     return float4((i.col.rgb*ink*soft+glow*shine*.30)*light*i.col.a,saturate(ink*min(1.0,light))*i.col.a);
    }
    if(_Mode<2.5){ // Lichtkegel vom Rahmen zur Projektion
     float grain=.75+.25*sin(i.uv.x*70.0+_Phase*1.7)*sin(i.uv.x*23.0-_Phase);
     return float4(float3(.06,.85,.20)*i.col.a*grain*power,0.0);
    }
    if(_Mode<3.5){ // Knopf: neongruener Koerper
     float3 n=normalize(cross(ddx(i.world),ddy(i.world))+1e-7);
     float3 eye=normalize(_WorldSpaceCameraPos-i.world);
     float face=abs(dot(n,eye));
     float3 c=i.col.rgb*(.72+.34*face)*(.92+.08*scan(p.y*1.4))*min(1.35,.55+.55*_Power);
     c=lerp(c,float3(.90,1.0,.86),_Press*.75);
     float3 mist=float3(.36,.50,.62);
     return float4(lerp(mist,c,saturate(fog*1.15)),1.0);
    }
    float2 r=(i.uv-.5)*2.0;
    if(_Mode<4.5){ // runder Schein
     float g=saturate(1.0-length(r)); 
     return float4(_Tint.rgb*g*g*_Tint.a*power,0.0);
    }
    if(_Mode>6.5){ // Huelle: am Umriss hell, in der Mitte durchsichtig
     float3 n=normalize(cross(ddx(i.world),ddy(i.world))+1e-7);
     float face=abs(dot(n,normalize(_WorldSpaceCameraPos-i.world)));
     return float4(_Tint.rgb*(.22+.95*pow(1.0-face,1.6))*power,0.0);
    }
    if(_Mode>5.5){ // Dampf: weiche, ausgefranste Wolke, _Press ist ihr Startwert
     float2 s=i.uv*3.1+_Press+float2(0.0,-_Phase*.22), c0=floor(s), f=frac(s); f=f*f*(3.0-2.0*f);
     float a=lerp(lerp(hash(c0),hash(c0+float2(1,0)),f.x),lerp(hash(c0+float2(0,1)),hash(c0+1.0),f.x),f.y);
     float2 s2=s*2.3+7.1, c1=floor(s2), g=frac(s2); g=g*g*(3.0-2.0*g);
     float b=lerp(lerp(hash(c1),hash(c1+float2(1,0)),g.x),lerp(hash(c1+float2(0,1)),hash(c1+1.0),g.x),g.y);
     float puff=smoothstep(0.0,.75,1.0-length(r)-.42*(.62*a+.38*b));
     // Am Boden und dicht vor der Kamera loest sich die Wolke auf
     puff*=saturate(i.world.y*2.2)*saturate((dist-.8)*.6)*saturate(power);
     return float4(_Tint.rgb*(.86+.2*a)*puff,puff);
    }
    // Funke: Strich mit hellem Kopf
    float body=saturate(1.0-abs(r.x))*smoothstep(-1.0,.7,r.y)*(1.0-smoothstep(.8,1.0,r.y));
    return float4(lerp(i.col.rgb,float3(1.0,.96,.80),body*body)*body*i.col.a*power,0.0);
   }
   ENDCG
  }
 }
 Fallback Off
}

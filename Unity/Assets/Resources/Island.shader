Shader "Fernlicht/Atmosphere" {
 Properties {
  _OrbitAtlas ("Earth", 2D) = "white" {}
  _AtlasControl ("Detail", Vector) = (0,0,0,0)
  _ScrapEye ("Scrap eye",Float) = 0
  _BikeFinish ("Bike paint",Float) = -1
  _TravellerWet ("Local rain", Float) = 0
  _Sun ("Shadow", 2D) = "black" {}
  _Kind ("Surface",Float) = 0
  _Daylight ("Daylight",Range(0,1)) = 1
  _Dusk ("Dusk",Range(0,1)) = 0
  _LevelPulse ("Level pulse",Vector) = (0,0,1,0)
  _HealthIndicator ("Health indicator",Float) = 0
  _Gauge ("Gauge: hurt, heal, low life, liquid tilt",Vector) = (0,0,0,0)
  _Health ("Health",Range(0,1)) = 1
  _HealthYellow ("Health yellow threshold",Range(0,1)) = .5
  _HealthRed ("Health red threshold",Range(0,1)) = .2
  _Beacon ("Health beacon",Float) = 0
  _NightCreature ("Night creature",Float) = 0
  _NightLevel ("Night level",Range(0,1)) = 0
  _AnimalEye ("Animal eye",Float) = 0
  _Phase ("Water time",Float) = 0
  _CharacterTint ("Character tint",Color) = (1,1,1,1)
  _SkinTint ("Skin tint",Color) = (1,1,1,1)
  _HairTint ("Hair tint",Color) = (1,1,1,1)
  _PackTint ("Backpack tint",Color) = (1,1,1,1)
  _GaugeYellow ("Always yellow: orb, chest gauge",Vector) = (0,0,0,0)
  _Canister ("Canister fog",Float) = 0
  _SnowGlove ("Snow glove",Float) = 0
  _Chrome ("Chrome",Range(0,1)) = 0
  _Metal ("Coloured metal",Range(0,1)) = 0
  _MetalShine ("Metal shine",Float) = 1
  _MetalTint ("Metal tint",Color) = (1,1,1,1)
  _Fill ("Fill light",Range(0,1)) = 0
  _FogScale ("Fog density",Float) = 1
  _EyeRange ("Glowing eye range",Float) = 45
  _DrillCut ("Digging: cut height, on",Vector) = (0,0,0,0)
  _SkyBall ("Celestial: smooth ball",Float) = 0
  _SkyGlow ("Celestial: brightness",Float) = 1
  _SkyDepth ("Celestial: depth scale",Float) = 0.01
  _SkyAir ("Celestial: own haze, below 0 = from the sky",Float) = -1
  _SkyTint ("Celestial: tint",Color) = (1,1,1,1)
  [HideInInspector] _ZWrite ("ZWrite",Float) = 1
  [HideInInspector] _Cull ("Cull",Float) = 0
  [HideInInspector] _SrcBlend ("Source blend",Float) = 1
  [HideInInspector] _DstBlend ("Target blend",Float) = 0
 }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Cull [_Cull]
   ZWrite [_ZWrite]
   Blend [_SrcBlend] [_DstBlend]
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_instancing
   #pragma multi_compile __ FERN_LITE // einfache Grafik fuer Tablets, siehe Fernlicht.Quality.cs
   #pragma instancing_options assumeuniformscaling
   #include "UnityCG.cginc"
   float _Kind, _Phase, _Dusk, _Daylight, _HealthIndicator, _Health, _HealthYellow, _HealthRed, _Beacon, _NightCreature, _NightLevel, _AnimalEye, _Canister, _SnowGlove, _Chrome, _Metal, _MetalShine, _Fill, _FogScale, _EyeRange; float _Leds[8]; float4 _LevelPulse; float4 _Mood, _CharacterTint, _SkinTint, _HairTint, _PackTint, _GaugeYellow, _DrillCut, _MetalTint; float4 station; float _Gloom, _Haze, _Warm;
   // Von aussen fuer alle Materialien gesetzt: Blitz und Regen aus Fernlicht.Storm.cs, Leuchtabstaende aus Fernlicht.Glow.cs
   float _ArmDepth;
   float4 _FernSurface; // Pigment, Umgebungsverdeckung, Schattenfilter, Lichtdurchlass
   float _FernVolume, _FernSeaOn;
   float4x4 _FernSeaVP;
   sampler2D _FernSea;
   float _NightLight, _Flash, _Downpour, _GlowRange, _CanisterShow, _IglooGlow, _MastGlow, _Indoors; float4 _Room; float3 _FlashDir, _GlowFrom;
   sampler2D _Sun; float4 _Centre; float4 gleams[8]; float4 _Contact;
   float _SkyBall, _SkyGlow, _SkyDepth, _SkyStars, _SkyAir; float4 _SkySun, _SkyTint;
   float _CloudBank, _CloudNear; // Vorspann: Wolken zwischen Flugzeug und Welt, Abstand des Flugzeugs
   // Weiss der Wolkenbank. Oben am Himmel reisst sie zuerst auf, unten haelt sie sich am laengsten
   float cloudBank(float3 dir,float away){return smoothstep(0.0,1.0,_CloudBank*2.0-smoothstep(-.12,.45,dir.y))*smoothstep(_CloudNear+6.0,_CloudNear+34.0,away);}
   // Mitten in der Bank fast weiss (BiomeLens hellt noch auf), beim Aufreissen im Ton des Dunstes am Horizont
   float3 cloudTone(float3 mist){return lerp(lerp(mist*float3(.24,.34,.57)*_NightLight,mist,_Daylight),float3(.70,.76,.84),smoothstep(.25,.95,_CloudBank));}
   sampler2D _OrbitAtlas;
   float4 _AtlasControl;
   float4 _StreetDistance;
   float _StarDensity, _OrbitSeed, _TravellerWet, _BikeFinish, _BikeRust, _ScrapEye;
   float _Space, _SpaceStars; // Vorspann: Anteil Weltraum im Himmel, siehe Rendering/Fernlicht.SpaceFlight.cs
#ifdef FERN_LITE
 #define LIGHTS 4
#else
 #define LIGHTS 8
#endif
// Hoehe des naechsten Hindernisses entlang des Sonnenstrahls.
float fernHeight(float2 uv){
 return dot(tex2Dlod(_Sun,float4(uv,0,0)).rg,float2(80.0,.31372549))-16.0;
}
float2 fernProject(float3 p){
 return (p.xz+float2(.55,-.62)*p.y-_Centre.xy)/84.0+.5;
}
// Lokale Horizontabschaetzung aus der vorhandenen Hoehenkarte.
// Hoehenversatz aus der schraegen Projektion in Weltkoordinaten zurueckrechnen.
float fernHorizon(float3 p,float3 n,float2 uv,float2 offset){
 float h=fernHeight(uv+offset/84.0)-p.y;
 float2 dx=offset-float2(.55,-.62)*h;
 float3 v=float3(dx.x,h,dx.y);
 float d2=dot(v,v);
 return saturate((dot(n,v)-.045)*rsqrt(d2+.001))*saturate(1.0-d2*.55);
}
float fernAO(float3 p,float3 n){
 float2 uv=fernProject(p);
 float edge=max(abs(uv.x-.5),abs(uv.y-.5));
 if(edge>.49)return 0;
 float2 a=float2(.34,.11), b=float2(-.11,.34);
 float total=fernHorizon(p,n,uv,a)+fernHorizon(p,n,uv,-a)
            +fernHorizon(p,n,uv,b)+fernHorizon(p,n,uv,-b);
 return total*.145*(1-smoothstep(.43,.49,edge));
}
// Lichtanteil der Luft zwischen Kamera und Oberflaeche.
float fernAir(float3 dir,float depth){
 #ifdef FERN_LITE
  #define FERN_STEPS 3
 #else
  #define FERN_STEPS 6
 #endif
 float span=min(32.0,depth), sum=0;
 [unroll] for(int j=0;j<FERN_STEPS;j++){
  float3 at=_WorldSpaceCameraPos+dir*(span*((j+.5)/FERN_STEPS));
  float2 uv=fernProject(at);
  float mask=1-smoothstep(.42,.49,max(abs(uv.x-.5),abs(uv.y-.5)));
  sum+=mask*smoothstep(-.16,.06,at.y-fernHeight(uv))*exp(-.10*max(0.0,at.y));
 }
 return sum*(span/(32.0*FERN_STEPS));
}
float occlusion(float3 p){
 float2 uv=(p.xz+float2(.55,-.62)*p.y-_Centre.xy)/84.0+.5;
 float edge=max(abs(uv.x-.5),abs(uv.y-.5));
 if(edge>.498)return 0.0;
 if(_FernSurface.z<.5)
  return step(.15,fernHeight(uv)-p.y)*(1.0-smoothstep(.395,.49,edge));
 float v=0.0;
#ifdef FERN_LITE
 // Vier Nachbarn, nach der Lage dazwischen gemischt: weicher Rand trotz halb so feinem Schattenbild
 float2 spot=uv*1024.0-.5, part=frac(spot), corner=(floor(spot)+.5)/1024.0;
 float4 tall;
 tall.x=dot(tex2D(_Sun,corner).rg,float2(80.0,.31372549));
 tall.y=dot(tex2D(_Sun,corner+float2(1.0/1024.0,0.0)).rg,float2(80.0,.31372549));
 tall.z=dot(tex2D(_Sun,corner+float2(0.0,1.0/1024.0)).rg,float2(80.0,.31372549));
 tall.w=dot(tex2D(_Sun,corner+1.0/1024.0).rg,float2(80.0,.31372549));
 float4 dark=smoothstep(.078,.223,tall-16.0-p.y);
 v=lerp(lerp(dark.x,dark.y,part.x),lerp(dark.z,dark.w,part.x),part.y);
 return v*(1.0-smoothstep(.395,.49,edge));
#else
 [unroll] for(int i=-1;i<=1;i++)
 [unroll] for(int j=-1;j<=1;j++){
  float diff=fernHeight(uv+float2((float)i,(float)j)*.00056)-p.y;
  v+=smoothstep(.078,.223,diff);
 }
 return v*.111111*(1.0-smoothstep(.395,.49,edge));
#endif
}
float field(float2 p){
 return frac(52.982*frac(dot(p,float2(.694212,.17133))));
}
// Ringe von Regentropfen: kleine Kreise, die in jeder Zelle nacheinander aufgehen
float fernRainLayer(float2 p,float k){
  float2 q=p*(1.7+k*.9)+k*13.7, cell=floor(q);
  float2 h=frac(sin(float2(dot(cell,float2(127.1,311.7)),dot(cell,float2(269.5,183.3))))*43758.5);
  float t=frac(_Phase*(1.0+.6*h.x)+h.y);
  float d=length(frac(q)-.5-(h-.5)*.4);
  float v=(1.0-t)*smoothstep(.045,.0,abs(d-t*.34));
  v+=1.7*smoothstep(.15,.0,t)*smoothstep(.075,.0,d); // Aufschlag des Tropfens
  return v;
}
float rainRings(float2 p){
 float v=fernRainLayer(p,0.0);
#ifndef FERN_LITE
 v+=fernRainLayer(p,1.0);
 v+=fernRainLayer(p,2.0);
#endif
 return v*min(.45+.75*_Downpour,2.4);
}
float segmentDistance(float2 p,float2 a,float2 b){float2 pa=p-a,ba=b-a;float h=saturate(dot(pa,ba)/max(dot(ba,ba),1e-5));return length(pa-ba*h);}
   float4 _Gauge;
// Chrom: gerechnete Spiegelung aus Himmel, hellem Horizont, dunkler Kante darunter und Boden, dazu die Sonne
float3 chromeColor(float3 dir,float3 norm,float3 lightDir,float3 mist,float3 zenith,float sun){
 float3 r=reflect(dir,norm);
 float h=r.y+.05*sin(r.x*7.0+r.z*5.0); // leicht verbogener Horizont wie auf gewoelbtem Metall
 float3 sky=lerp(mist*.40+float3(.68,.67,.66),mist*.22+zenith*.35+float3(.27,.29,.33),smoothstep(.02,.70,h));
 float3 ground=lerp(float3(.06,.062,.08),mist*.30+float3(.34,.33,.32),1.0-smoothstep(-.80,-.03,h));
 float3 c=lerp(ground,sky,smoothstep(-.035,.02,h));
 c+=float3(.30,.29,.26)*exp(-90.0*(h-.10)*(h-.10));
 float glint=max(0.0,dot(r,lightDir));
 c+=float3(1.0,.95,.82)*(.22*pow(glint,9.0)+1.35*pow(glint,70.0))*(.25+.75*sun);
 float edge=1.0-saturate(-dot(dir,norm));
 return c*(.86+.14*sun)+.22*edge*edge*edge;
}
   struct InputVertex { float4 vertex : POSITION; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct ToPixel { float4 vertex : SV_POSITION; float3 world : TEXCOORD0; float3 col : TEXCOORD1; float3 lensPos : TEXCOORD2; float led : TEXCOORD3; float skinMask : TEXCOORD4; float streetRange : TEXCOORD5; };
   ToPixel vert(InputVertex v){
    ToPixel o;
    UNITY_SETUP_INSTANCE_ID(v);
    o.vertex=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.streetRange=_StreetDistance.x;
    if(_StreetDistance.z>0){
     // Gehweg durchgehend lassen. Lampen stehen bei z=9+10k, Palmen dazwischen.
     if(v.vertex.y<.24)o.streetRange=10000;
     else if(abs(v.vertex.x)<47.75)
      o.streetRange=abs(frac((v.vertex.z-4)*.1)-.5)<.22?_StreetDistance.w:_StreetDistance.z;
    }
    if(_Kind==3)o.world.x+=sin(_Phase*1.28+o.world.z*1.37+o.world.x*.68)*min(.126,max(0.0,v.vertex.y)*.075);
 float mirage=_Mood.y*smoothstep(7.0,38.0,length(o.world-_WorldSpaceCameraPos))*exp(-.094*max(0.0,o.world.y-_WorldSpaceCameraPos.y));
 o.world.x+=mirage*(.043*sin(6.7*o.world.y+_Phase*3.2+o.world.z*.85)+.021*sin(o.world.z*3.2-_Phase*4.3));
 o.world.y+=mirage*.047*sin(o.world.x*1.71+_Phase*3.31+sin(o.world.z*.61));
#ifdef FERN_LITE
    // Grabende Tiere: Was unter der Schnitthoehe liegt, wird flach gedrueckt statt mit clip() ausgeblendet. Schon ein
    // unbenutztes clip() verhindert auf Tablet-Chips, dass verdeckte Bildpunkte frueh wegfallen
    if(_DrillCut.y>.5)o.world.y=max(o.world.y,_DrillCut.x);
#endif
    o.vertex=mul(UNITY_MATRIX_VP,float4(o.world,1));
    // Nur im Portraet: die Projektion der Arme bleibt erhalten, die Tiefe liegt hinter dem Terminal.
    if(_ArmDepth>0 && o.vertex.w>0){
     float d=max(o.vertex.w,_ArmDepth+o.vertex.w*.01);
     o.vertex.z=(UNITY_MATRIX_P._m23-UNITY_MATRIX_P._m22*d)*o.vertex.w/d;
    }
    // Himmelskoerper liegen hinter allem anderen, siehe Rendering/Fernlicht.Heaven.cs
    if(_Kind==4){
#if defined(UNITY_REVERSED_Z)
     o.vertex.z*=_SkyDepth;
#else
     o.vertex.z=lerp(o.vertex.w,o.vertex.z,_SkyDepth);
#endif
    }
    o.skinMask=abs(v.color.a*255-41)<.4 ? 1.0 : 0.0;
    o.col=v.color.rgb; if(abs(v.color.a*255-41)<.4)o.col*=_SkinTint.rgb; if(abs(v.color.a*255-82)<.4)o.col*=_HairTint.rgb; if(abs(v.color.a*255-120)<.4)o.col*=_PackTint.rgb;o.lensPos=v.vertex.xyz;
    // LEDs am Guertel: Alpha 100 bis 107 ist ihre Nummer, _Leds die Helligkeit. Dunkle Leuchten wirken wie totes Glas
    float led=round(v.color.a*255)-100; o.led=-1; if(led>=0&&led<8){o.led=_Leds[(int)led]; o.col*=.42;}
    if(_Kind==4)o.led=v.color.a; // Deckkraft von Wolken und Schweifen, 200 = selbst leuchtend
    return o;
   }
   float4 frag(ToPixel i):SV_Target{
    if(i.streetRange>0){
     float remaining=i.streetRange-distance(i.world.xz,_WorldSpaceCameraPos.xz);
     float noise=frac(52.982*frac(dot(floor(i.vertex.xy),float2(.06711056,.00583715))));
     clip(remaining-_StreetDistance.y*noise);
    }
   if(_Beacon>.5){float h=saturate(_Health);float fade=_AnimalEye>.5?1.0-smoothstep(_EyeRange*.4,_EyeRange,distance(i.world.xz,_GlowFrom.xz)):1.0;return float4(lerp(float3(.65,.12,.08),float3(.18,.66,.28),h)*(.75+.12*h)*fade,1.0);}
    float3 pos=i.world; float3 col=i.col;
    // Grabende Tiere: Unter der Schnitthoehe steht der Bohrer, darueber glueht ein schmaler Rand
    float drillEdge=0.0;
    if(_DrillCut.y>.5){
#ifndef FERN_LITE
     clip(pos.y-_DrillCut.x);
#endif
     drillEdge=1.0-smoothstep(.0,.07,pos.y-_DrillCut.x);col=lerp(col,float3(.27,1.0,.92),drillEdge);i.col=col;}
 float3 d=pos-_WorldSpaceCameraPos;
 float3 dir=normalize(d);
 float3 c=i.col; float canisterFog=0.0;
 // Leuchtfarben (Gelb und Tuerkis) bleiben nachts hell
 float shine=max(smoothstep(.72,.99,col.g)*smoothstep(.72,.99,col.r)*(1.0-col.b),smoothstep(.77,1.0,col.g)*smoothstep(.73,.97,col.b)*(1.0-col.r));
 // Eigenes Leuchten beginnt erst in der Naehe der Figur. Ohne Vorgabe (0) leuchtet das Objekt immer
 float glowNear=_GlowRange>0.0?1.0-smoothstep(_GlowRange*.75,_GlowRange,distance(pos.xz,_GlowFrom.xz)):1.0;
 shine*=glowNear;
 float3 flashLight=0;
 if(_NightCreature>.5)c*=lerp(float3(1.0,1.0,1.0),float3(.24,.28,.4),_NightLevel*(1.0-saturate(shine*1.6)));
 float3 mist=float3(.259,.395,.551)+_Mood.x*float3(.311,-.059,-.142)+_Mood.y*float3(.435,.019,-.132)+_Mood.z*float3(.036,.024,.142)+_Mood.w*float3(-.117,.089,.023);
 float3 zenith=float3(.035,.058,.191)+_Mood.x*float3(.104,-.01,.047)+_Mood.y*float3(.155,.019,.067)+_Mood.z*float3(.024,.037,.089)+_Mood.w*float3(-.022,.031,.038);
 mist+=float3(.11,.12,.134)+_Mood.y*float3(.13,.129,.036)+_Mood.z*float3(.154,.187,.135);
 zenith+=_Mood.y*float3(.12,.26,.31)+_Mood.z*float3(.14,.17,.22);
 // Daemmerung: warmer Horizont
 mist=lerp(mist,mist*float3(1.24,.86,.80)+float3(.13,.035,.0),_Dusk*.75);
 float daylight=dot(dir,normalize(float3(-.55,1.0,.62)));
 // Erde und Flugobjekte: eigenes Sonnenlicht, kein Nebel, am Tag und bei Unwetter im Dunst des Himmels
 if(_Kind==4){
  float3 n=_SkyBall>.5?normalize(mul((float3x3)unity_ObjectToWorld,i.lensPos)):normalize(cross(ddx(pos),ddy(pos))+1e-7);
  if(_SkyBall<.5&&dot(n,dir)>0.0)n=-n;
  float lit=saturate(dot(n,_SkySun.xyz));
  if(_AtlasControl.w>.5){
   float3 localRay=normalize(mul((float3x3)unity_WorldToObject,dir));
   float along=dot(i.lensPos,localRay);
   if(along>0.0 && dot(i.lensPos,i.lensPos)-along*along<1.0)discard;
  }
  if(_AtlasControl.x>0.0){
   float3 p=normalize(i.lensPos);
   float2 uv=float2(atan2(p.x,-p.z)*.15915494+.5,asin(clamp(p.y,-1.0,1.0))*.31830989+.5);
   float mip=max(_AtlasControl.y,log2(max(1.0,max(length(ddx(p)),length(ddy(p)))*651.8986))-.5*_AtlasControl.z);
   float3 texel=tex2Dlod(_OrbitAtlas,float4(uv,0,mip)).rgb;
   float3 soft=tex2Dlod(_OrbitAtlas,float4(uv,0,mip+1.0)).rgb;
   i.col=lerp(i.col,saturate(texel+(texel-soft)*_AtlasControl.z),_AtlasControl.x);
  }
  float3 body=i.col*_SkyTint.rgb*(float3(.14,.18,.30)+lit*float3(1.02,.98,.92))*_SkyGlow;
  float glows=step(abs(i.led*255.0-200.0),.6);
  body=lerp(body,i.col*_SkyTint.rgb*_SkyGlow,max(max(shine,glows),(1.0-_SkyBall)*.35));
  if(_SkyBall>.5)body=lerp(body,float3(.38,.62,1.0)*(.25+lit),pow(1.0-saturate(-dot(dir,n)),3.0)*.75);
  float3 air=lerp(mist,zenith,smoothstep(-.074,.678,saturate(dir.y)));
  float haze=saturate(.22*_Daylight+.55*(1.0-smoothstep(0.0,.10,dir.y))+.45*max(_Mood.y,_Mood.z));
  if(_SkyAir>=0.0){haze=_SkyAir;air=lerp(mist,float3(.90,.95,1.0),.45);}
  body=lerp(body,air,haze);
  if(_CloudBank>.001)body=lerp(body,cloudTone(mist),cloudBank(dir,1e4));
  return float4(body,(glows>.5?1.0:i.led)*(_AtlasControl.w<-.5?.45:1.0));
 }
 if(_Kind==1){
  float t=clamp(dir.y,0.0,1.0);
  c=lerp(mist,zenith,smoothstep(-.074,.678,t));
  float2 dome=dir.xz/(1.0+dir.y*.87)*164.0;
  float seed=frac(sin(dot(floor(dome),float2(52.4,177.193)))*4712.0);
  float spark=length(frac(dome)-float2(.5,.5));
  c+=float3(1.0,.93,.79)*smoothstep(.952-.048*_SkyStars,1.0,seed)*(1.0-smoothstep(.012,.196,spark))*(.78+.22*sin(_Phase*1.71+seed*316.0))*smoothstep(-.04,.26,dir.y)*(1.0-_Daylight);
  c+=float3(.095,.123,.23)*pow(max(0.0,daylight),16.0)*_Daylight;
  c+=float3(.38,.319,.161)*smoothstep(.9967,.9972,daylight)*_Daylight;
  if(_Mood.z>.01)c+=_Mood.z*float3(.1,.45,.37)*smoothstep(.03,.46,t)*pow(.5+.5*sin(7.0*dir.x+4.0*dir.z+sin(dir.y*7.0+_Phase*.13)),4.0);
  // Blitz am Himmel: heller Dunst am Horizont, am hellsten ueber dem Einschlag, Wolkenbaenke als Schatten davor
  float bank=.5+.5*sin(dir.x*9.0+dir.z*7.0+2.3*sin(dir.y*13.0+dir.x*5.0));
  flashLight=float3(.46,.56,.80)*(.34+.28*(1.0-t)+.62*pow(saturate(dot(dir,_FlashDir)),6.0))*(.72+.28*bank);
 }else{
  if(_Kind==2){
   float a=sin(pos.x*1.63+pos.z*.68+_Phase)+sin(pos.z*4.28+_Phase*.84)+sin(pos.x*.81-pos.z*1.2-_Phase);
   c=lerp(float3(.046,.266,.412),float3(.089,.628,.702),.47+.24*sin(pos.z*.44+pos.x*.23)+a*.063);
   c+=float3(.443,.536,.72)*smoothstep(2.35,2.52,a);
   c=lerp(c,mist,.24*pow(1.0-abs(dir.y),4.0));
  }
  float dep=length(d);
  float3 norm=normalize(cross(ddx(pos),ddy(pos))+float3(.0000001,.0000001,.0000001));
  if(dot(norm,dir)>0.0)norm=-norm;
  float3 lightDir=normalize(float3(-.55,1.0,.62));
  float facing=max(0.0,dot(norm,lightDir));
  float shade=occlusion(pos);
  // Im Iglu kommt kein Tageslicht an, solange die Kamera drinnen ist (Rendering/Fernlicht.IglooRoom.cs)
  float room=_Indoors*(1.0-smoothstep(4.0,5.4,distance(pos.xz,_Room.xz)));
  shade=max(shade,.9*room);
  float ht=clamp(pos.y*.091,0.0,1.0);

  float sun=1.0-shade;
  float sheen=pow(max(0.0,dot(reflect(dir,norm),lightDir)),19.0);
  if(_Kind==2){
   float ripple=sin(pos.z*3.97+pos.x*1.14+sin(pos.x*1.74+_Phase)+_Phase*.89);
   float glint=smoothstep(.88,1.0,ripple)*smoothstep(.1,.94,sin(1.7*pos.x+sin(pos.z*3.0)+_Phase*.55));
   c+=float3(.39,.39,.27)*glint;
   c=lerp(c,mist,.43*pow(1.0-abs(dir.y),2.0));
   c*=1.0-shade*.26;
   if(_FernSeaOn>.5){
    float4 projected=mul(_FernSeaVP,float4(pos.x,-1.0,pos.z,1.0));
    float2 surfaceUV=.5+.5*projected.xy/max(.001,projected.w);
    surfaceUV+=float2(.0025*ripple,.004*sin(pos.z*2+_Phase));
    float2 borders=min(surfaceUV,1-surfaceUV);
    float valid=smoothstep(.0,.034,min(borders.x,borders.y))*step(.01,projected.w);
    float fresnel=.14+.36*pow(1-saturate(abs(dir.y)),3);
    float3 reflected=tex2Dlod(_FernSea,float4(saturate(surfaceUV),0,0)).rgb;
    c=lerp(c,reflected,valid*fresnel);
   }
   if(_Mood.w>.02&&dep<26.0)c+=_Mood.w*rainRings(pos.xz)*(1.0-dep/26.0)*float3(.22,.30,.33);
  }else{
   float3 tintShade=float3(.546,.675,.76)+float3(.071,.061,.142)*ht;
   float3 tintSun=float3(1.04,1.0,.907)+float3(.171,.134,.084)*facing;
   c*=lerp(tintSun,tintShade,shade);
   c+=float3(.036,.054,.083)*shade;
   if(_FernSurface.x>.5){
    float speck=field(floor((pos.xz+pos.y*.42)*31.0))-.5;
    float pigment=sin(pos.x*3.49+sin(pos.z*.731)*5.0)*sin(pos.z*4.01+pos.x*.27);
    c+=(.026*pigment*c+.013*speck)*(1-smoothstep(12.0,36.0,dep));
   }
   if(_FernSurface.y>.5 && dep<30)
    c*=1.0-fernAO(pos,norm)*(1-smoothstep(20.0,30.0,dep));
   if(_FernSurface.w>.5 && (_Kind==3 || i.skinMask>.01)){
    float through=saturate(-dot(norm,lightDir)*.78+.22);
    float wrap=saturate(.58-dot(norm,lightDir))*(1-saturate(-dot(norm,dir)));
    float3 transmit=_Kind==3 ? col*float3(.39,.55,.18) : i.skinMask*float3(.27,.078,.043);
    c+=transmit*(through*.75+wrap*.25)*_Daylight*(1-room)*(1-.68*shade);
   }
   float rim=pow(1.0-clamp(-dot(dir,norm),0.0,1.0),3.0);
   c+=sun*float3(1.0,.843,.531)*(.085*rim+sheen*.073);
   if(_Kind==3)c+=float3(.079,.071,.016)*sun*max(0.0,daylight)*(.3+.7*rim);
  }
  // Nasser Boden im Wasserbiom: dunkler, mit spiegelnden Pfuetzen
  if(_Mood.w>.02&&_Kind<.5&&norm.y>.72){
   float puddle=smoothstep(.50,.72,.5+.25*sin(pos.x*.83+1.9*sin(pos.z*.37))+.25*sin(pos.z*.71+1.3*sin(pos.x*.53)))*smoothstep(.80,.96,norm.y);
   float wet=_Mood.w*(.35+.65*puddle);
   c*=1.0-.22*wet;
   float3 mirrored=lerp(mist,zenith,.35)*(.85+.3*sun);
   c=lerp(c,mirrored,_Mood.w*puddle*(.18+.55*pow(1.0-saturate(-dir.y),3.0)));
   if(dep<22.0)c+=wet*rainRings(pos.xz*1.3)*(1.0-dep/22.0)*float3(.17,.23,.25);
  }
  float3 diffuse=float3(.478,.604,.783)+_Mood.x*float3(.305,-.032,-.137)+_Mood.y*float3(.406,.011,-.21)+_Mood.z*float3(-.052,-.026,.108)+_Mood.w*float3(-.041,.039,.037);
  c*=diffuse;
  c*=lerp(float3(1.0,1.0,1.0),float3(.98,.80,.66),room);
  float edgeLight=pow(1.0-clamp(-dot(dir,norm),0.0,1.0),3.0);
  c+=float3(.085,.084,.144)*edgeLight*(.38+.62*sun);
  float unlit=clamp(1.0-dep/10.0,0.0,1.0);
  c+=col*.196*unlit;
  if(_ScrapEye>.5) c=dot(c,float3(.2126,.7152,.0722)).xxx;
  if(_BikeFinish>=0.0){
   // Türkis lackierte Verkleidung. Leder, Reifen und verchromte Teile behalten ihre Materialfarbe.
   float petrol=smoothstep(.025,.135,min(col.g,col.b)-col.r);
   float rust=smoothstep(.06,.18,col.r-col.g)*smoothstep(.018,.06,col.g-col.b);
   float paintMask=max(petrol,rust);
   float lum=dot(c,float3(.2126,.7152,.0722));
   float3 oldPaint=lerp(lum*float3(.88,.96,1.0),c,.18);
   float3 enamel=float3(.10,.82,.88)*(.37+lum*1.6)+float3(.07,.34,.41)*edgeLight;
   float gloss=pow(saturate(dot(reflect(dir,norm),lightDir)),26.0);
   enamel+=float3(.94,.88,.69)*(.75*gloss+.07*edgeLight);
   float3 localBike=mul(unity_WorldToObject,float4(pos,1)).xyz;
   float3 grain=sin(localBike*float3(43,27,51)+sin(localBike.zxy*19)*2);
   float pits=dot(grain,float3(.21,.17,.12))+.5;
   float oxide=smoothstep(pits+.01,pits+.15,_BikeRust);
   float3 patina=lerp(float3(.21,.054,.017),float3(.78,.29,.075),pits)*(.4+lum);
   c=lerp(c,lerp(lerp(oldPaint,enamel,_BikeFinish),patina,oxide),paintMask);
  }
  if(_Chrome>.001){
   // Nur neutrales Hellgrau spiegelt, bunte und dunkle Teile desselben Modells behalten ihre Farbe
   float low=min(col.r,min(col.g,col.b)),high=max(col.r,max(col.g,col.b));
   float metal=_Chrome*smoothstep(.45,.62,low)*(1.0-smoothstep(.10,.20,high-low));
   c=lerp(c,chromeColor(dir,norm,lightDir,mist,zenith,sun)*(.55+.5*col),metal);
  }
  if(_Metal>.001){
   // Gefaerbtes Metall: Spiegelung wie Chrom, aber in der Farbe des Modells, dunkle Fugen bleiben matt
   float3 plate=col*_MetalTint.rgb;
   float bright=max(plate.r,max(plate.g,plate.b));
   float3 hue=plate/max(bright,.05);
   // Normale aus dem Raum des Modells: Weit vom Ursprung der Welt rauscht die aus pos. Halb gerundet wie gehaemmertes Blech
   float3 flat3=normalize(mul((float3x3)unity_ObjectToWorld,cross(ddx(i.lensPos),ddy(i.lensPos)))+1e-7);
   if(dot(flat3,dir)>0.0)flat3=-flat3;
   float3 round3=normalize(mul((float3x3)unity_ObjectToWorld,i.lensPos+float3(0,0,.25)));
   if(dot(round3,dir)>0.0)round3=flat3;
   float3 mirror=chromeColor(dir,normalize(lerp(flat3,round3,.6)),lightDir,mist,zenith,sun);
   float3 steel=mirror*lerp(float3(1.0,1.0,1.0),hue,.62)*(.42+.85*bright)*_MetalShine;
   c=lerp(c,steel,_Metal*(.35+.65*smoothstep(.22,.42,bright)));
  }
  float igloo=length(pos.xz-(station.xz+float2(6.0,5.0)));
  c+=float3(.496,.21,.067)*exp(-igloo*igloo*.087)*_IglooGlow;
  for(int l=0;l<LIGHTS;l++){
   float3 delta=gleams[l].xyz-pos;
   float rad=dot(delta,delta);
   float lum=gleams[l].w;
   float hot=step(0.0,lum);
#ifdef FERN_LITE
   float flicker=1.0; // steckt schon in der Lichtstaerke, siehe View
#else
   float flicker=.968+.065*sin(_Phase*4.6+gleams[l].x)+.041*sin(_Phase*8.15+gleams[l].z);
#endif
   float3 colorLight=lerp(float3(.055,.758,.972),float3(1.0,.452,.102),hot);
   float faceLight=.42+.58*max(0.0,dot(norm,delta)*rsqrt(rad+.005));
   float nearLight=abs(lum)*flicker/(1.0+rad*.515);
   float3 lightVec=gleams[l].xyz-_WorldSpaceCameraPos;
   float closest=clamp(dot(lightVec,dir),0.0,dep);
   float3 nearest=lightVec-dir*closest;
   float d2=dot(nearest,nearest);
   float halo=.057/(1.0+d2*2.35)+.27/(1.0+d2*16.0);
   c+=colorLight*(nearLight*(.103+faceLight*(.18+col*.38))+halo*abs(lum)*flicker);
   c+=float3(.16,.18,.152)*nearLight*nearLight*faceLight;
  }
  c+=col*.25*shine;
  c+=col*_Fill*glowNear; // eigenes Aufhelllicht, der Seestern bleibt auch im Schatten knallgelb
  float3 footDistance=(pos-_Contact.xyz)*float3(1.7,3.8,1.7);
  c*=1.0-.49*exp(-dot(footDistance,footDistance));
  float lowMist=exp(-.292*max(pos.y,0.0))*(.81+.19*sin(pos.z*.33+pos.x*.24+_Phase*.126));
  float path=max(0.0,dep-5.0);
  float fog=1.0-exp(-path*(.012+.00091*path+.024*lowMist+.00127*_Mood.z*path)*(1.0+1.5*_Canister)*_FogScale*(1.0+1.6*_Haze));
  if(_CanisterShow>0.0)fog=min(fog,1.0-_CanisterShow*glowNear); // Atmungskanister leuchten durch den Nebel
  canisterFog=fog*_Canister;
  float dune=sin(pos.x*3.1+pos.z*6.2+sin(pos.x*.86+pos.z*.56)*2.1);
  c+=_Mood.y*float3(.143,.086,.027)*smoothstep(.06,.68,col.r-col.b)*(.86+.31*dune);
  float3 vapor=mist+lowMist*float3(.038,.054,.072);
  c=lerp(c,vapor,clamp(fog,0.0,.997));
  if(_FernVolume>.5 && _Daylight>.02 && dep>1 && _FogScale>.001){
   float scatterAir=fernAir(dir,dep)*(.18+.82*pow(saturate(daylight),4.0));
   c+=float3(1,.88,.62)*scatterAir*.34*_Daylight*(1-room)*saturate(_FogScale);
  }
  // Blitz auf der Landschaft: hartes, kaltes Licht vom Einschlag her, im Dunst dahinter leuchtet die Luft
  if(_Flash>.001){
   float struck=.30+1.0*max(0.0,dot(norm,_FlashDir));
   flashLight=lerp((col*.95+.07)*struck*float3(.80,.92,1.14),float3(.30,.37,.55),clamp(fog,0.0,.94));
  }
  float beam=sin((pos.x+.55*pos.y)*.87+pos.z*.24+_Phase*.061);
  c+=float3(.056,.067,.1)*smoothstep(.48,1.0,beam)*pow(max(0.0,daylight),3.0)*smoothstep(4.0,24.0,dep);
 }
 float3 relayDelta=station.xyz-_WorldSpaceCameraPos;
 float relayAlong=clamp(dot(relayDelta,dir),0.0,length(d));
 float3 rayOffset=relayDelta-dir*relayAlong;
 float rounding=dot(rayOffset,rayOffset);
 float signalPower=.19+.81*pow(max(0.0,cos(_Phase*4.25)),6.0);
 c+=_MastGlow*float3(1.0,.26,.058)*signalPower*(1.67/(1.0+rounding*4.0)+.18/(1.0+rounding*.33))*exp(-.009*length(relayDelta));
 float sunArc=max(0.0,dot(dir,normalize(float3(1.0,.165,.068))));
 float veil=.5+.5*sin(dir.y*51.0+dir.x*9.0+_Phase*3.1+sin(dir.z*11.0-_Phase*2.7));
 c+=_Mood.z*float3(.064,.075,.09)*veil*(1.0-_Indoors);
 c+=_Mood.y*float3(1.0,.64,.27)*(.33*pow(sunArc,11.0)+.53*pow(sunArc,135.0)+.064*veil);
 if(_Kind==1)c+=_Mood.y*float3(1.0,.87,.61)*smoothstep(.9981,.9986,sunArc);
 c+=float3(.032,.039,.066)*pow(max(daylight,0.0),5.0);
 c=lerp(c,c*float3(1.13,.95,.86),_Dusk*.55);
 // Schrottplatz: entsaettigt und gedaempft, Himmel bleigrau. Stadt: warmes Licht
 if(_Kind==1)c=lerp(c,float3(.30,.32,.35)+.04*sin(dir.x*5.0+dir.z*3.0+2.0*sin(dir.y*9.0+_Phase*.03)),_Gloom);
 c=lerp(c,dot(c,float3(.2126,.7152,.0722))*float3(.56,.66,.79),saturate(_TravellerWet)*(1.0-saturate(_BikeFinish)));
 c=lerp(c,dot(c,float3(.2126,.7152,.0722))*float3(.82,.86,.93),_Gloom*.72);
 c*=lerp(float3(1.0,1.0,1.0),float3(1.14,1.02,.84),_Warm);
 float nightBlend=1.0-_Daylight;
 float luminance=dot(c,float3(.2126,.7152,.0722));
 float3 nightColor=(c*float3(.24,.34,.57)+float3(.006,.011,.035))*_NightLight; // _NightLight: Debug-Seite Day / night
 c=lerp(c,nightColor,nightBlend*(1.0-.82*glowNear*smoothstep(.55,1.3,luminance)));
 c+=flashLight*_Flash; // nach der Nacht, damit ein Blitz die dunkelste Stunde taghell macht
 c*=1.048*lerp(_CharacterTint.rgb,float3(1.0,1.0,1.0),saturate(canisterFog));
 float3 excess=max(c-.75,float3(0.0,0.0,0.0));
 c=min(c,float3(.75,.75,.75))+excess/(1.0+excess*3.59);

 if(i.led>.001){
    float3 lit=min(col*2.75,1.0)+.10;
    c=lerp(c,lit,saturate(i.led*1.2))+col*max(0.0,i.led-.8);
 }

 if(_HealthIndicator>.5){
    // Vorne auf der Brust sitzt dieselbe Anzeige noch einmal, klein und eckig (Modell chestCO2, Kante 2*.040)
    float chest=step(-.1,i.lensPos.z);
    float lens=smoothstep(.50,.75,col.g)*smoothstep(.47,.70,col.b)*(1.0-smoothstep(.48,.62,col.r));
    float2 uv=lerp((i.lensPos.xy-float2(0.0,.432))/.100,float2(-i.lensPos.x,i.lensPos.y)/.040,chest);
    float radial=lerp(length(uv),max(abs(uv.x),abs(uv.y)),chest);
    float hp=saturate(_Health);
    float rim=smoothstep(lerp(.80,.92,chest),lerp(.86,.97,chest),radial);
    float3 hpColor=hp<=_HealthRed?lerp(float3(.82,.035,.018),float3(1.0,.12,.025),saturate(hp/max(.01,_HealthRed))):(hp<_HealthYellow?lerp(float3(1.0,.12,.025),float3(1.0,.76,.045),saturate((hp-_HealthRed)/max(.01,_HealthYellow-_HealthRed))):lerp(float3(1.0,.76,.045),float3(.12,.88,.24),saturate((hp-_HealthYellow)/max(.01,1.0-_HealthYellow))));
    // Farbe der Kugel am Ruecken: _GaugeYellow.x mischt auf Wunsch wieder festes Gelb bei
    hpColor=lerp(hpColor,float3(1.0,.76,.045),lerp(_GaugeYellow.x,_GaugeYellow.y,chest));
    // Gehaeuse: eigene Farben, nachts leicht selbstleuchtend, dazu Schein der Kugel
    c=c*1.1+col*(.06+.05*(1.0-_Daylight));
    float spill=exp(-2.6*max(0.0,radial-1.0))*max(chest,step(i.lensPos.z,-.25));
    c+=hpColor*spill*(.07+.04*(1.0-_Daylight)+.15*_Gauge.y)+float3(1.0,.17,.05)*spill*.38*_Gauge.x;
    // Fluessigkeit: Spiegel schwappt, darunter Tiefe und aufsteigende Blasen
    float level=(hp*2.0-1.0)*.84+uv.x*_Gauge.w+.016*sin(uv.x*11.0+_Phase*2.7)+.012*sin(uv.x*6.0-_Phase*1.9);
    if(hp>=.995)level=2.0;
    float below=level-uv.y;
    float fill=smoothstep(-.03,.03,below);
    float3 glass=float3(.035,.05,.06)+hpColor*.07;
    float3 liquid=hpColor*(.66+.30*exp(-2.2*max(0.0,below))+.20*(1.0-radial));
    float2 cell=float2(uv.x*4.5,uv.y*3.2-_Phase*(.32+.9*_Gauge.y));
    float2 id=floor(cell);
    float2 off=frac(cell)-.5-.22*float2(sin(id.x*7.3+id.y*3.1),cos(id.x*4.7+id.y*5.9));
    float bubble=1.0-smoothstep(.07,.13,abs(length(off)-.10));
    liquid+=(hpColor*.25+.12)*bubble*step(.5,frac(sin(id.x*12.9+id.y*78.2)*43.7))*(.35+.65*_Gauge.y);
    glass=lerp(glass,liquid,fill);
    glass+=(hpColor*.45+.22)*exp(-26.0*abs(below));
    // Skala am Rand, lange Striche bei 0, 50 und 100 Prozent
    float inner=lerp(sqrt(max(0.0,.80*.80-uv.y*uv.y)),.90,chest);
    float mark=uv.y/.21;
    float longMark=step(abs(frac(round(mark)*.5)),.01);
    float tick=(1.0-smoothstep(.10,.17,abs(mark-round(mark))))*step(abs(uv.y),.70)*smoothstep(inner-lerp(.12,.22,longMark),inner-lerp(.10,.20,longMark),abs(uv.x))*step(abs(uv.x),inner);
    glass=lerp(glass,float3(1.0,.93,.74)*.92,tick*.85);
    // Glasreflex, ruhiger Puls bei wenig Leben, Lichtstoss bei Treffer und Heilung
    glass+=float3(.34,.33,.27)*exp(-26.0*dot(uv-float2(-.34,.42),uv-float2(-.34,.42)));
    glass*=1.0+_Gauge.z*(.22*sin(_Phase*2.4)-.06);
    glass+=float3(1.05,.20,.07)*_Gauge.x*(.30+.55*radial*radial);
    glass+=hpColor*.22*_Gauge.y;
    glass=lerp(glass,float3(.16,.10,.05)+hpColor*.22,rim);
    float pulse=frac(_LevelPulse.y*1.22);
    float envelope=smoothstep(0.0,.14,_LevelPulse.y)*smoothstep(0.0,.28,_LevelPulse.x);
    float fade=smoothstep(0.0,.16,pulse)*(1.0-smoothstep(.69,1.0,pulse))*envelope;
    float2 p=uv/(1.0+(_LevelPulse.z-1.0)*.20);
    float sd;
    if(_LevelPulse.w>.5&&_LevelPulse.w<1.5){
        sd=min(length(p-float2(.12,.29))-.09,segmentDistance(p,float2(.07,.17),float2(-.06,-.055))-.055);
        sd=min(sd,segmentDistance(p,float2(.02,.10),float2(-.25,.21))-.045);
        sd=min(sd,segmentDistance(p,float2(.03,.10),float2(.26,.00))-.045);
        sd=min(sd,segmentDistance(p,float2(-.06,-.055),float2(-.30,-.30))-.052);
        sd=min(sd,segmentDistance(p,float2(-.06,-.055),float2(.22,-.25))-.052);
    }else if(_LevelPulse.w>1.5){
        sd=min(segmentDistance(p,float2(-.43,.19),float2(-.24,.19)),segmentDistance(p,float2(-.43,.19),float2(-.43,-.19)));
        sd=min(sd,segmentDistance(p,float2(-.43,-.19),float2(-.24,-.19)));
        sd=min(sd,abs(length(p)-.155)-.045);
        // tiefgestellte 2: Bogen, Schraege, Fuss
        float2 two=p-float2(.33,-.07);
        float bow=two.y>0.0||two.x>.06?abs(length(two)-.095):min(length(two-float2(-.095,0.0)),length(two-float2(.067,-.067)));
        sd=min(sd,bow);
        sd=min(sd,segmentDistance(two,float2(.067,-.067),float2(-.10,-.22)));
        sd=min(sd,segmentDistance(two,float2(-.10,-.22),float2(.11,-.22)));
        sd-=.035;
    }else{
        float2 arrowP=(uv-float2(0.0,lerp(-.34,.38,smoothstep(.0,1.0,pulse))))/(1.0+(_LevelPulse.z-1.0)*.44);
        float shaft=max(abs(arrowP.x)-.115,abs(arrowP.y+.17)-.305);
        float cap=max(abs(arrowP.x)+arrowP.y-.545,-arrowP.y+.055);
        sd=min(shaft,cap);
    }
    float aa=clamp(fwidth(sd)*.63,.023,.155);
    float glyph=1.0-smoothstep(-aa,aa,sd);
    float stroke=1.0-smoothstep(.07-aa,.07+aa,sd);
    float3 iconColor=_LevelPulse.w>.5&&_LevelPulse.w<1.5?float3(.62,1.35,1.65):(_LevelPulse.w>1.5?float3(.22,1.35,1.72):float3(1.47,1.21,.39));
    glass=lerp(glass,float3(.025,.055,.075),fade*(.54+.46*stroke));
    glass+=fade*iconColor*(.23*exp(-9.0*abs(sd))+.15*exp(-10.0*abs(sd)));
    glass=lerp(glass,iconColor,glyph*fade);
    glass+=rim*float3(.64,.47,.035)*.8*envelope;
    c=lerp(c,glass,lens);
 }

 if(_Kind==1&&_Space>.001){
    // Schwarzer Himmel mit Sternen in jeder Richtung: Gitter auf den sechs Seiten eines Wuerfels
    float3 w=abs(dir); float2 face; float side;
    if(w.x>w.y&&w.x>w.z){face=dir.yz/w.x;side=dir.x>0.0?1.0:2.0;}
    else if(w.y>w.z){face=dir.xz/w.y;side=dir.y>0.0?3.0:4.0;}
    else{face=dir.xy/w.z;side=dir.z>0.0?5.0:6.0;}
    float3 night=float3(.006,.009,.022)+float3(.030,.018,.052)*pow(.5+.5*sin(dir.x*3.1+dir.y*2.3+sin(dir.z*2.7+dir.y*4.0)),3.0);
    for(int layer=0;layer<2;layer++){
     float2 grid=face*(layer==0?46.0:95.0)+side*17.0+_OrbitSeed,cell=floor(grid);
     float2 h=frac(sin(float2(dot(cell,float2(127.1,311.7)),dot(cell,float2(269.5,183.3)))+side*3.7)*43758.5);
     float r=length(frac(grid)-.5-(h-.5)*.6);
     float bright=step(1.0-(layer==0?.07:.14)*_StarDensity,h.x)*(layer==0?1.0:.5);
     night+=bright*lerp(float3(1.0,.86,.70),float3(.75,.88,1.0),h.y)*(1.0-smoothstep(.02,.03+.10*h.y,r))*_SpaceStars;
    }
    c=lerp(c,night,_Space);
 }
 c=lerp(c,float3(.96,.98,1.0),saturate(_SnowGlove));
 if(_CloudBank>.001)c=lerp(c,cloudTone(mist),cloudBank(dir,_Kind==1?1e4:length(d)));
 return float4(c,1);
 }
 ENDCG
 }
 }
}

// Bildschirmeffekte je Biom. Die Bildmitte bleibt frei, damit das Spiel lesbar bleibt.
Shader "Fernlicht/BiomeLens" {
 Properties { _MainTex ("Bild",2D)="white"{} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert_img
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile __ FERN_LITE // einfache Grafik für Tablets, siehe Fernlicht.Quality.cs
   #include "UnityCG.cginc"
   sampler2D _MainTex; float4 _MainTex_TexelSize;
   float2 _FernTurn;
   float _FernGrade, _FernVolume;
   float4 _Biome;   // Anteile von Herbst, Wüste, Schnee, Wasser
   float4 _Body;    // Hitze, Kälte, Verletzung, Zielen
   float4 _Light;   // Tageslicht, Dämmerung, Blitz, Böe
   float4 _Threat;  // Richtung der Gefahr auf dem Bildschirm (x, y), Stärke
   float _Strength, _Phase, _Aspect, _NightLight, _Veil, _Lift; // Vorspann: Weiss der Wolkendecken, heller Tag am Bahnhof
   float2 hash2(float2 p){p=float2(dot(p,float2(127.1,311.7)),dot(p,float2(269.5,183.3)));return frac(sin(p)*43758.5453);}
   float cells(float2 p){
    float2 g=floor(p),f=frac(p);float a=8.0,b=8.0;
    for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){
     float2 o=float2(x,y),d=o+hash2(g+o)-f;float r=dot(d,d);
     if(r<a){b=a;a=r;}else if(r<b)b=r;}
    return sqrt(b)-sqrt(a);
   }
   // Tropfen auf der Scheibe: liefert Verschiebung (xy) und Glanz (z)
   float3 drops(float2 uv,float scale,float speed){
    float2 p=uv*float2(_Aspect,1.0)*scale; float2 cell=floor(p);
    p.y+=_Phase*speed*(.5+hash2(float2(cell.x,3.0)).x); cell=floor(p);
    float2 h=hash2(cell),f=frac(p)-.5-(h-.5)*.55;
    float size=.05+.16*h.x*step(.72,h.y);
    float d=length(f*float2(1.0,.82));
    float inside=smoothstep(size,size*.55,d);
    return float3(-f*inside*.12,inside*smoothstep(size*.5,0.0,length(f+float2(size*.3,-size*.35))));
   }
   // ---- Flacher, gemalter Bildrand: Blaetter, Duenen, Eiszapfen oder Wellen wie aus Papier geschnitten ----
   float4 _Rim;     // Staerke in Herbst, Wueste, Schnee, Wasser
   float4 _RimMore; // Staerke im Dschungel, Tiefe des Rands, Bewegung, im Spiel
   float4 over(float4 a,float4 b){return float4(lerp(a.rgb,b.rgb,b.a),a.a+b.a*(1.0-a.a));}
   float ink(float d){return smoothstep(0.0,.0022,d);} // weiche Kante eines Abstands
   // Blaetterreihe. along laeuft am Rand entlang, deep geht ins Bild. lobes macht Ahorn aus Farn
   float4 leaves(float along,float deep,float seed,float size,float wide,float lobes,float3 dark,float3 light){
    float4 sum=0; float cell=size*.62,c0=floor(along/cell),time=_Phase*_RimMore.z;
    for(int n=-1;n<=1;n++){
     float c=c0+n; float2 h=hash2(float2(c,seed));
     float turn=(h.y-.5)*1.3+.10*sin(time*(.7+h.x)+c*2.1),sn=sin(turn),cs=cos(turn);
     float2 p=float2(along-(c+.5+(h.x-.5)*.6)*cell,deep+size*.12); p=float2(p.x*cs-p.y*sn,p.x*sn+p.y*cs);
     float len=size*(.55+.65*h.x),k=saturate(p.y/len);
     float w=len*wide*sin(3.1416*pow(k,.72))*(1.0-lobes*.42*(.5+.5*cos(k*23.0)));
     float a=ink(w-abs(p.x))*step(.001,k)*step(k,.999);
     float3 c1=lerp(dark,light,.25+.6*h.y)*(p.x>0.0?1.12:.90);
     c1=lerp(c1,light*1.18,ink(.0016-abs(p.x))*.8);
     sum=over(sum,float4(c1,a));
    }
    return sum;
   }
   // Alles, was an einem Rand waechst. side: 0 unten, 1 oben, 2 links, 3 rechts
   float4 rim(float along,float deep,float side,float jungle){
    float size=_RimMore.y,time=_Phase*_RimMore.z; float4 sum=0;
    if(deep>size*1.5)return sum;
    float seed=side*17.0+3.0;
    if(jungle*_RimMore.x>.02){
     float4 f=leaves(along+.05,deep,seed,size*1.25,.17,0.0,float3(.02,.13,.07),float3(.07,.30,.13));
#ifndef FERN_LITE
     f=over(f,leaves(along,deep+size*.22,seed+5.0,size*1.1,.23,0.0,float3(.05,.26,.10),float3(.26,.58,.20)));
#endif
     sum=over(sum,f*float4(1,1,1,jungle*_RimMore.x));
    }
    if(_Biome.x*_Rim.x>.02){
     float4 f=leaves(along+.03,deep,seed+1.0,size*1.05,.34,1.0,float3(.36,.10,.04),float3(.72,.25,.06));
#ifndef FERN_LITE
     f=over(f,leaves(along,deep+size*.3,seed+7.0,size,.36,1.0,float3(.70,.28,.05),float3(.98,.68,.16)));
#endif
     sum=over(sum,f*float4(1,1,1,_Biome.x*_Rim.x));
    }
    if(_Biome.y*_Rim.y>.02){
     float4 f=0;
     if(side<.5){ // Duenen
      float a=size*(.62+.26*sin(along*3.1+.6+.05*time)+.10*sin(along*7.3)),b=size*(.36+.20*sin(along*4.3+2.4-.07*time)+.08*sin(along*9.1));
      f=over(f,float4(lerp(float3(.72,.42,.17),float3(.86,.55,.25),saturate(deep/size)),ink(a-deep)));
      f=over(f,float4(float3(.95,.69,.34)-.10*step(frac((deep-b)*62.0),.22),ink(b-deep)));
     }else{ // Sandschlieren im Wind
      for(int n=0;n<3;n++){
       float line_=size*(.16+.27*n)+size*.12*sin(along*(6.0+n)+time*(1.1+.3*n)+n*2.0);
       float dash=smoothstep(.15,.5,sin(along*(4.0+n)-time*1.7+n*4.0));
       f=over(f,float4(1.0,.80,.47,ink(size*.028*dash-abs(deep-line_))*.75));
      }
     }
     sum=over(sum,f*float4(1,1,1,_Biome.y*_Rim.y));
    }
    if(_Biome.z*_Rim.z>.02){
     float4 f=0;
     if(side<.5){ // Schneewehen
      float a=size*(.55+.20*sin(along*3.7+1.0)+.08*sin(along*8.9)),b=size*(.30+.16*sin(along*5.1+3.0));
      f=over(f,float4(.66,.82,.95,ink(a-deep)));f=over(f,float4(.95,.98,1.0,ink(b-deep)));
     }else if(side<1.5){ // Eiszapfen
      float cell=size*.34,c=floor(along/cell); float2 h=hash2(float2(c,seed)); float x=abs(frac(along/cell)-.5)*2.0;
      float len=size*(.30+.95*h.x*h.x);
      float a=len*(1.0-pow(x,.8))+size*.10-deep;
      f=over(f,float4(lerp(float3(.62,.84,.98),float3(.93,.98,1.0),step(frac(along/cell),.45)),ink(a)));
     }else{ // Schneesterne sinken herab
      float cell=size*.95,s=along+time*.022; float2 g=float2(floor(s/cell),0.0); float2 h=hash2(g+seed);
      float2 p=float2(frac(s/cell)-.5,deep/cell-.18-.5*h.x)*cell;
      float turn=time*.3*(h.y-.5)+h.x*6.0,r=length(p),t=atan2(p.y,p.x)+turn; t=abs(frac(t/1.0472)-.5)*1.0472;
      float2 q=float2(cos(t),sin(t))*r; float big=size*(.17+.14*h.y);
      float arm=min(size*.016-abs(q.y),big-q.x);
      float twig=min(size*.012-abs(q.y-(q.x-big*.55)*.9),min(big*.86-q.x,q.x-big*.55));
      f=over(f,float4(.93,.98,1.0,ink(max(arm,twig))));
     }
     sum=over(sum,f*float4(1,1,1,_Biome.z*_Rim.z));
    }
    if(_Biome.w*_Rim.w>.02){
     float4 f=0;
     if(side<.5){ // zwei Wellen
      float a=size*(.60+.13*abs(sin(along*9.0+time*.5))*-1.0+.10*sin(along*2.0)),b=size*(.36-.13*abs(sin(along*7.0-time*.7)));
      f=over(f,float4(lerp(float3(.12,.45,.60),float3(.72,.93,.96),step(a-deep,size*.05)),ink(a-deep)));
      f=over(f,float4(lerp(float3(.07,.32,.50),float3(.55,.86,.93),step(b-deep,size*.05)),ink(b-deep)));
     }else if(side<1.5){ // haengende Tropfen
      float cell=size*.42,c=floor(along/cell); float2 h=hash2(float2(c,seed)); float len=size*(.18+.5*h.x*(.8+.2*sin(time*(.8+h.y)+c)));
      float2 p=float2((frac(along/cell)-.5)*cell,deep-len); float ball=size*(.08+.06*h.y)-length(p),neck=min(size*.035*(1.2-deep/max(len,.001)),len-deep);
      f=over(f,float4(.42,.80,.90,ink(max(ball,max(neck,size*.07-deep)))));
      f=over(f,float4(.90,.98,1.0,ink(size*.022-length(p+size*.03))));
     }else{ // Blasen steigen
      for(int n=0;n<2;n++){
       float cell=size*(.62+.2*n),s=along-time*(.03+.02*n); float2 h=hash2(float2(floor(s/cell),seed+n));
       float2 p=float2((frac(s/cell)-.5)*cell,deep-size*(.15+.7*h.x)-size*.05*sin(time+h.y*6.0)); float r=size*(.07+.10*h.y),d=length(p);
       f=over(f,float4(.56,.86,.95,ink(r-d)*.30));f=over(f,float4(.80,.96,1.0,ink(size*.014-abs(d-r))));
       f=over(f,float4(1,1,1,ink(r*.2-length(p-r*.42))));
      }
     }
     sum=over(sum,f*float4(1,1,1,_Biome.w*_Rim.w));
    }
    return sum;
   }
   fixed4 frag(v2f_img i):SV_Target{
    float2 uv=i.uv, q=uv-.5; q.x*=min(_Aspect,2.0)/1.6;
    float edge=smoothstep(.34,.86,length(q)*1.28);   // 0 in der Mitte, 1 in den Ecken
    float s=_Strength, jungle=saturate(1.0-dot(_Biome,float4(1,1,1,1)));
    // Hitzeflimmern: waagerechte Schlieren, unten stärker
    float shimmer=_Biome.y*s*(.35+.65*_Body.x)*smoothstep(.95,.2,uv.y);
    uv.x+=shimmer*(.0011*sin(uv.y*92.0-_Phase*5.2)+.0008*sin(uv.y*41.0+_Phase*3.3+uv.x*6.0));
    uv.y+=shimmer*.0009*sin(uv.x*37.0+_Phase*2.6);
    float3 wet=0;
#ifdef FERN_LITE
    #define SECOND_DROPS 0.0
#else
    #define SECOND_DROPS drops(i.uv+.37,17.0,.05)
#endif
    if(_Biome.w*s>.01){wet=(drops(i.uv,9.0,.10)+SECOND_DROPS)*_Biome.w*s*(.25+.75*edge);uv+=wet.xy;}
    float3 c=tex2D(_MainTex,uv).rgb;
    if(dot(_FernTurn,_FernTurn)>1e-8){
     float2 shift=_FernTurn;
     #if UNITY_UV_STARTS_AT_TOP
      if(_MainTex_TexelSize.y<0)shift.y=-shift.y;
     #endif
     float2 pad=abs(_MainTex_TexelSize.xy)*.5;
     float3 nearPair=tex2Dlod(_MainTex,float4(clamp(uv+.5*shift,pad,1-pad),0,0)).rgb
                    +tex2Dlod(_MainTex,float4(clamp(uv-.5*shift,pad,1-pad),0,0)).rgb;
     float3 farPair=tex2Dlod(_MainTex,float4(clamp(uv+shift,pad,1-pad),0,0)).rgb
                   +tex2Dlod(_MainTex,float4(clamp(uv-shift,pad,1-pad),0,0)).rgb;
     c=(3*c+2*nearPair+farPair)/9.0;
    }
    // Weicher Schein heller Flächen
#ifndef FERN_LITE
    float3 glow=0;
    [unroll] for(int k=0;k<6;k++){
     float a=k*1.0472+.4;
     float radius=.006+.012*frac(.5*k);
     glow+=max(0,tex2D(_MainTex,uv+float2(cos(a)/_Aspect,sin(a))*radius).rgb-.62);
    }
    c+=glow*(.10-.06*_Biome.y)*s;
#endif
    // Farbstimmung je Biom
    float grey=dot(c,float3(.3,.59,.11));
    float3 tone=c;
    tone=lerp(tone,tone*float3(1.06,1.0,.91)+float3(.012,.004,-.004),_Biome.x);
    tone=lerp(tone,tone*float3(1.0,1.0,.97),_Biome.y);
    tone=lerp(tone,lerp(tone,grey.xxx,.10)*float3(.96,1.0,1.06),_Biome.z);
    tone=lerp(tone,lerp(tone,grey.xxx,.12)*float3(.93,1.0,1.04),_Biome.w);
    tone=lerp(tone,tone*float3(.98,1.03,.98),jungle);
    c=lerp(c,tone,s*_FernGrade);
    // Lichtbahnen von oben im Dschungel, warmer Schein im Herbst
    float slant=i.uv.x*_Aspect+i.uv.y*.55;
    float shafts=pow(saturate(.5+.5*sin(slant*7.0+sin(slant*3.1+_Phase*.05)*1.7)),5.0)*smoothstep(.25,1.05,i.uv.y);
    c+=_FernVolume*s*_Light.x*shafts*(jungle*float3(.055,.075,.035)+_Biome.x*float3(.095,.055,.015));
    // Schneeschleier und Frost am Rand
    float veil=sin(i.uv.y*13.0+i.uv.x*4.0-_Phase*3.4+sin(i.uv.x*6.0+_Phase))*.5+.5;
    c+=s*_Biome.z*veil*(.02+.05*_Light.w)*float3(.8,.92,1.0)*(.3+.7*edge);
    float cold=saturate(_Biome.z*(.30+.70*_Body.y))*s;
    if(cold>.01){
#ifdef FERN_LITE
     float ice=smoothstep(.0,.30,cells(i.uv*float2(_Aspect,1.0)*11.0));
#else
     float ice=smoothstep(.0,.30,cells(i.uv*float2(_Aspect,1.0)*9.0))*.55+.45*smoothstep(0.0,.2,cells(i.uv*float2(_Aspect,1.0)*23.0));
#endif
     float reach=smoothstep(1.02-.42*cold,1.22-.18*cold,length(q)*1.42+.10*(1.0-ice));
     c=lerp(c,float3(.80,.92,1.0)*(.35+.65*_Light.x)*(.86+.2*(1.0-ice)),reach*.72*cold);
    }
    // Hitzerand
    c=lerp(c,c*float3(1.04,.86,.68)+float3(.05,.016,0),s*_Biome.y*edge*(.12+.5*_Body.x));
    c+=wet.z*.22*_Light.x;
    c*=1.0-s*edge*(.07+.13*(1.0-_Light.x)+.04*_Biome.w);
    // Nachts Schatten leicht anheben, damit Wege und Tiere erkennbar bleiben
    c+=(1.0-_Light.x)*(1.0-smoothstep(0.0,.22,dot(c,float3(.3,.59,.11))))*float3(.012,.02,.036)*_NightLight;
    c*=1.0+.22*(1.0-_Light.x);
    // Gemalter Rand: erst die beiden Seiten, darueber oben und unten
    if(_RimMore.w*s>.01){
     float2 at=i.uv*float2(_Aspect,1.0);
     float deepX=min(at.x,_Aspect-at.x),deepY=min(i.uv.y,1.0-i.uv.y);
     float4 paper=0;
     if(deepX<_RimMore.y*1.5)paper=rim(at.y,deepX,at.x<_Aspect*.5?2.0:3.0,jungle);
     if(deepY<_RimMore.y*1.5)paper=over(paper,rim(at.x,deepY,i.uv.y<.5?0.0:1.0,jungle));
     c=lerp(c,paper.rgb*(.30+.70*_Light.x),paper.a*s*.94);
    }
    // Verletzung: ruhiger Puls am Rand. Bleibt auch bei abgeschalteten Effekten schwach sichtbar.
    float hurt=_Body.z*edge*(.62+.16*sin(_Phase*2.6))*max(s,.4);
    c=lerp(c,c*float3(.9,.42,.36)+float3(.16,.01,.01),hurt*.65);
    // Gefahr: warmer Rand auf der Seite, aus der ein Tier angreift
    float2 way=normalize(q+float2(.00001,0));
    float side=pow(saturate(dot(way,_Threat.xy)),3.0)*smoothstep(.36,.80,length(q)*1.28);
    c=lerp(c,float3(1.0,.45,.12),side*_Threat.z*.42);
    // Blitz: hellt das ganze Bild kurz auf
    // Blitz: Die Landschaft beleuchtet Island.shader, hier nur noch etwas Streulicht, das nie bis ins Weisse geht
    c+=_Light.z*(float3(.17,.20,.26)*(.35+c)+float3(.05,.06,.09)*i.uv.y)*saturate(1.1-c);
    c*=lerp(float3(1.0,1.0,1.0),float3(1.30,1.25,1.16),_Lift);
    c=lerp(c,float3(.90,.94,.98)-.05*(1.0-i.uv.y),_Veil);
    return fixed4(c,1);
   }
   ENDCG
  }
 }
}

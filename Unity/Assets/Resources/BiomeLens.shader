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
   float4 _Biome;   // Anteile von Herbst, Wüste, Schnee, Wasser
   float4 _Body;    // Hitze, Kälte, Verletzung, Zielen
   float4 _Light;   // Tageslicht, Dämmerung, Blitz, Böe
   float4 _Threat;  // Richtung der Gefahr auf dem Bildschirm (x, y), Stärke
   float _Strength, _Phase, _Aspect, _NightLight;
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
    // Weicher Schein heller Flächen
#ifndef FERN_LITE
    float3 glow=0;
    for(int k=0;k<6;k++){float a=k*1.0472+.4;glow+=max(0,tex2D(_MainTex,uv+float2(cos(a)/_Aspect,sin(a))*(.006+.006*(k%2))).rgb-.62);}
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
    c=lerp(c,tone,s);
    // Lichtbahnen von oben im Dschungel, warmer Schein im Herbst
    float slant=i.uv.x*_Aspect+i.uv.y*.55;
    float shafts=pow(saturate(.5+.5*sin(slant*7.0+sin(slant*3.1+_Phase*.05)*1.7)),5.0)*smoothstep(.25,1.05,i.uv.y);
    c+=s*_Light.x*shafts*(jungle*float3(.055,.075,.035)+_Biome.x*float3(.095,.055,.015));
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
    return fixed4(c,1);
   }
   ENDCG
  }
 }
}

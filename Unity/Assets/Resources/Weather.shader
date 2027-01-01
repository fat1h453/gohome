// Wetterteilchen. Die Positionen rechnet die Grafikkarte aus, je Wetterschicht genügt ein Zeichenaufruf.
Shader "Fernlicht/Weather" {
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   float _LocalShower;
   float3 _Origin;   // Mitte des Wetterwürfels in der Welt
   float3 _Box;      // Kantenlängen des Würfels
   float3 _Drift;    // bisher zurückgelegter Weg durch Wind und Fall
   float3 _Velocity; // aktuelle Bewegung, bestimmt die Richtung der Streifen
   float4 _ColorA, _ColorB;
   float _Count, _Shape, _Size, _Stretch, _Sway, _Phase, _Daylight, _Glow, _Opacity, _Fine, _NightLight, _Flash, _GlowRange;
   float3 _GlowFrom; // Spielfigur, siehe Fernlicht.Glow.cs
   struct appdata { float4 vertex:POSITION; float4 uv:TEXCOORD0; float2 seed:TEXCOORD1; };
   struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float4 col:COLOR; };
   v2f vert(appdata v){
    v2f o; o.uv=v.uv.xy;
    float rate=.72+.56*v.seed.x, turn=v.seed.y*6.2832;
    float3 cell=frac(v.vertex.xyz+(_Drift*rate-_Origin*(1.0-_LocalShower))/_Box);
    float3 p=(cell-.5)*_Box+_Origin;
    p.x+=_Sway*sin(_Phase*(.9+v.seed.x)+turn);
    p.z+=_Sway*cos(_Phase*(.7+v.seed.y)+turn*1.7);
    float3 edge=abs(cell-.5)*2.0;
    float3 toEye=_WorldSpaceCameraPos-p; float dist=length(toEye); toEye/=max(dist,.001);
    float near=_Shape>3.5?smoothstep(2.5,7.0,dist):smoothstep(.6,1.9,dist);
    float fade=saturate((1.0-max(edge.x,edge.z))*5.0)*saturate((1.0-edge.y)*6.0)*near;
    float3 right,up;
    if(_LocalShower>.5)fade*=1.0-smoothstep(.72,1.0,length(edge.xz));
    float size=_Size*(.6+.8*v.seed.x);
    if(_Shape>.5&&_Shape<1.5){            // Streifen: Regen, Schneeschleier, Sand
     up=normalize(_Velocity+float3(.0001,.0001,.0001));
     right=normalize(cross(up,toEye)+float3(.0001,0,0));
     // Regen: ferne Tropfen werden nie schmaler als ein Bildpunkt, sondern blasser. Sonst flimmern sie.
     float wide=lerp(size,max(size,dist*.0008),_Fine); fade*=size/wide;
     right*=wide; up*=size*_Stretch;
    }else if(_Shape>1.5&&_Shape<2.5){     // Blatt: taumelt frei
     float a=turn+_Phase*(1.4+2.1*v.seed.x), b=turn*2.3+_Phase*(.8+1.6*v.seed.y);
     right=float3(cos(a),sin(b)*.6,sin(a)); up=normalize(cross(right,float3(sin(b),cos(b),.3)));
     right=normalize(right)*size*.62; up*=size;
    }else{                                // Flocke, Funke, Dunst: zur Kamera gedreht
     right=UNITY_MATRIX_V[0].xyz*size; up=UNITY_MATRIX_V[1].xyz*size;
    }
    // Leuchtende Teilchen beginnen erst ab dem eingestellten Abstand zur Figur zu leuchten
    if(_GlowRange>0.0)fade*=1.0-smoothstep(_GlowRange*.75,_GlowRange,distance(p.xz,_GlowFrom.xz));
    if(v.uv.z>=_Count||fade<.004){right=0;up=0;}
    p+=right*v.uv.x+up*v.uv.y;
    o.vertex=mul(UNITY_MATRIX_VP,float4(p,1));
    float3 c=lerp(_ColorA.rgb,_ColorB.rgb,frac(v.seed.y*7.31));
    c*=lerp(lerp(float3(.26,.34,.56)*_NightLight,float3(1,1,1),_Daylight),float3(1,1,1),_Glow);
    float blink=lerp(1.0,.35+.65*pow(.5+.5*sin(_Phase*(1.1+v.seed.x*1.6)+turn),2.0),_Glow);
    // Ein Blitz lässt Tropfen und Gischt aufleuchten
    float lit=saturate(_Flash)*(1.0-_Glow);
    c+=lit*float3(.62,.70,.86); fade*=1.0+.9*lit;
    o.col=float4(c,fade*blink*_Opacity*lerp(_ColorA.a,_ColorB.a,v.seed.x));
    return o;
   }
   fixed4 frag(v2f i):SV_Target{
    float2 p=i.uv; float a;
    if(_Shape<.5)a=smoothstep(1.0,.45,length(p));
    else if(_Shape<1.5)a=(1.0-abs(p.x))*smoothstep(1.0,.2,abs(p.y));
    else if(_Shape<2.5){
     float w=.95*(1.0-p.y*p.y)*(.8+.2*abs(sin(p.y*11.0)));
     a=step(abs(p.x),w);
     i.col.rgb*=.82+.3*step(0.0,p.x)-.22*smoothstep(.09,.0,abs(p.x));
    }
    else if(_Shape<3.5){float d=length(p);a=smoothstep(.34,.08,d)+.45*exp(-5.0*d*d)*smoothstep(1.0,.6,d);}
    else{float d=length(p);a=exp(-3.2*d*d)*smoothstep(1.0,.4,d);}
    return fixed4(i.col.rgb,saturate(a*i.col.a));
   }
   ENDCG
  }
 }
}

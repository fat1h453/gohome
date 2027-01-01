using UnityEngine;
using System.Collections.Generic;

public sealed partial class Fernlicht
{
    // One pictogram per action. No font or platform-dependent emoji.
    enum Emblem { Touch, Jump, Heart, Crown, Flag, Camera, Home, Water, Spark, Next, Lock, Alert, Save, Foot, Sun }
    readonly Dictionary<Emblem,Texture2D> emblems = new Dictionary<Emblem,Texture2D>();

    Texture2D Badge(Emblem symbol)
    {
        if (emblems.TryGetValue(symbol,out var saved)) return saved;
        const int n=128;
        var pixels=new Color32[n*n];
        Color gold=new Color(1,.8f,.42f), mint=new Color(.49f,1,.86f), snow=new Color(1,.95f,.84f);
        void Stroke(float a,float b,float c,float d,float width,Color tint)
        {
            Vector2 start=new Vector2(a,b), line=new Vector2(c-a,d-b);
            for(int j=0;j<n;j++)
                for(int i=0;i<n;i++)
                {
                    Vector2 p=new Vector2(i-64,j-64)-start;
                    float dist=(p-line*Sat(Vector2.Dot(p,line)/Max(.001f,line.sqrMagnitude))).magnitude;
                    int at=i+n*j;
                    if(dist<width+1) pixels[at]=Color.Lerp(pixels[at],tint,Sat(width+.5f-dist));
                }
        }
        void Dot(float a,float b,float radius,Color tint)=>Stroke(a,b,a,b,radius,tint);
        Color baseColor=new Color(.075f,.15f,.23f,.94f);
        Dot(0,0,61,gold);
        Dot(0,0,57,baseColor);
        switch(symbol)
        {
            case Emblem.Heart:
                for(int i=-21;i<=21;i++) Stroke(i,-30+Abs(i),i,17,9,Coral);
                Dot(-15,16,18,Coral); Dot(15,16,18,Coral);
                break;
            case Emblem.Crown:
                for(int i=-1;i<=1;i++) {Stroke(i*22,-12,i*30,20,6,gold);Dot(i*30,24,7,snow);}
                Stroke(-22,-18,22,-18,6,gold); Stroke(-21,-6,21,-6,6,gold); break;
            case Emblem.Jump:
                Stroke(0,-14,0,29,6,mint);Stroke(-21,9,0,30,6,mint);Stroke(21,9,0,30,6,mint);
                Stroke(-25,-29,25,-29,4,snow); break;
            case Emblem.Flag:
                Stroke(-22,-32,-22,30,4,snow);
                for(int i=0;i<4;i++)for(int j=0;j<3;j++)
                    Stroke(-13+12*i,25-12*j,-13+12*i,25-12*j,7,(i+j)%2==0?mint:gold);
                break;
            case Emblem.Camera:
                Stroke(-20,0,20,0,19,snow);Stroke(-18,20,-7,20,6,snow);
                Dot(3,0,16,baseColor);Dot(3,0,10,mint);Dot(7,4,3,snow);break;
            case Emblem.Home:
                Stroke(-32,0,0,29,6,snow);Stroke(32,0,0,29,6,snow);
                Stroke(-20,0,-20,-24,5,mint);Stroke(20,0,20,-24,5,mint);Stroke(-20,-24,20,-24,5,mint);break;
            case Emblem.Water:
                Dot(0,-9,24,mint); for(int i=0;i<33;i++)Dot(0,i,Max(1,21-i*.58f),mint);
                Stroke(-13,-12,-9,-18,3,snow);break;
            case Emblem.Next:
                for(int i=-1;i<=1;i+=2){Stroke(i*15-9,24,i*15+10,0,6,mint);Stroke(i*15-9,-24,i*15+10,0,6,mint);}break;
            case Emblem.Lock:
                Dot(0,12,22,snow);Dot(0,12,14,baseColor);Stroke(-14,-11,14,-11,15,gold);Dot(0,-10,5,baseColor);break;
            case Emblem.Alert:
                Stroke(0,30,0,-7,7,gold);Dot(0,-28,7,snow);break;
            case Emblem.Save:
                Stroke(-17,0,17,0,16,mint);Stroke(0,32,0,0,6,snow);Stroke(-13,10,0,-3,4,baseColor);Stroke(13,10,0,-3,4,baseColor);break;
            case Emblem.Foot:
                for(int i=-1;i<=1;i+=2){Stroke(14*i,12*i,14*i,12*i+15,9,snow);Dot(14*i,12*i-14,6,mint);}break;
            case Emblem.Touch:
                Stroke(0,-19,0,26,7,snow);Stroke(-21,-6,-6,-23,7,snow);Stroke(0,-19,18,-7,11,snow);
                for(int i=-1;i<=1;i+=2)Stroke(i*16,20,i*26,28,4,mint);break;
            default:
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Stroke(23*Sin(a),23*Cos(a),33*Sin(a),33*Cos(a),4,gold);}
                Dot(0,0,16,mint);break;
        }
        var image=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
        image.SetPixels32(pixels); image.Apply(true,true); emblems[symbol]=image;
        return image;
    }

    void IconAt(Emblem symbol,float px,float py,float diameter)
    {
        if(Event.current.type!=EventType.Repaint)return;
        float d=diameter*Unit;
        GUI.DrawTexture(new Rect(px-d/2,py-d/2,d,d),Badge(symbol));
    }

    bool Wordless => !IntroRunning && !debugOpen && !characterEditorOpen && state!=StatePaused && state!=StateDead && !hudEditing && !quitting;
    void PlayIcons()
    {
        if(showKey && !leftBehind)IconAt(Emblem.Touch,ex*ScreenW,ey*ScreenH,48);
        Emblem? cue=null;
        if(InYard && bike==Bike.City)
        {
            Vector2 p=BikeInCity;
            if(leftBehind)
            {
                cue=savedGlow>0?Emblem.Heart:BesideSaveLamp?Emblem.Save:poseClock<4?Emblem.Camera:null;
                Vector3 lamp=viewCamera.WorldToViewportPoint(CarFloor+CitySpot(-6,168,2.1f));
                if(!BesideSaveLamp && lamp.z>0 && lamp.x>.02f && lamp.x<.98f && lamp.y>.05f && lamp.y<.95f)
                    IconAt(Emblem.Save,lamp.x*ScreenW,(1-lamp.y)*ScreenH,32);
            }
            else if(raceCeremony>=0)cue=raceCeremony<cfg.awardTime?Emblem.Crown:Emblem.Water;
            else if(departure>=0)cue=Emblem.Foot;
            else if(onDeck && jumpHint>0)cue=Emblem.Jump;
            else if(girlClock>=0)cue=Emblem.Next;
            else if(onDeck && !girlMet && OnGirlMark(new Vector2(p.x-ShaftSpot.x,p.y-DeckMid)))cue=Emblem.Touch;
            else if(showClock>=0)cue=Emblem.Next;
            else if(raceState==Heat.Grid && p.x<BowlX+50)cue=Emblem.Flag;
            else if(p.x<BowlX+61 && raceState==Heat.Locked)cue=bikeJumps?Emblem.Jump:Emblem.Lock;
            else if(raceState==Heat.Lost)cue=Emblem.Flag;
            else if(raceState==Heat.Won)cue=Emblem.Crown;
            else if(p.y>157 && Abs(p.x)<9)cue=champion?Emblem.Crown:Emblem.Lock;
            else if(feedbackTimer>0 && !Staged && raceState!=Heat.Racing)cue=champion?Emblem.Crown:!bikeWashed?Emblem.Water:!bikeJumps?Emblem.Heart:Emblem.Flag;
        }
        else if(feedbackTimer>0 && showFeedbackText)
        {
            string key=feedbackText??"";
            cue=key.Contains("!")?Emblem.Alert:key.Contains("?")?Emblem.Touch:Emblem.Spark;
        }
        if(cue.HasValue)IconAt(cue.Value,ScreenW*.5f,ScreenH*.82f,52+2*Sin(clock*3));
    }
}

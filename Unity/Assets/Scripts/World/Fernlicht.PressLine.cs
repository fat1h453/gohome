using UnityEngine;

public sealed partial class Fernlicht
{
    // Die komplette Linie inklusive Zulauf passt in die Ostnische (z 88 bis 104).
    float MillX => cfg.pressX;
    float MillZ => cfg.pressZ;
    float MillScale => cfg.pressScale;
    Vector3 MillSpot(float x0,float h,float z0) =>
        CitySpot(MillX-x0*MillScale,MillZ-z0*MillScale,h*MillScale);
    float millClock=0;
    int deliveredBales;
    partial class Tuning
    {
        public float pressPeriod=16;
        public float pressX=51.5f, pressZ=HubC-1, pressScale=.46f;
    }

    void TickMill(float dt)
    {
        float old=millClock;
        millClock+=dt*16/Max(8,cfg.pressPeriod);
        if(millClock>=32) millClock-=32;
        float a=Mathf.Repeat(old,16), b=Mathf.Repeat(millClock,16);
        if(a<14 && b>=14)
        {
            deliveredBales++;
            if(deliveredBales<=3) parkedFor=0;
        }
        if(bike!=Bike.City) return;
        for(int i=0;i<2;i++)
        {
            float hit=4.8f+4.4f*i;
            if(a<hit && b>=hit) ErrandSound("magnetClang",.98f,new Vector3(MillX,MillScale,MillZ-(-3+8*i)*MillScale),.74f);
        }
    }

    static float MillStep(float t,float from,float to)=>Smooth01(Mathf.Clamp01((t-from)/(to-from)));
    void DrawMill(Vector3 floor)
    {
        Quaternion lineTurn=Quaternion.Euler(0,180,0);
        float s=CityScale*MillScale, t=Mathf.Repeat(millClock,16);
        Vector3 Pos(float x0,float h,float z0)=>floor+MillSpot(x0,h,z0);
        Vector3 pickup=Pos(0,1.25f,11);
        if(bike==Bike.City && barrierBroken)
        {
            ExtraPiece("crusherLine",Pos(0,0,0),lineTurn,Vector3.one*s);
            float advance=11*MillStep(t,0,3.8f)+8*MillStep(t,6,8.2f)+6*MillStep(t,10.6f,13.2f);
            for(int j=0;j<20;j++)
                ExtraPiece("beltCleat",Pos(0,1.04f,-12.5f+Mathf.Repeat(j*1.25f+advance,25)),lineTurn,Vector3.one*s);
            float press1=MillStep(t,3.8f,4.8f),press2=MillStep(t,8.2f,9.2f);
            for(int j=0;j<2;j++)
            {
                float station=-3+j*8;
                float down=j==0?press1*(1-MillStep(t,5,6)):press2*(1-MillStep(t,9.45f,10.55f));
                float h=Lerp(4.85f,j==0?2.54f:2.17f,down);
                Vector3 rig=Pos(-5.4f,0,station);
                DrawLiveCar("bigRig",rig,j==0?0:180,1,680+j,Pos(0,1,station),0,down*3,1.22f*s);
                ExtraPiece("pressYardArm",Pos(0,0,station),lineTurn,Vector3.one*s);
                ExtraPiece("ramHead",Pos(0,h,station),lineTurn,Vector3.one*s);
                for(int sign=-1;sign<=1;sign+=2)
                    ExtraPiece("ramChrome",Pos(0,h+.43f,station+sign*1.43f),lineTurn,new Vector3(1,5.55f-h-.43f,1)*s);
                if(down>.94f && !mild)
                    DrawGlow(Pos(1.47f,h,station),2,flashes?.74f:.22f,new Color(1,.54f,.11f));
            }
            float beltZ=-14+advance;
            Vector3 crate=Pos(0,1.084f,beltZ);
            ExtraPiece("scrapCrate",crate,lineTurn,Vector3.one*s);
            if(press2<1)
            {
                string wreck=millClock<16?"wreckCar":"wreckVan";
                Bounds bounds=meshes[wreck].bounds;
                Vector3 scale=new Vector3(2.15f/bounds.size.x,(2.03f-.74f*press1-.39f*press2)/bounds.size.y,
                    (4.42f-1.42f*press2)/bounds.size.z);
                Vector3 anchor=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                ExtraPiece(wreck,crate+lineTurn*(Vector3.up*.166f-Vector3.Scale(anchor,scale))*s,lineTurn,scale*s);
            }
            else ExtraPiece("bale",crate+Vector3.up*.166f*s,lineTurn,Vector3.one*s);
        }
        Vector3 drop=floor+new Vector3(YardWest+3.5f,.06f,YardNorth-4);
        for(int i=0;i<2;i++)
        {
            float phase=Mathf.Repeat(millClock+16*i,32);
            bool outbound=phase<14;
            float lift=MillStep(phase,0,1.8f), travel=MillStep(phase,1.8f,12.2f), lower=MillStep(phase,12.2f,14);
            float back=MillStep(phase,16,30.2f);
            Vector3 cargo=Vector3.Lerp(pickup,drop,travel-back);
            cargo.y+=CityScale*(32*lift*(1-lower)+39*MillStep(phase,14.25f,16)*(1-MillStep(phase,30.2f,32)));
            cargo.x+=CityScale*(-22*Sin(travel*Mathf.PI)+8*Sin(back*Mathf.PI));
            if(phase>14 && phase<16) cargo.y+=s*.6f*Sin((phase-14)*Mathf.PI/2);
            if((viewCamera.transform.position-cargo).sqrMagnitude>Sq(210)) continue;
            float yaw0=180+180*MillStep(phase,14.4f,16)+180*MillStep(phase,30,32);
            Vector3 at=cargo+Vector3.up*(3.28f*s);
            var body=DrawLiveCar("helicopter",at,yaw0,.9f,690+i,outbound?drop:pickup,0,0,1.32f*s);
            Piece("heliRotor",body*Matrix4x4.TRS(HeliHub,Quaternion.Euler(0,clock*cfg.airRotor,0),Vector3.one));
            Vector3 claw=cargo+Vector3.up*(.95f*s);
            Bar("ashRail",at,claw+Vector3.up*.38f*s,.063f*s);
            ExtraPiece("courierClaw",claw,Quaternion.Euler(0,yaw0,0),Vector3.one*s);
            if(outbound) ExtraPiece("bale",cargo,lineTurn,Vector3.one*s);
            if(phase>=14 && phase<15)
                ExtraPiece("bale",drop+Vector3.right*(3.2f*s*MillStep(phase,14,15)),lineTurn,Vector3.one*s);
        }
        if((viewCamera.transform.position-drop).sqrMagnitude<10000)
            for(int i=t>=14 && t<15?1:0;i<Mathf.Min(deliveredBales,3);i++)
                ExtraPiece("bale",drop+Vector3.right*(3.2f+i*2.7f)*s,lineTurn,Vector3.one*s);
    }
}

using UnityEngine;

public sealed partial class Fernlicht
{
    static readonly Vector3[] thirstRow={new Vector3(14,0,33),new Vector3(18,0,32.7f)};
    static readonly Vector3[] feastRow={new Vector3(25.8f,0,38.2f),new Vector3(25.8f,0,41.8f)};
    static readonly string[] feastLines={"fuel.plead","fuel.more","fuel.last","fuel.laugh"};
    int feastBeat=-1;
    float feastTime;

    void TickFeast(float dt)
    {
        if(!barrierBroken || BikeBusy || onDeck || (BikeInCity-CityStations[CityFuel]).sqrMagnitude>225)
        {
            feastBeat=-1;
            feastTime=0;
            return;
        }
        feastTime+=dt;
        int beat=Whole(feastTime/3.5f)%5;
        if(beat==feastBeat) return;
        feastBeat=beat;
        if(beat==4)
        {
            Remark("police.pool",3.1f);
            ErrandSound("carScoff",cfg.errandSounds,new Vector3(15,0,47),.78f);
            return;
        }
        bool rich=(beat&1)!=0;
        Remark(feastLines[beat],3);
        ErrandSound(rich?(beat==1?"carSip":"carGiggle"):"carChat",cfg.errandSounds,
            rich?feastRow[beat/2]:thirstRow[beat/2],rich?1.15f:.59f);
    }

    void FeastContacts(ref float a,ref float c,float h,float r)
    {
        if(c<28 || c>51 || a<8) return;
        VehicleContact(ref a,ref c,h,r,new Vector3(15,0,47),202,"policeCar");
        for(int i=0;i<2;i++)
        {
            VehicleContact(ref a,ref c,h,r,thirstRow[i],i==0?25:0,i==0?"junkCar":"junkVan");
            VehicleContact(ref a,ref c,h,r,feastRow[i],-90,RichCars[i]);
            PushOut(ref a,ref c,22.94f,feastRow[i].z,.46f+r,.4f+r);
        }
    }

    void DrawFeast(Vector3 floor)
    {
        float s=CityScale, scale=cfg.vehicleScale;
        Vector3 Pos(Vector3 p)=>floor+CitySpot(p.x,p.z,p.y);
        Vector3 pool=floor+CitySpot(18,40,.34f);
        if((pool-viewCamera.transform.position).sqrMagnitude>Sq(cfg.guestReach*cfg.cityDrawFactor*s)) return;
        Vector3 patrol=Pos(new Vector3(15,0,47));
        DrawLiveCar("policeCar",patrol,202,1,746,Pos(thirstRow[0])+Vector3.up);
        DrawGlow(patrol+Vector3.up*1.76f*scale,1.8f,.42f*cfg.blueLight,new Color(.2f,.4f,1));
        for(int i=0;i<2;i++)
        {
            float beat=Mathf.Repeat(clock+i*4.9f,10);
            float reach=Smooth01(Sat(beat/2))*(1-Smooth01(Sat((beat-3)/1.4f)));
            float slump=Smooth01(Sat((beat-4)/2))*(1-Smooth01(Sat((beat-8)/2)));
            Vector3 at=Pos(thirstRow[i]);
            Matrix4x4 poor=DrawLiveCar(i==0?"junkCar":"junkVan",at,i==0?25:0,-1,740+i,
                Vector3.Lerp(pool,at+Vector3.down*2,slump),0,6*reach-8*slump,scale,
                (mild?0:1.8f*Sin(15*clock)*reach)+slump*6);
            float bonnet=i==0?.93f:1.21f;
            Vector3 hand=poor.MultiplyPoint3x4(new Vector3(.38f,bonnet,i==0?1.14f:1.44f));
            Vector3 empty=hand+scale*(Vector3.up*(.08f+.56f*reach)+poor.rotation*Vector3.forward*(.45f*reach));
            Bar("ashRail",hand,empty,.036f*scale);
            ExtraPiece("erFuelCup",empty,poor.rotation*Quaternion.Euler(12-35*reach,0,slump*47),Vector3.one*(1.46f*scale));
            ExtraPiece("fuelPlea",poor.MultiplyPoint3x4(new Vector3(-.44f,bonnet+.74f,1.08f)),poor.rotation,Vector3.one*(.84f*scale));
            ExtraPiece("reserve",at+Vector3.up*((i==0?2.45f:2.83f)+.05f*Sin(clock*3))*scale,Quaternion.Euler(0,-46,0),Vector3.one*scale);
            if(slump>.1f)
            {
                float drop=Mathf.Repeat(clock*.82f+i,1);
                Vector3 tear=poor.MultiplyPoint3x4(new Vector3(-.56f,.76f-drop*.57f,i==0?1.89f:2.17f));
                ExtraPiece("foam",tear,Quaternion.identity,Vector3.one*(.16f*slump*scale));
            }
            Vector3 seat=Pos(feastRow[i]);
            float sip=.5f+.5f*Sin(clock*2.7f+i*3);
            Matrix4x4 rich=DrawLiveCar(RichCars[i],seat,-90,1,744+i,pool+Vector3.up*3,
                mild?0:.1f*Abs(Sin(6*clock)),4+4*sip,scale);
            Vector3 mouth=rich.MultiplyPoint3x4(new Vector3(0,.36f,2.23f));
            Quaternion cupTurn=rich.rotation*Quaternion.Euler(-22-51*sip,0,0);
            Vector3 brim=mouth+rich.rotation*new Vector3(0,.17f*(1-sip),.29f+.19f*(1-sip))*scale;
            ExtraPiece("fuelFlute",brim-cupTurn*Vector3.up*.56f*scale,cupTurn,Vector3.one*scale);
            for(int j=0;j<4;j++)
            {
                Vector3 p=seat+new Vector3(-1.6f,.015f,-1.34f+.36f*j)*scale;
                ExtraPiece("erFuelCup",p,Quaternion.Euler(0,j*54,0),Vector3.one*scale);
            }
            for(int j=0;j<9;j++)
            {
                float u=Mathf.Repeat(clock*1.35f+j/9f,1);
                Vector3 spill=Vector3.Lerp(brim,pool+new Vector3(3.2f,0,i==0?-1:1)*s,u);
                spill+=Vector3.up*(u*(1-u)*4*(.6f+.7f*sip))*s;
                ExtraPiece("fuelSplash",spill,Quaternion.identity,Vector3.one*(s*(1-u*.48f)));
            }
        }
        // Drei Bögen zwischen den badenden Wagen.
        for(int i=0;i<3;i++)
        {
            float a=clock*.18f+i*2.1f;
            for(int j=0;j<12;j++)
            {
                float u=Mathf.Repeat(clock*.93f+j/12f,1),theta=a+2.1f*u;
                Vector3 p=pool+new Vector3(3.35f*Sin(theta),.4f+9*u*(1-u),3.35f*Cos(theta))*s;
                ExtraPiece("fuelSplash",p,Quaternion.Euler(0,0,70*u),Vector3.one*s);
            }
        }
    }
}

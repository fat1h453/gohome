using UnityEngine;

public sealed partial class Fernlicht
{
    float pursuitStarted=-1;
    static bool FadedCar(int seed)=>seed==869 || seed==710 || seed==740 || seed==741 || seed==731 || seed>=7500 && seed<7900;
    static readonly string[] dustStrips={"dust0","dust1","dust2","dust3"};
    static readonly string[] dryPlants={"wilt0","wilt1","wilt2"};

    void DrawShoulder(Vector3 floor,int i,float middle,float z0,float length,float eye)
    {
        for(int side=-1;side<=1;side+=2)
        {
            int seed=i*17+side*7;
            Vector3 start=floor+new Vector3(middle,0,z0);
            ExtraPiece(dustStrips[(seed+8)&3],start,Quaternion.identity,new Vector3(side,1,length/12));
            if(length<10 || Abs(z0-eye)>SightRange(Sight.Deco)) continue;
            Vector3 At(float x0,float dz)=>start+new Vector3(x0*side,.026f,dz);
            ExtraPiece(dryPlants[(seed+12)%3],At(16.8f+5*Scatter(seed),3+6*Scatter(seed+1)),
                Quaternion.Euler(0,seed*33,0),Vector3.one*(.53f+.73f*Scatter(seed+3)));
            if((i+side+2)%3==0)
            {
                ExtraPiece("binHeap",At(8.9f,8),Quaternion.Euler(0,seed*17,0),Vector3.one);
                if(Abs(z0-eye)<55)
                    for(int j=0;j<2;j++)
                    {
                        float a=clock*(1.9f+.25f*j)+seed+j*2;
                        ExtraPiece("dustRat",At(9+1.15f*Sin(a),8+2.2f*Cos(a)),Quaternion.Euler(0,Atan2(side*Cos(a),-2*Sin(a))*Mathf.Rad2Deg,0),Vector3.one*1.35f);
                    }
            }
            if(i%5==(side<0?1:3))
            {
                int who=7500+2*i+(side>0?1:0);
                Vector3 p=At(10.3f,3.8f);
                Matrix4x4 body=DrawLiveCar("junkCar",p,-90*side,-1,who,p+new Vector3(-side*4,-1,0));
                ExtraPiece("coinCup",body.MultiplyPoint3x4(new Vector3(.38f,.94f,1.3f)),body.rotation,Vector3.one*cfg.cupSize);
                ExtraPiece("fuelPlea",body.MultiplyPoint3x4(new Vector3(-.26f,1.78f,1.1f)),body.rotation,Vector3.one);
            }
        }
    }

    void DrawPursuit(Vector3 floor)
    {
        float origin=LandZ+.42f*cfg.highwayLong;
        if(Abs(cz-floor.z-origin)>SightRange(Sight.Deco)+38 || origin+38>CityZ) return;
        float t=pursuitStarted<0?0:Max(0,clock-pursuitStarted);
        float progress=Sat(t/4), stopped=Smooth01(Sat((t-2.2f)/1.8f));
        float distance=32*(1-Sq(1-progress));
        Vector3 p=floor+new Vector3(cfg.bikeSpotX+13.8f,.026f,origin+distance);
        float caught=Smooth01(Sat((t-4)/1.3f));
        Vector3 front=p+new Vector3(6*(1-stopped),0,4.9f+10*(1-stopped));
        Vector3 rear=p-Vector3.forward*(5+10*(1-progress));
        DrawLiveCar("junkVan",p,0,-1,731,p+Vector3.down+Vector3.forward,0,-caught*4);
        DrawLiveCar("policeCar",rear,0,1,732,p+Vector3.up*3,0,3);
        DrawLiveCar("policeVan",front,180+90*stopped,1,733,p+Vector3.up*3,0,3);
        for(int i=0;i<2;i++)
            DrawGlow((i==0?front:rear)+Vector3.up*2.15f,3,flashes&&!mild?.6f+.35f*Sin(clock*9):.52f,new Color(.22f,.5f,1));
        if(caught>.01f)
        {
            ExtraPiece("barricade",p+Vector3.forward*2.73f,Quaternion.identity,new Vector3(1,caught,1));
            ExtraPiece("policeTape",p+new Vector3(-1.32f,.92f,-2.62f),Quaternion.identity,new Vector3(2.64f*caught,1,1));
        }
    }
}

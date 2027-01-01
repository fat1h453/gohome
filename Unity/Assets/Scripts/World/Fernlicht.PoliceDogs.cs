using UnityEngine;

public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float dogPatrols=2;
        public float dogVoice=.6f;
        public float dogRange=9;
    }
    sealed class PatrolDog
    {
        public Vector3 at;
        public float path,turn,pace,scent,alert,cool,sniff;
    }
    readonly PatrolDog[] dogs={new PatrolDog(),new PatrolDog{path=8,cool=2}};
    int DogCount=>Mathf.Clamp(Whole(cfg.dogPatrols),0,2);

    void DogSound(bool bark,Vector3 position,int index)
    {
        if(cfg.dogVoice<=0) return;
        string key=bark?"k9Woof":"k9Sniff";
        if(!clips.ContainsKey(key))
        {
            var rng=new System.Random(814);
            float filter=0,phase=0;
            clips[key]=MakeClip(key,bark?.43f:.45f,t=>
            {
                float noise=(float)rng.NextDouble()*2-1;
                filter+=.31f*(noise-filter);
                if(!bark) return .24f*filter*Sq(Sin(Mathf.PI*Mathf.Repeat(t/.15f,1)));
                float env=Sat(t*55)*Mathf.Exp(-6.3f*t)*Sat((.43f-t)*18);
                phase+=.00028495f*(117+130*Mathf.Exp(-10*t)+38*Sin(t*21)+14*noise);
                float voice=Sin(phase)+.63f*Sin(2*phase)+.47f*Sin(3*phase)+.34f*Sin(5*phase)+.28f*Sin(8*phase);
                return env*Mathf.Clamp(.65f*voice+.59f*filter,-1,1);
            });
        }
        Vector3 p=CarFloor+CitySpot(position.x,position.z,1);
        SoundAt(key,cfg.dogVoice,p.x,p.y,p.z,index==0?.9f:1.13f);
    }

    void TickDogs(float dt)
    {
        if(!PoliceThere) return;
        for(int i=0;i<DogCount;i++)
        {
            PatrolDog d=dogs[i];
            float side=i==0?-1:1;
            d.cool-=dt;
            float old=d.alert;
            d.alert=Max(0,d.alert-dt);
            if(old>.5f && d.alert<=.5f) DogSound(true,d.at,i);
            float gap=(BikeInCity-new Vector2(d.at.x,d.at.z)).magnitude;
            if(d.at.z>0 && d.cool<=0 && gap*CityScale<cfg.dogRange && !BikeBusy && !onDeck)
            {
                d.alert=.91f;
                d.cool=6+2*i;
                DogSound(true,d.at,i);
            }
            float seek=Mathf.Repeat(playAge+i*3.2f,7.4f);
            float nose=Smooth01(Sat(seek*2))*Smooth01(Sat((2.5f-seek)*2));
            if(d.alert<=0 && nose>.7f && d.scent<=.7f && gap<18) DogSound(false,d.at,i);
            d.scent=d.alert>0?0:nose;
            d.sniff=Lerp(d.sniff,d.scent,Ease(9,dt));
            d.pace=Mathf.MoveTowards(d.pace,d.alert>0?0:2.55f*(1-.91f*d.scent),4.6f*dt);
            d.path+=d.pace*dt;
            var lane=Oval(d.path,1.22f,34,39);
            d.at=new Vector3(side*10.47f+lane.at.x,0,lane.at.y);
            d.turn=lane.turn;
        }
    }

    void DrawDogs(Vector3 floor)
    {
        if(!PoliceThere) return;
        for(int i=0;i<DogCount;i++)
        {
            PatrolDog d=dogs[i];
            Vector3 p=floor+CitySpot(d.at.x,d.at.z);
            float t=clock+i*3.12f;
            float bark=Sat(1-Abs(d.alert-.82f)*7)+Sat(1-Abs(d.alert-.4f)*7);
            float sniff=d.sniff*(.87f+.13f*Sin(t*41));
            float size=Min(cfg.vehicleScale,CityScale)*.86f;
            Vector3 target=d.alert>0?floor+bikeAt+Vector3.up:p+Quaternion.Euler(0,d.turn,0)*new Vector3(Sin(t*4),0,3);
            Matrix4x4 car=DrawLiveCar("policeCar",p,d.turn,.65f,764+i,target,.06f*size*bark,4*bark-9*sniff,size);
            Piece("k9Coat",car);
            Matrix4x4 PartAt(Vector3 pt,Quaternion rot)=>car*Matrix4x4.TRS(pt,rot,Vector3.one);
            for(int side=-1;side<=1;side+=2)
            {
                var ear=PartAt(new Vector3(side*.54f,1.36f,.25f),Quaternion.Euler(-14*sniff+9*bark,0,side*(3*Sin(6*t)-8)));
                Piece("k9Ear",ear*Matrix4x4.Scale(new Vector3(side,1,1)));
            }
            Piece("k9Nose",PartAt(new Vector3(0,.64f-.048f*sniff,2.14f),Quaternion.Euler(sniff*13,8*sniff*Sin(6*t),0)));
            Piece("k9Jaw",PartAt(new Vector3(0,.487f-.045f*sniff,2.14f),Quaternion.Euler(7+32*bark,0,0)));
            Piece("k9Tail",PartAt(new Vector3(0,.69f,-2.03f),Quaternion.Euler(12*sniff,Sin(9*t)*(mild?6:23),0)));
            if(d.alert>0) DrawGlow(p+Vector3.up*1.69f*size,2.3f,flashes&&!mild?bark:.36f,new Color(.22f,.45f,1));
        }
    }
}

using UnityEngine;

public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float stuntHeight=2.1f,stuntTrick=.45f;
        public float stuntCount=3,stuntSpeed=9,loopTime=2.4f,stuntSmoke=1;
    }
    sealed class StuntRider
    {
        public Vector3 at;
        public float trick,height;
        public bool jumping;
        public float yaw,front,rear,pitch,lean,smoke;
    }
    readonly StuntRider[] starsOnWheels={new StuntRider(),new StuntRider()};
    int StuntCount=>Mathf.Clamp(Whole(cfg.stuntCount),0,3);
    float StuntSize=>Min(CityScale,cfg.vehicleScale);
    int stuntStraight;
    float stuntPath,loopAngle,loopSpin;

    void TickStunts(float dt)
    {
        if(StuntCount==0) return;
        float size=StuntSize,scale=CityScale;
        float arc=dt*2*Mathf.PI/Max(1.6f,cfg.loopTime);
        loopAngle=Mathf.Repeat(loopAngle+arc,2*Mathf.PI);
        loopSpin=Mathf.Repeat(loopSpin+arc*5.2f*scale/(.345f*size)*Mathf.Rad2Deg,360);
        if(StuntCount<2) return;
        const float half=22+2.6f*Mathf.PI;
        float s=Mathf.Repeat(stuntPath,half);
        float fast=Smooth01(Sat(s/6))*Smooth01(Sat((22-s)/6));
        float speed=Lerp(3.2f,Max(4,cfg.stuntSpeed),fast);
        float ds=dt*speed/scale;
        stuntPath=Mathf.Repeat(stuntPath+ds,2*half);
        if(s+ds>=half) stuntStraight++;
        s=Mathf.Repeat(stuntPath,half);
        float wheelie=Smooth01(Sat((s-1)/5))*Smooth01(Sat((18-s)/5));
        float slip=Smooth01(Sat(s/1.6f))*Smooth01(Sat((13-s)/7));
        float degrees=ds*scale/(.345f*size)*Mathf.Rad2Deg;
        for(int i=0;i<StuntCount-1;i++)
        {
            StuntRider rider=starsOnWheels[i];
            var lane=Oval(stuntPath+i*half,2.6f,118,140);
            rider.at=new Vector3(14.8f+lane.at.x,0,lane.at.y);
            rider.yaw=lane.turn;
            rider.pitch=-wheelie*(36+5*i+2*Sin(playAge*6));
            rider.lean=21*Smooth01(Sat(s-22))*Smooth01(Sat(half-s));
            // Alternate wheelies and jumps. Commit to one trick at takeoff.
            bool flight=((stuntStraight+i)&1)==0 && s>=6 && s<16;
            if(flight && !rider.jumping)
            {
                rider.height=cfg.stuntHeight;
                rider.trick=rider.height>.5f && Scatter(1721+stuntStraight*17+i)<cfg.stuntTrick?
                    (((stuntStraight/2+i)&1)==0?360:-360):0;
            }
            rider.jumping=flight;
            bool jumpRun=((stuntStraight+i)&1)==0 && (flight?rider.height:cfg.stuntHeight)>.01f;
            if(jumpRun)
            {
                float u=Sat((s-6)*.1f);
                float rise=4*u*(1-u);
                rider.at.y=rise*rider.height/scale;
                rider.yaw+=rider.trick*Smooth01(u);
                rider.pitch=-15*rise*(1-2*u);
                rider.lean+=rise*Sin(2*Mathf.PI*u)*(rider.trick==0?8:22);
            }
            float burnout=jumpRun?0:slip;
            rider.front=Mathf.Repeat(rider.front+degrees*(jumpRun?1:1-.38f*wheelie),360);
            rider.rear=Mathf.Repeat(rider.rear+degrees*(1+2.7f*burnout),360);
            rider.smoke-=dt;
            if(burnout>.15f && cfg.stuntSmoke>0 && rider.smoke<=0 && !onDeck && (BikeInCity-lane.at-Vector2.right*14.8f).sqrMagnitude<2600)
            {
                Vector3 p=CarFloor+CitySpot(rider.at.x,rider.at.z)+Quaternion.Euler(0,rider.yaw,0)*new Vector3(0,.1f,-.89f)*size;
                Burst(p.x,p.y,p.z,"coal",mild?1:3,.14f*size*slip);
                rider.smoke=.065f/Max(.1f,cfg.stuntSmoke);
            }
        }
    }

    void DrawStunts(Vector3 floor)
    {
        if(StuntCount==0) return;
        float size=StuntSize;
        Vector3 origin=floor+CitySpot(23,130);
        ExtraPiece("velvetLoop",origin,Quaternion.identity,Vector3.one*CityScale);
        Quaternion rot=Quaternion.Euler(-loopAngle*Mathf.Rad2Deg,0,0);
        // Both tyre centres follow the inner circle, with half the wheelbase on either side.
        float radius=5.16f*CityScale-.345f*size;
        float offset=Mathf.Sqrt(radius*radius-.64f*size*size)+.345f*size;
        Racer(2,origin+Vector3.up*(5.25f*CityScale)+rot*Vector3.down*offset,rot,loopSpin,loopSpin);
        for(int i=0;i<StuntCount-1;i++)
        {
            StuntRider a=starsOnWheels[i];
            Quaternion heading=Quaternion.Euler(0,a.yaw,0);
            Quaternion spin=heading*Quaternion.Euler(a.pitch,0,a.lean);
            Vector3 axle=new Vector3(0,.345f,a.jumping?0:-.8f)*size;
            Vector3 p=floor+CitySpot(a.at.x,a.at.z,a.at.y)+heading*axle-spin*axle;
            Racer(i,p,spin,a.front,a.rear);
        }
    }

    void Racer(int id,Vector3 p,Quaternion rotation,float front,float rear)
    {
        VehicleBox("bikeBody",780+id,p,rotation,StuntSize);
        Matrix4x4 body=Matrix4x4.TRS(p,rotation,Vector3.one*StuntSize);
        Piece("bikeBody",body);
        Piece("bikeSteer",body);
        Piece(id==0?"racerSilk0":id==1?"racerSilk1":"racerSilk2",body);
        Piece("bikeWheel",body*Matrix4x4.TRS(new Vector3(0,.345f,.8f),Quaternion.Euler(front,0,0),Vector3.one));
        Piece("bikeWheel",body*Matrix4x4.TRS(new Vector3(0,.345f,-.8f),Quaternion.Euler(rear,0,0),Vector3.one));
        var eye=body*Matrix4x4.Translate(BikeEyeAt);
        Piece("bikeEyeball",eye);
        Piece("bikeIris",eye);
        Piece("bikeLid",eye*Matrix4x4.Rotate(Quaternion.Euler(-16,0,0)));
    }
}

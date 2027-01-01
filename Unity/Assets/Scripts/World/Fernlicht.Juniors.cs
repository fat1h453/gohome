using UnityEngine;

public sealed partial class Fernlicht
{
    static readonly Vector2 PitchCentre=new Vector2(21.3f,22);
    readonly Vector2[] juniors={ new Vector2(-1,-2),new Vector2(1,2),new Vector2(1,-5),new Vector2(-1,5) };
    readonly float[] juniorYaw={0,180,0,180};
    Vector2 matchBall,matchVelocity;
    Quaternion matchRoll=Quaternion.identity;
    float kickCooldown,goalPause,playAge;
    int matchGoals;
    const float KidScale=1.65f;

    // Eigene Bewegung im festen Spieltakt. Torhüter folgen dem Ball seitlich.
    void TickJuniors(float dt)
    {
        if(!barrierBroken) return;
        playAge+=dt;
        kickCooldown-=dt;
        if(goalPause>0)
        {
            goalPause-=dt;
            if(goalPause<=0) matchBall=matchVelocity=Vector2.zero;
            return;
        }
        Vector2 bikeLocal=BikeInCity-PitchCentre;
        for(int i=0;i<4;i++)
        {
            int side=i%2==0?1:-1;
            Vector2 gap=matchBall-juniors[i];
            Vector2 target=i<2?matchBall:new Vector2(Mathf.Clamp(matchBall.x,-1.12f,1.12f),-5.58f*side);
            if(i>=2 && gap.magnitude<1.6f) target=matchBall;
            float face=Atan2(gap.x,gap.y)*Mathf.Rad2Deg;
            juniorYaw[i]=Mathf.MoveTowardsAngle(juniorYaw[i],face,210*dt);
            float speed=i<2?3.5f+.55f*Sin(playAge*1.35f+i*3):2.4f;
            Vector2 p=Vector2.MoveTowards(juniors[i],target,speed*dt);
            for(int j=0;j<4;j++)
                if(j!=i && (p-juniors[j]).sqrMagnitude<1.49f)
                    p=juniors[j]+(p-juniors[j]).normalized*1.23f;
            if (!onDeck && !bikeAir && (p-bikeLocal).sqrMagnitude<2.25f)
                p=bikeLocal+(p-bikeLocal).normalized*1.51f;
            juniors[i]=new Vector2(Mathf.Clamp(p.x,-4.63f,4.63f),Mathf.Clamp(p.y,-5.65f,5.65f));
            if(kickCooldown<=0 && gap.magnitude<1.12f)
            {
                Vector2 goal=new Vector2(1.38f*Sin(playAge*3+i),side*6.8f);
                matchVelocity=(goal-matchBall).normalized*(i<2?9.8f:7.8f);
                kickCooldown=.31f;
            }
        }
        if(!onDeck && !bikeAir && (matchBall-bikeLocal).magnitude<1)
            matchVelocity=(matchBall-bikeLocal).normalized*Min(12,Abs(bikeSpeed)+3);
        matchBall+=matchVelocity*dt;
        // Rundungsfehler der aufeinanderfolgenden Drehungen dürfen sich nicht aufsummieren.
        if (matchVelocity.sqrMagnitude > 0)
            matchRoll = (Quaternion.AngleAxis(matchVelocity.magnitude * dt * Mathf.Rad2Deg / .34f,
                new Vector3(matchVelocity.y, 0, -matchVelocity.x)) * matchRoll).normalized;
        matchVelocity=Vector2.MoveTowards(matchVelocity,Vector2.zero,1.3f*dt);
        if(Abs(matchBall.x)>4.85f)
        {
            matchBall.x=Mathf.Sign(matchBall.x)*4.85f;
            matchVelocity.x*=-.78f;
        }
        if(Abs(matchBall.y)>6.6f)
        {
            if(Abs(matchBall.x)<1.32f)
            {
                matchGoals++;
                goalPause=1.2f;
                matchVelocity=Vector2.zero;
            }
            else
            {
                matchBall.y=Mathf.Sign(matchBall.y)*6.6f;
                matchVelocity.y*=-.82f;
            }
        }
    }

    Vector2 JuniorWalk(int i,float phase=0)
    {
        float a=playAge*.68f+i*Mathf.PI+phase;
        return new Vector2(28.65f+1.25f*Sin(a),22+5*Cos(a));
    }

    void JuniorContacts(ref float a,ref float c,float h,float r)
    {
        if(h>1.8f || a<14 || c<12 || c>32) return;
        for(int s=-1;s<=1;s+=2)
        {
            PushOut(ref a,ref c,PitchCentre.x,PitchCentre.y+s*7.1f,1.69f+r,.59f+r);
            Vector2 p=JuniorWalk(s<0?0:1),toy=JuniorWalk(s<0?0:1,-.54f);
            PushOut(ref a,ref c,p.x,p.y,.68f+r,.68f+r);
            PushOut(ref a,ref c,toy.x,toy.y,.6f+r,.6f+r);
        }
        foreach(Vector2 local in juniors)
            PushOut(ref a,ref c,PitchCentre.x+local.x,PitchCentre.y+local.y,.66f+r,.66f+r);
    }

    void DrawJuniors(Vector3 floor)
    {
        float s=CityScale;
        Vector3 Pos(Vector2 p,float h)=>floor+CitySpot(p.x,p.y,h);
        Vector3 center=Pos(PitchCentre,0);
        if((center-viewCamera.transform.position).sqrMagnitude>Sq(SightRange(Sight.Npc)+20*s)) return;
        ExtraPiece("juniorPitch",center,Quaternion.identity,Vector3.one*s);
        for(int side=-1;side<=1;side+=2)
            ExtraPiece("juniorGoal",center+Vector3.forward*(side*6.6f*s),Quaternion.Euler(0,side>0?0:180,0),Vector3.one*s);
        Vector3 ball=Pos(PitchCentre+matchBall,.4f);
        ExtraPiece("streetBall",ball,matchRoll,Vector3.one*s);
        for(int i=0;i<4;i++)
        {
            float cheer=goalPause>0 && (i%2==0)==(matchBall.y>0) && !mild?.28f*Abs(Sin(goalPause*9)):0;
            Matrix4x4 car=DrawLiveCar("rideToy",Pos(PitchCentre+juniors[i],.06f),juniorYaw[i],.65f,650+i,ball,cheer*s,0,KidScale*s);
            Piece(i%2==0?"redTeam":"blueTeam",car);
        }
        for(int i=0;i<2;i++)
        {
            Vector3 p=Pos(JuniorWalk(i),.01f);
            Vector3 forward=Pos(JuniorWalk(i,.02f),.01f)-p;
            float turn=Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
            Matrix4x4 car=DrawLiveCar("rideToy",p,turn,.8f,660+i,p+forward.normalized*4,0,0,KidScale*s);
            Piece(i==0?"blueTeam":"redTeam",car);
            Vector3 tow=Pos(JuniorWalk(i,-.54f),.01f);
            if((p-tow).magnitude<1.7f*s) tow=p-(p-tow).normalized*1.7f*s;
            Quaternion q=Quaternion.LookRotation(p-tow);
            float scale=.82f*s;
            ExtraPiece("salvageToy",tow,q,Vector3.one*scale);
            Bar("ashRail",car.MultiplyPoint3x4(new Vector3(0,.27f,-.48f)),tow+q*new Vector3(0,.38f,.76f)*scale,.018f*s);
            for(int j=0;j<2;j++)
            {
                Vector4 pivot=AxleMap["junkCar"][j];
                Quaternion spin=q*Quaternion.Euler(playAge*460,0,0);
                Vector3 axle=tow+q*new Vector3(pivot.x,pivot.y,0)*scale;
                ExtraPiece(j==0?"w0_junkCar":"w1_junkCar",axle-spin*(Vector3)pivot*scale,spin,Vector3.one*scale);
            }
        }
    }
}

using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public sealed partial class Fernlicht
{
    sealed class RoadMotion
    {
        public BoxCollider box;
        public Vector3 last;
        public float heading,time,bank,curvature;
        public int seen;
        public bool rolling;
        public float[] angles;
        public string[] wheels;
        public string paint, shell, far;
        // Rennwagen: Aufbau auf Federn über stehenden Rädern (Grad, m), sichtbarer Lenkeinschlag, siehe Fernlicht.RacePhysics.cs
        public bool sprung;
        public float steer, nose, lean, sag;
    }
    readonly Dictionary<(string,int),RoadMotion> roadFleet=new Dictionary<(string,int),RoadMotion>();
    int vehicleFrame;
    static string FinishFor(string model,int seed)
    {
        if (model!="sportCar" && model!="superCar" && model!="luxCar") return model;
        int k=(int)(Scatter(seed+1051)*15);
        return k<12 ? "trim"+k : model;
    }

    RoadMotion VehicleBox(string model,int seed,Vector3 at,Quaternion rotation,float scale,float flat=1)
    {
        if (!roadFleet.TryGetValue((model,seed),out RoadMotion m))
        {
            m=new RoadMotion { paint=FinishFor(model,seed),time=-100 };
            m.shell=FadedCar(seed)?"ash"+model:"r_"+m.paint;
            m.far=m.paint+"~";
            if (AxleMap.TryGetValue(model,out var wheels))
            {
                m.angles=new float[wheels.Length];
                m.wheels=new string[wheels.Length];
                for(int i=0;i<wheels.Length;i++) m.wheels[i]="w"+i+"_"+model;
            }
            roadFleet.Add((model,seed),m);
        }
        m.seen=vehicleFrame;
        if (!worldRoot) return m;
        if (!m.box && meshes.TryGetValue(m.paint,out var mesh))
        {
            var obj=Body(model+" "+seed);
            m.box=obj.AddComponent<BoxCollider>();
            m.box.center=mesh.bounds.center;
            m.box.size=mesh.bounds.size;
            if(seed==764 || seed==765)
            {
                m.box.center=new Vector3(0,1.08f,-.2f);
                m.box.size=new Vector3(2,2.24f,5.6f);
            }
            if(model=="bikeBody"){ m.box.center=new Vector3(0,.66f,0); m.box.size=new Vector3(.82f,1.32f,2.29f); }
            if(seed<10000)
            {
                var rb=obj.AddComponent<Rigidbody>();
                rb.isKinematic=true;
                rb.useGravity=false;
            }
        }
        if(m.box)
        {
            if(!m.box.enabled) m.box.enabled=true;
            var t=m.box.transform;
            if(t.position!=at || t.rotation!=rotation) t.SetPositionAndRotation(at,rotation);
            var extent=new Vector3(scale,scale,scale*flat);
            if(t.localScale!=extent) t.localScale=extent;
        }
        return m;
    }

    void RetireVehicles()
    {
        foreach(var m in roadFleet.Values)
            if (m.seen!=vehicleFrame && m.box && m.box.enabled) m.box.enabled=false;
    }

    RoadMotion CarMotion(string model,int seed,Vector3 at,float turn,float size,float flat)
    {
        RoadMotion m=VehicleBox(model,seed,at,Quaternion.Euler(0,turn,0),size,flat);
        float dt=clock-m.time;
        if (m.angles!=null && dt>0)
        {
            var wheels=AxleMap[model];
            float yawStep=Mathf.DeltaAngle(m.heading,turn);
            Vector3 travel=at-m.last;
            float ds=Vector3.Dot(travel,Quaternion.Euler(0,turn-yawStep*.5f,0)*Vector3.forward);
            if(dt>.35f || travel.magnitude>1+dt*80 || Abs(yawStep)>70)
                m.bank=m.curvature=0;
            else
            {
                bool driving=Abs(ds)>dt*.04f && (seed!=710 || PatrolTime<5.35f) && (seed<810 || seed>899) && seed<9000;
                m.rolling=driving;
                float k=driving?Mathf.Clamp(yawStep*Mathf.Deg2Rad/ds,-.48f/size,.48f/size):0;
                m.curvature=Lerp(m.curvature,k,Ease(13,dt));
                float lateral=Sq(ds/dt)*m.curvature;
                m.bank=Lerp(m.bank,Mathf.Clamp(lateral*(model=="motorBike"?-3:.55f),-12,12),Ease(7,dt));
                if(driving)
                    for(int i=0;i<wheels.Length;i++)
                    {
                        Vector4 w=wheels[i];
                        float arc=ds*(1-k*w.x*size);
                        m.angles[i]=Mathf.Repeat(m.angles[i]+arc*Mathf.Rad2Deg/(size*w.w),360);
                    }
            }
        }
        m.time=clock; m.last=at; m.heading=turn;
        return m;
    }

    void RenderChassis(string model,RoadMotion m,Matrix4x4 body,float size,bool distant)
    {
        if(m.angles==null || !meshes.ContainsKey(m.shell) || distant && !m.rolling && m.shell.StartsWith("r_",System.StringComparison.Ordinal))
        {
            Piece(distant && meshes.ContainsKey(m.far)?m.far:m.paint,body);
            return;
        }
        Piece(m.shell,body);
        var wheels=AxleMap[model];
        float rear=wheels[0].z;
        foreach(var wheel in wheels) rear=Min(rear,wheel.z);
        Matrix4x4 ground=m.sprung?Matrix4x4.TRS(m.last,Quaternion.Euler(0,m.heading,0),Vector3.one*size):body;
        for(int i=0;i<wheels.Length;i++)
        {
            Vector4 w=wheels[i];
            Vector3 pivot=new Vector3(w.x,w.y,w.z);
            float steer=w.z>0?Mathf.Clamp(Mathf.Atan2((w.z-rear)*size*m.curvature,1-w.x*size*m.curvature)*Mathf.Rad2Deg,-38,38):0;
            if(m.sprung && w.z>0) steer=m.steer;
            var spin=Quaternion.AngleAxis(steer,Vector3.up)*Quaternion.AngleAxis(m.angles[i],Vector3.right);
            Piece(m.wheels[i],ground*Matrix4x4.TRS(pivot-spin*pivot,spin,Vector3.one));
        }
        parent=body;
    }

    // Fahrbahn im Voraus abtasten. Querbeschleunigung v²/r, Bremsweg bis zum Kurvenanfang.
    float CornerLimit(float target,float path,bool parade)
    {
        float limit=target;
        for(int i=0;i<=24;i+=2)
        {
            float a=path+i,b=a+2;
            float bend=parade?Mathf.DeltaAngle(Parade(a).turn,Parade(b).turn):Mathf.DeltaAngle(Lane(a).turn,Lane(b).turn);
            float k=Abs(bend)*Mathf.Deg2Rad*.5f;
            if(k>.001f) limit=Min(limit,Sqrt(4.6f/(CityScale*k)+6*i));
        }
        return limit;
    }

    void VehicleContact(ref float x0,ref float z0,float h,float r,Vector3 p,float yaw,string model,float customSize=0)
    {
        if(!meshes.TryGetValue(model,out var mesh)) return;
        Bounds box=mesh.bounds;
        float scale=(customSize>0?customSize:cfg.vehicleScale)/CityScale;
        if(h>p.y+box.max.y*scale || h+1.3f*scale<p.y+box.min.y*scale) return;
        float c=Cos(yaw*Mathf.Deg2Rad),s=Sin(yaw*Mathf.Deg2Rad);
        float x1=(x0-p.x)*c-(z0-p.z)*s,z1=(x0-p.x)*s+(z0-p.z)*c;
        float u=x1,v=z1;
        PushOut(ref u,ref v,box.center.x*scale,box.center.z*scale,box.extents.x*scale+r,box.extents.z*scale+r);
        x0+=(u-x1)*c+(v-z1)*s;
        z0+=(v-z1)*c-(u-x1)*s;
    }

    readonly Dictionary<string,List<Vector4>> residentBays=new Dictionary<string,List<Vector4>>();
    void Residents(string id,int group,Vector3 origin,float angle,float scale,float height)
    {
        if(!residentBays.TryGetValue(id,out var bays))
        {
            bays=new List<Vector4>();
            residentBays.Add(id,bays);
            var data=Resources.Load<TextAsset>("Bays_"+id);
            if(!data) return;
            foreach(string row in data.text.Split('\n'))
            {
                var values=row.Split(' ');
                if(values.Length!=4) continue;
                float Read(int i)=>float.Parse(values[i],CultureInfo.InvariantCulture);
                bays.Add(new Vector4(Read(0),Read(1),Read(2),Read(3)));
            }
        }
        Quaternion q=Quaternion.Euler(0,angle,0);
        float size=Min(cfg.vehicleScale,scale);
        for(int i=0;i<bays.Count;i++)
        {
            Vector4 bay=bays[i];
            Vector3 at=origin+q*new Vector3(bay.x*scale,bay.y*height,bay.z*scale);
            float dist=(at-viewCamera.transform.position).sqrMagnitude;
            if(dist>Sq(Max(SightRange(Sight.Vehicle),cfg.carDetail+12))) continue;
            int seed=10000+group*2048+i;
            string model=RichCars[(seed+group)%3];
            Quaternion face=Quaternion.Euler(0,angle+bay.w,0);
            RoadMotion m=VehicleBox(model,seed,at,face,size);
            if(!InView(at.x,at.z,5) && dist>900) continue;
            if(dist<Sq(cfg.carDetail))
                DrawLiveCar(model,at,angle+bay.w,.6f,seed,CarFloor+bikeAt+Vector3.up,0,0,size);
            else
                ExtraPiece(meshes.ContainsKey(m.far)?m.far:m.paint,at,face,Vector3.one*size);
        }
    }
}

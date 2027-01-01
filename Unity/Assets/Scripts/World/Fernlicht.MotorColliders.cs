using System.Collections.Generic;
using UnityEngine;

public sealed partial class Fernlicht
{
    bool collectingProps;
    sealed class PropGroup
    {
        public readonly List<Collider> items=new List<Collider>();
        public int used;
    }
    readonly Dictionary<string,PropGroup> propGroups=new Dictionary<string,PropGroup>();
    static bool SolidSurface(string id)=>id is
        "airportFence" or "padFence" or "velvetLoop" or "juniorGoal" or "juniorPitch" or "cityCore" or "cityCore~" or "erGarage" or "erCityLand" or "erVilla" or "erFuelBar" or
        "cityDetail0" or "cityDetail1" or "cityDetail2" or "galaDeck" or "clubPool" or "liftShaft" or
        "washArch" or "washArch~" or "hwRoad" or "hwRoad~" or "dust0" or "dust1" or "dust2" or "dust3" or
        "motorLand" or "scrapField" or "scrapHeap" or "crashCrater" or "tyreSalon" or "chargeCafe" or
        "boutique" or "villaGarage" or "parkTower" or "parkTower~" or "richTowerA" or "richTowerB" or "richTowerC";
    static bool SolidObject(string id)=>id is
        "crusherLine" or "scrapCrate" or "ramChrome" or "ramHead" or "pressYardArm" or "bale" or "courierClaw" or
        "erFuelCup" or "fuelFlute" or "salvageToy" or "streetBall" or "wreckCar" or "wreckRed" or "wreckVan" or "wreckRoof" or "crushStack" or "scrapBits" or "oilDrum" or
        "steamPipe" or "scrapFence" or "scrapGate" or "carTower" or "wreckNose" or "girderPile" or "tyreStack" or
        "carHood" or "carHoodOpen" or "hwLamp" or "deadLamp" or "windPump" or "windRotor" or "looseDoor" or
        "cityBarrier" or "barrierPost" or "barricade" or "drone" or "polishBot" or "fuelFountain" or "gripArm" or
        "spaLift" or "parkPlate" or "runwayStrip" or "helipad" or "driveIn" or "jumpWall" or "trophy" or
        "signNoWreck" or "signNoYard" or "signCleanOnly" or "signLuxuryOnly" or "signLiftClean" or "cityMirror" or
        "vipBay" or "goldDrone" or "ropePost" or "redRope" or "liftCabin" or "erLiftPlate" or "erLiftFoot" or
        "erLiftSeg" or "erLiftHead" or "galaPalm" or "galaSpeaker" or "galaBar" or "galaOrb" or "galaRing" or
        "galaIce" or "clubBooth" or "clubPlinth" or "clubCam" or "clubFrame" or "waiterMirror" or "tourCamera" or
        "coinCup" or "fuelPlea" or "liftDisc" or "binHeap" or "wilt0" or "wilt1" or "wilt2" or "dustRat" or
        "craneCab" or "craneBoom" or "craneYoke" or "craneArm" or "digArm" or "bentShell" or "washBrush" or
        "policeTape" or "spaHand" or "salonScissor" or "towWinch" or "towHook" or "clubGlass";
    void BeginProps()
    {
        foreach(var group in propGroups.Values) group.used=0;
    }
    void TrackProp(string id,Mesh model,Matrix4x4 matrix)
    {
        if(!worldRoot || !model) return;
        bool surface=SolidSurface(id);
        if(!surface && !SolidObject(id) && !(id.EndsWith("~",System.StringComparison.Ordinal) && SolidObject(id[..^1]))) return;
        Vector3 scale=matrix.lossyScale;
        if(Abs(scale.x*scale.y*scale.z)<.00001f) return;
        if(!propGroups.TryGetValue(id,out var group))
            propGroups.Add(id,group=new PropGroup());
        int index=group.used++;
        if(index==group.items.Count) group.items.Add(null);
        Collider part=group.items[index];
        if(!part)
        {
            GameObject go=Body(id);
            if(surface)
            {
                MeshCollider mc=go.AddComponent<MeshCollider>();
                mc.sharedMesh=model;
                part=mc;
            }
            else
            {
                var box=go.AddComponent<BoxCollider>();
                box.center=model.bounds.center;
                box.size=Vector3.Max(model.bounds.size,Vector3.one*.035f);
                part=box;
            }
            group.items[index]=part;
        }
        Transform tr=part.transform;
        Quaternion rot=matrix.rotation;
        Vector3 at=matrix.GetColumn(3);
        if(tr.position!=at || tr.rotation!=rot) tr.SetPositionAndRotation(at,rot);
        if(tr.localScale!=scale) tr.localScale=scale;
        if(!part.enabled) part.enabled=true;
    }
    void EndProps()
    {
        foreach(var g in propGroups.Values)
            for(int i=g.used;i<g.items.Count;i++)
                if(g.items[i] && g.items[i].enabled) g.items[i].enabled=false;
    }

    // Die Spiellogik löst Kontakte in Stadtmetern, unabhängig von Unitys Render- und Physiktakt.
    void StreetContacts(ref float a,ref float c,float height,float r)
    {
        if(height<1.6f)
        {
            for(int i=0;i<3;i++)
            {
                float angle=clock*.18f+i*2.1f;
                Vector3 p=new Vector3(18+3.4f*Sin(angle),.05f,40+3.4f*Cos(angle));
                VehicleContact(ref a,ref c,height,r,p,angle*Mathf.Rad2Deg+90,RichCars[i]);
            }
        }
        if(cfg.cafeOn>=.5f)
            VehicleContact(ref a,ref c,height,r,new Vector3(CafeSpot.x+6,0,CafeSpot.y+2.5f),-90,"luxCar");
        if(cfg.salonOn>=.5f)
            VehicleContact(ref a,ref c,height,r,new Vector3(SalonSpot.x+7.2f,0,SalonSpot.y),0,"superCar");
        if(cfg.cinemaOn>=.5f)
            for(int i=-1;i<=1;i++) VehicleContact(ref a,ref c,height,r,new Vector3(4.5f*i,0,254),0,RichCars[i+1]);
    }
}

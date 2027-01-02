using System.Collections.Generic;
using UnityEngine;

public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float biomeFixedX = 3f, biomeFixedY = 545f, biomeFixedZ = -551f, biomeSafe = 220f;
        public float hopeSeeds = 3f, hopeTime = 60f, hopeLight = .8f, hopeVolume = .6f;
        public float haulWait = 5f, haulApproach = 3f, haulSpeed = 48f, haulHeight = 32f, haulDrop = 2f;
        public float haulRotor = .5f, haulGrab = .6f, haulWelcome = 1f, haulRest = 4f, haulHelpers = 2f, haulLamp = .7f;
        public float haulBroadcast = 1f, haulMock = 24f, haulLaugh = .5f, haulDisplay = 6f, haulRefresh = 10f;
        public float haulOffsetX, haulOffsetZ, haulWelcomeGain = .45f, haulHorn = .4f;
    }

    IEnumerable<Tool> ReturnTools()
    {
        const string biome = "Biome", page = "Return";
        yield return Cfg(biome, nameof(Tuning.biomeFixedX), "Planet X", "m", -900f, 900f);
        yield return Cfg(biome, nameof(Tuning.biomeFixedY), "Planet Y", "m", -900f, 900f);
        yield return Cfg(biome, nameof(Tuning.biomeFixedZ), "Planet Z", "m", -900f, 900f);
        yield return Cfg(biome, nameof(Tuning.biomeSafe), "Robot clearance", "m", 100f, 650f);
        yield return Cfg(biome, nameof(Tuning.hopeSeeds), "Seeds", "", 1f, 5f, whole: true);
        yield return Cfg(biome, nameof(Tuning.hopeTime), "Growth", "s", 2f, 300f);
        yield return Cfg(biome, nameof(Tuning.hopeLight), "Seed glow", "x", 0f, 2f);
        yield return Cfg(biome, nameof(Tuning.hopeVolume), "Planting sound", "", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.haulWait), "Rest after fall", "s", 0f, 15f);
        yield return Cfg(page, nameof(Tuning.haulApproach), "Helicopter approach", "s", 1f, 8f);
        yield return Cfg(page, nameof(Tuning.haulSpeed), "Return flight", "m/s", 10f, 100f);
        yield return Cfg(page, nameof(Tuning.haulHeight), "Flight altitude", "m", 18f, 70f);
        yield return Cfg(page, nameof(Tuning.haulDrop), "Drop height", "m", 1f, 6f);
        yield return Cfg(page, nameof(Tuning.haulOffsetX), "Drop offset east", "m", -3f, 3f);
        yield return Cfg(page, nameof(Tuning.haulOffsetZ), "Drop offset north", "m", -3f, 1f);
        yield return Cfg(page, nameof(Tuning.haulRotor), "Rotor sound", "", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.haulGrab), "Grab sound", "", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.haulWelcome), "Welcome", "", 0f, 1f, whole: true);
        yield return Cfg(page, nameof(Tuning.haulWelcomeGain), "Welcome sound", "", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.haulRest), "Welcome duration", "s", 1f, 10f);
        yield return Cfg(page, nameof(Tuning.haulHelpers), "Helpers", "", 1f, 4f, whole: true);
        yield return Cfg(page, nameof(Tuning.haulLamp), "Lantern", "x", 0f, 2f);
        yield return Cfg(page, nameof(Tuning.haulBroadcast), "City screens", "", 0f, 1f, whole: true);
        yield return Cfg(page, nameof(Tuning.haulDisplay), "Screen duration", "s", 1f, 15f);
        yield return Cfg(page, nameof(Tuning.haulRefresh), "Screen picture", "Hz", 2f, 24f);
        yield return Cfg(page, nameof(Tuning.haulMock), "Mockery radius", "m", 5f, 60f);
        yield return Cfg(page, nameof(Tuning.haulLaugh), "Laughter", "", 0f, 1f);
        yield return Cfg(page, nameof(Tuning.haulHorn), "Mocking horn", "", 0f, 1f);
    }

    void ReplayPickup()
    {
        if (!InYard || bike != Bike.City || !champion || PalaceScene) return;
        if (debugOpen) BeginMovie(false);
        backInYard = leftBehind = false;
        CalmBike();
        CalmPlanet();
        bikeSpeed = bikeTurn = bikePitch = 0;
        bikeWashed = bikeJumps = girlMet = true;
        bikeClean = dirtClean = 1;
        bikeAt = CitySpot(0, 166);
        TickPalaceGate(0);
    }

    bool backInYard;
    float HaulStart => cfg.wheelTime + .9f + cfg.haulWait;
    float HaulClock => departure - HaulStart - cfg.haulApproach;
    float HaulDuration => Vector3.Distance(LandingFoot, DropFoot) / Max(1, cfg.haulSpeed);
    bool ReturningNearYard => Tossed && HaulClock >= 0 && HeroPoint.z < CarFloor.z + YardNorth + 80;
    bool Broadcasting => Tossed && cfg.haulBroadcast > .5f && HaulClock >= 0
        && HaulClock < Min(cfg.haulDisplay, HaulDuration + 2);
    Vector3 DropFoot => CarFloor + BikeHome + new Vector3(cfg.haulOffsetX,0,cfg.haulOffsetZ-3);
    Vector3 GardenLamp => DropFoot + Vector3.left * 2;

    void TickHaul(float dt)
    {
        if (departure < HaulStart) return;
        float t = HaulClock;
        if (t < 0) return;
        if (t < dt)
        {
            BikeSound("magnetClang", cfg.haulGrab);
            if (Broadcasting)
            {
                BikeSound("carGiggle", cfg.haulLaugh);
                BikeSound("carHorn", cfg.haulHorn);
            }
        }
        float travel = HaulDuration;
        float lift = Smooth01(Sat(t/2));
        float across = Smooth01(Sat((t-2)/travel));
        float lower = Smooth01(Sat((t-2-travel)/2));
        float fall = Sat((t-4-travel)/.75f);
        float high = cfg.haulHeight * lift * (1-lower) + cfg.haulDrop * lower * (1-fall*fall);
        Vector3 p = Vector3.Lerp(LandingFoot, DropFoot, across) + Vector3.up*high;
        (x,y,z) = (p.x,p.y,p.z);
        friendAt = p + Vector3.right*2.7f;
        bikeAt = Vector3.Lerp(CitySpot(0,169),BikeHome,across) + Vector3.up*high;
        float rest = t - travel - 4.75f;
        if (rest < 0) return;
        if (rest < dt)
        {
            impactStrength = mild ? 0 : .65f;
            BikeSound("bootLand",cfg.throwSound);
            if (cfg.haulWelcome>.5f) BikeSound("carChat",cfg.haulWelcomeGain);
        }
        if (cfg.haulWelcome > .5f && rest < cfg.haulRest && !use) return;
        use = false;
        FinishHaul();
    }

    void FinishHaul()
    {
        SetOnFoot();
        backInYard = true;
        bikeAt = BikeHome;
        Vector3 p = DropFoot;
        (x,y,z) = (p.x,p.y,p.z);
        friendAt = p + Vector3.right*2.7f;
        camY = y;
        (safeX,safeZ,safeYaw) = (x,z,yaw);
    }

    void HaulPose(Vector3 feetAt)
    {
        float t = HaulClock;
        float rest = t-HaulDuration-4.75f;
        float prone = Smooth01(Sat((departure-cfg.wheelTime-.65f)/.25f))
            * (1-Smooth01(Sat(t/.85f)) + Smooth01(Sat((rest+.25f)/.25f))
            * (1-Smooth01(Sat(rest/cfg.haulRest))));
        float swing = mild ? 0 : 7*Sin(clock*3)*Sat(t)*(1-Sat(rest+1));
        Vector3 hip = feetAt+Vector3.up*.92f;
        figureMoved=true;
        figureTurn=Matrix4x4.Translate(hip-Vector3.up*(.59f*prone))
            *Matrix4x4.Rotate(Quaternion.Euler(88*prone,0,swing))
            *Matrix4x4.Translate(-hip);
    }

    void DrawHaul()
    {
        if (!Tossed || departure < HaulStart) return;
        float t = HaulClock;
        float rest = t - HaulDuration - 4.75f;
        if (rest >= 0)
        {
            float reach = Smooth01(Sat(rest / cfg.haulRest * 2));
            for (int i=0; i<Whole(cfg.haulHelpers); i++)
            {
                float side = i%2==0 ? -1 : 1;
                Vector3 p = DropFoot + new Vector3(side*(6.6f-reach)+1.35f,0,-1.65f-i/2*3);
                p.x = CarFloor.x+BikeHome.x+side*Max(4,side*(p.x-CarFloor.x-BikeHome.x));
                DrawLiveCar("junkCar",p,i%2==0 ? 90 : -90,-.5f,9740+i,HeroPoint,0,6*(1-reach));
            }
            Vector3 lamp = GardenLamp + Vector3.back*1.3f*(1-reach);
            Vector3 blanket = Vector3.Lerp(DropFoot+Vector3.up*.48f,lamp+new Vector3(.65f,.14f,0),reach);
            ExtraPiece("hostCloth",blanket,Quaternion.Euler(-90,25*reach,0),Vector3.one*(5-reach));
            ExtraPiece("vipLamp",lamp,Quaternion.identity,Vector3.one*.6f);
            DrawGlow(lamp+Vector3.up*.4f,2,cfg.haulLamp*(flashes && !mild ? .8f+.2f*Sin(clock*12) : 1),new Color(1,.69f,.35f));
            return;
        }
        float approach = Smooth01(Sat(-t/cfg.haulApproach));
        Vector3 heli = HeroPoint + new Vector3(1.35f,6+12*approach,1+25*approach);
        Matrix4x4 body = DrawLiveCar("scrapChopper",heli,180,-.6f,9760,HeroPoint);
        float spin = clock * cfg.airRotor * (mild ? .2f : 1);
        Piece("heliRotor",body*Matrix4x4.TRS(HeliHubAt,Quaternion.Euler(0,spin,0),Vector3.one));
        Piece("heliTail",body*Matrix4x4.TRS(HeliTailAt,Quaternion.Euler(1.7f*spin,0,0),Vector3.one));
        for(int i=0;i<3;i++)
        {
            Vector3 cargo = i==0 ? HeroPoint : i==1 ? friendAt : CarFloor+bikeAt;
            Vector3 grip = Vector3.Lerp(cargo+Vector3.up*1.9f,heli-Vector3.up,Max(approach,Sat((rest+.75f)*2)));
            Bar("ashRail",heli,grip,.045f);
            ExtraPiece("liftDisc",grip,Quaternion.identity,Vector3.one*.46f);
        }
    }

    void TickGardenLamp(float dt)
    {
        savedGlow=Max(0,savedGlow-dt);
        if (!use || savedGlow>0 || (HeroPoint-GardenLamp).sqrMagnitude>2.25f) return;
        use=false;
        SaveSession();
        savedGlow=2;
        BikeSound("magClick",.8f);
    }

    int seedMask, plantedMask;
    readonly float[] plantAge = new float[5];
    static readonly Vector2[] SeedSites = {
        new Vector2(-4,12), new Vector2(8,-6), new Vector2(-15,-8),
        new Vector2(18,9), new Vector2(4,23)
    };

    readonly Vector3[] seedPositions = new Vector3[5];
    Vector3 SeedPoint(int i) => seedPositions[i];

    // Nach dem Weltaufbau einmal prüfen, ohne die Zufallsfolge zu verändern.
    void LocateSeeds()
    {
        for (int i=0; i<SeedSites.Length; i++)
        {
            for (int j=0; j<1024; j++)
            {
                float angle = j*2.399963f;
                Vector2 site = SeedSites[i]+new Vector2(Cos(angle),Sin(angle))*(.65f*Mathf.Sqrt(j));
                float h = H(site.x,site.y);
                Vector3 p = new Vector3(site.x,h+.4f,site.y);
                if (!SeedClear(p)) continue;
                bool separate = true;
                for (int k=0;k<i;k++)
                    if ((seedPositions[k]-p).sqrMagnitude<9) separate = false;
                if (!separate) continue;
                seedPositions[i] = p;
                break;
            }
        }
    }

    bool SeedClear(Vector3 p)
    {
        if (p.y<.59f) return false;
        foreach (Thing o in solids)
        {
            float x0 = p.x-o.x, z0 = p.z-o.z;
            if (Abs(x0)>o.r+1 || Abs(z0)>o.r+1 || o.top<p.y-.4f || o.y>p.y+1.65f) continue;
            if (Abs(x0*o.ca-z0*o.sa)<o.rx+1 && Abs(x0*o.sa+z0*o.ca)<o.rz+1) return false;
        }
        return true;
    }

    Vector3 Planter(int i) => CarFloor + BikeHome + new Vector3(3.2f,0,i*1.25f);

    void TickGarden(float dt)
    {
        for(int i=0;i<plantAge.Length;i++)
            if ((plantedMask & (1<<i))!=0) plantAge[i] = Min(cfg.hopeTime,plantAge[i]+dt);
    }

    bool UseGarden()
    {
        if (Visiting || InRealm && !InYard || OnBikeSeat || Tossed) return false;
        int choice = -1;
        float closest = 2.25f;
        for(int i=0;i<SeedSites.Length;i++)
        {
            int bit = 1<<i;
            if (InYard ? (seedMask & ~plantedMask & bit)==0 : i>=Whole(cfg.hopeSeeds) || (seedMask & bit)!=0) continue;
            float gap = (HeroPoint-(InYard ? Planter(i) : SeedPoint(i))).sqrMagnitude;
            if (gap>=closest) continue;
            closest = gap;
            choice = i;
        }
        if (choice<0) return false;
        if (InYard) plantedMask |= 1<<choice;
        else seedMask |= 1<<choice;
        use = false;
        SoundAt("leafrustle",cfg.hopeVolume,x,y,z);
        return true;
    }

    void DrawGarden()
    {
        if (Visiting || InRealm && !InYard) return;
        if (InYard && backInYard)
        {
            ExtraPiece("vipLamp",GardenLamp,Quaternion.identity,Vector3.one*.6f);
            DrawGlow(GardenLamp+Vector3.up*.4f,2,savedGlow>0 ? 1 : cfg.haulLamp,Color.cyan);
        }
        for(int i=0;i<SeedSites.Length;i++)
        {
            int bit = 1<<i;
            if (InYard ? (seedMask & bit)==0 : i>=Whole(cfg.hopeSeeds) || (seedMask & bit)!=0) continue;
            Vector3 p = InYard ? Planter(i) : SeedPoint(i);
            if (Dist(p.x-cx,p.z-cz)>55) continue;
            if (InYard)
            {
                ExtraPiece("bikeWheel",p+Vector3.up*.1f,Quaternion.Euler(0,0,90),Vector3.one*1.4f);
                if ((plantedMask & bit)!=0)
                {
                    float age = plantAge[i]/cfg.hopeTime;
                    float size = age<.33f ? .38f : age<.67f ? .8f : 1.4f;
                    ExtraPiece("grass1",p,Quaternion.Euler(0,70*i,0),Vector3.one*size);
                    continue;
                }
                p += Vector3.up*.3f;
            }
            ExtraPiece("vipLamp",p,Quaternion.identity,Vector3.one*.22f);
            DrawGlow(p,1.1f,cfg.hopeLight,new Color(.42f,1,.48f));
        }
    }
}

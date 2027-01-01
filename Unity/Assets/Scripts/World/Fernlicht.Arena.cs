using System.Collections.Generic;
using UnityEngine;

public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float standRise=1, standRows=5;
        public float raceCheck = 12f;
        public float raceOpen = 1f;
        public float raceCars = 4f;
        public float raceRounds = 2f;
        public float raceBox = 1.8f;
        public float raceHold = 0.35f;
        public float raceBeat = 1f;
        public float raceDirt = 0.12f;
        public float raceCrowd = 0.7f;
        public float raceShot = 1f;
        public float raceBeep = 1f;
        public float raceFlare = 2f;
        public float raceFlash = 1f;
    }

    IEnumerable<Tool> ArenaTools()
    {
        yield return Cfg("Arena", nameof(Tuning.standRise), "Grandstand height", "x", .9f, 1.4f);
        yield return Cfg("Arena", nameof(Tuning.standRows), "Spectator rows", "", 1, 5, whole:true);
        yield return Cfg("Arena", nameof(Tuning.raceCheck), "Jump check", "m", 4f, 22f);
        yield return Cfg("Arena", nameof(Tuning.raceOpen), "Gate", "s", 0.2f, 4f);
        yield return Cfg("Arena", nameof(Tuning.raceCars), "Rivals", "", 1f, 5f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.raceRounds), "Laps", "", 1f, 6f, whole: true);
        yield return Cfg("Arena", nameof(Tuning.raceBox), "Grid tolerance", "m", 1f, 3f);
        yield return Cfg("Arena", nameof(Tuning.raceHold), "Wait on grid", "s", 0.1f, 2f);
        yield return Cfg("Arena", nameof(Tuning.raceBeat), "Countdown", "s", 0.3f, 2f);
        yield return Cfg("Arena", nameof(Tuning.raceDirt), "Mud per puddle", "", 0f, 0.4f);
        yield return Cfg("Arena", nameof(Tuning.raceCrowd), "Crowd", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceShot), "Start pistol", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceBeep), "Signal", "", 0f, 1f);
        yield return Cfg("Arena", nameof(Tuning.raceFlare), "Flare", "s", 0.3f, 4f);
        yield return Cfg("Arena", nameof(Tuning.raceFlash), "Flash", "", 0f, 1f);
    }

    enum Heat { Locked, Grid, Countdown, Racing, Lost, Won }
    Heat raceState;
    float raceGate, raceWait, raceTime, mudTimer;
    int startSignal, raceCount, raceLaps;
    float BowlX => -140 - RowShift;
    Vector2 Bowl => new Vector2(BowlX, HubC);
    bool Staged => raceState == Heat.Countdown;
    const float GridLane = 25.5f;
    Vector2 TrackPoint(float angle, float radius) =>
        Bowl + new Vector2(Cos(angle * Mathf.Deg2Rad), Sin(angle * Mathf.Deg2Rad)) * radius;

    float boundWay; // letzter Weg für RaceBounds, damit die Suche kurz bleibt

    /// <summary>Hält das Motorrad zwischen den Wänden der Strecke. Die Teilnehmer schiebt Collide() in Fernlicht.RacePhysics.cs.</summary>
    void RaceBounds(ref float a, ref float c, float round)
    {
        VehicleContact(ref a,ref c,bikeAt.y/CityScale,round,new Vector3(BowlX+48,0,HubC+4),90,"policeVan");
        Vector2 v = new Vector2(a,c) - Bowl;
        if (raceGate < .95f) { a = Max(a,BowlX+46.5f+round); c=Mathf.Clamp(c,HubC-5+round,HubC+5-round); return; }
        if (v.x > 44 - round && Abs(v.y) < 6)
        {
            c = Mathf.Clamp(c, HubC - 5 + round, HubC + 5 - round);

            return;
        }
        Vector2 free = KeepInside(Circuit, new Vector2(a, c) * CityScale, round * CityScale, ref boundWay, out _, out _) / CityScale;
        (a, c) = (free.x, free.y);
    }

    void TickRace(float dt)
    {
        Vector2 v = BikeInCity - Bowl;
        float radius = v.magnitude;
        if (raceState == Heat.Racing)
        {
            TrackBike();
            if (bikeRaceWay >= Circuit.length * raceLaps)
            {
                raceState = Heat.Won;
                BeginAwards();
                raceWait = 4;
                Remark("race.win", 4);
                BikeSound("cheer", cfg.raceCrowd);
                return;
            }
        }
        // Außer Sicht ruht das Feld. Wer das Rennen verlässt, findet es wieder auf den Startplätzen
        if (radius < 170)
            TickField(dt);
        else if (!FieldParked())
            PlaceField();
        if (raceState == Heat.Locked)
        {
            if (v.x < 46 || v.x > 46 + cfg.raceCheck || Abs(v.y) > 5) return;
            if (!bikeAir || !bikeJumps || bikeAt.y < .12f)
            {
                if (feedbackTimer <= 0) Remark("race.jump", 2);
                return;
            }
            raceState = Heat.Grid;
            BikeSound("cheer", cfg.raceCrowd);
            Remark("race.grid", 4);
        }
        raceGate = Mathf.MoveTowards(raceGate, 1, dt / cfg.raceOpen);
        if (radius > 47 || v.x > 46 && raceState == Heat.Racing)
        {
            raceState = Heat.Grid;
            raceWait = 0;
            fieldRacing = false; // abgebrochen, das Feld rollt heim
            return;
        }
        if (raceState == Heat.Lost || raceState == Heat.Won)
        {
            // Die übrigen Teilnehmer fahren ihr Rennen zu Ende
            if ((raceWait -= dt) <= 0) { raceWait = 0; raceState = Heat.Grid; }
            return;
        }
        if (raceState == Heat.Grid)
        {
            bool inBox = Abs(v.x - GridLane) <= cfg.raceBox && Abs(v.y + 3) < 2.4f && !bikeAir;
            raceWait = inBox ? raceWait + dt : 0;
            // Erst wenn das Feld heimgefahren ist, oder nach der eingestellten Wartezeit
            if (raceWait < cfg.raceHold || !FieldParked() && raceWait < cfg.raceReturn) return;
            if (!FieldParked()) PlaceField();
            raceState = Heat.Countdown;
            raceLaps = Whole(cfg.raceRounds);
            bikeSpeed = bikeSlip = bikeTurn = bikeGas = bikeSteerNow = 0;
            bikeAt = CitySpot(BowlX + GridLane, HubC - 3);
            ArmField();
            startSignal = 4;
            raceTime = 0;
        }
        raceTime += dt;
        if (Staged)
        {
            int signal = Mathf.Max(0, 3 - Mathf.FloorToInt(raceTime / cfg.raceBeat));
            if (signal == startSignal) return;
            startSignal = signal;
            if (signal > 0) { BikeSound("magClick", cfg.raceBeep); return; }
            raceState = Heat.Racing;
            fieldTime = 0;
            raceTime = 0;
            BikeSound("champPop", cfg.raceShot);
            return;
        }
        mudTimer -= dt;
        if (mudTimer <= 0 && !bikeAir && Circuit.Dirty(bikeWay, bikeOff))
        {
            bikeClean = Max(0, bikeClean - cfg.raceDirt);
            mudTimer = 1;
            BikeSound("champFizz", .45f);
        }
        foreach (Racer r in racers)
            if (r.done)
            {
                raceState = Heat.Lost;
                raceWait = 3;
                Remark("race.retry", 4);
                return;
            }
    }

    void RacePart(string id, Vector3 floor, float a, float c, float h, float w, float ySize, float d, float yaw=0) =>
        ExtraPiece(id, floor + CitySpot(a,c,h), Quaternion.Euler(0,yaw,0), new Vector3(w,ySize,d)*CityScale);

    void DrawArena(Vector3 floor)
    {
        if (BikeInCity.x - BowlX > SightRange(Sight.Arena) + 100) return;
        sightGroup = Sight.Arena;
        float x0 = BowlX;
        ExtraPiece("raceBowl",floor+CitySpot(x0,HubC),Quaternion.identity,new Vector3(1,cfg.standRise,1)*CityScale);
        for(int i=0;i<18;i++)
        {
            Vector2 point=TrackPoint(10+i*20,21);
            Vector3 lamp=floor+CitySpot(point.x,point.y,3.35f);
            RacePart("raceDark",floor,point.x,point.y,1.6f,.17f,3.2f,.17f);
            ExtraPiece("vipLamp",lamp,Quaternion.identity,Vector3.one*.7f);
            DrawGlow(lamp,2.4f,.55f,new Color(1,.74f,.38f));
        }
        // Fahrzeuge sitzen auf den fünf Terrassen. Nur nahe Gäste bewegen ihre Augen.
        for(int i=0;i<48*Whole(cfg.standRows);i++)
        {
            int row=i/48;
            float angle=12+336*(i%48)/47f;
            float height=(2.2f+row*3.1f)*cfg.standRise;
            Vector2 seat=TrackPoint(angle,46.575f+row*2.35f);
            Vector3 at=floor+CitySpot(seat.x,seat.y,height);
            if(!InView(at.x,at.z,4)) continue;
            string car=i%5==1?"ladyBelle":RichCars[i%3];
            float hop=Max(0,Sin(clock*3+i*.72f))*(raceCeremony>=0?.42f:.07f);
            if((at-viewCamera.transform.position).sqrMagnitude<900)
                DrawLiveCar(car,at,-90-angle,1,9200+i,floor+bikeAt,hop,0,.54f*CityScale);
            else CityPiece(meshes.ContainsKey(CarNames(car).far)?CarNames(car).far:car,floor,seat.x,seat.y,height+hop,-90-angle,.54f);
        }
        RacePart("raceDark",floor,x0+46,HubC,-.09f,6,.16f,10);
        RacePart("raceGold",floor,x0+46,HubC,1+raceGate*5,1,1.8f,10);
        DrawLiveCar("policeVan",floor+CitySpot(x0+48,HubC+4),90,1,8500,floor+bikeAt);
        if (raceCeremony>=0) return;
        CityPiece("raceBox",floor,x0+GridLane,HubC-3,0,0);
        DrawField(floor);
        for (int i=0;i<racers.Count;i++)
            RacePart("raceWhite",floor,x0+29+i*3.2f,HubC-6,.04f,2.7f,.04f,.3f);
        for (int i=0;i<6;i++)
        {
            Vector2 p = TrackPoint(30+60*i,28);
            RacePart("raceMud",floor,p.x,p.y,0,6,1,4,-30-60*i);
        }
        if (mudTimer > .5f && raceState == Heat.Racing)
            for(int i=0;i<14;i++)
                ExtraPiece("raceBrown",floor+bikeAt+new Vector3(Sin(i*5),Sin(6*(1-mudTimer)),Cos(i*5))*2*(1-mudTimer),Quaternion.identity,Vector3.one*.13f);
        CityPiece("goldDrone",floor,x0+28,HubC,5,180);
        RacePart("raceDark",floor,x0+29,HubC,5.6f,.3f,1.4f,.3f);
        for (int i=0;i<3;i++)
            RacePart(!Staged ? "raceMint" : i<startSignal ? "raceRed":"raceDark",floor,x0+24+i,HubC,4,.8f,.8f,.8f);
        if (raceState == Heat.Racing && raceTime < cfg.raceFlare)
        {
            Vector3 at = floor+CitySpot(x0+29,HubC,6+raceTime*10);
            DrawGlow(at,3,flashes ? cfg.raceFlash : .15f,Color.yellow);
            ExtraPiece("raceGold",at,Quaternion.identity,Vector3.one*.4f);
        }
    }
}

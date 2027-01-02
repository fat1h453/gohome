using System.Collections.Generic;
using UnityEngine;

// Luftverkehr: Polizeihubschrauber mit Suchscheinwerfer, Nachrichtenhubschrauber mit Kamera und ein Zeppelin mit Werbung.
// Zwei Routen: ein Oval über der Allee (|x| < 28, z < 160, dort stehen keine Türme) oder ein weiter Ring über der ganzen
// Stadt, dann immer über allen Dächern (Türme bis 67 m, Palast bis 60 m).
// Modelle: Blender/build_city_life.py. Regler: Debug-Seite "City Air".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float airPolice = 3;
        public float balloonTours=1, balloonHeight=24, balloonSpeed=3.5f, balloonGuests=6;
        public float tourInterval=6, tourFlash=1, airWaves=1;
        public float airNews = 3;
        public float airZep = 2;
        public float airPoliceHigh = 36; // m
        public float airNewsHigh = 45;
        public float airZepHigh = 58;
        public float airPolicePace = 11; // m/s
        public float airNewsPace = 8;
        public float airZepPace = 4;
        public float airRoute = 0; // 0 = über der Allee, 1 = weiter Ring über den Türmen
        public float airRotor = 1100; // Grad/s
        public float airLight = 1; // Suchscheinwerfer
        public float airBlink = 1; // Blaulicht und Positionslichter
        public float airNoise = .5f;
        public float airHear = 85; // m
        public float airAdTime = 7; // s je Werbung
        public float photoTime = 6; // s je Foto an den Fotoständen
        public float cityPictureLight = .45f; // Helligkeit von Fotos und Werbung
    }

    IEnumerable<Tool> AirTools()
    {
        const string page = "City Air";
        yield return Cfg(page,nameof(Tuning.airWaves),"Route variation","",0,2,whole:true);
        yield return Cfg(page,nameof(Tuning.balloonTours),"Giant eye balloon","",0,1,whole:true);
        yield return Cfg(page,nameof(Tuning.balloonHeight),"Basket altitude","m",22,45);
        yield return Cfg(page,nameof(Tuning.balloonSpeed),"Balloon drift","m/s",0,10);
        yield return Cfg(page,nameof(Tuning.balloonGuests),"Passenger cars","",0,6,whole:true);
        yield return Cfg(page,nameof(Tuning.tourInterval),"Camera interval per tourist","s",4,24);
        yield return Cfg(page,nameof(Tuning.tourFlash),"Tourist flash intensity","",0,2);
        yield return Cfg(page, nameof(Tuning.airPolice), "Police helicopters", "", 0, 6, whole: true);
        yield return Cfg(page, nameof(Tuning.airNews), "News helicopters", "", 0, 6, whole: true);
        yield return Cfg(page, nameof(Tuning.airZep), "Zeppelins", "", 0, 3, whole: true);
        yield return Cfg(page, nameof(Tuning.airPoliceHigh), "Police: height", "m", 36, 110);
        yield return Cfg(page, nameof(Tuning.airNewsHigh), "News: height", "m", 36, 110);
        yield return Cfg(page, nameof(Tuning.airZepHigh), "Zeppelin: height", "m", 42, 120);
        yield return Cfg(page, nameof(Tuning.airPolicePace), "Police: speed", "m/s", 0, 30);
        yield return Cfg(page, nameof(Tuning.airNewsPace), "News: speed", "m/s", 0, 30);
        yield return Cfg(page, nameof(Tuning.photoTime), "Photo stays", "s", 1, 30);
        yield return Cfg(page, nameof(Tuning.cityPictureLight), "Photo and banner brightness", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.airZepPace), "Zeppelin: speed", "m/s", 0, 15);
        yield return Cfg(page, nameof(Tuning.airRoute), "Wide ring above the towers", "", 0, 1, whole: true);
        yield return Cfg(page, nameof(Tuning.airRotor), "Rotor speed", "°/s", 0, 2500);
        yield return Cfg(page, nameof(Tuning.airLight), "Searchlight", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.airBlink), "Blue and position lights", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.airNoise), "Aircraft volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.airHear), "Aircraft heard within", "m", 20, 200);
        yield return Cfg(page, nameof(Tuning.airAdTime), "Zeppelin: advert changes every", "s", 1, 60);
    }

    const int AirPolice = 0, AirNews = 1, AirZep = 2;
    static readonly Vector3 HeliHubAt = new Vector3(0, 2.72f, -.1f),
        HeliTailAt = new Vector3(.16f, 1.98f, -4.1f),
        LightAt = new Vector3(0, .5f, 1.3f),
        CameraAt = new Vector3(0, .5f, 1.42f);
    static readonly string[] ZepAds = { "zepAdA", "zepAdB", "zepAdC" };

    Vector3 airWay = new Vector3(60, 150, 40); // Weg je Art auf ihrer Route (m), siehe Moment
    readonly float[] airCalled = new float[3]; // clock, bis zu der ein gerufenes Luftfahrzeug bleibt

    int AirCount(int kind)
    {
        int count = Mathf.Clamp(Whole(kind == AirPolice ? cfg.airPolice : kind == AirNews ? cfg.airNews : cfg.airZep), 0, kind == AirZep ? 3 : 6);
        return clock < airCalled[kind] && airCalled[kind] - clock < 90 ? Mathf.Max(1, count) : count;
    }

    /// <summary>Breite, Anfang und Ende des Ovals in Stadtmaßen.</summary>
    (float lane, float from, float to) AirOval(int kind) =>
        cfg.airRoute >= .5f
            ? (kind == AirZep ? 46 : 60 + 8 * kind, 40, 150)
            : kind == AirPolice ? (12, 20, 138)
            : kind == AirNews ? (15, 24, 134)
            : (14, 20, 140);

    float AirLength(int kind)
    {
        var (lane, from, to) = AirOval(kind);
        return 2 * (to - from) + 2 * Mathf.PI * lane;
    }

    /// <summary>Ort (a, Höhe, c in Stadtmaßen), Richtung und Schräglage auf der Route. Die Nachrichten fliegen andersherum.</summary>
    (Vector3 at, float turn, float roll) AirSpot(int kind, float way)
    {
        var (lane, from, to) = AirOval(kind);
        var (at, turn) = Oval(way, lane, from, to);
        float ease = kind == AirZep ? 9 : 5,
            bend = Mathf.DeltaAngle(Oval(way - ease, lane, from, to).turn, Oval(way + ease, lane, from, to).turn);
        // Die Mitte der Richtungen davor und dahinter dreht weich in die Kurve hinein
        turn = Oval(way - ease, lane, from, to).turn + .5f * bend;
        float high = AirHigh(kind);
        high += (kind == AirZep ? .5f : .3f) * Sin(clock * (kind == AirZep ? .5f : 1.1f) + kind);
        float side = kind == AirNews ? -1 : 1;
        return (new Vector3(side * at.x, high, at.y), side * turn, -side * Mathf.Clamp(bend * (kind == AirZep ? .06f : .3f), -16, 16));
    }

    /// <summary>Flughöhe. Jede Art bleibt über der darunter, denn ihre Wege kreuzen sich.</summary>
    float AirHigh(int kind)
    {
        float high = kind == AirPolice ? cfg.airPoliceHigh : kind == AirNews ? cfg.airNewsHigh : cfg.airZepHigh;
        if (cfg.airRoute >= .5f)
            high = Max(high, 78);
        if (cfg.balloonTours>.5f) high=Max(high,cfg.balloonHeight+35);
        return kind == AirPolice ? high : Max(high, AirHigh(kind - 1) + (kind == AirNews ? 9 : 13));
    }

    void TickCityAir(float dt)
    {
        tourPhase=Mathf.Repeat(tourPhase+cfg.balloonSpeed*dt/48,2*Mathf.PI);
        airWay.x = Mathf.Repeat(airWay.x + cfg.airPolicePace * dt, AirLength(AirPolice));
        airWay.y = Mathf.Repeat(airWay.y + cfg.airNewsPace * dt, AirLength(AirNews));
        airWay.z = Mathf.Repeat(airWay.z + cfg.airZepPace * dt, AirLength(AirZep));
    }

    /// <summary>Ruft ein Luftfahrzeug herbei: Es setzt kurz vor dem Motorrad auf seiner Route ein.</summary>
    void CallAir(int kind)
    {
        Vector2 me = BikeInCity;
        float length = AirLength(kind),
            best = 0,
            near = float.MaxValue;
        for (float way = 0; way < length; way += 2)
        {
            Vector3 at = AirSpot(kind, way).at;
            float gap = Sq(at.x - me.x) + Sq(at.z - me.y);
            if (gap < near)
                (best, near) = (way, gap);
        }
        float pace = kind == AirPolice ? cfg.airPolicePace : kind == AirNews ? cfg.airNewsPace : cfg.airZepPace;
        airWay[kind] = Mathf.Repeat(best - Mathf.Clamp(5 * pace, 15, 45), length);
        airCalled[kind] = clock + 60;
    }

    float AirWayOf(int kind, int number) => airWay[kind] + AirLength(kind) * number / Mathf.Max(1, AirCount(kind));

    /// <summary>Einmal je Bild: Rotoren und Propeller, je Art das nächste Luftfahrzeug.</summary>
    void MixCityAir(float dt)
    {
        for (int kind = 0; kind < 3; kind++)
        {
            Vector3 best = Vector3.zero;
            float near = float.MaxValue;
            for (int i = 0; i < AirCount(kind); i++)
            {
                Vector3 at = CityFlight(kind,i).at;
                Vector3 world = CarFloor + CitySpot(at.x, at.z, at.y);
                float gap = (world - viewCamera.transform.position).sqrMagnitude;
                if (gap < near)
                    (best, near) = (world, gap);
            }
            CityHum(HumPolice + kind, kind == AirZep ? "cityZep" : "cityRotor", best, near < float.MaxValue ? cfg.airNoise * effects * (kind == AirZep ? .6f : 1) : 0,
                kind == AirNews ? 1.12f : 1, cfg.airHear, dt);
        }
    }

    (Vector3 at,float turn,float roll) CityFlight(int kind,int index)
    {
        float way=AirWayOf(kind,index);
        var pose=AirSpot(kind,way);
        if(cfg.airWaves<.5f || index==0) return pose;
        float rate=2*Mathf.PI*(2+index%3)/AirLength(kind);
        float a=rate*way+kind;
        float amp=kind==AirZep?1.2f:cfg.airWaves>1.5f?4:2;
        pose.at.x+=amp*Sin(a);
        pose.at.y+=(mild?.25f:1)*1.3f*Cos(a*2);
        float yaw=pose.turn*Mathf.Deg2Rad;
        pose.turn=Atan2(Sin(yaw)+rate*amp*Cos(a),Cos(yaw))*Mathf.Rad2Deg;
        pose.roll+=mild?0:amp*Sin(a)*1.6f;
        return pose;
    }

    float tourPhase=2.65f;
    void DrawTour(Vector3 floor)
    {
        float a=tourPhase, s=CityScale;
        var basket=floor+CitySpot(11*Sin(a),85+48*Cos(a),cfg.balloonHeight+(mild?0:.65f*Sin(3*a)));
        var turn=Quaternion.Euler(0,180+22*Sin(2*a),0);
        Vector3 globe=basket+Vector3.up*(18.15f*s);
        ExtraPiece("eyeEnvelope",globe,turn*Quaternion.Euler(13,0,0),Vector3.one*s);
        ExtraPiece("eyeGondola",basket,turn,Vector3.one*s);
        VehicleBox("eyeGondola",9000,basket,turn,s);
        VehicleBox("eyeEnvelope",9001,globe,turn,s);
        int count=Mathf.Clamp(Whole(cfg.balloonGuests),0,6);
        for(int i=0;i<count;i++)
        {
            float heading=turn.eulerAngles.y+360f*i/count;
            Quaternion outwards=Quaternion.Euler(0,heading,0);
            Vector3 at=basket+outwards*Vector3.forward*(3.25f*s);
            float cycle=Mathf.Repeat(clock/Max(4,cfg.tourInterval)+i/(float)count,1);
            Vector3 landmark=basket+outwards*new Vector3(12*Sin(2*Mathf.PI*cycle+i),-cfg.balloonHeight,31)*s;
            float size=Min(s,cfg.vehicleScale);
            Matrix4x4 car=DrawLiveCar(RichCars[i%3],at,heading,.8f,9010+i,landmark,0,0,size);
            Vector3 cameraAt=car.MultiplyPoint3x4(new Vector3(0,1.52f,0));
            Quaternion aim=Quaternion.LookRotation(landmark-cameraAt);
            ExtraPiece("tourCamera",cameraAt,aim,Vector3.one*size);
            if(flashes && !mild && cfg.tourFlash>0 && cycle*cfg.tourInterval<.16f)
            {
                float power=cfg.tourFlash*Sq(1-cycle*cfg.tourInterval/.16f);
                Vector3 bulb=cameraAt+aim*new Vector3(-.29f,.54f,.17f)*size;
                DrawGlow(bulb,5*s,power*2,new Color(.83f,.93f,1));
                DrawGlow(bulb,1.4f*s,power*4,Color.white);
            }
        }
    }

    void DrawCityAir(Vector3 floor)
    {
        if(cfg.balloonTours>.5f) DrawTour(floor);
        Vector3 me = floor + bikeAt + Vector3.up;
        for (int kind = 0; kind < 3; kind++)
            for (int i = 0; i < AirCount(kind); i++)
            {
                var (spot, turn, roll) = CityFlight(kind,i);
                Vector3 at = floor + CitySpot(spot.x, spot.z, spot.y);
                if (CityFade(Dist(at.x-cx,at.z-cz),cfg.trafficReach)<=0) continue;
                if (kind == AirZep)
                    DrawZeppelin(at, turn, roll, me,i);
                else
                    DrawCityHeli(kind, i, at, turn, roll, me);
            }
    }

    void DrawCityHeli(int kind, int number, Vector3 at, float turn, float roll, Vector3 me)
    {
        bool police = kind == AirPolice;
        float pace = police ? cfg.airPolicePace : cfg.airNewsPace;
        Matrix4x4 body = DrawLiveCar(police ? "policeHeli" : "newsHeli", at, turn, .1f, 480 + 6 * kind + number, me, 0, -Min(9, .6f * pace), 0, roll);
        float spin = Mathf.Repeat(clock * cfg.airRotor, 360);
        Piece("heliRotor", body * Matrix4x4.TRS(HeliHubAt, Quaternion.Euler(0, spin, 0), Vector3.one));
        Piece("heliTail", body * Matrix4x4.TRS(HeliTailAt, Quaternion.Euler(Mathf.Repeat(clock * cfg.airRotor * 1.7f, 360), 0, 0), Vector3.one));
        float beat = clock * 1.6f + number * .5f;
        bool first = Mathf.Repeat(beat, 1) < .5f;
        if (!police)
        {
            // Die Kamera filmt das Motorrad
            Vector3 joint = body.MultiplyPoint3x4(CameraAt);
            Piece("newsCamera", Matrix4x4.TRS(joint, Quaternion.LookRotation(me - joint), Vector3.one * cfg.vehicleScale));
            for (int s = -1; s <= 1; s += 2)
                DrawGlow(body.MultiplyPoint3x4(new Vector3(.95f * s, .5f, 0)), .9f, cfg.airBlink * (flashes ? (first == s > 0 ? .8f : .1f) : .35f), s > 0 ? new Color(.3f, 1, .4f) : new Color(1, .2f, .15f));
            return;
        }
        for (int s = -1; s <= 1; s += 2)
            DrawGlow(body.MultiplyPoint3x4(new Vector3(.34f * s, 2.2f, .3f)), 2, cfg.airBlink * (flashes ? (first == s > 0 ? .95f : .1f) : .45f), new Color(.2f, .4f, 1));
        // Suchscheinwerfer: Er schwenkt über die Straße, in der Nähe erfasst er das Motorrad
        Vector3 lamp = body.MultiplyPoint3x4(LightAt),
            sweep = new Vector3(at.x, me.y - 1, at.z) + Quaternion.Euler(0, turn, 0) * new Vector3(9 * Sin(clock * .7f + number), 0, 14 + 6 * Sin(clock * .43f + 2));
        float hold = Smooth01(Sat((46 - Dist(me.x - at.x, me.z - at.z)) / 16));
        Vector3 aim = Vector3.Lerp(sweep, me + Vector3.down, hold);
        Piece("policeLight", Matrix4x4.TRS(lamp, Quaternion.LookRotation(aim - lamp), Vector3.one * cfg.vehicleScale));
        if (cfg.airLight <= 0)
            return;
        var white = new Color(.85f, .93f, 1);
        DrawGlow(lamp, 1.8f, .9f * cfg.airLight, white);
        // Dicht an der Lampe enge Schritte, weiter unten breite, sonst zerfällt der Kegel in Punkte
        const int Steps = 26;
        for (int k = 1; k <= Steps; k++)
        {
            float t = Mathf.Pow(k / (Steps + 1f), 1.6f);
            Vector3 spot = Vector3.Lerp(lamp, aim, t);
            DrawGlow(spot, Min(1.5f + 6.5f * t, 1.8f * (spot.y - aim.y)), cfg.airLight * (.13f - .08f * t), white);
        }
        DrawFloorGlow(aim + Vector3.up * .05f, 9, .45f * cfg.airLight, white);
    }

    void DrawZeppelin(Vector3 at, float turn, float roll, Vector3 me,int number)
    {
        Matrix4x4 body = DrawLiveCar("zeppelin", at, turn, .4f, 495+number, me, 0, 1.5f * Sin(clock * .3f), 0, roll);
        PicturePiece(ZepAds[(number+Whole(clock / Max(.5f, cfg.airAdTime))) % 3], body);
        float spin = Mathf.Repeat(clock * cfg.airRotor * .45f, 360);
        for (int s = -1; s <= 1; s += 2)
        {
            Piece("zepProp", body * Matrix4x4.TRS(new Vector3(2.55f * s, -2.55f, -1.62f), Quaternion.Euler(0, 0, s * spin), Vector3.one));
            DrawGlow(body.MultiplyPoint3x4(new Vector3(3.3f * s, -.2f, 0)), 1.6f, cfg.airBlink * (flashes ? .7f * Sat(Sin(clock * 3 + s)) : .3f), s > 0 ? new Color(.3f, 1, .4f) : new Color(1, .2f, .15f));
        }
    }
}

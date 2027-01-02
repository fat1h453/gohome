using System.Collections.Generic;
using UnityEngine;

// Hub der Stadt: Kreuzung mit Parkbuchten, Straßen zu Aufzug, Flughafen und Arena, Laternen, Wegweiser, geparkte Wagen,
// das Schild am Aufzug und die vom Türsteher verprügelten Schrottwagen daneben. Maße: mds/STADTPLAN.md, Modelle:
// Blender/build_hub.py, Schrift: World/Fernlicht.CityText.cs. Reine Kulisse ohne Rand-Aufrufe. Regler: Debug-Seite "City Hub".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float avenueLevels=4;
        public float cityWide = 44; // m, halbe Breite bis zum Gehweg
        public float hubDeep = 44; // m entlang der Allee
        public float hubParked = 8;
        public float hubLampGlow = .9f;
        public float hubLampSize = 2; // m
        public float signTextLight = .75f; // Helligkeit der Schrift
        public float signTextSize = 1;
        public float signHalo = .25f; // Lichtschein um die Tafeln
        public float liftSignAway = 4.9f; // m neben dem Türsteher
        public float liftSignHigh = 1; // Streckung in der Höhe
        public float liftSignGlow = .5f;
        public float beatCount = 4;
        public float beatShake = 1;
        public float beatEvery = 5; // s zwischen zwei Jammerlauten
        public float beatVolume = .5f;
        public float beatReach = 30; // m
    }

    IEnumerable<Tool> HubTools()
    {
        const string page = "City Hub";
        yield return Cfg(page, nameof(Tuning.cityWide), "City: half width", "m", 44, 56);
        yield return Cfg(page, nameof(Tuning.hubDeep), "Hub: size along the avenue", "m", 38, 46);
        yield return Cfg(page, nameof(Tuning.hubParked), "Hub: parked cars", "", 0, 16, whole: true);
        yield return Cfg(page, nameof(Tuning.avenueLevels), "Arena road parking levels", "", 2, 6, whole:true);
        yield return Cfg(page, nameof(Tuning.hubLampGlow), "Road lamps: brightness", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.hubLampSize), "Road lamps: glow size", "m", .2f, 5);
        yield return Cfg(page, nameof(Tuning.signTextLight), "Signposts: text brightness", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.signTextSize), "Signposts: text size", "x", .4f, 1.2f);
        yield return Cfg(page, nameof(Tuning.signHalo), "Signposts: glow", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.liftSignAway), "Elevator sign: distance", "m", 4.4f, 5.1f);
        yield return Cfg(page, nameof(Tuning.liftSignHigh), "Elevator sign: height", "x", .85f, 1.4f);
        yield return Cfg(page, nameof(Tuning.liftSignGlow), "Elevator sign: brightness", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.beatCount), "Beaten cars", "", 0, 4, whole: true);
        yield return Cfg(page, nameof(Tuning.beatShake), "Beaten cars: trembling", "x", 0, 3);
        yield return Cfg(page, nameof(Tuning.beatEvery), "Beaten cars: whimper every", "s", 1, 30);
        yield return Cfg(page, nameof(Tuning.beatVolume), "Beaten cars: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.beatReach), "Beaten cars: heard within", "m", 5, 80);
        yield return Cfg(page, nameof(Tuning.errandHub), "Car trips: parking at the hub", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandHome), "Car trips: villa garage", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandAir), "Car trips: airport", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandArena), "Car trips: arena road", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.errandYield), "Cars wait at the avenue up to", "s", 1, 15);
    }

    const float HubC = 96, // Mitte des Hubs auf der Allee
        HubHalf = 27, // halbe Breite quer zur Allee
        SideRoad = 22, // Aufzug- und Flughafenstraße
        RoadHalf = 4.5f,
        RoadRise = .03f; // Fahrbahnen liegen so weit über dem Boden

    /// <summary>So weit sind die Häuserzeilen über die gebaute Breite hinausgeschoben.</summary>
    float RowShift => Mathf.Clamp(cfg.cityWide, 44, 56) - 44;

    /// <summary>Befahrbar bis zu diesem Abstand von der Mitte.</summary>
    float CityEdge => 43.4f + RowShift;

    float HubScale => Mathf.Clamp(cfg.hubDeep, 38, 46) / 44;
    float HubEnd => 22 * HubScale;

    /// <summary>Stelle im Hub entlang der Allee, gebaut für 44 m.</summary>
    float HubAt(float c) => HubC + (c - HubC) * HubScale;

    // Fahrbelag aus build_hub.py. CityRise enthält zusätzlich Plätze und Marmorränder.
    bool CityAsphalt(Vector2 p)
    {
        float x0=Abs(p.x), z0=Abs(p.y-HubC);
        if (x0<6) return true;
        if (z0<=HubEnd)
        {
            if (x0<=8.3f || Abs(x0-SideRoad)<=RoadHalf) return true;
            if (x0<=HubHalf && z0<=RoadHalf*HubScale) return true;
        }
        const float asphaltHalf=4.25f; // danach beginnt das goldene Bordband
        if (x0>=HubHalf && p.x>=BowlX+44 && p.x<=44+RowShift && z0<=asphaltHalf) return true;
        if (p.y>HubC+HubEnd && p.y<=(p.x<0 ? 244 : 184) && Abs(x0-SideRoad)<=asphaltHalf) return true;
        float radius=TrackLocal(p).sqrMagnitude;
        return radius>=Sq(TrackInner) && radius<=44*44;
    }

    /// <summary>Höhe der Fahrbahn über dem Stadtboden (Stadtmaß), am Rand abgeschrägt.</summary>
    float CityRise(float a, float c)
    {
        float s = RowShift,
            in_ = -1;
        void Slab(float a0, float a1, float c0, float c1) =>
            in_ = Max(in_, Min(Min(a - a0, a1 - a), Min(c - c0, c1 - c)));
        Slab(-HubHalf, HubHalf, HubC - HubEnd, HubC + HubEnd);
        Slab(-97 - s, 44 + s, HubC - RoadHalf, HubC + RoadHalf);
        Slab(SideRoad - RoadHalf, SideRoad + RoadHalf, HubC, 184.2f);
        Slab(SideRoad - 5.5f, SideRoad + 5.5f, 184, 191);
        Slab(-SideRoad - RoadHalf, -SideRoad + RoadHalf, HubC, 245);
        Slab(28.7f, 40.5f, 56.5f, 72.5f); // Tankstelle
        Slab(30.2f, 40.8f, 75.6f, 86.3f); // Fotostand
        Slab(-43, -31.8f, 15.1f, 23.9f); // Espressobar
        return RoadRise * Sat(in_ / .3f);
    }

    /// <summary>Stelle der Straßenfahrzeuge mit der Höhe der Fahrbahn.</summary>
    Vector3 RoadSpot(float a, float c, float high = 0) => CitySpot(a, c, high > -.02f && high < RoadRise ? Max(high, CityRise(a, c)) : high);

    // ---------------------------------------------------------------- Plätze

    /// <summary>Laternen: Ort und Richtung des Arms.</summary>
    static readonly Vector3[] RoadLamps =
    {
        new Vector3(17, 122, 0), new Vector3(27.1f, 136, 180), new Vector3(17, 150, 0), new Vector3(27.1f, 164, 180), new Vector3(17, 178, 0),
        new Vector3(-17, 122, 180), new Vector3(-27.1f, 136, 0), new Vector3(-17, 164, 180), new Vector3(-27.1f, 178, 0), new Vector3(-17, 192, 180),
        new Vector3(-27.1f, 206, 0), new Vector3(-17, 220, 180), new Vector3(-27.1f, 234, 0),
        new Vector3(-36, 101.1f, 90), new Vector3(-50, 90.9f, -90), new Vector3(-64, 101.1f, 90), new Vector3(-78, 90.9f, -90), new Vector3(36, 101.1f, 90),
    };

    /// <summary>Mitten der Parkbuchten je Reihe. Die mittlere bleibt für ankommende Wagen frei.</summary>
    static readonly float[] BayRows = { 76.6f, 79.8f, 83, 86.2f, 89.4f, 103.1f, 106.3f, 109.5f, 112.7f, 115.9f };
    static readonly int[] BayOrder = { 0, 13, 6, 9, 15, 4, 11, 2, 8, 5, 3, 14, 1, 10, 7, 12 };
    const float BaySide = 13.75f;

    int ParkedCount => Mathf.Clamp(Whole(cfg.hubParked), 0, BayOrder.Length);

    /// <summary>Platz des geparkten Wagens i, bunt über die 16 belegbaren Buchten verteilt.</summary>
    Vector2 BaySpot(int i)
    {
        int slot = BayOrder[i],
            row = slot % 8;
        row += row >= 6 ? 2 : row >= 2 ? 1 : 0; // Bucht 2 und 7 sind die freien
        return new Vector2(slot < 8 ? BaySide : -BaySide, HubAt(BayRows[row]));
    }

    static readonly Vector3[] BeatenSpots = // a, c, Drehung
    {
        new Vector3(30.5f, 193.5f, 247),
        new Vector3(35.1f, 191.8f, 262),
        new Vector3(31.6f, 198.2f, 226),
        new Vector3(35.4f, 197.4f, 240),
    };
    static readonly string[] BeatenModels = { "beatCar", "beatLittle", "beatVan", "beatCar" };

    int BeatenCount => Mathf.Clamp(Whole(cfg.beatCount), 0, BeatenSpots.Length);

    Vector2 LiftSignSpot => new Vector2(ShaftSpot.x - Mathf.Clamp(cfg.liftSignAway, 4.4f, 5.1f), 186.2f);

    /// <summary>Feste Teile von Hub, Straßen und Aufzugecke. round: halbe Breite des Motorrads.</summary>
    void HubSolids(ref float a, ref float c, float round)
    {
        float s = RowShift;
        for (int i = 0; i < ParkedCount; i++)
            CityBox(ref a, ref c, BaySpot(i).x, BaySpot(i).y, 2.25f, 1, round);
        foreach (Vector3 lamp in RoadLamps)
            CityBox(ref a, ref c, lamp.x, lamp.y, .2f, .2f, round);
        for (int side = -1; side <= 1; side += 2)
            CityBox(ref a, ref c, 9.6f * side, 76, .25f, .25f, round);
        for (int i = 0; i < HubPosts.Length; i++)
            CityBox(ref a, ref c, HubPosts[i].x, HubPosts[i].y, .2f, .2f, round);
        CityBox(ref a, ref c, LiftSignSpot.x, LiftSignSpot.y, .15f, .15f, round);
        for (int i = 0; i < BeatenCount; i++)
            CityBox(ref a, ref c, BeatenSpots[i].x, BeatenSpots[i].y, 1.75f, 1.7f, round);
        CityBox(ref a, ref c, 25, 202, 8, Thick, round); // Hecke hinter dem Aufzug
        CityBox(ref a, ref c, 46.4f + s, 124.6f, 5.6f, 1.8f, round); // Aufzug am Appartement
    }

    /// <summary>Hält einen Punkt in der Stadt: zwischen den Häusern, auf der Arenastraße und in der Nische gegenüber.</summary>
    void CityBounds(ref float a, ref float c, float round, float height)
    {
        if (a < BowlX + 49 && (a < BowlX + 44 || Abs(c-HubC)<6))
        {
            RaceBounds(ref a,ref c,round,height);
            return;
        }
        float s = RowShift,
            edge = CityEdge - round;
        // Lücke in den Häuserzeilen, hinter der Stadt der schmalere Damm
        static void Wall(float from, float half, ref float x, ref float z)
        {
            float over = Abs(x) - from,
                aside = Abs(z - HubC) - half;
            if (over <= 0 || aside <= 0)
                return;
            if (over < aside)
                x = Mathf.Sign(x) * from;
            else
                z = HubC + Mathf.Sign(z - HubC) * half;
        }
        if (a > 0)
            a = Min(a, 58.6f + s - round);
        else
            a = Max(a, -92.6f - s + round);
        Wall(edge, 7.8f - round, ref a, ref c);
        if (a < 0)
            Wall(82 + s, 5.2f - round, ref a, ref c);
    }

    // ---------------------------------------------------------------- Ablauf

    float beatWait = 2;
    int beatTurn;

    void HubClips()
    {
        clips["carWhine"] = MakeClip("carWhine", 1.1f, t =>
        {
            // Zwei abfallende Jauler mit Zittern
            float u = t < .6f ? t / .6f : (t - .6f) / .5f,
                hz = (t < .6f ? 560 : 470) - 190 * u;
            return .28f * Mathf.Sin(6.2831853f * hz * t) * Mathf.Sin(Mathf.PI * u) * (.65f + .35f * Mathf.Sin(6.2831853f * 11 * t));
        });
    }

    void TickHub(Vector2 me, float dt)
    {
        beatWait -= dt;
        if (beatWait > 0 || BeatenCount == 0)
            return;
        beatWait = Max(.5f, cfg.beatEvery) * (.7f + .6f * Scatter(++beatTurn * 5));
        Vector3 spot = BeatenSpots[beatTurn % BeatenCount];
        if (onDeck || (new Vector2(spot.x, spot.y) - me).magnitude * CityScale > cfg.beatReach)
            return;
        Vector3 at = CarFloor + CitySpot(spot.x, spot.y, 1);
        SoundAt("carWhine", cfg.beatVolume, at.x, at.y, at.z, .85f + .3f * Scatter(beatTurn * 3));
        beatCry = clock + 1.1f;
    }

    float beatCry; // bis dahin jammert der Wagen beatTurn

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Gerades Straßenstück aus Kacheln zu 12 m, in Richtung turn.</summary>
    void DrawRoad(Vector3 floor, float a, float c, float turn, float length)
    {
        int count = Mathf.Max(1, Mathf.RoundToInt(length / 12));
        float each = length / count;
        Vector2 way = new Vector2(Sin(turn * Mathf.Deg2Rad), Cos(turn * Mathf.Deg2Rad));
        for (int i = 0; i < count; i++)
            ExtraPiece("cityRoad", floor + CitySpot(a + way.x * each * i, c + way.y * each * i), Quaternion.Euler(0, turn, 0), new Vector3(1, 1, each / 12) * CityScale);
    }

    static readonly Vector3[] HubPosts = // a, c, Drehung
    {
        new Vector3(-29, 103.3f, 90),
        new Vector3(-27.9f, 119.4f, 180),
        new Vector3(28.2f, 119.8f, 180),
        new Vector3(9.6f, 164, 180),
    };
    static readonly string[] HubPostTexts = { "sign.arena", "sign.airport", "sign.lift", "sign.palace" };

    Matrix4x4 CityPose(Vector3 floor, float a, float c, float high, float turn) =>
        Matrix4x4.TRS(floor + CitySpot(a, c, high), Quaternion.Euler(0, turn, 0), Vector3.one * CityScale);

    /// <summary>Text mit Pfeil davor oder dahinter, leer bleibt leer.</summary>
    string SignWay(string key, string before, string after = "")
    {
        string text = Txt(key);
        return Blank(text) ? text : before + text + after;
    }

    // Die Mauerkante der Zeilen beginnt 7,8 m ab der Straßenmitte.
    void DrawArenaFrontages(Vector3 floor)
    {
        if (CityFade((BikeInCity - new Vector2(-70-RowShift, HubC)).magnitude * CityScale, cfg.cityView) <= 0) return;
        float x0=-70-RowShift;
        for(int side=-1;side<=1;side+=2)
        {
            float z0=HubC+side*10.35f;
            float top=Whole(cfg.avenueLevels)*3.2f+.25f;
            for(int col=-2;col<=2;col++)
                RacePart("raceDark",floor,x0+col*4.9f,z0+side*2,top*.5f,.38f,top,.45f);
            for(int level=0;level<=Whole(cfg.avenueLevels);level++)
            {
                float y0=.25f+level*3.2f;
                RacePart("raceDark",floor,x0,z0,y0-.15f,20,.3f,5);
                RacePart(side<0?"raceMint":"raceGold",floor,x0,z0-side*2.5f,y0-.12f,20,.14f,.09f);
                if(level==Whole(cfg.avenueLevels)) break;
                for(int j=0;j<7;j++)
                {
                    int seed=level*7+j;
                    Vector3 at=floor+CitySpot(x0+(j-3)*2.72f,z0-side*.3f,y0);
                    if(!InView(at.x,at.z,4)) continue;
                    float yaw0=side>0?180:0;
                    string car=RichCars[seed%3];
                    if((viewCamera.transform.position-at).sqrMagnitude<Sq(cfg.carDetail))
                        DrawLiveCar(car,at,yaw0,.8f,12300+side*100+seed,floor+bikeAt,0,0,.68f*CityScale);
                    else ExtraPiece(car,at,Quaternion.Euler(0,yaw0,0),Vector3.one*(.68f*CityScale));
                }
            }
        }
    }

    void DrawHub(Vector3 floor)
    {
        float s = RowShift;
        ExtraPiece("hubPlaza", floor + CitySpot(0, HubC), Quaternion.identity, new Vector3(1, 1, HubScale) * CityScale);
        DrawRoad(floor, SideRoad, HubC + HubEnd, 0, 184 - HubC - HubEnd);
        CityPiece("liftCourt", floor, SideRoad, 187.5f, 0, 0);
        DrawRoad(floor, -SideRoad, HubC + HubEnd, 0, 244 - HubC - HubEnd);
        DrawRoad(floor, -HubHalf, HubC, -90, 55 + s);
        DrawRoad(floor, HubHalf, HubC, 90, 17 + s);
        CityPiece("arenaRoad", floor, -82 - s, HubC, 0, -90);
        DrawArenaFrontages(floor);
        DrawArena(floor);

        var tint = new Color(cfg.lampRed, cfg.lampGreen, cfg.lampBlue);
        foreach (Vector3 lamp in RoadLamps)
        {
            Vector3 at = floor + CitySpot(lamp.x, lamp.y);
            float away = Dist(at.x - cx, at.z - cz);
            if (!InView(at.x, at.z, 4) || CityFade(away, cfg.postReach) <= 0)
                continue;
            CityPiece("cityLamp", floor, lamp.x, lamp.y, 0, lamp.z);
            float power = cfg.hubLampGlow * CityFade(away, cfg.lampView * cfg.lightReach);
            if (power > 0)
                DrawGlow(CityPose(floor, lamp.x, lamp.y, 0, lamp.z).MultiplyPoint3x4(new Vector3(1.4f, 4.6f, 0)), cfg.hubLampSize, power, tint);
        }
        DrawSignposts(floor);
        for (int i = 0; i < ParkedCount; i++)
        {
            Vector2 bay = BaySpot(i);
            CityCar(MixedCar(i), floor, bay.x, bay.y, RoadRise, bay.x > 0 ? -90 : 90, 520 + i);
        }
    }

    void DrawSignposts(Vector3 floor)
    {
        var gold = new Color(1, .85f, .5f);
        Vector3 sign = floor+CitySpot(0,76);
        if (CityFade(Dist(sign.x-cx,sign.z-cz),cfg.boardReach)>0)
        {
            CityPiece("hubGantry", floor, 0, 76, 0, 180);
            Matrix4x4 gantry = CityPose(floor, 0, 76, 0, 180);
            for (int i = 0; i < 4; i++)
            {
                var board = new Vector3(6.9f - 4.6f * i, 6.6f, .18f);
                string text = i switch
                {
                    0 => SignWay("sign.arena", "< "),
                    1 => SignWay("sign.airport", "< "),
                    2 => SignWay("sign.palace", "^ "),
                    _ => SignWay("sign.lift", "", " >"),
                };
                SignText(text, gantry * Matrix4x4.Translate(board), 3.9f, .68f, cfg.signTextSize); // gleich große Schrift auf allen Tafeln
                if (cfg.signHalo > 0)
                    DrawGlow(gantry.MultiplyPoint3x4(board + new Vector3(0, 0, .3f)), 3.4f, cfg.signHalo * .6f, gold);
            }
        }
        for (int i = 0; i < HubPosts.Length; i++)
        {
            Vector3 post = HubPosts[i];
            Vector3 at = floor + CitySpot(post.x, post.y);
            if (!InView(at.x, at.z, 3) || CityFade(Dist(at.x-cx,at.z-cz), cfg.boardReach) <= 0)
                continue;
            CityPiece("hubSign", floor, post.x, post.y, 0, post.z);
            SignText(SignWay(HubPostTexts[i], "^ "), CityPose(floor, post.x, post.y, 2.7f, post.z) * Matrix4x4.Translate(new Vector3(0, 0, .12f)), 2.5f, .62f, cfg.signTextSize);
            SignText(SignWay("sign.hub", "^ "), CityPose(floor, post.x, post.y, 2.7f, post.z + 180) * Matrix4x4.Translate(new Vector3(0, 0, .12f)), 2.5f, .62f, cfg.signTextSize);
            if (cfg.signHalo > 0)
                DrawGlow(at + Vector3.up * (2.7f * CityScale), 2.2f, cfg.signHalo * .5f, gold);
        }
    }

    /// <summary>Leuchtschild neben dem Türsteher. Die Tafel schwebt am Kragarm über dem Straßenrand, unten steht nur der Mast.</summary>
    void DrawLiftSign(Vector3 floor)
    {
        Vector2 spot = LiftSignSpot;
        float high = Mathf.Clamp(cfg.liftSignHigh, .85f, 1.4f);
        Matrix4x4 pose = CityPose(floor, spot.x, spot.y, 0, 180) * Matrix4x4.Scale(new Vector3(1, high, 1));
        Piece("liftSign", pose);
        string text = Txt("sign.clean");
        SignText(text, pose * Matrix4x4.Translate(new Vector3(-1.5f, 3.45f, .11f)), 2.3f, .66f, cfg.signTextSize);
        SignText(text, pose * Matrix4x4.TRS(new Vector3(-1.5f, 3.45f, -.11f), Quaternion.Euler(0, 180, 0), Vector3.one), 2.3f, .66f, cfg.signTextSize);
        if (cfg.liftSignGlow > 0)
            for (int s = -1; s <= 1; s += 2)
                DrawGlow(pose.MultiplyPoint3x4(new Vector3(-1.5f + .7f * s, 3.8f, .4f)), 2.2f, cfg.liftSignGlow * (.5f + (mild ? 0 : .06f * Sin(clock * 2.1f))), new Color(.55f, .85f, 1));
    }

    /// <summary>Gelenk der hängenden Stoßstange je Modell.</summary>
    static Vector3 BumperAt(string model) =>
        model == "beatVan" ? new Vector3(.80f, .50f, 1.99f) : model == "beatLittle" ? new Vector3(.80f, .49f, 1.92f) : new Vector3(.76f, .48f, 1.82f);

    /// <summary>Verbeult, zitternd, den Blick auf den Türsteher gerichtet: Man sieht, wer das war.</summary>
    void DrawBeaten(Vector3 floor)
    {
        Vector3 fear = floor + CitySpot(BouncerSpot.x, BouncerSpot.y, 1.2f);
        float shake = cfg.beatShake * (mild ? .2f : 1);
        for (int i = 0; i < BeatenCount; i++)
        {
            Vector3 spot = BeatenSpots[i];
            string model = BeatenModels[i];
            Vector3 place = floor + CitySpot(spot.x, spot.y);
            if (!InView(place.x, place.z, 4))
                continue;
            bool cries = clock < beatCry && beatTurn % BeatenCount == i;
            // Zittern in Schüben, beim Jammern stärker
            float fit = shake * (.35f + .65f * Sat(Sin(clock * 1.3f + i * 2.1f) * 2)) * (cries ? 1.6f : 1);
            Vector3 at = place + new Vector3(.012f * Sin(clock * 47 + i), 0, .01f * Sin(clock * 53 + i * 2)) * fit;
            Matrix4x4 body = DrawLiveCar(model, at, spot.z + .5f * fit * Sin(clock * 41 + i * 3), -.35f, 560 + i, fear, 0, cries ? 2.5f * Sat((beatCry - clock) * 3) : 0);
            LiveBody face = BodyOf(model);
            float side = i % 2 == 0 ? 1 : -1;
            Piece("beatShiner", body * Matrix4x4.TRS(new Vector3(side * face.eye.x, face.eye.y, face.eye.z + EyeShift(face)), Quaternion.identity, Vector3.one * (face.size * cfg.carEyes)));
            Piece("beatBumper", body * Matrix4x4.TRS(BumperAt(model), Quaternion.Euler(0, 0, -2 - 2 * Sin(clock * 2.3f + i) - 2 * fit * Abs(Sin(clock * 23 + i))), Vector3.one));
        }
    }
}

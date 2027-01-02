using System;
using UnityEngine;

// Car Planet: das Motorrad mit lila Auge, Schranke und Polizeisperre, Schilder, Attraktionen, Flugplatz, Aufzug und die
// selbst erzeugten Klänge dazu. Modelle: Blender/build_planet.py, Lageplan: mds/STADTPLAN.md. Ablauf: Story/Fernlicht.PlanetStory.cs.
public sealed partial class Fernlicht
{
    static readonly Vector3 BikeEyeAt = new Vector3(0, 1.02f, .72f),
        MirrorAt = new Vector3(1.32f, 1.3f, 2.42f), // Spiegel am Arm des Kellner-Autos
        MonocleAt = new Vector3(.46f, 1.02f, 2.18f),
        HeliHub = new Vector3(0, 2.72f, -.1f);

    float wheelAngle;
    MaterialPropertyBlock lacquerBlock, irisBlock,
        ringBlock;

    // ---------------------------------------------------------------- Motorrad

    /// <summary>Drehung der Lenkergruppe um die Gabelachse, in Modellmaßen des Motorrads.</summary>
    Matrix4x4 SteerTurn
    {
        get
        {
            var axle = new Vector3(0, .345f, .8f);
            Vector3 axis = (new Vector3(0, 1.22f, .48f) - axle).normalized;
            return Matrix4x4.Translate(axle)
                * Matrix4x4.Rotate(Quaternion.AngleAxis(photoPending ? 36 : bikeSteerNow * cfg.rideBarAngle - (showClock>=0 ? cfg.washTurn*GlassAttention : 0), axis))
                * Matrix4x4.Translate(-axle);
        }
    }

    /// <summary>Iris und Ringkratzer bekommen ihre Farbe je Zeichenaufruf.</summary>
    MaterialPropertyBlock PlanetBlock(string id)
    {
        if (id is "bikeBody" or "bikeBody~" or "bikeSteer" or "bikeLid")
        {
            lacquerBlock ??= new MaterialPropertyBlock();
            lacquerBlock.SetFloat("_BikeFinish",BikeColour);
            return lacquerBlock;
        }
        if (id is "partyTilesA" or "partyTilesB")
            return TileBlock(id == "partyTilesB");
        if (id is "bikeIris" or "bikeIrisWide")
        {
            irisBlock ??= new MaterialPropertyBlock();
            irisBlock.SetColor("_CharacterTint", BikeEyeTint);
            return irisBlock;
        }
        if (!id.StartsWith("bikeRing", StringComparison.Ordinal))
            return null;
        ringBlock ??= new MaterialPropertyBlock();
        ringBlock.SetColor("_CharacterTint", Color.Lerp(new Color(.45f, .3f, .22f), Color.white, cfg.ringStrength));
        return ringBlock;
    }

    void Piece(string id, Matrix4x4 at)
    {
        parent = at;
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
    }

    /// <summary>Schmutz nach Stärke: Die Flecken liegen gemischt im Modell, gezeichnet wird der vordere Anteil.</summary>
    void Dirt(string id, Matrix4x4 at)
    {
        int part = Mathf.RoundToInt(Sat(cfg.dirtStrength) * DirtLeft * 10);
        if (part <= 0 || !meshes.TryGetValue(id, out Mesh whole))
            return;
        if (part < 10)
        {
            string key = id + "#" + part;
            if (!meshes.ContainsKey(key))
            {
                var some = Instantiate(whole);
                int[] all = whole.GetTriangles(0);
                var front = new int[all.Length * part / 10 / 24 * 24]; // ganze Flecken zu je 8 Dreiecken
                Array.Copy(all, front, front.Length);
                some.SetTriangles(front, 0);
                meshes[key] = some;
            }
            id = key;
        }
        Piece(id, at);
    }

    /// <summary>Lage der Lenkpartie samt gehobener oder hängender Schnauze.</summary>
    Matrix4x4 BikeSteerFrame => SteerOn(BikeFrame);

    Matrix4x4 SteerOn(Matrix4x4 body)
    {
        // Gedreht wird um die Vorderachse, so bleibt das Rad am Boden
        var axle = new Vector3(0, .345f, .8f);
        return body * SteerTurn * Matrix4x4.Translate(axle) * Matrix4x4.Rotate(Quaternion.Euler(-PrideNose, 0, 0)) * Matrix4x4.Translate(-axle);
    }

    // Die Haube bleibt auf ihrer Kugel. Die Mitte sinkt, die Seiten steigen an.
    Mesh browMesh;
    Vector3[] browRest, browBent;
    float browLast;
    void ShapeBikeLid(float angle)
    {
        if (!meshes.TryGetValue("bikeLid", out var lid)) return;
        if (browMesh != lid)
        {
            browMesh = lid;
            browRest = lid.vertices;
            browBent = new Vector3[browRest.Length];
            browLast = 0;
        }
        if (Mathf.Approximately(angle, browLast)) return;
        browLast = angle;
        for (int i = 0; i < browRest.Length; i++)
        {
            Vector3 p = browRest[i];
            float a = angle * Mathf.Deg2Rad * (.25f - 1.4f * Sat(Abs(p.x) / .218f));
            float c = Mathf.Cos(a), s = Sin(a);
            browBent[i] = new Vector3(p.x, c*p.y - s*p.z, s*p.y + c*p.z);
        }
        lid.vertices = browBent;
        lid.RecalculateNormals();
    }

    void DrawPlanetBike(Matrix4x4 body, Vector3 look)
    {
        float size = cfg.vehicleScale;
        Vector4 at = body.GetColumn(3);
        VehicleBox("bikeBody",898,(Vector3)at,body.rotation,size);
        if (!photoPending && Dist(at.x - cx, at.z - cz) > cfg.carDetail && meshes.ContainsKey("bikeBody~"))
        {
            Piece("bikeBody~", body);
            return;
        }
        Matrix4x4 steer = SteerOn(body),
            spin = Matrix4x4.Rotate(Quaternion.Euler(wheelAngle, 0, 0)),
            front = steer * Matrix4x4.Translate(new Vector3(0, .345f + WheelLift(.8f), .8f)) * spin,
            rear = body * Matrix4x4.Translate(new Vector3(0, .345f + WheelLift(-.8f), -.8f)) * spin;
        Piece("bikeBody", body);
        Piece("bikeSteer", steer);
        Piece("bikeWheel", front);
        Piece("bikeWheel", rear);
        if (cfg.ringStrength > 0)
        {
            Piece("bikeRing", body);
            Piece("bikeRingSteer", steer);
            Piece("bikeRingWheel", front);
            Piece("bikeRingWheel", rear);
        }
        Dirt("bikeDirt", body);
        Dirt("bikeDirtSteer", steer);
        Dirt("bikeDirtWheel", front);
        Dirt("bikeDirtWheel", rear);
        Rust("bikeDirt", body);
        Rust("bikeDirtSteer", steer);
        Rust("bikeDirtWheel", front);
        Rust("bikeDirtWheel", rear);

        // Ein Auge: folgt dem Blickziel, blinzelt, vor der Wäsche trüb gesenkt
        float shock = Max(BikeShock, WashAmazement);
        float eyes = .95f * Lerp(cfg.carEyes, cfg.petEyes, shock),
            every = Max(1, cfg.eyeBlink),
            beat = Mathf.Repeat(clock, every),
            blink = photoPending ? 0 : Sat(1 - Abs(beat - .12f) / .12f) * (1 - shock);
        Vector3 place = BikeEyeAt + Vector3.forward * (.1f * (eyes - .95f)),
            aim = steer.inverse.MultiplyPoint3x4(look) - place;
        float side = Mathf.Clamp(Mathf.Atan2(aim.x, Max(.1f, aim.z)) * Mathf.Rad2Deg, -34, 34),
            high = Mathf.Clamp(Mathf.Atan2(aim.y, Max(.4f, Dist(aim.x, aim.z))) * Mathf.Rad2Deg, -22, 26);
        if(Mounted && bike==Bike.City && GlassAttention>0)
        {
            Vector3 local=steer.inverse.MultiplyPoint3x4(GlassTarget)-place;
            side=Lerp(side,Mathf.Clamp(Atan2(local.x,local.z)*Mathf.Rad2Deg,-82,82),GlassAttention);
            high=Lerp(high,Mathf.Clamp(Atan2(local.y,Dist(local.x,local.z))*Mathf.Rad2Deg,-48,48),GlassAttention);
        }
        Matrix4x4 ball = steer * Matrix4x4.TRS(place, Quaternion.Euler(-high, side, 0), Vector3.one * eyes);
        Piece(shock > 0 ? "bikeEyeWide" : "bikeEyeball", ball);
        Piece(shock > 0 ? "bikeIrisWide" : "bikeIris", ball);
        float open = Lerp(PrideLid(), -80, shock);
        float polish = photoPending || dirtClean < 0 ? bikeClean : dirtClean;
        ShapeBikeLid(cfg.prideVAngle * Sat(polish) * (1 - blink) * (1 - shock));
        Piece("bikeLid", steer * Matrix4x4.TRS(place, Quaternion.Euler(Lerp(open, 70, blink), 0, 0), Vector3.one * eyes));
        DrawGlow(
            steer.MultiplyPoint3x4(place + Vector3.forward * (.16f * eyes)),
            .4f * size,
            cfg.eyeGlow * (1 - blink),
            BikeEyeTint
        );
    }

    // ---------------------------------------------------------------- Schranke und Polizei

    void DrawBarrier(Vector3 floor)
    {
        float wobble = barrierShake > 0 ? 5 * Sin(clock * 32) * barrierShake / Max(.1f, cfg.gateWobble) : 0;
        for (int s = -1; s <= 1; s += 2)
        {
            CityPiece("barrierPost", floor, 7.8f * s, GateLine, 0, 0);
            if (!barrierBroken)
                ExtraPiece("cityBarrier", floor + CitySpot(7.8f * s, GateLine, 1.1f), Quaternion.Euler(0, s > 0 ? 180 : 0, wobble), Vector3.one * CityScale);
            CityPiece("alarmLamp", floor, 8.6f * s, GateLine, 1.4f, barrierClock < cfg.alarmTime && barrierClock >= 0 ? clock * 360 : 0);
            if (barrierClock >= 0 && barrierClock < cfg.alarmTime)
                DrawGlow(floor + CitySpot(8.6f * s, GateLine, 1.8f), 3, flashes ? .25f + .7f * Sat(Sin(clock * 9 + s * 1.57f)) : .55f, new Color(1, .15f, .1f));
        }
        if (!barrierBroken)
            return;
        for (int i = 0; i < 16; i++)
        {
            float a = -7 + .93f * i,
                up = (2 + 4 * Scatter(i + 3)) * cfg.shardFly,
                ahead = (2 + 6 * Scatter(i + 17)) * cfg.shardFly,
                aside = (Scatter(i + 31) - .5f) * 4 * cfg.shardFly,
                land = (up + Sqrt(up * up + 2 * 9.81f * 1.05f)) / 9.81f,
                t = Min(barrierClock, land);
            var spot = CitySpot(a + aside * t, GateLine + ahead * t, Max(.06f, 1.1f + up * t - 4.9f * t * t));
            bool flies = barrierClock < land;
            ExtraPiece(
                "barrierShard",
                floor + spot,
                Quaternion.Euler(flies ? t * 500 * Scatter(i) : 0, i * 47 + t * 90, flies ? t * 300 : 0),
                Vector3.one * CityScale
            );
        }
    }

    void DrawPolice(Vector3 floor)
    {
        if (!barrierBroken || barrierClock < cfg.policeArrive)
            return;
        int count = Mathf.Clamp(Whole(cfg.policeCount), 2, 6);
        float come = Smooth01(Sat((barrierClock - cfg.policeArrive) / 2.5f));
        for (int i = 0; i < count; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float slot = side * (1.6f + 2.9f * (i / 2)),
                a = slot + side * (26 * (1 - come)+2.5f*Passage),
                row = i / 2 == 1 ? 5.6f : 6.8f;
            Vector3 at = floor + CitySpot(a, row);
            Vector3 look=Vector3.Lerp(floor+bikeAt+Vector3.up,at+new Vector3(side*7,4,6),
                Smooth01(Sat((Mathf.Repeat(clock+i,6)-1)*2)));
            DrawLiveCar(i % 3 == 2 ? "policeVan" : "policeCar", at, come < 1 ? -90 * side : side * (35 + 8 * Sin(clock * .5f + i)), .1f, 300 + i, look);
            float beat = flashes ? Sat(Sin(clock * 11 + i * 3.14159f)) : .5f;
            DrawGlow(at + Vector3.up * ((i % 3 == 2 ? 2.55f : 1.72f) * cfg.vehicleScale), 2.2f, cfg.blueLight * (.2f + .8f * beat), new Color(.2f, .4f, 1));
        }
        for (int i = -2; i <= 2; i++)
        {
            CityPiece("barricade", floor, 3.2f * i, 8.6f, -2*Passage, 0, come);
            CityPiece("barricade", floor, 3.2f * i, -7.5f, -2*Passage, 0, come);
        }
        ExtraPiece("policeTape", floor + CitySpot(-8, 8.9f, 1-2*Passage), Quaternion.identity, new Vector3(16 * come, 1, 1) * CityScale);
        for (int s = -1; s <= 1; s += 2)
            DrawLiveCar("policeVan", floor + CitySpot(3.4f * s, -10.5f), 90 * s, .1f, 320 + s, floor + CitySpot(12 * Sin(clock), -20, 1));
    }

    // ---------------------------------------------------------------- Orte

    static readonly string[] Signs = { "signNoWreck", "signNoYard", "signCleanOnly", "signLuxuryOnly" };

    static readonly float[] SignRows = { 14, 30, 46, 62, 120, 120, 136, 140 }; // entlang der Allee, der Hub bleibt frei

    static Vector2 SignSpot(int i) => new Vector2(i % 2 == 0 ? -10.2f : 10.2f, SignRows[i]);

    int SignCount => Mathf.Clamp(Whole(cfg.signCount), 0, 8);

    static readonly Vector2 CafeSpot = new Vector2(-37, 155),
        SalonSpot = new Vector2(-36, 111),
        CinemaSpot = new Vector2(-35, 196),
        GardenSpot = new Vector2(36, 150),
        WaiterSpot = new Vector2(-12.5f, 47);

    void CityBox(ref float a, ref float c, float x0, float z0, float halfX, float halfZ, float round) =>
        PushOut(ref a, ref c, x0, z0, halfX + round, halfZ + round);

    /// <summary>Feste Teile der neuen Orte. high: Höhe über dem Boden in Stadtmaßen.</summary>
    void PlanetSolids(ref float a, ref float c, float high, float round)
    {
        for (int i = 0; i < SignCount; i++)
            CityBox(ref a, ref c, SignSpot(i).x, SignSpot(i).y, .2f, .2f, round);
        if (cfg.cafeOn >= .5f)
            CityBox(ref a, ref c, CafeSpot.x, CafeSpot.y, 4, 5, round);
        if (cfg.salonOn >= .5f)
            CityBox(ref a, ref c, SalonSpot.x, SalonSpot.y, 4, 5, round);
        if (cfg.cinemaOn >= .5f)
            CityBox(ref a, ref c, CinemaSpot.x, CinemaSpot.y, 7.2f, .5f, round);
        if (showClock < 0)
            CityBox(ref a, ref c, WaiterSpot.x, WaiterSpot.y, 1.1f, 2.3f, round);
        // Der Pokalgarten: nur im Sprung über die Mauer
        if (high < .8f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                CityBox(ref a, ref c, GardenSpot.x, GardenSpot.y + 6 * s, 6.2f, .2f, round);
                CityBox(ref a, ref c, GardenSpot.x + 6 * s, GardenSpot.y, .2f, 6, round);
            }
        }
        CityBox(ref a, ref c, GardenSpot.x, GardenSpot.y, .7f, .7f, round);
        // Aufzug: Schacht und der Türsteher davor
        for (int s = -1; s <= 1; s += 2)
            CityBox(ref a, ref c, ShaftSpot.x + 2.45f * s, ShaftSpot.y, .15f, 2.5f, round * .3f);
        CityBox(ref a, ref c, ShaftSpot.x, ShaftSpot.y + 2.5f, 2.5f, .15f, round * .3f);
        // Geschlossen sperrt er die ganze Breite, zur Seite gerollt nur noch sich selbst
        CityBox(ref a, ref c, BouncerSpot.x, BouncerSpot.y, Lerp(2.6f, 1.3f, BouncerSlide), 2.2f, round);
        // Villa-Garagen
        for (int i = 0; i < Villas; i++)
            CityBox(ref a, ref c, VillaSpot(i).x, VillaSpot(i).y, 5, 3.5f, round);
        if (cfg.airDensity > 0)
        {
            var (plane, height, _) = Airliner();
            if (height < 1.5f)
                CityBox(ref a, ref c, plane.x, plane.y, 1.6f, 3.5f, round);
        }
        for (int i = 0; i < Helis; i++)
            if (HeliHigh(i) < 2)
                CityBox(ref a, ref c, HeliSpot(i).x, HeliSpot(i).y, 1.4f, 2.6f, round);
    }

    int Villas => Mathf.RoundToInt(3 * Sat(cfg.airDensity));
    int Helis => Mathf.RoundToInt(2 * Sat(cfg.airDensity));

    static Vector2 VillaSpot(int i) => new Vector2(38, 207.5f + 13.5f * i);

    static Vector2 HeliSpot(int i) => new Vector2(23, 262 + 22 * i);

    float HeliHigh(int i)
    {
        float p = Mathf.Repeat(clock / Max(8, cfg.airBeat) + .5f * i, 1);
        return 12 * Smooth01(Sat((p - .3f) * 5)) * (1 - Smooth01(Sat((p - .75f) * 5)));
    }

    /// <summary>Flugzeug: wartet, startet nach hinten, kommt von dort zurück. Liefert Platz, Höhe und Richtung.</summary>
    (Vector2 at, float high, float turn) Airliner()
    {
        float p = Mathf.Repeat(clock / Max(8, cfg.airBeat), 1);
        const float Bay = 256; // Bahn B, das Düsenflugzeug hat seine eigene
        if (p < .25f)
            return (new Vector2(RunwayB, Bay), 0, 0);
        if (p < .55f)
        {
            float k = (p - .25f) / .3f;
            return (new Vector2(RunwayB, Bay + 190 * k * k), 40 * Sq(Sat(k * 2 - .8f)), 0);
        }
        float back = Sat((p - .6f) / .4f),
            near = 1 - Sq(1 - back);
        return (new Vector2(RunwayB, Bay + 190 - 190 * near), 40 * Sq(Sat(1 - back * 1.6f)), back > .94f ? Mathf.LerpAngle(180, 0, (back - .94f) / .06f) : 180);
    }

    const float RunwayA = -34,
        RunwayB = -10;

    float attractionNext;
    int attractionTurn;

    void Attraction(Vector2 spot, string clip, float volume)
    {
        Vector3 at = CarFloor + CitySpot(spot.x, spot.y, 2);
        SoundAt(clip, volume, at.x, at.y, at.z);
    }

    void DrawPlanet(Vector3 floor)
    {
        float eye = (cz - floor.z - CityZ) / CityScale;
        DrawPolice(floor);
        for (int i = 0; i < SignCount; i++)
        {
            Vector2 s = SignSpot(i);
            CityPiece(Signs[i % 4], floor, s.x, s.y, 0, 180, cfg.signSize);
            DrawGlow(floor + CitySpot(s.x, s.y - .3f, 2 * cfg.signSize), 1.8f * cfg.signSize, cfg.signGlow, new Color(1, .93f, .8f));
        }
        DrawWaiter(floor);
        DrawAttractions(floor);

        // Pokalgarten hinter der Mauer
        for (int i = -1; i <= 1; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                CityPiece("jumpWall", floor, GardenSpot.x + 4 * i, GardenSpot.y + 6 * s, 0, 0);
                CityPiece("jumpWall", floor, GardenSpot.x + 6 * s, GardenSpot.y + 4 * i, 0, 90);
            }
        CityPiece("trophy", floor, GardenSpot.x, GardenSpot.y, 0, clock * 20);
        DrawGlow(floor + CitySpot(GardenSpot.x, GardenSpot.y, 2.8f), 2.5f, .35f + .15f * Sin(clock * 2), new Color(1, .85f, .35f));

        DrawLift(floor);
        DrawMirrors(floor);
        DrawDrone(floor);
        if (eye > 196 - SightRange(Sight.Building))
            DrawAirfield(floor);

        // Klänge der Attraktionen, reihum
        if (clock < attractionNext)
            return;
        attractionNext = clock + .5f;
        attractionTurn++;
        if (cfg.cafeOn >= .5f && attractionTurn % Math.Max(1, Whole(6 / Max(.1f, cfg.cafeSpeed))) == 0)
            Attraction(CafeSpot, "hiss", cfg.cafeVolume);
        if (cfg.salonOn >= .5f && attractionTurn % Math.Max(1, Whole(3 / Max(.1f, cfg.salonSpeed))) == 0)
            Attraction(SalonSpot, "snip", cfg.salonVolume);
        if (cfg.cinemaOn >= .5f && attractionTurn % Math.Max(1, Whole(5 / Max(.1f, cfg.cinemaSpeed))) == 0)
            Attraction(CinemaSpot, "reel", cfg.cinemaVolume);
        if (cfg.airDensity > 0 && attractionTurn % 4 == 0)
        {
            var (plane, height, _) = Airliner();
            if (height > 0)
                Attraction(plane, "jet", cfg.airVolume);
            else if (Helis > 0 && HeliHigh(0) > 0)
                Attraction(HeliSpot(0), "jet", cfg.airVolume * .6f);
        }
    }

    void WaiterPose(Vector3 floor,out Vector3 at,out float turn)
    {
        if (showClock >= 0)
        {
            // Der Griff liegt im weißen Handschuh. Der Wagen bleibt rechts neben dem Spiegel sichtbar.
            turn = 142;
            Vector3 anchor=WashGlass-Quaternion.Euler(0,turn,0)*MirrorAt*cfg.vehicleScale;
            anchor.y=floor.y;
            at=anchor-Quaternion.Euler(0,turn,0)*Vector3.forward*(3*(1-Smooth01(Sat(showClock/1.1f))));
        }
        else
        {
            at = floor + CitySpot(WaiterSpot.x, WaiterSpot.y);
            turn = 180;
        }
    }

    void DrawWaiter(Vector3 floor)
    {
        WaiterPose(floor,out Vector3 at,out float turn);
        Vector3 bikeWorld = floor + bikeAt + Vector3.up;
        Matrix4x4 body = DrawLiveCar("waiterCar", at, turn, .8f, 330, bikeWorld);
        WaiterGlass(body, out Vector3 centre, out Quaternion orientation, out Vector3 scale);
        ExtraPiece("waiterMirror",centre,orientation,scale);
    }

    void DrawAttractions(Vector3 floor)
    {
        if (cfg.cafeOn >= .5f)
        {
            CityPiece("chargeCafe", floor, CafeSpot.x, CafeSpot.y, 0, 90);
            for (int i = 0; i < 5; i++)
            {
                float t = Mathf.Repeat(clock * .3f * cfg.cafeSpeed + i * .2f, 1);
                CityPiece("cafeSteam", floor, CafeSpot.x - .8f, CafeSpot.y + 2.6f + .3f * Sin(t * 6 + i), 7 + 2 * t, 0, .4f + Sin(t * Mathf.PI));
            }
            CityCar("luxCar", floor, CafeSpot.x + 6, CafeSpot.y + 2.5f, 0, -90, 340);
        }
        if (cfg.salonOn >= .5f)
        {
            float snip = 18 + 16 * Sin(clock * 6 * cfg.salonSpeed);
            CityPiece("tyreSalon", floor, SalonSpot.x, SalonSpot.y, 0, 90);
            // Das Modell ist eine halbe Schere, die zweite Hälfte liegt gespiegelt darüber
            for (int s = -1; s <= 1; s += 2)
                ExtraPiece(
                    "salonScissor",
                    floor + CitySpot(SalonSpot.x + .6f, SalonSpot.y, 3 + (s < 0 ? .03f : 0)),
                    Quaternion.Euler(0, 90 + s * snip, 0),
                    new Vector3(s, 1, 1) * CityScale
                );
            CityCar("superCar", floor, SalonSpot.x + 7.2f, SalonSpot.y, 0, 0, 341);
        }
        if (cfg.cinemaOn >= .5f)
        {
            CityPiece("driveIn", floor, CinemaSpot.x, CinemaSpot.y, 0, 180);
            float t = clock * .12f * cfg.cinemaSpeed;
            CityPiece("filmCarA", floor, CinemaSpot.x + Mathf.PingPong(t * 10, 9) - 4.5f, CinemaSpot.y - .45f, 3.4f + .3f * Abs(Sin(t * 14)), 180);
            CityPiece("filmCarB", floor, CinemaSpot.x + 4.5f - Mathf.PingPong(t * 7 + 3, 9), CinemaSpot.y - .5f, 5.4f, 180);
            for (int i = -1; i <= 1; i++)
                CityCar(RichCars[i + 1], floor, CinemaSpot.x + 4.5f * i, CinemaSpot.y - 14, 0, 0, 342 + i);
        }
    }

    void DrawLift(Vector3 floor)
    {
        float high = CabinHigh;
        CityPiece("liftShaft", floor, ShaftSpot.x, ShaftSpot.y, 0, 0);
        CityPiece("liftCabin", floor, ShaftSpot.x, ShaftSpot.y, high + .02f, 0);
        if (LargeClub)
        {
            CityPiece("galaDeck", floor, ShaftSpot.x, 216, DeckHigh, 0);
            DrawClub(floor);
        }
        else DrawParty(floor);
        DrawLiftSign(floor);
        DrawBeaten(floor);
        DrawBouncer(floor);
    }

    /// <summary>Erst drehen sich alle Räder quer, dann rollt er seitlich aus dem Weg.</summary>
    float BouncerWheelTurn => 90 * Smooth01(Sat(ropeOpen * 3));
    float BouncerSlide => Smooth01(Sat((ropeOpen - .34f) / .66f));
    Vector2 BouncerSpot => new Vector2(ShaftSpot.x + cfg.bouncerAside * BouncerSlide, RopeSpot.y + 1);

    void DrawBouncer(Vector3 floor)
    {
        Vector3 at = floor + CitySpot(BouncerSpot.x, BouncerSpot.y);
        // Er mustert das Motorrad, stutzt am Kratzer und poliert sein Monokel
        float k = bouncerClock / Max(1, cfg.bouncerTime);
        Vector3 look = floor + bikeAt + Vector3.up * (k > 0 && k < .55f ? .2f + 1.5f * Sat(k * 2) : .9f);
        Matrix4x4 body = DrawLiveCar("bouncerCar", at, 180, bikeWashed ? .4f : .9f, 350, look, 0, k > .5f && k < .6f ? -4 : 0);
        float roll = cfg.bouncerAside * BouncerSlide * CityScale / (.44f * cfg.vehicleScale) * Mathf.Rad2Deg;
        for (int s = -1; s <= 1; s += 2)
            for (int f = -1; f <= 1; f += 2)
                Piece("bouncerWheel", body * Matrix4x4.TRS(
                    new Vector3(1.122f * s, .44f, 1.28f * f),
                    Quaternion.Euler(0, (s < 0 ? 180 : 0) + BouncerWheelTurn, 0) * Quaternion.Euler(-s * roll, 0, 0),
                    Vector3.one));
        bool polish = k > .6f && k < 1;
        Vector3 glass = MonocleAt + (polish ? new Vector3(.12f * Sin(clock * 18), .25f + .06f * Cos(clock * 18), .2f) : Vector3.zero);
        Piece("monocle", body * Matrix4x4.TRS(glass, Quaternion.identity, Vector3.one * .8f));
    }

    void DrawAirfield(Vector3 floor)
    {
        CityPiece("airportFence",floor,-24,194,0,0);
        CityPiece("padFence",floor,23,241,0,0);
        // Boden hinter der Stadt, bündig mit der Straße (sie endet bei z = 200)
        // Boden hinter der Stadt, bündig mit der Straße (sie endet bei z = 244)
        if (meshes.TryGetValue("motorLand", out Mesh land))
            for (int i = 0; i < 2; i++)
                ExtraPiece("motorLand", floor + CitySpot(0, 250 + 75 * i) + Vector3.down * (land.bounds.max.y + .02f), Quaternion.identity, Vector3.one);
        for (int i = 0; i < 8; i++)
        {
            CityPiece("runwayStrip", floor, RunwayA, 252 + 12 * i, .02f, 0);
            CityPiece("runwayStrip", floor, RunwayB, 252 + 12 * i, .02f, 0);
        }
        DrawAirportGate(floor);
        for (int i = 0; i < 4; i++) // Hecke zwischen Aufzug und Villen
            CityPiece("jumpWall", floor, 19 + 4 * i, 202, 0, 0);
        for (int i = 0; i < Villas; i++)
        {
            CityPiece("villaGarage", floor, VillaSpot(i).x, VillaSpot(i).y, 0, 180);
            Residents("villaGarage",100+i,floor+CitySpot(VillaSpot(i).x,VillaSpot(i).y),180,CityScale,CityScale);
        }
        if (cfg.airDensity > 0)
        {
            var (plane, height, turn) = Airliner();
            Vector3 at = floor + CitySpot(plane.x, plane.y, height);
            DrawLiveCar("airliner", at, turn, 1, 360, floor + bikeAt + Vector3.up);
        }
        for (int i = 0; i < 2; i++)
        {
            CityPiece("helipad", floor, HeliSpot(i).x, HeliSpot(i).y, .02f, 0);
            if (i >= Helis)
                continue;
            float high = HeliHigh(i);
            Matrix4x4 body = DrawLiveCar("helicopter", floor + CitySpot(HeliSpot(i).x, HeliSpot(i).y, high), 180, 1, 361 + i, floor + bikeAt + Vector3.up);
            Piece("heliRotor", body * Matrix4x4.TRS(HeliHub, Quaternion.Euler(0, clock * (high > 0 ? 900 : 90), 0), Vector3.one));
        }
    }

    // ---------------------------------------------------------------- Klänge

    AudioClip MakeClip(string name, float seconds, Func<float, float> wave)
    {
        const int rate = 22050;
        var data = new float[Mathf.RoundToInt(seconds * rate)];
        for (int i = 0; i < data.Length; i++)
            data[i] = wave((float)i / rate);
        var clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void PlanetSounds()
    {
        const float Turn = 6.2831853f;
        float Tone(float t, float hz) => Mathf.Sin(Turn * hz * t);
        float Fade(float t, float length) => Mathf.Clamp01(t * 40) * Mathf.Clamp01((length - t) * 12);
        float Noise(float t) => Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1;
        clips["alarm"] = MakeClip("alarm", .5f, t => .4f * Fade(t, .5f) * Mathf.Sign(Tone(t, t < .25f ? 880 : 660)));
        clips["siren"] = MakeClip("siren", 1.4f, t => .35f * Fade(t, 1.4f) * Mathf.Sin(Turn * (700 * t - 250 * 1.4f / Turn * Mathf.Cos(Turn * t / 1.4f))));
        clips["cheer"] = MakeClip("cheer", .5f, t => .4f * Fade(t, .5f) * (Tone(t, t < .16f ? 523 : t < .32f ? 659 : 784) + .3f * Tone(t, 1568)));
        clips["hiss"] = MakeClip("hiss", .8f, t => .25f * Fade(t, .8f) * Noise(t));
        clips["snip"] = MakeClip("snip", .25f, t => .4f * Noise(t) * Mathf.Exp(-40 * Mathf.Repeat(t, .12f)));
        clips["reel"] = MakeClip("reel", .9f, t => .2f * Fade(t, .9f) * (Tone(t, 196) + Tone(t, 247)) * (.6f + .4f * Tone(t, 18)));
    }

    /// <summary>Motorton: ganzzahlige Schwingungen je Schleife, so hat er keine Naht.</summary>
    AudioClip EngineLoop() =>
        MakeClip(
            "engineLoop",
            1,
            t =>
            {
                float w = 6.2831853f * t;
                return (.34f * Mathf.Sin(w * 70) + .2f * Mathf.Sin(w * 140 + 1) + .12f * Mathf.Sin(w * 210 + 2) + .06f * Mathf.Sin(w * 350))
                    * (.8f + .2f * Mathf.Sin(w * 35));
            }
        );

    AudioSource liftSong;

    /// <summary>Aufzugmusik, nur während der Fahrt.</summary>
    void HumLift()
    {
        bool plays = liftClock >= 0 && state == StatePlaying;
        if (!liftSong)
        {
            if (!plays)
                return;
            int[] notes = { 0, 4, 7, 11, 9, 7, 4, 2 };
            liftSong = gameObject.AddComponent<AudioSource>();
            liftSong.clip = MakeClip(
                "liftMusic",
                4,
                t =>
                {
                    float beat = Mathf.Repeat(t, .5f),
                        hz = 392 * Mathf.Pow(2, notes[(int)(t * 2) % 8] / 12f);
                    return .3f * Mathf.Sin(6.2831853f * hz * t) * Mathf.Clamp01(beat * 30) * Mathf.Exp(-4 * beat);
                }
            );
            liftSong.playOnAwake = false;
            liftSong.loop = true;
            liftSong.spatialBlend = 0;
        }
        liftSong.volume = cfg.liftMusic * effects;
        if (plays && !liftSong.isPlaying)
            liftSong.Play();
        else if (!plays && liftSong.isPlaying)
            liftSong.Stop();
    }
}

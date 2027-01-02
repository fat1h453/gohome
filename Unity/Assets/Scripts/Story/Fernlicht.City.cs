using UnityEngine;

// Die luxuriöse Stadt am Ende des Highways: eine reine Fahrzeugstadt. Man fährt ohne Schnitt hinein, bleibt auf dem
// Motorrad und fährt frei, begrenzt durch Collider. Alles läuft mühelos und vollautomatisch.
// Lage in Metern relativ zum Stadttor (x nach rechts, z in die Stadt), mal cfg.citySize.
// Modelle: Blender/build_highway.py (cityCore, cityRow…) und Blender/build_city.py. Regler: Debug-Seite "Highway".
public sealed partial class Fernlicht
{
    const int CityGate = 0,
        CityWash = 1,
        CityFuel = 2,
        CityShop = 3,
        CitySpa = 4,
        CityPark = 5;

    static readonly Vector2[] CityStations =
    {
        new Vector2(0, 2),
        new Vector2(-18, 24), // weit vor der Tiefgarage, damit die Spiegelszene Platz hat
        new Vector2(18, 40),
        new Vector2(-36, 78),
        new Vector2(37, 34),
        new Vector2(-36, 126),
    };

    // Feste Hindernisse: Mitte x, Mitte z, halbe Breite, halbe Tiefe
    static readonly Vector4[] CitySolids =
    {
        new Vector4(10.6f, 2.5f, 2.7f, 2), // Pylone des Tors
        new Vector4(-10.6f, 2.5f, 2.7f, 2),
        new Vector4(14.6f, 2.5f, 1.7f, 1.7f),
        new Vector4(-14.6f, 2.5f, 1.7f, 1.7f),
        new Vector4(38, 1.7f, 22, .5f), // Flügelmauern bis an den Rand
        new Vector4(-38, 1.7f, 22, .5f),
        new Vector4(-21.6f, 24, .6f, 4), // Pfeiler des Waschpalasts
        new Vector4(-14.4f, 24, .6f, 4),
        new Vector4(18, 40, 5, 5), // Brunnen
        new Vector4(-36, 78, 4.2f, 7), // Boutique
        new Vector4(-28.6f, 78, 1.1f, 3.15f), // Kunde vor der Boutique
        new Vector4(37, 20, 1.6f, 3.15f), // Hebebühnen
        new Vector4(37, 34, 1.6f, 3.15f),
        new Vector4(37, 48, 1.6f, 3.15f),
        new Vector4(-36, 126, 5, 5), // Parkturm
        new Vector4(0, 206, 16.6f, 34), // Hof des Präsidenten samt Palast
        new Vector4(-20.6f, 58.9f, 10, 9.1f), // Tiefgarage
        new Vector4(36.4f, 112, 6.9f, 7.4f), // Villa
        new Vector4(-16, 148, .8f, 1.6f), // Benzinbar
    };

    static readonly string[] ParadeCars = { "luxLimo", "luxLimo", "sportCar", "luxCar", "superCar", "luxCar" };
    static readonly int[] ParadeOrder = { 0, 3, 1, 4, 2, 5 }; // so stehen auch wenige Wagen weit auseinander

    readonly float[] cityOpen = new float[6]; // 0 = ruht, 1 = in vollem Gang
    readonly float[] paradeAt = new float[6], // Weg auf der Rundfahrt (m)
        paradeGreet = new float[6];

    float CityScale => Max(.5f, cfg.citySize);

    /// <summary>Stelle in der Stadt, relativ zu CarFloor.</summary>
    Vector3 CitySpot(float a, float c, float high = 0) => new Vector3(cfg.bikeSpotX + a * CityScale, high * CityScale, CityZ + c * CityScale);

    Vector2 BikeInCity => new Vector2(bikeAt.x - cfg.bikeSpotX, bikeAt.z - CityZ) / CityScale;

    /// <summary>Rundfahrt auf dem Boulevard: rechts hinein, hinten wenden, links zurück.</summary>
    static (Vector2 at, float turn) Parade(float way) => Oval(way, 7, 20, 150);

    /// <summary>Oval gegen den Uhrzeigersinn: Halbkreise mit dem Radius Lane um (0, From) und (0, To).</summary>
    static (Vector2 at, float turn) Oval(float way, float Lane, float From, float To)
    {
        float straight = To - From,
            bend = Mathf.PI * Lane,
            s = Mathf.Repeat(way, 2 * straight + 2 * bend);
        if (s < straight)
            return (new Vector2(Lane, From + s), 0);
        s -= straight;
        if (s < bend)
        {
            float a = s / Lane;
            return (new Vector2(Lane * Cos(a), To + Lane * Sin(a)), -a * Mathf.Rad2Deg);
        }
        s -= bend;
        if (s < straight)
            return (new Vector2(-Lane, To - s), 180);
        s -= straight;
        float b = s / Lane;
        return (new Vector2(-Lane * Cos(b), From - Lane * Sin(b)), 180 - b * Mathf.Rad2Deg);
    }

    int ParadeCount => Mathf.Clamp(Whole(cfg.cityParade), 0, ParadeCars.Length);

    float ParadeLength => 2 * 130 + 2 * Mathf.PI * 7;

    /// <summary>Schiebt einen Punkt (relativ zu CarFloor) aus Bauten, Autos und dem Stadtrand.</summary>
    Vector3 CityFree(Vector3 spot)
    {
        float scale = CityScale,
            round = cfg.bikeRound / scale,
            a = (spot.x - cfg.bikeSpotX) / scale,
            c = (spot.z - CityZ) / scale;
        if (onDeck || spot.y > DeckHigh * CityScale * .5f)
        {
            // Oben halten Geländer und Party, der Korb liegt vorne in der Mitte
            if (LargeClub) ClubSolids(ref a, ref c, round);
            else PartySolids(ref a, ref c, round);
            a = Mathf.Clamp(a, DeckArea.xMin + round, DeckArea.xMax - round);
            c = Mathf.Clamp(c, ShaftSpot.y - 2, DeckArea.yMax - round);
            if (c < DeckArea.yMin + round)
            {
                if (Abs(a-ShaftSpot.x)>2) c=DeckArea.yMin+round;
                else a=Mathf.Clamp(a,ShaftSpot.x-2+round,ShaftSpot.x+2-round);
            }
            return new Vector3(cfg.bikeSpotX + a * scale, spot.y, CityZ + c * scale);
        }
        // Die Arena liegt ganz außerhalb der Stadt, dort gelten nur ihre Banden
        if (a < GateA + 3)
        {
            RaceBounds(ref a, ref c, spot.y / scale, round);
            return new Vector3(cfg.bikeSpotX + a * scale, spot.y, CityZ + c * scale);
        }
        if (Posted)
            for(int i=0;i<Whole(cfg.adCount);i++)
            {
                Vector2 site=AdSite(i);
                float radius=spot.y/scale>=cfg.adHeight-.23f*cfg.adWidth ? .54f*cfg.adWidth : .87f;
                PushOut(ref a,ref c,site.x,site.y,radius+round,radius+round);
            }
        PushOut(ref a,ref c,cfg.adStandX,cfg.adStandZ,.55f+round,3.85f+round);
        foreach (Vector4 box in CitySolids)
            PushOut(ref a, ref c, box.x, box.y, box.z + round, box.w + round);
        PlanetSolids(ref a, ref c, spot.y / scale, round);
        HubSolids(ref a, ref c, round);
        AirportSolids(ref a, ref c, round);
        PlaceSolids(ref a, ref c, round);
        for (int i = 0; i < ParadeCount; i++)
        {
            var (at, turn) = Parade(paradeAt[i]);
            VehicleContact(ref a,ref c,spot.y/scale,round,new Vector3(at.x,0,at.y),turn,ParadeCars[i]);
        }
        for(int i=0;i<ErrandCount;i++)
        {
            Errand e=errands[i];
            VehicleContact(ref a,ref c,spot.y/scale,round,e.at,e.turn,e.model);
        }
        if(PoliceThere)
            for(int j=0;j<DogCount;j++) VehicleContact(ref a,ref c,spot.y/scale,round,dogs[j].at,dogs[j].turn,"policeCar",.86f*Min(cfg.vehicleScale,CityScale));
        FeastContacts(ref a,ref c,spot.y/scale,round);
        JuniorContacts(ref a,ref c,spot.y/scale,round);
        RecoveryContact(ref a,ref c,spot.y/scale,round);
        for(int i=0;i<MirrorSpots.Length;i++)
            PushOut(ref a,ref c,MirrorSide*MirrorSpots[i].x,MirrorSpots[i].y,.19f+round,1.56f+round);
        StreetContacts(ref a,ref c,spot.y/scale,round);
        // Ränder: beim Tor nur die Durchfahrt, dahinter der ganze Boulevard
        if (c < 6)
            a = Mathf.Clamp(a, -7.6f + round, 7.6f - round);
        else
            CityBounds(ref a, ref c, round);
        // Die Sperre schiebt nie nach vorn, sie lässt nur nicht mehr zurück
        float back = PoliceThere ? Mathf.Clamp(BikeInCity.y - .02f, -14, BlockLine) : -14;
        c = Mathf.Clamp(c, back, AirBack - 1);
        // Keep both flight areas closed even during jumps and at the city boundary.
        if(c>194-round-.32f && a<-17+round+.32f)
        {
            if(c-194 < -17-a) c=194-round-.32f;
            else a=-17+round+.32f;
        }
        if(c>241-round-.32f && c<277+round+.32f && a>16-round-.32f)
        {
            if(Min(c-241,277-c)>a-16) a=16-round-.32f;
            else c=c<259?241-round-.32f:277+round+.32f;
        }
        return new Vector3(cfg.bikeSpotX + a * scale, spot.y, CityZ + c * scale);
    }

    static void PushOut(ref float a, ref float c, float x0, float z0, float halfX, float halfZ)
    {
        float dx = a - x0,
            dz = c - z0,
            inX = halfX - Mathf.Abs(dx),
            inZ = halfZ - Mathf.Abs(dz);
        if (inX <= 0 || inZ <= 0)
            return;
        if (inX < inZ)
            a = x0 + (dx < 0 ? -halfX : halfX);
        else
            c = z0 + (dz < 0 ? -halfZ : halfZ);
    }

    void EnterCity()
    {
        System.Array.Clear(cityOpen, 0, cityOpen.Length);
        for (int i = 0; i < paradeAt.Length; i++)
            paradeAt[i] = ParadeLength * ParadeOrder[i] / paradeAt.Length;
        ResetCityLife();
        ResetShow();
    }

    /// <summary>Ein Schritt in der Stadt: freie Fahrt, Stationen und Verkehr.</summary>
    void TickCity(float dt)
    {
        if (bikeClock <= dt * 1.5f)
            EnterCity();
        Vector3 stood = bikeAt;
        if (raceCeremony>=0) { TickAwards(dt); TickShow(dt); return; }
        if (departure>=0) { TickDeparture(dt); return; }
        if (backInYard) { TickGardenLamp(dt); return; }
        if (leftBehind) { TickShoot(dt); TickErrands(dt); TickCityLife(dt); return; }
        if (Staged || raceState == Heat.Lost) { jump = false; TickRace(dt); TickShow(dt); return; }
        BikeJump();
        if (showClock>=0 || approachTime>0 && !bikeWashed)
        {
            // Der Förderer übernimmt die Bewegung vollständig, auch bei Dauergas.
            bikeAir=false;
            bikeGas=bikeSpeed=bikeSlip=0;
        }
        else if (DroneHolds)
        {
            bikeAir = false;
            bikeSpeed = 0;
        }
        else if (liftClock >= 0)
            bikeAir = false;
        else if (bikeAir)
        {
            bikeTurn = Mathf.DeltaAngle(0, bikeTurn + rudder * cfg.jumpSteer * dt);
            if (BikeFly(showClock >= 0 ? 0 : BikeGasInput(), BikeBrakeInput(), rudder, float.PositiveInfinity, dt))
                BikeTouchDown();
            bikeAt = CityFree(bikeAt);
            GateCheck(stood);
        }
        else
        {
            bool held = BikeBusy;
            float limit=onDeck?Min(cfg.cityPace,Max(1,cfg.partyPace)):BikeStreetTop;
            if(onDeck) bikeSpeed=Mathf.Clamp(bikeSpeed,-limit,limit);
            BikeRoll(held ? 0 : BikeGasInput(), held ? 0 : BikeBrakeInput(), held ? 0 : rudder, limit, 99, bikeTurn, 0, dt);
            if(onDeck) bikeSpeed=Mathf.Clamp(bikeSpeed,-limit,limit);
            if (held)
                bikeSpeed = 0;
            BikeBump(CityFree, dt);
            bikeAt = CityFree(bikeAt); // letzte Sicherung, auch quer zum Rad
            GateCheck(stood);
            bikeAt.y = Mathf.MoveTowards(bikeAt.y, BikeGround(bikeAt.x, bikeAt.z, out _, out _), 6 * dt);
            bikePitch = Lerp(bikePitch, 0, Ease(10, dt));
        }
        Vector2 me = BikeInCity;
        TickPlanet(me, dt);
        if (!LargeClub) TickParty(me, dt);
        TickRace(dt);
        TickShow(dt);
        TickPalaceGate(dt);
        TickHub(me, dt);
        TickErrands(dt);
        TickWell(me, dt);
        TickFootball(dt);
        TickFamilies(dt);
        TickSnobs(dt);
        TickCityLife(dt);
        for (int i = 0; i < cityOpen.Length; i++)
        {
            bool near = (CityStations[i] - me).sqrMagnitude < cfg.cityOpenAt * cfg.cityOpenAt;
            float before = cityOpen[i];
            cityOpen[i] = Mathf.MoveTowards(before, near ? 1 : 0, dt / Max(.1f, cfg.cityOpenTime));
            if (before <= 0 && cityOpen[i] > 0)
                CityChime(i);
        }
        for (int i = 0; i < ParadeCount; i++)
        {
            var (at, turn) = Parade(paradeAt[i]);
            Vector2 gap = me - at,
                ahead = new Vector2(Sin(turn * Mathf.Deg2Rad), Cos(turn * Mathf.Deg2Rad));
            float front = Vector2.Dot(gap, ahead);
            // Höflich: Steht das Motorrad davor, bremst der Wagen und wartet
            DriveParade(i, front, Abs(gap.x * ahead.y - gap.y * ahead.x), dt);
            paradeGreet[i] -= dt;
            if (paradeGreet[i] <= 0 && gap.sqrMagnitude < 90)
            {
                paradeGreet[i] = cfg.cityGreetEvery * (1 + .3f * Scatter(i + 40));
                Vector3 spot = CarFloor + CitySpot(at.x, at.y, 1);
                SoundAt("carHorn", cfg.cityHorn, spot.x, spot.y, spot.z);
            }
        }
    }

    void CityChime(int station)
    {
        Vector2 s = CityStations[station];
        Vector3 at = CarFloor + CitySpot(s.x, s.y, 2);
        SoundAt(station == CityGate ? "magnetClang" : "botServo", cfg.citySounds, at.x, at.y, at.z);
    }

    void CityPiece(string id, Vector3 floor, float a, float c, float high, float turn, float scale = 1) =>
        ExtraPiece(id, floor + CitySpot(a, c, high), Quaternion.Euler(0, turn, 0), Vector3.one * (scale * CityScale));

    /// <summary>Zeichnet ein Fahrzeug der Stadt. car: Nummer in StreetCar, dann mit Auspuff und Radio.</summary>
    void CityCar(string model, Vector3 floor, float a, float c, float high, float turn, int seed, int car = -1)
    {
        Vector3 at = floor + CitySpot(a, c, high);
        if (!meshes.ContainsKey(model))
            return;
        Vector3 bike_ = floor + bikeAt + Vector3.up;
        Vector3 look = at + Quaternion.Euler(0, turn, 0) * new Vector3(0, 1, 12);
        if ((bike_ - at).sqrMagnitude < 300)
            look = bike_;
        else
            for (int i = 0; i < MirrorSpots.Length; i++) // im Vorbeifahren ein Blick in den Spiegel
                if ((MirrorWorld(i, floor) - at).sqrMagnitude < 200)
                    look = MirrorWorld(i, floor) + Vector3.up * (1.2f * CityScale);
        Matrix4x4 body = DrawLiveCar(model, at, turn, 1, seed, look);
        if (car < 0)
            return;
        DrawExhaust(car, body, model);
        DrawRoofRadio(car, body, model);
    }

    void DrawCity(Vector3 floor, float eye)
    {
        float away = CityZ - eye;
        if (away >= SightFarthest())
            return;
        sightGroup = Sight.Building;
        DrawCityParts(floor, away > cfg.shellSimple);
        sightGroup = Sight.None;
    }

    void DrawCityParts(Vector3 floor, bool far)
    {
        Vector3 gate = floor + CitySpot(0, 0);
        // Boden mit dem Loch für die Tiefgarage, sonst schwebte die Stadt über dem Rand des Platzes
        ExtraPiece("erCityLand", gate, Quaternion.identity, Vector3.one * CityScale);
        if (!barrierBroken)
        {
            DrawBarrier(floor);
            return;
        }
        // Jeder Abschnitt gibt vor, mit welcher Sichtweite seine freien Modelle gemessen werden
        void As(Sight group) => sightGroup = group;
        DrawCityShell(gate, far);
        As(Sight.Vehicle); DrawCityAir(floor);
        As(Sight.Deco); DrawCityLook(floor);
        DrawHub(floor);
        DrawCityGate(floor);
        As(Sight.Building); DrawCityWash(floor);
        DrawCityFuel(floor);
        As(Sight.Npc); DrawFeast(floor);
        DrawDogs(floor);
        As(Sight.Building); DrawCityShop(floor);
        DrawCitySpa(floor);
        DrawCityPark(floor);
        As(Sight.Vehicle); DrawCityParade(floor);
        DrawRecovery(floor);
        As(Sight.Npc); DrawJuniors(floor);
        As(Sight.Deco); DrawPlanet(floor);
        As(Sight.Npc); DrawErrands(floor);
        As(Sight.Building); DrawPlaces(floor);
    }

    /// <summary>Boden, Tor, Häuserzeilen, Schwebebahn und der Hof des Präsidenten. far: einfache Fassung aus der Ferne.</summary>
    void DrawCityShell(Vector3 gate, bool far)
    {
        string end = far ? "~" : "";
        float scale = CityScale,
            s = RowShift;
        void Part(string id, float a, float c, float wide) =>
            ExtraPiece(id, gate + new Vector3(a, 0, c) * scale, Quaternion.identity, new Vector3(wide, 1, 1) * scale);
        Part("cityCore" + end, 0, 0, 1);
        for (int i = 0; i < CityRows.Length; i++)
        {
            string row = CityRows[i];
            float offset = row[7] == 'L' ? -s : s;
            Part(far ? FarRows[i] : row, offset, 0, 1);
            sightGroup = Sight.Vehicle;
            Residents(row, 200 + i, gate + Vector3.right * (offset * scale), 0, scale, scale);
            sightGroup = Sight.Building;
        }
        Part("cityTrain" + end, 0, 0, (46 + s) / 46);
        if (s > 0) // weiter hinausgeschobene Zeilen: der Streifen dazwischen
            for (int side = -1; side <= 1; side += 2)
                Part("cityVerge", 44 * side, 0, s * side);
        Part("cityPalace", 0, 229, 1);
        if (!far)
            DrawFame(CarFloor);
    }

    static readonly string[] CityRows = { "cityRowLA", "cityRowLB", "cityRowRA", "cityRowRB" },
        FarRows = { "cityRowLA~", "cityRowLB~", "cityRowRA~", "cityRowRB~" };

    /// <summary>Schranke öffnet von selbst, der rote Teppich rollt aus, Drohnen werfen Konfetti.</summary>
    void DrawCityGate(Vector3 floor)
    {
        float k = Smooth01(cityOpen[CityGate]);
        DrawBarrier(floor);
        if (k > 0)
            ExtraPiece("redCarpet", floor + CitySpot(0, 4, .02f), Quaternion.identity, new Vector3(1, 1, 30 * k) * CityScale);
        for (int i = 0; i < 4; i++)
        {
            float a = clock * .7f + i * Mathf.PI / 2;
            CityPiece("drone", floor, 6 * Sin(a), 8 + 5 * Cos(a), 5.5f + .4f * Sin(clock * 3 + i), a * Mathf.Rad2Deg);
        }
        int count = Whole(cfg.cityConfetti * (mild ? .4f : 1) * k);
        for (int i = 0; i < count; i++)
        {
            float fall = Mathf.Repeat(clock * (.18f + .1f * Scatter(i + 7)) + Scatter(i), 1);
            ExtraPiece(
                "confetti",
                floor + CitySpot(14 * Scatter(i + 11) - 7 + .4f * Sin(clock * 2 + i), 2 + 14 * Scatter(i + 23), 6.5f * (1 - fall)),
                Quaternion.Euler(clock * 160 + i * 31, i * 57, clock * 90),
                Vector3.one * CityScale
            );
        }
    }

    /// <summary>Schaum, Bürsten und ein Politurroboter, auch für das Motorrad.</summary>
    void DrawCityWash(Vector3 floor)
    {
        Vector2 spot = CityStations[CityWash],
            me = BikeInCity - spot;
        bool inside = Abs(me.x) < 3 && Abs(me.y) < 4.5f;
        DrawPhotoShow(floor);
        float k = inside && !dirtyPrint ? 0 : cityOpen[CityWash];
        CityPiece("washArch", floor, spot.x, spot.y, 0, 0);
        if (inside && (Approaching || showClock>=0)) return;
        for (int s = -1; s <= 1; s += 2)
            CityPiece("washBrush", floor, spot.x + 2.4f * s, spot.y + 1.5f * s, 0, clock * 380 * s * Sat(k * 2));
        // Geschrubbt wird, wer drin steht: das Motorrad oder ein Wagen auf seiner Runde
        Errand guest = errands.Find(e => e.goal == GoalWash && e.phase == 2);
        int foam = inside || guest != null ? Whole(cfg.cityFoam * Max(k, guest != null ? 1 : 0)) : 0;
        Vector2 target = inside ? me : Vector2.zero;
        for (int i = 0; i < foam; i++)
        {
            float t = Mathf.Repeat(clock * .8f + Scatter(i + 3), 1);
            CityPiece("foam", floor, spot.x + target.x + 1.5f * Scatter(i + 1) - .75f, spot.y + target.y + 2.4f * Scatter(i + 2) - 1.2f, 2.6f * (1 - t), i * 40, .5f + .7f * Sin(t * Mathf.PI));
        }
        float round = clock * 2.2f;
        CityPiece("polishBot", floor, spot.x + target.x + 1.5f * Sin(round), spot.y + target.y + 1.5f * Cos(round), 0, round * Mathf.Rad2Deg + 180);
    }

    /// <summary>Greifarme tauschen makellose Felgen nur zum Spaß, die alten fliegen weg.</summary>
    void DrawCityShop(Vector3 floor)
    {
        Vector2 spot = CityStations[CityShop];
        float k = cityOpen[CityShop];
        CityPiece("boutique", floor, spot.x, spot.y, 0, 0);
        CityCar("luxCar", floor, spot.x + 7.4f, spot.y, 0, 0, 220);
        ExtraPiece("cityGantry", floor + CitySpot(spot.x + 7.4f, spot.y), Quaternion.identity, new Vector3(1, 3.4f, 1) * CityScale);
        for (int s = -1; s <= 1; s += 2)
        {
            float swing = 28 * Sin(clock * 3 + s) * k;
            ExtraPiece("gripArm", floor + CitySpot(spot.x + 7.4f, spot.y + 1.5f * s, 3.4f), Quaternion.Euler(0, 0, swing) , Vector3.one * CityScale);
            float t = Mathf.Repeat(clock * .45f + (s > 0 ? .5f : 0), 1);
            if (k > .5f)
                ExtraPiece(
                    "luxRim",
                    floor + CitySpot(spot.x + 8.5f + 7 * t, spot.y + 1.5f * s + 3 * s * t, .4f + 4 * t * (1 - t)),
                    Quaternion.Euler(t * 720, 0, t * 300),
                    Vector3.one * CityScale
                );
        }
    }

    /// <summary>Fahrzeuge liegen auf Hebebühnen und werden massiert.</summary>
    void DrawCitySpa(Vector3 floor)
    {
        float k = .3f + .7f * cityOpen[CitySpa];
        for (int i = 0; i < 3; i++)
        {
            Vector2 spa = CityStations[CitySpa];
            float z = spa.y + 14 * (i - 1);
            CityPiece("spaLift", floor, spa.x, z, 0, 0);
            ExtraPiece("cityGantry", floor + CitySpot(spa.x, z), Quaternion.identity, new Vector3(1, 4.3f, 1) * CityScale);
            CityCar(RichCars[(i + 1) % 3], floor, spa.x, z, 1.2f + .06f * Sin(clock * 1.3f + i) * k, 0, 230 + i);
            for (int s = -1; s <= 1; s += 2)
                ExtraPiece(
                    "spaHand",
                    floor + CitySpot(spa.x + .4f * s, z + .9f * s + .5f * Sin(clock * 2.6f * k + i + s), 4.3f + .12f * Sin(clock * 7 + s) * k),
                    Quaternion.Euler(8 * Sin(clock * 2.6f + i), 0, 0),
                    Vector3.one * CityScale
                );
        }
    }

    /// <summary>Der Lift parkt, dreht und zeigt Sportwagen wie Schmuck.</summary>
    void DrawCityPark(Vector3 floor)
    {
        Vector2 spot = CityStations[CityPark];
        CityPiece(Dist(floor.x + CitySpot(spot.x, spot.y).x - cx, floor.z + CitySpot(spot.x, spot.y).z - cz) > cfg.carDetail ? "parkTower~" : "parkTower", floor, spot.x, spot.y, 0, 0);
        float cycle = Mathf.Repeat(clock * .07f, 1),
            high = .3f + 11 * Smooth01(Sat(1.5f - 3 * Abs(cycle - .5f))),
            turn = clock * 25;
        CityPiece("parkPlate", floor, spot.x, spot.y, high, turn);
        CityCar("superCar", floor, spot.x, spot.y, high, turn, 240);
        for (int i = 0; i < 4; i++)
            DrawGlow(floor + CitySpot(spot.x + 3 * Sin(i * 1.57f), spot.y + 3 * Cos(i * 1.57f), high + 2.4f), .7f, .5f * Sat(Sin(clock * 2 + i)), new Color(1, .9f, .6f));
    }

    /// <summary>Stretchlimousinen, Lichthupe und Feuerwerk aus den Auspuffrohren.</summary>
    void DrawCityParade(Vector3 floor)
    {
        for (int i = 0; i < ParadeCount; i++)
        {
            var (at, turn) = Parade(paradeAt[i]);
            CityCar(ParadeCars[i], floor, at.x, at.y, CityRise(at.x, at.y), turn, 250 + i, i);
            Vector3 fwd = Quaternion.Euler(0, turn, 0) * Vector3.forward,
                mid = floor + CitySpot(at.x, at.y, .8f);
            // Lichthupe zum Gruß
            float greet = cfg.cityGreetEvery - paradeGreet[i];
            if (greet < .8f && flashes && ((int)(greet * 6) & 1) == 0)
                DrawGlow(mid + fwd * 2.4f, 1.6f, .8f, new Color(1, .95f, .75f));
            float boom = Mathf.Repeat(clock * .25f + i * .37f, 1);
            if (mild || boom > .5f || cfg.cityFireworks <= 0)
                continue;
            float t = boom * 2;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4;
                Vector3 star = mid - fwd * 2.6f + Vector3.up * (4.5f * t) + new Vector3(Sin(a), .4f * Cos(a * 2), Cos(a)) * (1.6f * t * t);
                ExtraPiece("exhaustStar", star, Quaternion.Euler(t * 300, k * 45, 0), Vector3.one * (cfg.cityFireworks * (1 - t)));
            }
        }
    }
}

using UnityEngine;

// Die große Reise hinter der Holzburg: Wer König oder Königin angreift, erlebt sie Abschnitt für Abschnitt. Diese Datei
// hält nur den Ablauf und die Orte zusammen, jeder Abschnitt hat seine eigene Datei in diesem Ordner:
//   CastleFight   Regeln und Gegenangriffe in der Burg
//   RoyalWrath    Fesseln aus Pfauenfedern und der Wurf des Königs
//   SkyDuel       Flug durch bunte Wolken, Kampf gegen den Eisdrachen, Absturz
//   WaterPlanet   Meeresboden, Wasserspiegel und die ertrinkenden Drachen
//   Swimming      Schwimmen mit den Federn als Schiffsschraube
//   Reef          Korallen, Fische, Aale und Bildschirme
//   PufferFish    der Kugelfisch, der die Figur verschluckt
//   PirateShip    Erwachen, brennendes Schiff, Galaxis
//   KoalaCrew     Koalas und ihr Kapitän
//   GorillaUfo    UFO, Harpunen, Netz und Zeitsprung
//   ApePlanet     Gorillatempel: X-Pfahl, König, Ausstellungsraum mit dem Porträt
//   Homeward      Rückflug vor die Holzburg und von dort nach Hause
//   RoyalShove    Magiestoß des Königs vor das Tor, sobald der Inuit gefangen ist
//   MagpieMagnet  Schild gegen Magie, Magnet der Elster, Absturz mit dem UFO ins Iglu
//   DiamondCraft  Teile für den Erfinder-Affen, Herstellung des Diamanten
//
// Alle Orte liegen bei RealmX nebeneinander entlang z. So gilt InRealm überall, und Klima, Tiere und Wetter zu Hause
// stehen still, ohne dass jede Stelle im Code die neuen Orte kennen muss.
public sealed partial class Fernlicht
{
    const int StoryNone = 0,
        StoryBind = 1, // die Königin fesselt, der König hebt den Stab
        StoryToss = 2, // durch Magie in die Luft
        StoryFlight = 3, // in den Krallen des Burgdrachen, unterwegs greift der Eisdrache an
        StorySink = 4, // beide Drachen gehen unter
        StorySwim = 5, // die Figur schwimmt
        StorySuck = 6, // der Kugelfisch zieht sie ein
        StoryFaint = 7, // schwarzes Bild
        StoryWake = 8, // benommen an Deck
        StoryShip = 9, // Kampf gegen die Koalas
        StoryLeap = 10, // Sprung zum UFO
        StoryNet = 11, // im Harpunennetz
        StoryWarp = 12, // Flug zum Gorillaplaneten
        StoryLanding = 13, // das UFO landet vor dem Tempel
        StoryPole = 14, // gefesselt am drehenden X-Pfahl
        StoryWalk = 15, // der König führt in den Ausstellungsraum
        StoryPortrait = 16, // vor dem Gemälde, alle verbeugen sich
        StoryFree = 17, // die Figur hat den Zugang zum UFO
        StoryBoard = 18, // Sprung durch die offene Kuppel
        StoryRide = 19, // Flug mit dem UFO
        StoryAlight = 20, // hinaus auf die Wiese vor der Burg
        StoryShove = 21, // Magiestoß des Königs vor den Burgeingang
        StoryDeflect = 22, // der Stoß prallt am Schild ab, der Magnet der Elster fliegt heran
        StoryHurl = 23, // der König schleudert die Figur in ihr UFO
        StoryUfoFall = 24, // Absturz am Wrack und ins Iglu
        StoryCaged = 25; // im Netz vor dem Tempel, die Wachen laden nach
    const int PlaceCastle = 0,
        PlaceSea = 1,
        PlaceShip = 2,
        PlaceApes = 3, PlaceMotors = 4;
    const float SeaZ = 1700; // Mitte des Startbeckens auf dem Wasserplaneten

    int story;
    float storyTime; // Sekunden seit Beginn des Abschnitts
    float storyPace; // Gehtempo, wenn die Handlung die Figur führt (m/s)
    float storyBlack; // schwarzes Bild, 0 bis 1
    Color storyVeil = Color.clear; // farbiger Schleier vor dem Bild, zum Beispiel in einer Wolke

    static int PlaceAt(float c) =>
        c < 850 ? PlaceCastle
        : c < 2500 ? PlaceSea
        : c < 3900 ? PlaceShip
        : c < 6000 ? PlaceApes : PlaceMotors;

    /// <summary>Ort der Reise, an dem die Figur ist. Nur innerhalb von InRealm von Bedeutung.</summary>
    int StoryPlace => PlaceAt(z);

    bool OnMotorPlanet => InRealm && StoryPlace == PlaceMotors;

    bool InKnightLand => InRealm && StoryPlace == PlaceCastle;

    /// <summary>Die Handlung führt die Figur, sie nimmt keine Eingaben an.</summary>
    bool StoryHolds =>
        story == StoryBind && storyTime > FeathersFly + FeatherSeconds
        || story >= StoryToss && story <= StorySink
        || story >= StorySuck && story <= StoryWake
        || story == StoryShove && shoveFlies
        || story >= StoryLeap && story != StoryWalk && story != StoryFree && story != StoryShove && !KeyWaits;

    /// <summary>Abschnitte, die in der eigentlichen Welt spielen: Absturz und Rückflug mit dem wartenden UFO.</summary>
    bool HomeStory =>
        story == StoryUfoFall || ufoHome && (story == StoryBoard || story == StoryRide);

    /// <summary>Die Figur wird vom Drachen oder von der Handlung getragen.</summary>
    bool Carried => DragonHolds || StoryHolds || courtScene>0 || OnShell || ejecting;

    /// <summary>Fester Streuwert von 0 bis 1 zu einer Nummer, ohne die Zufallsfolge des Spiels zu berühren.</summary>
    static float Scatter(int number) => .5f + .5f * Jitter(number);

    void StartStory(int next)
    {
        story = next;
        storyTime = 0;
    }

    void ResetStory()
    {
        StartStory(StoryNone);
        storyBlack = 0;
        storyVeil = Color.clear;
        ResetSkyDuel();
        warpPart = shipFire = shipFireTime = shipLeft = pufferOpen = 0;
        seaRound = 0;
        ufoParked = false;
        keyFlight = -1;
        padDrop = 0;
        apeActSize = 1;
        storyPace = 0;
    }

    /// <summary>Ein Simulationsschritt vor der Bewegung der Figur.</summary>
    void TickStory(float dt)
    {
        storyVeil.a = Mathf.MoveTowards(storyVeil.a, 0, dt * 1.6f);
        TickLid(dt);
        if (ufoParked)
            TickParkedUfo(dt);
        TickHomeUfo(dt);
        if (story == StoryNone)
            return;
        if (!InRealm && !HomeStory)
        {
            // Gerettet, geladen oder über das Debug-Menü nach Hause
            ResetStory();
            return;
        }
        storyTime += dt;
        switch (story)
        {
            case StoryBind:
                TickBinding();
                break;
            case StoryToss:
                TickToss(dt);
                break;
            case StoryFlight:
                TickSkyDuel(dt);
                break;
            case StorySink:
            case StorySwim:
            case StorySuck:
                TickWaterPlanet(dt);
                break;
            case StoryFaint:
                TickFaint();
                break;
            case StoryWake:
            case StoryShip:
                TickShip(dt);
                break;
            case StoryLeap:
                TickLeap(dt);
                break;
            case StoryNet:
                TickNet(dt);
                break;
            case StoryWarp:
                TickWarp(dt);
                break;
            case StoryBoard:
                if (StoryPlace == PlaceApes)
                    TickApeFolk(dt);
                TickBoard(dt);
                break;
            case StoryRide:
                if (StoryPlace == PlaceApes)
                    TickApeFolk(dt);
                TickRide(dt);
                break;
            case StoryAlight:
                TickAlight(dt);
                break;
            case StoryShove:
                TickShove(dt);
                break;
            case StoryDeflect:
                TickDeflect(dt);
                break;
            case StoryHurl:
                TickHurl(dt);
                break;
            case StoryUfoFall:
                TickUfoFall(dt);
                break;
            default:
                TickApes(dt);
                break;
        }
    }

    /// <summary>Hält die Figur still, solange die Handlung sie führt. Ersetzt Travel.</summary>
    void HoldByStory()
    {
        invul = Max(invul, 1);
        u = w = 0;
        walkRate = storyPace;
        jump = tap = false;
        attack = Min(attack, 0);
        delay = 0;
        keyFling = false;
    }

    /// <summary>Boden der Orte hinter der Burg.</summary>
    float StoryGround(float a, float c) =>
        PlaceAt(c) == PlaceMotors ? 0 : PlaceAt(c) == PlaceApes ? (Dist(a - RealmX, c - ApesZ - 8) < 41.5f ? 0 : -60)
        : PlaceAt(c) == PlaceSea ? SeaGround(a - RealmX, c - SeaZ)
        : ShipRail(a - RealmX, c - ShipZ) < .4f ? 0
        : -60;

    float StoryEdge(float a, float c) =>
        PlaceAt(c) == PlaceMotors ? YardEdge(a, c) : PlaceAt(c) == PlaceApes ? ApesEdge(a - RealmX, c - ApesZ)
        : PlaceAt(c) == PlaceSea ? SeaEdge(a - RealmX, c - SeaZ)
        : ShipEdge(a - RealmX, c - ShipZ);

    /// <summary>
    /// Licht des Ortes: Unter Wasser ist es dämmrig, im Ritteruniversum immer Tag, egal wie spät es zu Hause ist.
    /// </summary>
    float ShownDaylight =>
        AtPort ? 1 : BeyondCastle || InYard ? (courtScene==SpaceScene?.3f:1) : !InRealm ? daylight
        : StoryPlace == PlaceSea ? cfg.seaLight
        : StoryPlace == PlaceShip ? cfg.shipLight
        : StoryPlace == PlaceApes ? cfg.apeLight
        : cfg.realmLight;

    /// <summary>Nebeldichte hinter der Burg. Im Anflug auf den Planeten bleibt die Sicht frei.</summary>
    float StoryFog =>
        YardWorld ? (YardGloom && cfg.yardLook <= .5f ? 0 : cfg.yardFog) : BeyondCastle ? 0 : story == StoryFlight ? cfg.fog * cfg.dragonFog
        : StoryPlace == PlaceSea ? cfg.seaFog
        : StoryPlace == PlaceApes ? cfg.apeFog
        : cfg.shipFog;

    /// <summary>Stimmung des Ortes. leaf, dust, snow und tide färben Licht, Nebel und Himmel.</summary>
    void StoryMood(out float gold, out float wet)
    {
        gold =
            StoryPlace == PlaceCastle || story == StoryFlight ? cfg.realmGold
            : StoryPlace == PlaceMotors ? cfg.yardGold
            : StoryPlace == PlaceApes ? cfg.apeGold
            : 0;
        wet = StoryPlace == PlaceSea && story != StoryFlight ? 1 : 0;
        if (YardWorld)
        {
            gold *= 1 - LookSoak;
            wet = LookSoak * .85f * Sat(cfg.yardRain); // nasser Boden mit Pfützen und Regenringen
        }
    }

    /// <summary>Zeichnet den Ort hinter der Burg und alles, was zur Handlung gehört.</summary>
    void DrawStory()
    {
        if (!InRealm)
        {
            DrawUfoAtHome();
            DrawWorkshop();
            DrawParts();
            return;
        }
        if (StoryPlace == PlaceSea)
            DrawWaterPlanet();
        else if (StoryPlace == PlaceShip)
            DrawShipPlace();
        else if (StoryPlace == PlaceApes)
            DrawApePlanet();
        DrawHomewardUfo();
        DrawShove();
        DrawMagpieMagnet();
        DrawSkyDuel();
    }

    /// <summary>Haltung der Figur in den Abschnitten der Reise, Schicht in PoseBody.</summary>
    void PoseStory()
    {
        if (story == StoryNone && !Swimming && !Mounted)
            return;
        PoseBound();
        PoseSwim();
        PosePole();
        PoseNet();
        PoseUfoSeat();
        PoseRider();
    }

    /// <summary>Kippt oder dreht die ganze Figur, zum Beispiel im Flug oder beim Schwimmen.</summary>
    void TurnForStory(float a, float h, float c)
    {
        if (characterEditorOpen || !StoryTilt(out Quaternion turn, out float pivot))
            return;
        var centre = new Vector3(a, h + pivot, c);
        Matrix4x4 lay =
            Matrix4x4.Translate(centre) * Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-centre);
        figureTurn = figureMoved ? lay * figureTurn : lay;
        figureMoved = true;
    }

    /// <summary>Drehung der Figur um einen Punkt in der Höhe pivot über den Füßen.</summary>
    bool StoryTilt(out Quaternion turn, out float pivot)
    {
        pivot = 1;
        turn = Quaternion.identity;
        if (story == StoryWake)
        {
            // Liegt auf dem Rücken und richtet sich langsam auf
            float up = Curve(Sat((storyTime - 2.2f) / (WakeSeconds - 2.2f)));
            pivot = .16f;
            turn =
                Rotation(dir, 0, 0)
                * Quaternion.Euler(-88 * (1 - up), 0, 0)
                * Quaternion.Inverse(Rotation(dir, 0, 0));
            return true;
        }
        if (story == StoryToss)
        {
            turn = TossTumble();
            return true;
        }
        if (OnDragon)
        {
            pivot = SeatHip;
            Matrix4x4 body = DragonBody();
            turn = body.rotation * Quaternion.Inverse(Rotation(dragonDir, 0, 0));
            if (dragonAct == DragonGrabs)
                turn = Quaternion.Slerp(Quaternion.identity, turn, Sat(dragonTime / MountSeconds));
            return true;
        }
        if (story == StoryShove && shoveFlies)
        {
            turn = ShoveTumble();
            return true;
        }
        if (story == StoryHurl && hurlFlies && storyTime < HurlLands)
        {
            turn = HurlTumble();
            return true;
        }
        if (story == StoryUfoFall && fallEnds)
        {
            turn = Quaternion.Euler(180 + 540 * Sat(storyTime / FallExit), 0, 0); // er beginnt kopfüber im Sitz
            return true;
        }
        if (InNet)
        {
            // Liegt eingerollt auf der Seite und schaukelt mit dem Netz
            pivot = cfg.netPivot;
            float sway = (story == StoryLanding || story == StoryWarp ? 5 : 1.5f) * Sin(clock * 1.7f);
            turn = Rotation(dir, 0, 0) * Quaternion.Euler(0, 0, (cfg.netRoll + sway) * NetPart)
                * Quaternion.Inverse(Rotation(dir, 0, 0));
            return true;
        }
        if (story == StoryPole)
        {
            pivot = 1.05f;
            turn = Quaternion.Euler(0, 0, -poleTurn * Mathf.Rad2Deg);
            return true;
        }
        if (!Swimming)
            return false;
        turn = SwimTilt();
        return true;
    }

    /// <summary>Faustschlag am Ort der Reise.</summary>
    void PunchStory()
    {
        if (StoryPlace == PlaceCastle)
            PunchFolk();
        else if (story == StoryShip)
            PunchCrew();
        else if (InYard)
            PunchBike();
    }

    bool SnowballHitsStory(Vector3 delta) =>
        StoryPlace == PlaceCastle
            ? SnowballHitsFolk(delta)
            : story == StoryShip && SnowballHitsCrew(delta);

    // ---------------------------------------------------------------- Debug-Menü

    /// <summary>Lässt den nächsten Bewohner dieser Art so reagieren, als hätte die Figur ihn geschlagen.</summary>
    void TestCounter(int kind)
    {
        if (!InKnightLand)
            JumpToRealm();
        Folk best = null;
        foreach (Folk f in knightFolk)
            if (f.kind == kind && (best == null || D(f.at.x, f.at.z) < D(best.at.x, best.at.z)))
                best = f;
        if (best == null)
            return;
        if (D(best.at.x, best.at.z) > 6)
        {
            WarpTo(best.at.x + Sin(best.dir) * 1.8f, best.at.z + Cos(best.dir) * 1.8f, 0);
            yaw = dir = best.dir + 3.1415927f;
        }
        StrikeFolk(best, best.at + Vector3.up);
    }

    void DrawStoryTools()
    {
        ToolNote("Debug jumps replace unsaved progress. B during a film reloads the last save.");
        DrawGrid(
            ("Royal magic", false, () => JumpToStory(StoryBind)),
            ("Shield deflection", false, () => JumpToStory(StoryDeflect)),
            ("Thrown into UFO", false, () => JumpToStory(StoryHurl)),
            ("Royal shove", false, () => JumpToStory(StoryShove)),
            ("UFO crash", false, () => { BeginMovie(false); JumpToFall(); }),
            ("Flight with the dragon", story == StoryFlight, () => JumpToStory(StoryFlight)),
            ("Water planet", Swimming, () => JumpToStory(StorySink)),
            ("Last pufferfish", false, () => JumpToStory(StorySuck)),
            ("Pirate ship", StoryPlace == PlaceShip && InRealm, () => JumpToStory(StoryWake)),
            ("Koalas overboard", false, ClearCrew),
            ("Jump to UFO", false, () => JumpToStory(StoryLeap)),
            ("Warp", false, () => JumpToStory(StoryWarp)),
            ("At the pole", false, () => JumpToStory(StoryPole)),
            ("Royal portrait", false, () => JumpToStory(StoryPortrait)),
            ("Captured on the UFO", story == StoryNet, () => JumpToStory(StoryNet)),
            ("Gorilla planet", story == StoryPole || story == StoryCaged, () => JumpToStory(StoryLanding)),
            ("Exhibition room", story == StoryPortrait, () => JumpToStory(StoryWalk)),
            ("Flight back with the UFO", story == StoryRide, () => JumpToStory(StoryFree)),
            ("Back to the castle", InKnightLand, () =>
            {
                ResetStory();
                JumpToRealm();
            })
        );
    }

    /// <summary>Beginnt die Reise an einem bestimmten Abschnitt.</summary>
    void JumpToStory(int part)
    {
        if (debugOpen) BeginMovie(false);
        if (state != StatePlaying && state != StatePaused || Visiting || Flinging)
            return;
        ResetStory();
        if (!InRealm)
            EnterRealm();
        realmVisited = true;
        if (part == StoryBind || part == StoryShove || part == StoryDeflect || part == StoryHurl)
        {
            WarpTo(QueenStand.x, AudiencePoint.z, 0);
            if (part == StoryBind) StartWrath();
            else
            {
                StartShove();
                if (part == StoryDeflect)
                {
                    stowFlights.Clear();
                    rodInHand = false;
                    shieldOwned = true;
                    shieldUp = 1;
                    magnetState = MagnetNone;
                    ufoParked = true;
                    if (wrathKing != null)
                    {
                        dir = yaw = Atan2(wrathKing.at.x - x, wrathKing.at.z - z);
                        DeflectShove();
                    }
                }
                if (part == StoryHurl && wrathKing != null)
                {
                    ufoParked = true;
                    StartHurl();
                }
            }
        }
        else if (part == StoryFlight)
        {
            WarpTo(RealmX, 30, 0);
            y = 50;
            dragonAt = AboveFigure();
            StartAct(DragonDuels);
            StartSkyFlight();
        }
        else if (part == StorySink)
            EnterSea();
        else if (part == StorySuck)
        {
            EnterSea();
            EnterPool();
            (x, z) = (RealmX + PufferX, SeaZ + 188);
            y = camY = SwimHeight(x, z);
            seaRound = Whole(cfg.pufferRounds) - 1;
            pufferOpen = 1;
            suckFrom = new Vector3(x, y, z);
            StartStory(StorySuck);
        }
        else if (part == StoryWake)
            WakeOnShip();
        else if (part == StoryNet || part == StoryLeap || part == StoryWarp)
        {
            WakeOnShip();
            storyBlack = 0;
            ClearCrew();
            shipFireTime = 7;
            (x, y, z) = (NetSpot.x, NetSpot.y, NetSpot.z);
            if (part == StoryLeap)
            {
                leapStart = new Vector3(RealmX + ShipHalf(0), y, ShipZ);
                StartStory(StoryLeap);
            }
            else
            {
                StartNet();
                if (part == StoryWarp) StartStory(StoryWarp);
            }
        }
        else if (part >= StoryLanding)
        {
            (x, z) = (RealmX, ApesZ);
            LandOnApePlanet();
            if (part == StoryLanding)
                return;
            padDrop = 0;
            story = part;
            (x, y, z) = (RealmX, 0, ApesZ + (part == StoryFree ? -12 : TempleZ + 11));
            camY = y;
            yaw = dir = part == StoryFree ? 3.1415927f : 0;
            dragonView = 0;
            ufoKey = part == StoryFree;
            ApeKing.at = new Vector3(0, 0, TempleZ + 13);
            for (int i = 0; i < ApeGuards; i++)
                apes[i].at = new Vector3(i % 2 == 0 ? -2.5f : 2.5f, 0, TempleZ + 9.5f + i);
            SendApesInside();
            if (part == StoryPole) StartPole();
            if (part == StoryPortrait)
            {
                ApeKing.at = ApeKing.goal = KingStage;
                z = ApesZ + HallEnd - 9;
                StartStory(StoryPortrait);
            }
            if (part == StoryFree)
            {
                boardFrom = BoardSpot + Vector3.back * 2;
                lidOpen = 1;
                StartStory(StoryBoard);
            }
        }
    }

    void ClearCrew()
    {
        foreach (Koala k in crew)
            if (!k.over)
                Overboard(k, new Vector3(k.at.x < 0 ? -1 : 1, 0, 0));
    }

    /// <summary>Schleier und Schwarzbild vor der Welt, hinter den Anzeigen.</summary>
    void DrawStoryVeil()
    {
        var all = new Rect(0, 0, ScreenW, ScreenH);
        if (storyVeil.a > .004f)
            Fill(all, storyVeil);
        if (storyBlack > .004f)
            Fill(all, new Color(0, 0, 0, Curve(storyBlack)));
    }
}

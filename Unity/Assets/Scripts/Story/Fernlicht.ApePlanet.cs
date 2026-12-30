using UnityEngine;

// Der Gorillaplanet: eine schwebende Insel mit Maya-Tempel. Ablauf: Landung, Fesselung am drehenden X-Pfahl, der König
// hält alle auf, gemeinsamer Gang in den Ausstellungsraum, das Porträt, Verbeugung, Zugang zum UFO, Rückflug.
// Koordinaten relativ zu (RealmX, ApesZ), der Tempel steht bei +z. Regler: Debug-Seite "Gorilla Planet".
public sealed partial class Fernlicht
{
    const float ApesZ = 4600,
        TempleZ = 10, // Vorderkante des Tempels
        HallEnd = TempleZ + 24, // Rückwand des Ausstellungsraums
        PoleSeconds = 1.6f; // die Magnetfesseln schnappen zu
    const int ApeGuards = 6;
    static readonly Vector3 PadSpot = new Vector3(0, .05f, -20), // das UFO liegt versenkt in seiner Grube
        PoleSpot = new Vector3(0, 0, -3),
        KingDoor = new Vector3(4.6f, 0, TempleZ + 9.6f),
        KingStage = new Vector3(5, 0, HallEnd - 3.4f);

    /// <summary>Gorilla auf seinem Planeten.</summary>
    class ApeFolk
    {
        public Vector3 at; // relativ zum Planeten
        public Vector3 goal;
        public float dir;
        public float face; // Blickrichtung, wenn er steht
        public float pace;
        public float step;
        public float gun; // Harpune im Anschlag, 0 bis 1
        public float kick; // über 0 = kein Bolzen im Rohr
        public float bow;
        public float point; // zeigt auf etwas
        public Vector3 pointAt;
        public bool king;
    }

    readonly ApeFolk[] apes = new ApeFolk[ApeGuards + 1];
    ApeFolk ApeKing => apes[ApeGuards];
    float poleTurn; // Drehwinkel des X-Pfahls
    float poleRate;
    float padDrop; // Höhe des UFOs über seiner Grube (m)
    float portraitLight; // Licht auf dem Gemälde, 0 bis 1
    Vector3 kingPalm;
    Vector3 storyPalm;
    float keyFlight = -1; // ab 0 hält der König den Zugang hin
    float kingHurry = 1; // Tempo des Königs gegenüber den Wachen
    bool ufoKey; // die Figur hat den Zugang
    bool ufoParked; // das UFO steht vor der Holzburg und wartet
    Vector3 boardFrom;
    readonly Vector3 parkSpot = new Vector3(0, .1f, 57);

    static float BoxGap(float a, float c, float halfWide, float halfDeep) =>
        Mathf.Max(Mathf.Abs(a) - halfWide, Mathf.Abs(c) - halfDeep);

    /// <summary>Negativ heißt begehbar: Insel ohne Tempel, dazu Gang und Halle.</summary>
    float ApesEdge(float a, float c)
    {
        float island = Dist(a, c - 8) - 38,
            outside = Max(
                .5f - BoxGap(a, c - TempleZ - 16, 15, 16),
                .5f - BoxGap(a, c - TempleZ - 3, 4.6f, 4.5f)
            ),
            rooms = Min(
                BoxGap(a, c - TempleZ - 2, 2.1f, 6.5f),
                BoxGap(a, c - TempleZ - 15.5f, 7.1f, 7.8f)
            ),
            dome = story == StoryPole || story == StoryCaged ? -9 : 2.5f - Dist(a - PadSpot.x, c - PadSpot.z),
            pole = story == StoryPole || story == StoryCaged ? -9 : .7f - Dist(a - PoleSpot.x, c - PoleSpot.z);
        // Säulen in der Halle
        float pillar = Max(
            .8f - Dist(Abs(a) - 5.2f, c - TempleZ - 10.5f),
            .8f - Dist(Abs(a) - 5.2f, c - TempleZ - 17)
        );
        return Max(Max(island, Min(outside, rooms)), Max(Max(dome, pole), pillar)) - 2.36f;
    }

    Vector3 ApesPoint(Vector3 at) => new Vector3(RealmX + at.x, at.y, ApesZ + at.z);

    /// <summary>Ankunft nach dem Zeitsprung: Das UFO sinkt vor dem Tempel in seine Grube.</summary>
    void LandOnApePlanet()
    {
        warpPart = shipLeft = shipFire = shipFireTime = 0;
        padDrop = 26;
        poleTurn = poleRate = portraitLight = 0;
        keyFlight = -1;
        ufoKey = false;
        kingHurry = 1;
        for (int i = 0; i <= ApeGuards; i++)
        {
            bool king = i == ApeGuards;
            // Bogen vor dem Tempeleingang, die Mitte bleibt für den König frei
            float side = i % 2 == 0 ? -1 : 1;
            int rank = i / 2;
            Vector3 at = king
                ? KingDoor
                : new Vector3(
                    side * (cfg.guardLane + 1.75f * rank),
                    0,
                    TempleZ - cfg.guardFront - .55f * rank * rank
                );
            apes[i] = new ApeFolk
            {
                at = at,
                goal = at,
                king = king,
                dir = Atan2(PoleSpot.x - at.x, PoleSpot.z - at.z),
            };
            apes[i].face = apes[i].dir;
        }
        StartStory(StoryLanding);
        RidePad();
        yaw = .1f;
        pitch = .12f;
        cameraReach = 1;
        lastCameraTime = clock;
    }

    /// <summary>Hält die Figur auf dem gelandeten UFO.</summary>
    void RidePad()
    {
        Vector3 at = ApesPoint(PadSpot + new Vector3(-3.2f, padDrop, 0));
        (x, y, z) = (at.x, at.y, at.z);
        camY = Max(camY, y - 1);
        grounded = true;
    }

    void TickApes(float dt)
    {
        flashWhite = Max(0, flashWhite - dt * .7f);
        TickApeFolk(dt);
        switch (story)
        {
            case StoryLanding:
                TickLanding(dt);
                break;
            case StoryCaged:
                TickCaged(dt);
                break;
            case StoryPole:
                TickPole(dt);
                break;
            case StoryWalk:
                TickWalk(dt);
                break;
            case StoryPortrait:
                TickPortrait(dt);
                break;
            case StoryFree:
                ApesFarewell(dt);
                TickBoarding(ApesPoint(PadSpot));
                break;
        }
    }

    void TickLanding(float dt)
    {
        const float seconds = 4.2f;
        float t = Sat(storyTime / seconds);
        padDrop = 26 * Sq(1 - t);
        RidePad();
        dragonView = Mathf.MoveTowards(dragonView, .5f, dt);
        yaw += Delta(-yaw) * Sat(dt);
        if (storyTime - dt < 2.6f && storyTime >= 2.6f)
            Sound("ufoLand", .8f);
        if (t < 1)
            return;
        // Kurzes Schwarzbild, danach hängt die Figur schon am Pfahl
        storyBlack = Sat((storyTime - seconds) * 1.6f);
        if (storyBlack < 1)
            return;
        padDrop = 0;
        StartStory(StoryCaged);
        Vector3 cage = ApesPoint(PoleSpot + CageShift);
        (x, y, z) = (cage.x, cage.y, cage.z);
        camY = y;
        dir = yaw = 0;
        pitch = .16f;
        lastCameraTime = clock;
        Remark("feedback.caged", 3.4f);
    }

    static readonly Vector3 CageShift = new Vector3(-2.4f, .02f, 2.1f);

    /// <summary>
    /// Vor dem Tempel: Die Figur liegt zusammengerollt im Netz. Die Wachen stehen vor dem Eingang, bereiten die Folter vor
    /// und laden ihre Harpunen nach. Am Ende zielen sie auf die Figur, dann hängt sie am Pfahl.
    /// </summary>
    void TickCaged(float dt)
    {
        float t = storyTime,
            before = t - dt,
            ends = Max(1.5f, cfg.cageTime);
        bool Reached(float moment) => before < moment && t >= moment;
        storyBlack = t < 1 ? Sat(1 - t * 1.4f) : Sat((t - ends) * 2.2f);
        dragonView = Mathf.MoveTowards(dragonView, .06f, dt);
        yaw += Delta(-cfg.poleView * Mathf.Deg2Rad - yaw) * Sat(dt * 1.5f);
        grounded = true;
        v = 0;
        if (t < ends && Whole(t * 1.2f) != Whole(before * 1.2f))
            Sound("apeDrum", .45f);
        if (Whole(t / 2.3f) != Whole(before / 2.3f))
            Cue(ExtraSound.ApeMurmur, "gorilla", ApesPoint(apes[Whole(t / 2.3f) % ApeGuards].at));
        for (int i = 0; i < ApeGuards; i++)
        {
            ApeFolk e = apes[i];
            // Harpune hoch, leeres Rohr, Bolzen rastet ein, am Schluss im Anschlag
            float own = t - .5f - .28f * i,
                load = Max(.6f, cfg.reloadTime);
            bool holds = own > 0,
                empty = own > .3f && own < load;
            e.gun = Mathf.MoveTowards(e.gun, holds ? 1 : 0, dt * 2.4f);
            e.kick = empty ? .25f + .75f * Sat(Sin(own * 6)) : 0;
            if (own - dt < load && own >= load)
                SoundAt("magClick", .7f, RealmX + e.at.x, 1, ApesZ + e.at.z);
            e.face = Atan2(x - RealmX - e.at.x, z - ApesZ - e.at.z);
        }
        if (Reached(ends * .55f))
            Remark("feedback.torture", 3);
        if (storyBlack < 1 || t < ends)
            return;
        StartPole();
    }

    void StartPole()
    {
        StartStory(StoryPole);
        x = RealmX + PoleSpot.x;
        z = ApesZ + PoleSpot.z;
        y = camY = 1.35f;
        dir = 0; // Gesicht zum Tempeleingang, dort stehen die Wachen
        yaw = cfg.poleView * Mathf.Deg2Rad;
        pitch = .1f;
        lastCameraTime = clock;
        Remark("feedback.pole", 3.4f);
    }

    /// <summary>Zusammengerollt im Netz: Knie an der Brust, Arme darum, der Kopf dazwischen.</summary>
    float poleAside; // Kamera neben Kreuz und Netz statt genau dahinter (m)

    void TickPoleView() =>
        poleAside = Lerp(
            poleAside,
            story == StoryPole ? cfg.poleSide : story == StoryCaged ? -.6f : 0,
            Sat(Mathf.Clamp(clock - lastCameraTime, 0, .1f) * 1.6f)
        );

    bool InNet => story == StoryNet && storyTime > .9f || story == StoryWarp || story == StoryLanding || story == StoryCaged;

    void PoseNet()
    {
        if (!InNet)
            return;
        float shiver = .05f * Sin(clock * 17) * Sat(Sin(clock * 1.1f) * 2);
        torsoLean.Aim(1.02f + shiver, 1);
        torsoTwist.Aim(.05f, 1);
        torsoRoll.Aim(0, 1);
        headNod.Aim(.62f + shiver, 1);
        foreach (Arm arm in arms)
        {
            arm.swing.Aim(-.78f + shiver, 1);
            arm.elbow.Aim(-1.55f, 1);
            arm.spread.Aim(.02f, 1);
        }
    }

    bool NetFoot(out float front, out float up, out float pitch, ref float side)
    {
        front = .34f;
        up = .52f;
        pitch = .5f;
        if (!InNet)
            return false;
        side = .1f;
        return true;
    }

    /// <summary>Zeitpunkte am Pfahl: Trommeln, Anschlag, Auftritt des Königs, Befreiung.</summary>
    void TickPole(float dt)
    {
        float t = storyTime,
            before = t - dt,
            ready = Max(3, cfg.sacrificeTime),
            free = ready + 5.2f;
        bool Reached(float moment) => before < moment && t >= moment;
        storyBlack = Sat(1 - t * 1.4f);
        dragonView = Mathf.MoveTowards(dragonView, .12f, dt);
        for (int i = 0; i < 4; i++)
            if (Reached(.5f + .28f * i))
            {
                Sound("magClick", .7f);
                shake = Max(shake, .05f);
            }
        bool stopped = t > ready + .6f;
        poleRate = Mathf.MoveTowards(
            poleRate,
            t > PoleSeconds + .4f && t < free - 1.4f ? cfg.poleSpin : 0,
            dt * (stopped ? 2.4f : .8f)
        );
        poleTurn += poleRate * dt;
        // Zum Schluss dreht er sich noch bis in die aufrechte Lage
        if (t > free - 1.4f)
            poleTurn += Delta(-poleTurn) * Sat(dt * 4);
        grounded = false;
        v = 0;
        y = 1.35f;
        if (t < ready && Whole(t * 1.6f) != Whole(before * 1.6f))
            Sound("apeDrum", .5f);
        for (int i = 0; i < ApeGuards; i++)
        {
            float aims = t > ready - 3.2f + .22f * i && !stopped ? 1 : 0;
            apes[i].gun = Mathf.MoveTowards(apes[i].gun, aims, dt * 2.4f);
            apes[i].kick = 0;
            if (stopped)
                apes[i].face = Atan2(ApeKing.at.x - apes[i].at.x, ApeKing.at.z - apes[i].at.z);
        }
        // Der König kommt aus der Halle durch das Tor
        if (Reached(ready - 6))
            ApeKing.goal = new Vector3(0, 0, TempleZ + 9);
        // Im letzten Moment tritt er durch das Tor
        if (Reached(ready - 1.3f))
        {
            kingHurry = cfg.kingHurry;
            ApeKing.goal = new Vector3(0, 0, TempleZ - 3.4f);
            Sound("thump", .6f);
        }
        if (Reached(ready - 3.2f))
            Remark("feedback.sacrifice", 3);
        if (Reached(ready))
        {
            Announce("feedback.kingStops", 3.4f);
            Sound("apeKing", 1);
            shake = Max(shake, .16f);
            ApeKing.goal = PoleSpot + new Vector3(1.5f, 0, 4.2f);
        }
        ApeKing.point = Mathf.MoveTowards(
            ApeKing.point,
            t > ready && t < ready + 2.4f ? 1 : 0,
            dt * 4
        );
        ApeKing.pointAt = PoleSpot + Vector3.up * 2;
        ApeKing.face = Atan2(PoleSpot.x - ApeKing.at.x, PoleSpot.z - ApeKing.at.z);
        if (!Reached(free))
            return;
        for (int i = 0; i < 4; i++)
            Sound("magClick", .4f);
        StartStory(StoryWalk);
        // Vor dem Pfahl auf die Füße
        kingHurry = 1;
        x = RealmX + PoleSpot.x - 2.2f;
        z = ApesZ + PoleSpot.z + 2.2f;
        y = camY = 0;
        grounded = true;
        yaw = dir = 0;
        dragonView = 0;
        landing.speed += 1.2f;
        Sound("thump", .45f);
        Announce("feedback.kingLeads", 4);
    }

    void TickWalk(float dt)
    {
        dragonView = 0;
        SendApesInside();
        float a = x - RealmX,
            c = z - ApesZ;
        // Der König wartet, wenn die Figur nicht nachkommt
        if (ApeKing.at.z > c + 11 && ApeKing.at.z < HallEnd - 6)
            ApeKing.goal = ApeKing.at;
        bool there = (ApeKing.at - KingStage).magnitude < 1;
        if (Whole(storyTime / 14) != Whole((storyTime - dt) / 14))
            Announce(there ? "feedback.kingWaits" : "feedback.kingLeads", 3);
        if (!there || c < HallEnd - 11 || Abs(a) > 7)
            return;
        StartStory(StoryPortrait);
        Sound("apeAwe", .7f);
    }

    /// <summary>Der König geht voran zum Gemälde, die Wachen folgen und stellen sich in zwei Reihen auf.</summary>
    void SendApesInside()
    {
        ApeKing.goal = Inside(ApeKing.at, KingStage, 0);
        ApeKing.face = 3.6f;
        for (int i = 0; i < ApeGuards; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            var spot = new Vector3(side * 3.9f, 0, HallEnd - 10.2f - 2.3f * (i / 2));
            apes[i].goal = Inside(apes[i].at, spot, side);
            apes[i].face = Atan2(-spot.x * .3f, HallEnd - spot.z);
        }
    }

    /// <summary>Nächster Wegpunkt durch die Tür zu einem Platz in der Halle.</summary>
    static Vector3 Inside(Vector3 at, Vector3 spot, float lane)
    {
        if (at.z < TempleZ - 4)
            return at.z < PoleSpot.z + 1.5f && Mathf.Abs(at.x) < 2.4f
                ? new Vector3(3.4f * (lane < 0 ? -1 : 1), 0, 0)
                : new Vector3(lane, 0, TempleZ - 3.8f);
        return at.z < TempleZ + 9 ? new Vector3(lane * .9f, 0, TempleZ + 9.3f) : spot;
    }

    const float PortraitUnderstood = 5.2f,
        PortraitPoints = 6.4f,
        PortraitBows = 9;
    float portraitTaken; // Sekunden seit der Übergabe

    /// <summary>Ab hier hält der König den Schlüssel hin. Die Figur geht selbst zu ihm und berührt ihn.</summary>
    bool KeyWaits => story == StoryPortrait && keyFlight >= 0;

    /// <summary>
    /// Vor dem Gemälde: Der König steht daneben und zeigt darauf, alle staunen. Dann zeigt er auf die Figur, alle verbeugen
    /// sich, auch er. Dabei hält er den Zugang zum UFO hin und bleibt so stehen, bis die Figur ihn holt.
    /// </summary>
    void TickPortrait(float dt)
    {
        float t = storyTime,
            before = t - dt;
        bool Reached(float moment) => before < moment && t >= moment;
        portraitLight = Mathf.MoveTowards(portraitLight, 1, dt * .6f);
        var me = new Vector3(x - RealmX, 0, z - ApesZ);
        if (!KeyWaits)
        {
            // Die Figur tritt vor das Gemälde
            Vector3 way = new Vector3(0, 0, HallEnd - 9) - me;
            if (way.magnitude > .15f && t < PortraitPoints)
            {
                Vector3 step = way.normalized * Min(way.magnitude, 1.9f * dt);
                x += step.x;
                z += step.z;
                storyPace = 1.9f;
                dir += Delta(Atan2(way.x, way.z) - dir) * Sat(dt * 6);
            }
            else
            {
                storyPace = 0;
                // Erst zum Gemälde, dann zum König, der sich vor ihr verbeugt
                float toKing = Atan2(ApeKing.at.x - me.x, ApeKing.at.z - me.z);
                dir += Delta((t > PortraitPoints - .4f ? toKing : 0) - dir) * Sat(dt * 4);
            }
            y = 0;
            grounded = true;
            bool turned = t > PortraitUnderstood + .4f;
            yaw += Delta((turned ? .52f : .06f) - yaw) * Sat(dt * 2.6f);
            pitch = Lerp(pitch, turned ? .06f : -.06f, Sat(dt * 2));
            dragonView = Mathf.MoveTowards(dragonView, turned ? .1f : 0, dt);
        }
        else
            dragonView = Mathf.MoveTowards(dragonView, 0, dt * .5f);
        if (Reached(.5f))
            Announce("feedback.portrait", 4.2f);
        if (Reached(2.4f))
            Sound("apeAwe", .8f);
        if (Reached(PortraitUnderstood))
        {
            Sound("apeAwe", 1);
            Announce("feedback.legend", 3.4f);
        }
        if (Reached(PortraitBows))
        {
            Sound("apeAwe", .8f);
            Remark("feedback.bowing", 3.6f);
        }
        ApeKing.goal = Inside(ApeKing.at, KingStage, 0);
        for (int i = 0; i <= ApeGuards; i++)
        {
            ApeFolk e = apes[i];
            float late = .16f * i;
            bool shows = e.king && t < PortraitUnderstood + .5f;
            float toMe = Atan2(me.x - e.at.x, me.z - e.at.z);
            e.pointAt = shows ? new Vector3(0, 4, HallEnd) : me + Vector3.up * 1.2f;
            // Auch die Wachen heben beim Staunen die Hand zum Bild
            bool marvels = !e.king && t > 2.4f + late && t < PortraitUnderstood;
            if (marvels)
                e.pointAt = new Vector3(0, 4, HallEnd);
            e.point = Mathf.MoveTowards(
                e.point,
                shows || marvels || t > PortraitPoints + late && t < PortraitBows ? 1 : 0,
                dt * 3
            );
            float bow = t > PortraitBows + late && portraitTaken < cfg.keySalute ? cfg.keyBow : 0;
            e.bow = Mathf.MoveTowards(e.bow, bow, dt * 1.3f);
            if (shows)
                e.face = -.9f;
            else if (t > PortraitUnderstood + .5f + late && !KeyWaits)
                e.face = toMe;
        }
        if (!KeyWaits)
        {
            if (t < PortraitBows + cfg.keyHold)
                return;
            // Tief verbeugt streckt er den Zugang hin
            keyFlight = portraitTaken = 0;
            Sound("keyShine", cfg.keySound);
            Announce("feedback.ufoKey", 4);
        }
        if (!ufoKey)
        {
            if (Whole((t - PortraitBows) / 12) != Whole((before - PortraitBows) / 12))
                Remark("feedback.takeKey", 3);
            Vector3 king = ApesPoint(ApeKing.at);
            if (D(king.x, king.z) > cfg.keyReach && !MagnetCollects(king + Vector3.up * 1.2f))
                return;
            ufoKey = true;
            StartStow("ufoKey", KeyInHand);
            Sound("take", .7f);
            Sound("reward", cfg.keySound);
            Feedback(Txt("feedback.keyTaken"), 3.4f, true);
            Burst(x, 1.3f, z, "kitGlowFlake", Mathf.RoundToInt(cfg.keySparks), .1f);
        }
        portraitTaken += dt;
        if (portraitTaken < cfg.keySalute)
            return;
        keyFlight = -1;
        dragonView = 0;
        StartStory(StoryFree);
    }

    Vector3 KeyInHand => kingPalm + Vector3.up * .32f;

    /// <summary>
    /// Ist die Kuppel offen (siehe Fernlicht.UfoLid.cs), trägt ein Sprung hinein und löst den Flug aus. Gilt für das UFO am Tempel
    /// und für das vor der Holzburg.
    /// </summary>
    void TickBoarding(Vector3 ufo)
    {
        if (grounded || lidOpen < .6f || D(ufo.x, ufo.z) > cfg.lidReach || Visiting)
            return;
        boardFrom = new Vector3(x, y, z);
        StartStory(StoryBoard);
        Sound("jump", .6f);
    }

    float templeBow; // so lange verbeugen sie sich noch (s)

    /// <summary>Die Figur steht im Tempeleingang.</summary>
    bool InTempleGate =>
        Abs(x - RealmX) < 3 && z - ApesZ > TempleZ - 2.6f && z - ApesZ < TempleZ + 8.4f;

    /// <summary>
    /// Mit dem Zugang zum UFO wird die Figur geehrt: Die Wachen gehen voraus und stehen am Tempeleingang Spalier. Sobald
    /// sie ihn betritt, verbeugen sich alle Gorillas.
    /// </summary>
    void HonourAtGate(float dt)
    {
        if (InTempleGate && cfg.templeBow > 0)
        {
            if (templeBow <= 0)
            {
                Sound("apeAwe", .8f);
                Remark("feedback.honour", 3);
            }
            templeBow = cfg.templeBow;
        }
        templeBow = Max(0, templeBow - dt);
        for (int i = 0; i <= ApeGuards; i++)
        {
            ApeFolk e = apes[i];
            e.bow = Mathf.MoveTowards(e.bow, templeBow > 0 ? 1 : 0, dt * 1.5f);
            if (templeBow > 0)
            {
                e.goal = e.at;
                continue;
            }
            float side = i % 2 == 0 ? -1 : 1;
            e.goal = e.king
                ? new Vector3(0, 0, TempleZ + 12)
                : Outside(e.at, new Vector3(2.7f * side, 0, TempleZ - 3.6f - 2.1f * (i / 2)), side);
        }
    }

    /// <summary>Nächster Wegpunkt aus der Halle vor den Tempel.</summary>
    static Vector3 Outside(Vector3 at, Vector3 spot, float lane)
    {
        if (at.z > TempleZ + 9.6f && Mathf.Abs(at.x - lane * .9f) > .5f)
            return new Vector3(lane * .9f, 0, Mathf.Min(at.z, TempleZ + 10));
        return at.z > TempleZ - 2.2f ? new Vector3(lane * .9f, 0, TempleZ - 2.6f) : spot;
    }

    /// <summary>Hinweis auf die Kuppel des UFOs. Die Gorillas sehen der Figur nach.</summary>
    void ApesFarewell(float dt)
    {
        const float often = 16;
        if (Whole((storyTime + often - 1) / often) > Whole((storyTime - dt + often - 1) / often))
            Remark("feedback.dome", 4);
        HonourAtGate(dt);
        foreach (ApeFolk e in apes)
        {
            e.point = Mathf.MoveTowards(e.point, 0, dt * 2);
            e.face = Atan2(x - RealmX - e.at.x, z - ApesZ - e.at.z);
        }
    }

    void TickApeFolk(float dt)
    {
        foreach (ApeFolk e in apes)
        {
            if (e == null)
                continue;
            Vector3 way = e.goal - e.at;
            way.y = 0;
            float far = way.magnitude,
                wanted = far > .25f ? cfg.apeWalk * (e.king ? kingHurry : 1) * Sat(far) : 0;
            e.pace = Lerp(e.pace, wanted, dt * 5);
            if (far > .02f)
                e.at += way / far * Min(far, e.pace * dt);
            e.step += dt * 3.1f * e.pace;
            e.dir += Delta((wanted > 0 ? Atan2(way.x, way.z) : e.face) - e.dir) * Sat(dt * 5);
        }
    }

    /// <summary>Sprechblase in der Farbe der Gorillas.</summary>
    void Announce(string key, float seconds)
    {
        Remark(key, seconds);
        speaker = SpeakerApe;
        Sound("gorilla", .4f);
    }

    /// <summary>Arme und Beine liegen auf dem X. Anfangs und beim Drehen zerrt die Figur an den Fesseln.</summary>
    void PosePole()
    {
        if (story != StoryPole)
            return;
        float struggle = Sin(clock * 9) * Sat(Sin(clock * 1.3f) * 2);
        torsoLean.Aim(-.04f, 1);
        torsoTwist.Aim(.07f * struggle, 1);
        torsoRoll.Aim(.04f * struggle, 1);
        headNod.Aim(-.05f + .1f * struggle, 1);
        foreach (Arm arm in arms)
        {
            arm.swing.Aim(0, 1);
            arm.elbow.Aim(-.06f, 1);
            arm.spread.Aim(2.35f, 1);
        }
    }

    bool PoleFoot(out float front, out float up, out float pitch, ref float side)
    {
        front = 0;
        up = .05f;
        pitch = .5f;
        if (story != StoryPole)
            return false;
        side = .4f;
        return true;
    }

    /// <summary>Freier Anteil der Strecke vom Kopf zur Kamera, damit sie im Tempel nicht in der Mauer steckt.</summary>
    float TempleLimit(float head, float ax, float ay, float az)
    {
        if (!InRealm || StoryPlace != PlaceApes)
            return 1;
        for (int j = 1; j <= 32; j++)
        {
            float s = j / 32f;
            if (TempleSolid(x + ax * s - RealmX, head + ay * s, z + az * s - ApesZ - TempleZ))
                return Max(.12f, s - .05f);
        }
        return 1;
    }

    /// <summary>Punkt im Mauerwerk? c zählt ab der Vorderkante des Tempels.</summary>
    static bool TempleSolid(float a, float h, float c)
    {
        a = Mathf.Abs(a);
        if (a < 7.7f && c > 7.2f && c < 24.1f && h < 7.8f || a < 2.3f && c < 7.5f && h < 4.9f)
            return false;
        if (a < 4.5f && c > -2.3f && c < 7 && h < 7)
            return true;
        int step = Mathf.Max(0, Mathf.FloorToInt(h / 2.1f));
        return step < 6
            && a < 15.6f - 2.2f * step
            && c > 2.2f * step - .1f
            && c < 32.1f - 2.2f * step;
    }
}

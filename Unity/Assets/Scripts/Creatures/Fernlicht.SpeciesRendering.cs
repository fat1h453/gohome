using UnityEngine;

// Darstellung und Animation der Tierarten aus PlaceNewSpecies. Gorilla, Wolf, Eichhörnchen, Käfer, Krabbe und
// Biene stehen in Fernlicht.WildlifeRendering.cs. Die Modelle stammen aus Blender/build_creatures.py.
// Jedes Tier steht auf einem Bodenpunkt (Root). Der Rumpf bewegt sich darüber, die Beine erreichen ihre
// Bodenpunkte über zwei Gelenke (Limb). So bleiben die Füße auch beim Ducken und Aufrichten am Boden.
public sealed partial class Fernlicht
{
    /// <summary>Haltung eines Tiers in diesem Bild, abgeleitet aus dem Spielzustand.</summary>
    struct Pose
    {
        public float pace; // Lauftempo 0 bis 1
        public float still; // Gegenstück zu pace
        public float time; // Zeit für Ruhebewegungen
        public float step; // Schrittphase

        // Ablauf des Angriffs aus Fernlicht.Blows.cs. Alle Werte laufen stetig, auch bei einem Abbruch.
        public float windup; // Fortschritt des Ausholens: 0 bis 1 über die ganze Dauer
        public float held; // Spannung: 1 beim Ausholen, 0 ab dem Treffer. Alles aus windup damit malnehmen.
        public float charge; // Ausholen: 0 bis 1, das Warnsignal vor dem Angriff
        public float strike; // Zuschlagen: beim Treffer rund .8, danach 1, hält kurz und geht zurück
        public float leap; // Sprung: 0 bis 1 bis 0, vom Beginn des Schlags bis kurz nach dem Treffer
        public float bite; // Maul: 1 beim Treffer, schnappt gleich danach zu
        public float recoil; // Treffer: 1 bis 0
        public float fallen; // Umfallen beim Sterben: 0 bis 1
        public float angry; // 1 = greift an
        public float night; // 0 bis 1
        public string lid; // Modell des geschlossenen Augenlids, null = Augen offen
        public Mood mood; // Körpersprache der Freunde, siehe Fernlicht.JunglePeace.cs
    }

    /// <summary>
    /// Haltung eines Tiers. dead ist die Zeit seit seinem Tod, fallen sein Umfallen von 0 bis 1.
    /// </summary>
    Pose PoseOf(Animal e, float dead, float fallen, float nightLevel)
    {
        BlowPose look = e.look;
        float power = cfg.blowPower;
        if (speciesTable.TryGetValue(e.id, out Species species))
            power *= species.force;
        // Beim Zurückweichen setzt es ein paar kleine Schritte rückwärts, statt zu rutschen
        float walking = e.pace * (1 - fallen),
            pace = Max(walking, .5f * look.retreat * (1 - fallen));
        return new Pose
        {
            pace = pace,
            still = 1 - pace,
            time = clock - dead + e.phase,
            step = e.stride + 1.7f * look.strike * (1 - walking),
            windup = look.windup,
            held = look.held,
            charge = Curve(Sat(look.windup * 1.9f)) * look.held,
            strike = look.strike * power,
            leap = look.leap * power,
            bite = look.bite,
            recoil = look.recoil * Sat(1 - dead * 4),
            fallen = fallen,
            angry = look.angry,
            night = nightLevel,
        };
    }

    /// <summary>Zeichnet alle Arten außer Fuchs und Fisch. sink: Versinken nach dem Tod in Metern.</summary>
    void DrawNewSpecies(Animal e, Pose p, float sink)
    {
        switch (e.kind)
        {
            case KindForest:
                DrawSquirrel(e, p, sink);
                break;
            case KindBeetle:
                DrawBeetle(e, p, sink);
                break;
            case KindWolf:
                DrawWolf(e, p, sink);
                break;
            case KindCrab:
                DrawCrab(e, p, sink);
                break;
            case KindGorilla:
                DrawGorilla(e, p, sink);
                break;
            case KindDog:
                DrawDog(e, p, sink);
                break;
            case KindBear:
                DrawBear(e, p, sink);
                break;
            case KindLizard:
                DrawLizard(e, p, sink);
                break;
            case KindMonkey:
                DrawMonkey(e, p, sink);
                break;
            case KindKangaroo:
                DrawKangaroo(e, p, sink);
                break;
            case KindShark:
                DrawShark(e, p, sink);
                break;
            case KindScorpion:
                DrawScorpion(e, p, sink);
                break;
            case KindSnake:
                DrawSnake(e, p, sink);
                break;
            case KindDino:
                DrawDino(e, p, sink);
                break;
            case KindWasp:
                DrawWasp(e, p, sink);
                break;
            case KindOwl:
            case KindSnail:
            case KindYeti:
            case KindSquid:
                DrawNightCreature(e, p, sink);
                break;
        }
    }

    /// <summary>Stellt ein Tier auf den Boden. Beim Sterben kippt es zur Seite und versinkt danach.</summary>
    void Stand(Animal e, Pose p, float lunge, float halfWidth, float sink, float size)
    {
        float forward = lunge - .22f * p.recoil;
        Root(
            e.x + Sin(e.dir) * forward,
            e.y + halfWidth * p.fallen * size - sink + .1f * Sin(p.fallen * 3.14159f),
            e.z + Cos(e.dir) * forward,
            e.dir,
            e.slope * (1 - p.fallen),
            1.5f * p.fallen
                + (.16f * SleepTurn(e) + .035f * SleepBreath(e)) * p.mood.sleep * (1 - p.mood.hang)
                + .09f * p.recoil * Sin(clock * 47)
                + .012f * p.angry * cfg.threat * Sin(clock * 39),
            size * (1 + .04f * p.mood.sleep * (SleepBreath(e) - .4f) + .07f * p.angry * cfg.threat)
        );
        MoodRoot(e, p.mood, size);
        if (e.flat)
        {
            // Platt gefahren wie eine Briefmarke, dann springt es federnd zurück in Form
            float flat = DazeOf(e, cfg.snailFlat);
            parent *= Matrix4x4.Scale(new Vector3(1 + .35f * flat, 1 - .86f * flat, 1 + .35f * flat));
        }
    }

    /// <summary>Zeichnet ein Teil und macht sein Gelenk zum neuen Bezugspunkt. Liefert den vorigen Bezugspunkt.</summary>
    Matrix4x4 Joint(
        string id,
        float a,
        float b,
        float c,
        float heading,
        float tilt,
        float roll,
        float size = 1,
        float side = 1
    )
    {
        Matrix4x4 before = parent;
        parent =
            parent
            * Matrix4x4.TRS(
                new Vector3(a, b, c),
                Rotation(heading, tilt, roll),
                new Vector3(size * side, size, size)
            );
        if (id != null)
            Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        return before;
    }

    /// <summary>
    /// Bein oder Arm aus zwei Teilen, das von hip bis foot reicht (beide relativ zum Bezugspunkt).
    /// bend = 1 knickt nach vorne, -1 nach hinten. Liefert den Knöchel.
    /// </summary>
    Vector3 Limb(
        string upper,
        string lower,
        Vector3 hip,
        Vector3 foot,
        float upperLength,
        float lowerLength,
        float bend,
        float side
    )
    {
        float dy = foot.y - hip.y,
            dz = foot.z - hip.z;
        float span = Mathf.Clamp(
            Dist(dy, dz),
            Abs(upperLength - lowerLength) + .01f,
            (upperLength + lowerLength) * .998f
        );
        float aim = Atan2(-dz, -dy);
        float knee =
            (upperLength * upperLength + span * span - lowerLength * lowerLength)
            / (2 * upperLength * span);
        float a = aim - bend * Mathf.Acos(Mathf.Clamp(knee, -1, 1));
        float ky = hip.y - upperLength * Cos(a),
            kz = hip.z - upperLength * Sin(a);
        float ey = hip.y - span * Cos(aim),
            ez = hip.z - span * Sin(aim);
        float b = Atan2(-(ez - kz), -(ey - ky));
        Put(upper, hip.x, hip.y, hip.z, 0, a, 0, side, 1, 1, true);
        Put(lower, hip.x, ky, kz, 0, b, 0, side, 1, 1, true);
        limbKnee = new Vector3(hip.x, ky, kz);
        limbTilt = b;
        return new Vector3(hip.x, ey, ez);
    }

    /// <summary>Fußpunkt im Schritt: Standphase am Boden nach hinten, Schwungphase angehoben nach vorne.</summary>
    Vector3 Step(float side, float rest, float phase, float length, float lift, float pace)
    {
        return new Vector3(
            side,
            lift * Max(0, -Sin(phase)) * pace,
            rest + length * Cos(phase) * pace
        );
    }

    /// <summary>Rumpf mit Neigung um einen Punkt, zum Beispiel um die Hinterbeine beim Aufrichten.</summary>
    static Matrix4x4 Tilted(float height, float forward, float tilt, float roll, Vector3 pivot)
    {
        Quaternion turn = Rotation(0, tilt, roll);
        return Matrix4x4.TRS(
            new Vector3(0, height, forward) + pivot - turn * pivot,
            turn,
            Vector3.one
        );
    }

    /// <summary>Husky und Lawinenhund. Bei Tag wedeln sie, setzen sich hin und hecheln.</summary>
    void DrawDog(Animal e, Pose p, float sink)
    {
        string id = e.id == "husky" ? "husky" : "rescue";
        float size = e.id == "husky" ? 1.08f : 1.2f;
        float sit =
            Curve(Sat(Sin(p.time * .37f) * 3 - 1.2f))
            * Sat(1 - p.pace * 4)
            * (1 - p.angry)
            * (1 - p.fallen);
        Stand(e, p, .62f * p.strike - .16f * p.charge, .17f, sink, size);
        Matrix4x4 ground = parent;
        float bounce = .035f * Sin(p.step * 2 + .6f) * p.pace;
        float leap = .2f * p.leap;
        Matrix4x4 trunk = Tilted(
            .585f
                + bounce
                + leap
                - .07f * p.charge
                - .17f * sit
                + .008f * Sin(p.time * 3.2f) * p.still,
            0,
            .2f * p.charge
                - .36f * p.leap
                + .1f * p.strike
                - .46f * sit
                + .05f * Sin(p.step * 2) * p.pace
                - .2f * p.recoil,
            .04f * Sin(p.step) * p.pace,
            Vector3.zero
        );
        for (int s = -1; s <= 1; s += 2)
        for (int end = -1; end <= 1; end += 2)
        {
            Vector3 hip = trunk.MultiplyPoint3x4(new Vector3(.125f * s, -.05f, .3f * end));
            float phase = p.step + (s == end ? 0 : 3.14159f);
            Vector3 foot = Step(
                hip.x,
                .3f * end + .02f + (end < 0 ? .17f * sit : 0),
                phase,
                .3f,
                .16f,
                p.pace
            );
            foot.y += leap * (end > 0 ? 1.5f : .5f) + .28f * p.fallen;
            foot.z += end * .16f * p.strike + (end > 0 ? .1f * p.charge : 0);
            Limb(id + "Leg", id + "Paw", hip, foot, .28f, .3f, end > 0 ? -1 : 1, s);
        }
        parent = ground * trunk;
        Put(id + "Body", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        float wag = (1 - p.angry) * (.35f + .25f * p.still) * Sin(p.time * 9.5f);
        Matrix4x4 body = Joint(
            id + "Tail",
            0,
            .11f,
            -.5f,
            wag + .2f * Sin(p.step) * p.pace,
            .35f * p.angry - .3f * p.charge + .8f * p.fallen,
            .4f * wag
        );
        parent = body;
        float look = .45f * Sin(p.time * .83f) * p.still * (1 - .8f * p.angry);
        Joint(
            id + "Head",
            0,
            .2f,
            .5f,
            look,
            .46f * sit
                + .3f * p.charge
                - .25f * p.leap
                + .18f * p.strike
                + .06f * Sin(p.step * 2 + 1) * p.pace
                + .5f * p.fallen,
            .22f * Sin(p.time * .61f) * p.still * (1 - p.angry)
        );
        float pant =
            (1 - p.angry) * (.17f + .06f * Sin(p.time * 11))
            + .16f * p.angry * (1 - .8f * Sat(p.strike - p.bite))
            + .3f * p.charge
            + .5f * p.bite;
        Part(id + "Jaw", 0, -.015f, .2f, pant, 0);
        Eyes(p, .14f, .285f, .088f);
        parent = body;
    }

    /// <summary>
    /// Eisbär mit brennenden Chrom-Schlagringen und Braunbär mit Chromschuhen. Vor dem Prankenhieb richten sie sich
    /// hoch auf. Beide Modellsätze haben gleiche Maße und Drehpunkte.
    /// </summary>
    void DrawBear(Animal e, Pose p, float sink)
    {
        bool brown = e.id == "brownBear";
        Stand(e, p, .75f * p.strike, .42f, sink, 1.05f);
        Matrix4x4 ground = parent;
        float rear = p.charge;
        float bounce = .045f * Sin(p.step * 2) * p.pace;
        Matrix4x4 trunk = Tilted(
            1.0f + bounce + .06f * rear + .012f * Sin(p.time * 1.9f) * p.still,
            0,
            -.98f * rear + .17f * p.strike + .03f * Sin(p.step * 2) * p.pace,
            .055f * Sin(p.step) * p.pace,
            new Vector3(0, -.22f, -.55f)
        );
        for (int s = -1; s <= 1; s += 2)
        for (int end = -1; end <= 1; end += 2)
        {
            Vector3 hip = trunk.MultiplyPoint3x4(
                new Vector3(.28f * s, -.2f, end > 0 ? .42f : -.55f)
            );
            float phase = p.step + (s == 1 ? 0 : 3.14159f) + (end > 0 ? .9f : 0);
            Vector3 foot = Step(hip.x, end > 0 ? .46f : -.5f, phase, .38f, .2f, p.pace);
            if (end > 0)
            {
                // Pranken: oben beim Ausholen, beim Treffer auf Brusthöhe der Figur, danach schlagen sie auf
                foot.z += .42f * p.strike;
                foot.y = Lerp(foot.y, hip.y + .28f + .1f * s + .05f * Sin(p.time * 9 + s), rear);
                foot.z = Lerp(foot.z, hip.z + .62f, rear);
                float claw = p.bite * (s > 0 ? 1 : .6f);
                foot.y = Lerp(foot.y, 1.02f, claw);
                foot.z = Lerp(foot.z, hip.z + .72f, claw);
            }
            foot.y += .4f * p.fallen;
            Limb(
                brown ? "brownLeg" : "bearLeg",
                brown ? "brownPaw" : "bearPaw",
                hip,
                foot,
                .42f,
                .43f,
                end > 0 ? -1 : 1,
                s
            );
            if (brown)
                Wear("bearShoe", s, cfg.brownShoeSize);
            else if (end > 0)
            {
                Wear("bearKnuckle", s, cfg.bearKnuckleSize);
                KnuckleFlames(e, p, s);
            }
        }
        parent = ground * trunk;
        Put(brown ? "brownBody" : "bearBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Matrix4x4 body = Joint(
            brown ? "brownHead" : "bearHead",
            0,
            .16f,
            .92f,
            .33f * Sin(p.time * .7f) * p.still * (1 - .7f * p.angry),
            .62f * rear
                + .16f * Sq(Max(0, Sin(p.time * .53f))) * p.still * (1 - p.angry)
                + .05f * Sin(p.step * 2) * p.pace
                - .1f * p.strike
                + .35f * p.fallen,
            .05f * Sin(p.step) * p.pace
        );
        Part(
            brown ? "brownJaw" : "bearJaw",
            0,
            -.07f,
            .24f,
            .05f + .6f * p.charge + .55f * p.bite + .15f * p.strike + .02f * Sin(p.time * 2),
            0
        );
        Eyes(p, .15f, .335f, .115f);
        parent = body;
    }

    /// <summary>Kragenechse. Der leuchtende Kragen klappt auf, wenn sie den Spieler bemerkt und ausholt.</summary>
    void DrawLizard(Animal e, Pose p, float sink)
    {
        Stand(e, p, .5f * p.strike - .1f * p.charge, .1f, sink, 2f);
        Matrix4x4 ground = parent;
        float wave = Sin(p.step) * p.pace;
        float up = p.charge;
        Matrix4x4 trunk = Tilted(
            .215f + .012f * Sin(p.time * 2.3f) + .04f * up + .09f * p.leap - .13f * p.mood.sleep,
            0,
            -.62f * up + .3f * p.mood.bow - .1f * p.angry * p.still + .12f * p.strike,
            0,
            new Vector3(0, -.05f, -.24f)
        );
        parent = ground * trunk;
        Put("lizardBody", 0, 0, 0, .14f * wave, 0, 0, 1, 1, 1, true);
        Matrix4x4 body = parent;
        for (int s = -1; s <= 1; s += 2)
        for (int end = -1; end <= 1; end += 2)
        {
            float phase = p.step + (s == end ? 0 : 3.14159f);
            Put(
                "lizardLeg",
                .1f * s,
                0,
                .22f * end,
                s * (.62f * Cos(phase) * p.pace - .25f * end),
                (end > 0 ? .5f : .55f) * up - .45f * end * p.leap,
                s
                    * (
                        .5f * Max(0, -Sin(phase)) * p.pace
                        + (end > 0 ? .35f * up : 0)
                        + 1.05f * p.mood.sleep
                    ),
                s,
                1,
                1,
                true
            );
        }
        // Schwanz als Kette, jede Stufe etwas dünner
        Joint(null, 0, .01f, -.34f, 0, .3f * up, 0);
        for (int i = 0; i < 5; i++)
        {
            float bend =
                .3f * Sin(p.step - .8f - i * .8f) * p.pace
                + .16f * Sin(p.time * 1.6f - i * .9f) * p.still
                + (.52f + .03f * SleepBreath(e)) * p.mood.sleep; // im Schlaf legt er sich um den Körper
            Joint("lizardTail", 0, 0, i == 0 ? 0 : -.25f, bend, .06f, 0, i == 0 ? 1 : .8f);
        }
        parent = body;
        Joint(
            "lizardHead",
            0,
            .055f,
            .38f,
            .55f * p.mood.sleep
                + Lerp(
                    .4f * Sin(p.time * 1.1f),
                    .75f * Snappy(p.time * 1.7f, 3) * (1 - p.mood.sleep),
                    cfg.lizardJerk
                )
                    * p.still
                    * (1 - p.angry)
                - .1f * wave,
            .5f * up
                - .1f * p.strike
                + .1f * Sq(Max(0, Sin(p.time * 2.4f))) * p.still
                + .55f * p.mood.bow * Sin(clock * 9)
                + .2f * p.mood.sleep,
            0
        );
        float open = (.3f + .28f * p.angry + .55f * p.charge) * (1 - .6f * p.mood.sleep);
        open *= 1 + .05f * Sin(clock * 31) * p.charge;
        Put("lizardFrill", 0, 0, -.02f, 0, 0, 0, open, open, .6f + .4f * open, true);
        Part("lizardJaw", 0, -.03f, .045f, .04f + .6f * p.charge + .65f * p.bite, 0);
        Eyes(p, .08f, .1f, .115f);
        parent = body;
    }

    /// <summary>Affe mit Fliegerbrille. Reißt vor dem Angriff beide Arme hoch.</summary>
    void DrawMonkey(Animal e, Pose p, float sink)
    {
        bool genius = e == inventor; // siehe Fernlicht.Inventor.cs
        if (genius)
            dress = InventorDress();
        Stand(e, p, .4f * p.strike, .13f, sink, genius ? 1.15f * cfg.inventorSize : 1.15f);
        Matrix4x4 ground = parent;
        float hop = Abs(Sin(p.step)) * .09f * p.pace + .12f * p.leap;
        Mood mood = p.mood;
        float up = Max(p.charge, mood.grip),
            doze = Curve(mood.sleep) * mood.hang; // schläft kopfüber
        float tilt =
            .16f
            + .5f * p.pace
            - .3f * up
            + .5f * p.strike
            + .85f * mood.bow
            + .22f * mood.push
            - .75f * mood.pull;
        float duck = genius ? Curve(craftDuck) : 0, // vor der Explosion, siehe Fernlicht.DiamondCraft.cs
            cover = genius ? Curve(craftHands) : 0;
        tilt += .5f * duck;
        Matrix4x4 trunk = Tilted(
            .575f - .24f * duck + hop + .05f * up - .03f * p.pace + .01f * Sin(p.time * 2.6f),
            0,
            tilt,
            .05f * Sin(p.time * 1.3f) * p.still,
            new Vector3(0, -.17f, 0)
        );
        // Beim Stehen kratzt er sich ab und zu am Kopf
        float scratch = Curve(Sat(Sin(p.time * .47f) * 4 - 2.4f)) * p.still * (1 - p.angry);
        for (int s = -1; s <= 1; s += 2)
        {
            float phase = p.step + (s == 1 ? 0 : 3.14159f);
            Vector3 hip = trunk.MultiplyPoint3x4(new Vector3(.09f * s, -.16f, 0));
            Vector3 foot = Step(hip.x, .02f, phase, .22f, .14f, p.pace);
            foot.y += hop * .7f + .2f * p.fallen;
            // An der Liane hängen die Beine locker nach, im Schlaf zieht er sie an
            foot.z += .1f * mood.grip * Sin(clock * 5 + s);
            foot = Vector3.Lerp(foot, new Vector3(hip.x, .03f, .08f + .02f * s), doze);
            Limb("monkeyLeg", "monkeyFoot", hip, foot, .21f, .22f, 1, s);

            Vector3 shoulder = trunk.MultiplyPoint3x4(new Vector3(.175f * s, .17f, 0));
            Vector3 hand = new Vector3(
                shoulder.x,
                .2f + .03f * Sin(p.time * 1.7f + s) + .12f * Max(0, Sin(phase)) * p.pace,
                .12f - .3f * Cos(phase) * p.pace
            );
            hand = Vector3.Lerp(
                hand,
                new Vector3(
                    0,
                    shoulder.y
                        + .5f
                        + .04f * Sin(clock * 26 + s * 1.5f) * (1 - mood.grip)
                        + .045f * s * mood.grip,
                    .08f
                ),
                up
            );
            // Im Bogen vor dem Körper hoch. Auf geradem Weg streifte die Hand die Schulter und der Arm klappte um.
            hand.z += .34f * Sin(3.14159f * up);
            hand = Vector3.Lerp(hand, new Vector3(0, shoulder.y - .12f, .62f), p.strike);
            if (s > 0)
                hand =
                    Vector3.Lerp(
                        hand,
                        new Vector3(0, shoulder.y + .26f + .03f * Sin(clock * 19), .02f),
                        scratch
                    )
                    + Vector3.forward * (.3f * Sin(3.14159f * scratch));
            // Am Felsen: beide Hände auf dem Stein, beim Zerren gestreckt
            hand = Vector3.Lerp(
                hand,
                new Vector3(
                    0,
                    shoulder.y + .06f + .05f * s,
                    shoulder.z + .4f + .05f * Sin(p.time * 9)
                ),
                Max(mood.push, mood.cling)
            );
            hand = Vector3.Lerp(
                hand,
                new Vector3(0, shoulder.y - .1f + .04f * s, shoulder.z + .54f),
                mood.pull
            );
            // Winken mit der rechten Hand, Verbeugung mit einer Hand am Bauch
            if (s > 0)
                hand = Vector3.Lerp(
                    hand,
                    new Vector3(
                        0,
                        shoulder.y + .42f + .06f * Cos(clock * 11),
                        .16f + .2f * Sin(clock * 11)
                    ),
                    mood.wave
                );
            else
                hand = Vector3.Lerp(
                    hand,
                    new Vector3(0, shoulder.y - .28f, shoulder.z + .16f),
                    mood.bow
                );
            // Im Schlaf verschränkt er die Arme vor der Brust und lässt sie beim Ausatmen sinken
            hand = Vector3.Lerp(
                hand,
                new Vector3(
                    0,
                    shoulder.y - .1f + .03f * s + .025f * SleepBreath(e),
                    shoulder.z + .2f
                ),
                doze
            );
            // In der Hocke schützt er mit beiden Händen seinen Kopf
            hand = Vector3.Lerp(
                hand,
                new Vector3(0, shoulder.y + .36f + .015f * Sin(clock * 37), shoulder.z + .1f),
                cover
            );
            // Beide Hände greifen dieselbe Liane, dafür neigen sich die Arme zur Mitte
            float inward = 20 * mood.grip + 26 * doze + 14 * cover;
            if (inward > .1f)
                parent =
                    ground
                    * Matrix4x4.TRS(shoulder, Quaternion.Euler(0, 0, inward * s), Vector3.one)
                    * Matrix4x4.Translate(-shoulder);
            if (genius && JunglePeace) ResearchHands(ground, s, ref hand);
            Limb("monkeyArm", "monkeyHand", shoulder, hand, .26f, .31f, -1, s);
            parent = ground;
        }
        parent = ground * trunk;
        Put("monkeyBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (genius)
        {
            Put("labCoat", 0, 0, 0, 0, 0, 0, cfg.coatFit, 1, cfg.coatFit, true);
            Put("labHem", 0, -.18f, 0, 0, 0, 0, cfg.coatFit, cfg.coatLength, cfg.coatFit, true);
        }
        Matrix4x4 body = Joint(
            "monkeyTail",
            0,
            -.14f,
            -.09f,
            // Beim Tanzen schwingt der Schwanz weit aus
            (genius && craftAct >= ActBrew ? 1.1f * Sin(clock * 7) : .35f * Sin(p.time * 1.4f)),
            -tilt * .8f + .12f * Sin(p.step * 2) * p.pace - .3f * p.charge,
            .2f * Sin(p.time * 1.1f)
        );
        parent = body;
        Joint(
            "monkeyHead",
            0,
            .24f,
            .02f,
            .5f * Sin(p.time * .9f) * p.still * (1 - p.angry),
            -tilt * .85f + .1f * Sin(p.time * 1.9f) * p.still + .15f * p.charge,
            .17f * Sin(p.time * .77f) * p.still + .2f * scratch
        );
        Part("monkeyJaw", 0, .035f, .09f, .04f + .55f * p.charge + .5f * p.bite, 0);
        Eyes(p, .155f, .19f, .068f);
        if (genius)
        {
            dress = null;
            DrawBrain(parent, p); // Joint liefert den Rumpf, der Bezugspunkt ist jetzt der Kopf
        }
        parent = ground * trunk;
        parent = body;
    }

    /// <summary>Hai. Im Wasser ist nur die Rückenflosse zu sehen, beim Zuschnappen taucht der Kopf auf.</summary>
    void DrawShark(Animal e, Pose p, float sink)
    {
        float sway = Sin(p.step * 2.2f + p.time * 1.6f);
        float forward = 1.05f * p.strike - .3f * p.charge - .3f * p.recoil;
        Root(
            e.x + Sin(e.dir) * forward,
            e.y + .1f * p.strike + .16f * p.leap - sink * .8f + .25f * p.fallen,
            e.z + Cos(e.dir) * forward,
            e.dir + .07f * sway,
            -.34f * p.charge - .34f * p.leap + .12f * p.strike,
            .06f * sway + 3f * p.fallen,
            1
        );
        Put("sharkBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Matrix4x4 body = parent;
        Part(
            "sharkJaw",
            0,
            -.075f,
            .74f,
            .02f + (.62f + .08f * Sin(clock * 22)) * p.charge + .85f * p.bite,
            0
        );
        for (int s = -1; s <= 1; s += 2)
            Put(
                "sharkFin",
                .27f * s,
                -.14f,
                .22f,
                0,
                .15f * Sin(p.time * 1.3f),
                s * (-.25f + .12f * Sin(p.time * 1.7f)),
                s,
                1,
                1,
                true
            );
        Eyes(p, .11f, .905f, .29f);
        Joint("sharkTail", 0, 0, -.4f, -.32f * sway, .1f * p.charge, 0);
        Joint("sharkFluke", 0, .03f, -.66f, -.4f * Sin(p.step * 2.2f + p.time * 1.6f - .8f), 0, 0);
        parent = body;
        // Schaumspur hinter der Flosse
        if (p.fallen > .3f)
            return;
        creatureRendering = false;
        for (int i = 0; i < 10; i++)
        {
            float back = i * .21f,
                wide = (i % 2 == 0 ? 1 : -1) * (.07f + back * .23f);
            float a = -.15f - back;
            Obj(
                "flake",
                e.x + Sin(e.dir) * a + Cos(e.dir) * wide,
                -.985f,
                e.z + Cos(e.dir) * a - Sin(e.dir) * wide,
                i,
                (.075f - i * .005f) * (.4f + .6f * p.pace) * (1 + .3f * Sin(clock * 5 + i))
            );
        }
        creatureRendering = true;
    }

    /// <summary>Skorpion. Hebt vor dem Stich Scheren und Schwanz, die Giftblase schwillt an.</summary>
    void DrawScorpion(Animal e, Pose p, float sink)
    {
        Stand(e, p, .42f * p.strike - .14f * p.charge, .12f, sink, 1.45f);
        float up = p.charge;
        Joint(
            "scorpBody",
            0,
            .285f + .008f * Sin(p.time * 2.8f) - .03f * up,
            0,
            .05f * Sin(p.step) * p.pace,
            .14f * up - .1f * p.strike,
            .03f * Sin(p.step * 2) * p.pace
        );
        Matrix4x4 body = parent;
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i < 4; i++)
            {
                float phase = p.step + i * 1.7f + (s > 0 ? 3.14159f : 0);
                Put(
                    "scorpLeg",
                    .17f * s,
                    0,
                    .2f - .14f * i,
                    s * ((i - 1.3f) * .36f + .28f * Cos(phase) * p.pace),
                    0,
                    s * (.34f * Max(0, -Sin(phase)) * p.pace + .6f * p.fallen),
                    s,
                    1,
                    1,
                    true
                );
            }
            Joint(
                "scorpArm",
                .13f * s,
                .01f,
                .34f,
                s * (.75f + .25f * up - .5f * p.strike + .07f * Sin(p.time * 1.7f + s)),
                -.12f - .75f * up + .1f * Sin(p.time * 2.1f + s * 2) * p.still,
                0,
                1,
                s
            );
            Joint("scorpClaw", 0, 0, .28f, -1.05f - .1f * up + .45f * p.strike, .25f * up, 0);
            float snap = .12f + .1f * Max(0, Sin(p.time * 3.3f + s)) + .75f * up;
            Put("scorpFinger", -.055f, .01f, .2f, -snap, 0, 0, 1, 1, 1, true);
            parent = body;
        }
        // Schwanz als Kette: in Ruhe gerollt, beim Ausholen zurückgelehnt, beim Stich nach vorne
        float curl = .4f + .035f * Sin(p.time * 1.9f) - .1f * up + .24f * p.strike;
        float lean = -1.15f + .12f * up + .3f * p.strike + .9f * p.fallen;
        for (int i = 0; i < 6; i++)
            Joint(
                "scorpTail",
                0,
                i == 0 ? .03f : .165f,
                i == 0 ? -.34f : 0,
                0,
                i == 0 ? lean : curl,
                .06f * Sin(p.time * 1.3f + i),
                i == 0 ? 1.12f : .95f
            );
        Joint(
            "scorpSting",
            0,
            .165f,
            0,
            0,
            .35f + .2f * p.strike,
            0,
            1.15f + .4f * up * (1 + .12f * Sin(clock * 24))
        );
        parent = body;
        Eyes(p, .11f, .385f, .055f);
    }

    readonly Vector3[] spine = new Vector3[17]; // Wirbelpunkte der Schlange, 0 = Kopf

    /// <summary>Schlange aus Gliedern, die einer Wellenlinie folgen. Bei Gefahr richtet sie sich auf und spreizt den Schild.</summary>
    void DrawSnake(Animal e, Pose p, float sink)
    {
        Stand(e, p, 0, .06f, sink, 1.5f);
        Matrix4x4 ground = parent;
        float rise =
            Sat(.16f + .34f * p.angry * p.still + .2f * p.angry + .55f * p.charge)
            * (1 - p.fallen)
            * (1 - .45f * p.strike);
        const float gap = .165f;
        for (int i = 0; i < spine.Length; i++)
        {
            float swing = (.1f + .07f * Sat(i / 5f)) * (.75f + .25f * p.pace);
            var flat = new Vector3(
                swing * Sin(i * .82f + p.step * 1.6f + .5f * Sin(p.time * .5f)),
                .085f,
                .45f - i * gap * .86f
            );
            float neck = Sat(1 - i / 6.5f);
            // S-Bogen des aufgerichteten Halses
            var tall = new Vector3(
                flat.x * .3f + .03f * Sin(p.time * 1.6f - i * .4f),
                .085f + .66f * Curve(neck),
                .12f - .26f * Sin(neck * 5.2f) * neck - .13f * i * .6f
            );
            spine[i] = Vector3.Lerp(flat, tall, rise * Sat(neck * 4));
            float push = neck * neck;
            spine[i].z += (.62f * p.strike - .16f * p.charge) * push;
            spine[i].y += .02f * Sin(p.time * 2.2f) * neck;
        }
        for (int i = spine.Length - 2; i >= 0; i--)
        {
            Vector3 way = spine[i] - spine[i + 1],
                mid = (spine[i] + spine[i + 1]) * .5f;
            float girth =
                Mathf.Lerp(.8f, 1.12f, Sat(i / 5f)) * Mathf.Lerp(1, .42f, Sat((i - 7) / 8f));
            Put(
                i % 3 == 1 ? "snakeSegB" : "snakeSegA",
                mid.x,
                mid.y,
                mid.z,
                Atan2(way.x, way.z),
                -Atan2(way.y, Dist(way.x, way.z)),
                0,
                girth,
                girth,
                way.magnitude * 5.1f,
                true
            );
        }
        Vector3 end = spine[spine.Length - 1];
        Put(
            "snakeRattle",
            end.x,
            end.y + .02f,
            end.z - .04f,
            .3f * Sin(clock * 41) * p.angry,
            .7f + .3f * p.charge,
            0,
            1,
            1,
            1,
            true
        );
        Vector3 top = spine[0];
        float hood = Sat(.75f * p.angry * rise * 1.6f + p.charge) * (1 - .6f * p.fallen);
        if (hood > .08f)
            Put("snakeHood", top.x, top.y - .05f, top.z - .05f, 0, -.12f, 0, hood, hood, 1, true);
        Joint(
            "snakeHead",
            top.x,
            top.y + .03f,
            top.z + .05f,
            .25f * Sin(p.time * 1.1f) * p.still * (1 - p.angry),
            .1f - .35f * p.charge + .15f * p.strike,
            .1f * Sin(p.time * 1.6f)
        );
        Part("snakeJaw", 0, -.03f, .03f, .03f + .75f * p.charge + .85f * p.bite, 0);
        float flick = Max(0, Sin(p.time * 5.3f)) * Sat(Sin(p.time * 1.2f) * 3);
        if (flick > .05f && p.fallen < .1f)
            Put("snakeTongue", 0, -.015f, .2f, 0, .1f * Sin(clock * 37), 0, 1, 1, flick, true);
        Eyes(p, .055f, .155f, .1f);
        parent = ground;
    }

    /// <summary>Feuer-Dino. Lehnt sich vor dem Feuerstoß zurück, die Glut im Rachen wächst.</summary>
    void DrawDino(Animal e, Pose p, float sink)
    {
        Stand(e, p, .34f * p.strike - .12f * p.charge, .28f, sink, 1.05f);
        Matrix4x4 ground = parent;
        float up = p.charge;
        float bounce = .05f * Sin(p.step * 2 + .5f) * p.pace;
        float tilt =
            -.3f * up + .2f * p.strike + .08f * p.pace + .02f * Sin(p.time * 1.6f) * p.still;
        Matrix4x4 trunk = Tilted(
            1.06f + bounce + .012f * Sin(p.time * 2.1f) - .06f * p.strike,
            0,
            tilt,
            .05f * Sin(p.step) * p.pace,
            new Vector3(0, -.08f, -.12f)
        );
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hip = trunk.MultiplyPoint3x4(new Vector3(.215f * s, -.08f, -.12f));
            float phase = p.step + (s == 1 ? 0 : 3.14159f);
            Vector3 foot = Step(hip.x, -.06f + .1f * s * p.still, phase, .4f, .26f, p.pace);
            float toe = .7f * Max(0, -Sin(phase)) * p.pace;
            foot.y += .16f + .25f * p.fallen;
            Vector3 ankle = Limb("dinoThigh", "dinoShin", hip, foot, .48f, .42f, 1, s);
            Put("dinoFoot", ankle.x, ankle.y, ankle.z, 0, toe, 0, s, 1, 1, true);
        }
        parent = ground * trunk;
        Put("dinoBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Matrix4x4 body = parent;
        for (int s = -1; s <= 1; s += 2)
            Put(
                "dinoArm",
                .2f * s,
                .06f,
                .42f,
                0,
                -.2f - .7f * up + .18f * Sin(p.time * 2.4f + s) + .2f * Sin(p.step) * s * p.pace,
                -.12f * s,
                s,
                1,
                1,
                true
            );
        for (int i = 0; i < 4; i++)
            Joint(
                i < 3 ? "dinoTail" : "dinoTailTip",
                0,
                i == 0 ? .02f : 0,
                i == 0 ? -.52f : -.4f,
                .13f * Sin(p.time * 1.2f - i * .8f) + .14f * Sin(p.step - i * .7f) * p.pace,
                (i == 0 ? -tilt * .8f : 0) - .05f + .1f * Sin(p.time * .9f - i),
                0,
                i == 0 ? 1.03f : .8f
            );
        parent = body;
        float shiver = .03f * Sin(clock * 34) * p.charge;
        Joint(
            "dinoHead",
            0,
            .52f,
            .64f,
            .42f * Sin(p.time * .73f) * p.still * (1 - .8f * p.angry) + shiver,
            -tilt * .7f
                - .22f * up
                + .12f * p.strike
                + .1f * Sin(p.step * 2 + 1) * p.pace
                + .4f * p.fallen,
            shiver
        );
        float mouth = .08f + .05f * Sin(p.time * 2.1f) + .55f * p.charge + .75f * p.strike;
        Part("dinoJaw", 0, -.03f, .08f, mouth, 0);
        Eyes(p, .14f, .165f, .155f);
        creatureRendering = false;
        float seen = FlameGlow(),
            glow = (.04f + .1f * up * (1 + .2f * Sin(clock * 29))) * seen;
        Put("ember", 0, .01f, .24f, clock * 3, 0, 0, glow, glow, glow, true);
        if (p.strike > .05f)
            for (int i = 0; i < 9; i++)
            {
                float far = Loop(clock * 5.5f + i * .111f * 9, 9) / 9f;
                float flare = p.strike * (.1f + .34f * far) * (1.1f - .45f * far) * seen;
                Put(
                    i % 3 == 0 ? "ember" : "flame",
                    .22f * far * Sin(i * 2.4f + clock * 9),
                    -.05f - .28f * far + .12f * far * Sin(i * 1.7f),
                    .5f + 2.1f * far,
                    i * 1.3f,
                    1.35f,
                    clock * 4 + i,
                    flare,
                    flare * (i % 3 == 0 ? 1 : 1.5f),
                    flare,
                    true
                );
            }
        creatureRendering = true;
        parent = body;
    }

    /// <summary>Nachtaugen relativ zum aktuellen Bezugspunkt. Bei gestorbenen Tieren erlöschen sie.</summary>
    void Eyes(Pose p, float height, float forward, float offset)
    {
        if (p.lid != null)
            for (int s = -1; s <= 1; s += 2)
                Put(
                    p.lid,
                    s * offset * .84f,
                    height,
                    forward - .025f,
                    0,
                    0,
                    0,
                    .051f,
                    .051f,
                    .051f,
                    true
                );
        // Im Angriff ziehen sich finstere Brauen über die Augen. Rot glühen sie nur nachts.
        float fury = Sat(p.angry * cfg.threat);
        float wide = Mathf.Clamp(offset * .72f, .038f, .1f); // Augen und Kopf sind je Art verschieden groß
        if (fury > .05f)
            for (int s = -1; s <= 1; s += 2)
                Put(
                    "kitBrow",
                    s * offset,
                    height + wide * (1.05f - .45f * fury),
                    forward + wide * .1f,
                    0,
                    0,
                    s * -.25f * (1 - fury),
                    s * wide * fury,
                    wide * fury,
                    wide * fury,
                    true
                );
        float glow = Max(p.night, fury * Sat(p.night * 6)) * (1 - p.fallen);
        if (glow > .03f)
            AnimalEyes(height, forward, offset, glow);
    }

    /// <summary>
    /// Warnzeichen über dem Tier: gelbes Ausrufezeichen, wenn es die Spielfigur bemerkt, rotes mit Klammern,
    /// solange es zum Angriff ausholt. Form und Farbe unterscheiden sich, damit es auch ohne Farbsehen lesbar ist.
    /// </summary>
    void WarningSign(Animal e)
    {
        bool striking = e.wind > 0;
        if (e.health <= 0 || !striking && e.alert <= 0)
            return;
        float height =
            e.id == "fox" ? 1.3f
            : e.kind == KindFish ? 1.3f
            : e.kind == KindBird ? .55f
            : e.kind == KindForest ? 1.85f
            : e.kind == KindBeetle ? (striking ? 1.6f : 1.25f)
            : e.kind == KindCrab ? (striking ? 2.05f : 1.35f)
            : e.kind == KindWolf ? 1.95f
            : e.kind == KindGorilla ? (striking ? 3.15f : 2.6f)
            : e.kind == KindLizard ? (striking ? 2.55f : 1.35f)
            : e.kind == KindMonkey ? (striking ? 1.95f : 1.6f)
            : e.kind == KindDog ? 1.5f
            : e.kind == KindBear ? (striking ? 3.05f : 2.05f)
            : e.kind == KindShark ? 1.5f
            : e.kind == KindScorpion ? 1.95f
            : e.kind == KindSnake ? 1.55f
            : e.kind == KindWasp ? .75f
            : e.night != null ? NightSignHeight(e)
            : 2.3f;
        float shown = striking
            ? Sat((e.windSpan - e.wind) * 9)
            : Sat((.8f - e.alert) * 8) * Sat(e.alert * 6);
        float size = shown * (striking ? 1.25f + .16f * Sin(clock * 21) : 1.1f);
        float up = e.y + height + .05f * Sin(clock * 5);
        // Ohne Tiermaterial, das nachts auch leuchtende Farben abdunkelt.
        bool before = creatureRendering;
        creatureRendering = false;
        Put(
            striking ? "strikeArrows" : "alertSign",
            e.x,
            up,
            e.z,
            ang,
            0,
            0,
            size,
            size,
            size,
            false
        );
        bool dark = daylight < .45f;
        if (striking && !dark)
            Put("strikeSign", e.x, up, e.z, ang, 0, 0, size, size, size, false);
        creatureRendering = before;
        if (!striking || !dark || !meshes.ContainsKey("strikeSign"))
            return;
        // Rot leuchtet im normalen Material nicht; nachts springt deshalb das Augenmaterial ein.
        var place = Matrix4x4.TRS(
            new Vector3(e.x, up, e.z),
            Quaternion.Euler(0, ang * Mathf.Rad2Deg, 0),
            Vector3.one * size
        );
        Graphics.DrawMesh(
            meshes["strikeSign"],
            place,
            materials[7],
            0,
            viewCamera,
            0,
            null,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false
        );
    }
}

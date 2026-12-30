using UnityEngine;

// Darstellung der Burgbewohner. Hände und Füße folgen Zielpunkten, Ellbogen und Knie ergeben sich daraus.
// Maße des gemeinsamen Skeletts: Blender/build_realm_models.py, Funktion limbs.
public sealed partial class Fernlicht
{
    static readonly string[] FolkNames = { "liz", "buf", "nob", "king", "queen", "mag", "rav", "fro", "bad" };
    static readonly Vector3 NobleHand = new Vector3(.4f, .27f, .32f); // rechte Pfote der Füchse, frei vor dem Körper
    readonly Matrix4x4[] folkThighs = new Matrix4x4[2]; // Oberschenkel des Bewohners, für Holster und Dolche
    const float FolkHip = .84f, // Beinlänge (m)
        BuffaloGun = 1.4f, // Größe der Revolver
        FolkCycle = 1; // Weg je Doppelschritt (m)

    float folkBulk = 1; // Breite des Bewohners, der gerade gezeichnet wird
    Mesh[] swordMeshes; // die Klinge in allen Farbstufen

    void DrawKnights()
    {
        BeginBright();
        foreach (Folk f in knightFolk)
            if (InView(f.at.x, f.at.z, 3) && Dist(f.at.x - cx, f.at.z - cz) < 90)
                DrawFolk(f);
        EndBright();
    }

    void DrawFolk(Folk f)
    {
        Vector3 at = Vector3.Lerp(f.before, f.at, betweenPart);
        float dir = f.beforeDir + Delta(f.dir - f.beforeDir) * betweenPart,
            size = f.kind switch
            {
                FolkBuffalo => cfg.buffaloSize,
                FolkLizard => 1.04f,
                FolkKing => 1.1f,
                FolkQueen => 1.04f,
                FolkMagpie => cfg.magpieSize,
                FolkRaven => cfg.ravenSize,
                FolkFrog => cfg.frogSize,
                FolkBadger => cfg.badgerSize,
                _ => .97f,
            },
            moving = Sat(f.pace * 1.6f),
            t = clock + f.phase,
            cycle = f.walked / (FolkCycle * size);
        bool sparring = f.role == RoleSpar;
        float jump = 0,
            spin = 0,
            flip = 0;
        bool busy = f.counter != CounterNone || PartnerBusy(f);
        folkBulk = f.kind == FolkBuffalo ? cfg.buffaloBulk : 1;
        if (sparring && !busy)
        {
            float beatPart = SparTime(f, out int beat);
            if (LeapBeat(beat) && Attacks(f, beat))
            {
                float air = Sat((beatPart - .1f) / .56f);
                jump = .62f * Sin(air * 3.1415927f);
                spin = 6.2831853f * Curve(air);
            }
        }

        // Stolze Haltung: Brust heraus, Kinn hoch, das Becken wiegt sich nur wenig
        float lean = sparring ? .16f : -.045f - .02f * Sin(t * 1.4f),
            bow = f.kind == FolkNoble
                ? .55f * Curve(f.notice) * Sat(1.6f - Abs(Mathf.Repeat(t, 6) - 1.6f))
                : 0,
            drop = sparring ? .1f
            : f.role == RoleRange ? .05f
            : .012f,
            sway = .025f * Sin(cycle * 6.2831853f) * moving,
            seat = Curve(f.seat);
        // Hinsetzen und Aufstehen: Der Körper beugt sich vor und gleitet zwischen Stand und Sitz nach hinten
        lean += .55f * Sin(seat * 3.1415927f);
        at -= new Vector3(Sin(dir), 0, Cos(dir)) * (ThroneBack * seat);
        if (f.kind == FolkBuffalo)
            lean += .09f; // mächtiger Nacken, der Kopf hängt etwas vor
        CourtBody(f, busy, ref jump, ref lean);
        CounterBody(f, ref jump, ref flip, ref lean);
        float crouched = 0;
        if (f.kind == FolkFrog)
            HopPose(f, ref jump, ref crouched);
        StrikePose(f, ref jump, ref crouched, ref lean);
        drop += crouched;
        if (f.kind == FolkQueen && Offering)
            lean += .33f*Sin(Mathf.PI*Sat(courtClock/GemTransfer));
        Matrix4x4 ground = Matrix4x4.TRS(
            at + Vector3.up * jump,
            Rotation(dir + spin, 0, 0),
            Vector3.one * size
        );
        if (f.kind == FolkMagpie && magpieDown > 0)
        {
            // Vom eigenen Zauber des Königs umgeworfen
            float down = Curve(magpieDown);
            ground *= Matrix4x4.TRS(
                new Vector3(0, .16f * down, -.7f * down),
                Quaternion.Euler(-84 * down, 0, 7 * Sin(clock * 5) * down),
                Vector3.one
            );
        }
        if (flip != 0)
            ground *=
                Matrix4x4.Translate(Vector3.up * .95f)
                * Matrix4x4.Rotate(Rotation(0, flip, 0))
                * Matrix4x4.Translate(Vector3.down * .95f);
        float pelvisY = Lerp(
            FolkHip + .03f - drop + .012f * Cos(cycle * 12.566371f) * moving,
            .85f / size,
            seat
        );
        Matrix4x4 pelvis =
            ground
            * Matrix4x4.TRS(
                new Vector3(sway, pelvisY, 0),
                Rotation(.06f * Sin(cycle * 6.2831853f) * moving, lean + bow, -sway),
                Vector3.one
            );
        string name = FolkNames[f.kind];
        void Piece(string id, Matrix4x4 pose)
        {
            parent = pose;
            Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        Piece(
            f.kind == FolkNoble ? "nobBody" + f.look : name + "Body",
            pelvis * Matrix4x4.Scale(new Vector3(folkBulk, 1, folkBulk))
        );

        // Kopf: Er bleibt aufrecht und wendet sich der Figur zu
        float look =
                f.gaze * Curve(f.notice)
                + .3f * Sin(t * .5f) * (1 - f.notice) * (sparring || f.role == RoleRange ? 0 : 1),
            nod = -lean - bow * .3f - .06f + .03f * Sin(t * 1.1f);
        CourtHead(f, ref look, ref nod);
        CounterHead(f, ref look, ref nod);
        PrisonHead(f, ref look, ref nod);
        Piece(
            name + "Head",
            pelvis
                * Matrix4x4.TRS(
                    new Vector3(0, .62f, 0),
                    Rotation(look, nod, .05f * Sin(t * .7f)),
                    Vector3.one
                )
        );

        if (f.kind == FolkFrog)
            DrawThroat(f);
        if (f.kind == FolkQueen && courtScene > 0)
            crownAt = parent.MultiplyPoint3x4(new Vector3(cfg.crownGemX,.39f+cfg.crownGemY,.09f+cfg.crownGemZ));
        if (f.kind == FolkKing && courtScene > 0) kingWand = RodTip(f);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hip = pelvis.MultiplyPoint3x4(new Vector3(.13f * s * folkBulk, -.04f, 0)),
                foot = FolkFoot(f, s, cycle, moving, seat, size);
            foot = ground.MultiplyPoint3x4(foot);
            if (jump <= 0 && seat < .5f && !(f.kind == FolkMagpie && magpieDown > 0))
                foot.y += H(foot.x, foot.z) - at.y;
            FolkLimb(
                name + "Thigh",
                name + "Shin",
                hip,
                foot,
                .42f * size,
                .42f * size,
                ground.MultiplyVector(Vector3.forward),
                ground.MultiplyVector(Vector3.forward),
                s,
                size
            );
            folkThighs[(s + 1) / 2] = limbUpper;
            if (f.kind != FolkBuffalo)
                continue;
            parent = limbUpper;
            Put("bufHolster", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        DrawFolkArms(f, name, pelvis, cycle, moving, seat, size);
        if (f.role == RoleTorch && f.counter == CounterNone)
            DrawFireTree(pelvis, size);
        switch (f.kind)
        {
            case FolkLizard:
                DrawTailChain("lizTail", pelvis, 7, .2f, t, moving + (sparring ? 1 : 0));
                break;
            case FolkNoble:
            case FolkKing:
                Piece(
                    name + "Tail",
                    pelvis
                        * Matrix4x4.TRS(
                            new Vector3(-.16f * seat, -.02f + .05f * seat, -.13f + .06f * seat),
                            // Im Sitzen liegt er neben ihm auf der Armlehne, statt durch den Thron zu ragen
                            Rotation(
                                .22f * Sin(t * 1.7f) * (1 - .8f * seat) + 1.25f * seat,
                                .25f + .06f * Sin(t * 2.3f) - .32f * seat,
                                0
                            ),
                            Vector3.one * (1 - .5f * seat)
                        )
                );
                if (f.kind == FolkKing)
                    DrawKingCape(pelvis, t, moving, seat);
                break;
            case FolkQueen:
                Piece(
                    "queenSkirt",
                    pelvis
                        * Matrix4x4.TRS(
                            Vector3.zero,
                            Rotation(
                                0,
                                -lean + .03f * Sin(cycle * 12.6f) * moving - .95f * seat,
                                .03f * Sin(cycle * 6.2831853f) * moving
                            ),
                            new Vector3(1, 1 - .06f * seat, 1 - .3f * seat)
                        )
                );
                DrawQueenFan(pelvis, t, f.notice, seat);
                break;
            case FolkMagpie:
            case FolkRaven:
                DrawBirdExtras(f, pelvis, lean + bow, t, cycle, moving);
                break;
            case FolkFrog:
                if (f.counter == CounterStrike)
                {
                    var (grip, to, part) = GuitarSwing(f);
                    parent = pelvis * Matrix4x4.TRS(
                        Vector3.Lerp(new Vector3(.05f, .17f, .27f), grip + to * .32f, part),
                        Quaternion.Slerp(Quaternion.Euler(0, 0, 154), Quaternion.FromToRotation(Vector3.up, to), part),
                        Vector3.one
                    );
                    Put("froLute", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
                }
                else
                    DrawLute(f, pelvis);
                break;
            case FolkBadger:
                Piece(
                    "badTail",
                    pelvis
                        * Matrix4x4.TRS(
                            new Vector3(0, -.04f, -.15f),
                            Rotation(.3f * Sin(t * 2.6f), .35f, 0),
                            Vector3.one
                        )
                );
                break;
        }
    }

    /// <summary>Fußpunkt in der Ebene des Bodens. Im Stand bleibt er liegen, das andere Bein schwingt vor.</summary>
    Vector3 FolkFoot(Folk f, int side, float cycle, float moving, float seat, float size)
    {
        bool sparring = f.role == RoleSpar;
        float p = Mathf.Repeat(cycle + (side > 0 ? 0 : .5f), 1),
            reach = FolkCycle * .25f,
            z,
            lift = 0;
        if (p < .5f)
            z = reach * (1 - 4 * p);
        else
        {
            float q = (p - .5f) * 2;
            z = reach * (-1 + 2 * Curve(q));
            // Ritter heben die Knie wie bei einer Parade
            lift = Sin(q * 3.1415927f) * (f.kind == FolkLizard && !sparring ? .17f : .1f);
        }
        float wide = f.role == RoleRange ? .24f
            : sparring ? .2f
            : .115f,
            rest = sparring ? .17f * side : 0;
        return Vector3.Lerp(
                new Vector3(
                    wide * side,
                    lift * moving,
                    Lerp(rest, z, sparring ? Min(moving, .55f) : moving)
                ),
                // Im Sitzen ruhen die Füße auf dem Schemel
                new Vector3(.13f * side, StoolTop / size, .45f / size),
                seat
            )
            + Vector3.up * (.12f * Sin(seat * 3.1415927f)); // Schritt auf den Schemel
    }

    Matrix4x4 limbUpper; // oberes Glied aus dem letzten FolkLimb

    /// <summary>Ein Arm oder Bein aus zwei Teilen. pole zeigt zum Knick, front ist die Vorderseite der Modelle.</summary>
    Matrix4x4 FolkLimb(
        string upperId,
        string lowerId,
        Vector3 root,
        Vector3 tip,
        float upper,
        float lower,
        Vector3 pole,
        Vector3 front,
        int side,
        float size
    )
    {
        Vector3 way = tip - root;
        float span = Mathf.Clamp(way.magnitude, Abs(upper - lower) + .02f, (upper + lower) * .998f);
        Vector3 along = way.sqrMagnitude > .0001f ? way.normalized : Vector3.down,
            bend = pole - along * Vector3.Dot(pole, along);
        bend = bend.sqrMagnitude > .0001f ? bend.normalized : Vector3.up;
        float part = (upper * upper + span * span - lower * lower) / (2 * span);
        Vector3 knee = root + along * part + bend * Mathf.Sqrt(Max(0, upper * upper - part * part)),
            end = root + along * span;
        Matrix4x4 Segment(string id, Vector3 from, Vector3 to)
        {
            Vector3 up = (from - to).normalized,
                // Beim Sitzen liegt der Oberschenkel waagerecht: Vorne ist dann die Kniescheibe, sonst stünde er verdreht
                toward = Vector3.Dot(pole, front) > .9f ? bend : front,
                face = toward - up * Vector3.Dot(toward, up);
            if (face.sqrMagnitude < .0004f)
                face = -bend;
            parent = Matrix4x4.TRS(
                from,
                Quaternion.LookRotation(face, up),
                new Vector3(size * side * folkBulk, size, size * folkBulk)
            );
            Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            return parent;
        }
        limbUpper = Segment(upperId, root, knee);
        return Segment(lowerId, knee, end);
    }

    /// <summary>Hände und was sie halten. Ziele gelten im Raum des Beckens.</summary>
    void DrawFolkArms(
        Folk f,
        string name,
        Matrix4x4 pelvis,
        float cycle,
        float moving,
        float seat,
        float size
    )
    {
        float t = clock + f.phase;
        for (int s = -1; s <= 1; s += 2)
        {
            float swing = Sin(cycle * 6.2831853f + (s > 0 ? 3.1415927f : 0)) * moving;
            Vector3 hand = new Vector3(.34f * s, .0f, .03f + .16f * swing),
                point = new Vector3(0, 1, .2f); // Richtung von Klinge, Zepter oder Lauf
            float gunSpin = 0,
                drawn = 0;
            switch (f.kind)
            {
                case FolkLizard:
                    if (f.role == RoleSpar)
                        SparHands(f, s, out hand, out point);
                    else
                    {
                        // Wache und Streife tragen die Schwerter aufrecht, zum Gruß kreuzen sie sie
                        float salute = Curve(f.notice);
                        hand = Vector3.Lerp(
                            new Vector3(.36f * s, .12f, .2f + .06f * swing),
                            new Vector3(.1f * s, .5f, .34f),
                            salute
                        );
                        point = Vector3.Lerp(
                            new Vector3(.12f * s, 1, .1f),
                            new Vector3(-.5f * s, 1, .12f),
                            salute
                        );
                    }
                    break;
                case FolkBuffalo:
                    drawn = BuffaloHands(f, s, swing, out hand, out point, out gunSpin);
                    break;
                case FolkNoble:
                    // Eine Hand liegt am Rücken, die andere begleitet das Gespräch
                    hand =
                        s < 0
                            ? new Vector3(-.16f, .1f, -.2f)
                            : Vector3.Lerp(
                                NobleHand + Vector3.up * (.05f * Sin(t * 2.1f)),
                                new Vector3(.36f, .4f + .03f * Sin(t * 1.4f), .42f),
                                Curve(f.notice)
                            );
                    break;
                case FolkKing:
                    hand =
                        s > 0
                            ? new Vector3(.36f, .2f + .22f * Curve(f.notice) + .03f * swing, .26f)
                            : Vector3.Lerp(
                                new Vector3(-.3f, .06f + .02f * Sin(t), .1f),
                                new Vector3(-.34f, .1f, .3f),
                                seat
                            );
                    point = new Vector3(.12f, 1, .12f);
                    break;
                case FolkMagpie:
                case FolkRaven:
                    BirdHands(f, s, swing, out hand);
                    break;
                case FolkFrog:
                    BardHands(f, s, out hand);
                    break;
                case FolkBadger:
                    SmithHands(f, s, out hand, out point);
                    break;
                default:
                    // Die Königin faltet die Hände und winkt der Figur zu
                    float wave = s > 0 ? Curve(f.notice) : 0;
                    hand = Vector3.Lerp(
                        new Vector3(.07f * s, .1f, .25f),
                        new Vector3(.36f + .05f * Sin(t * 5), .72f, .16f),
                        wave
                    );
                    break;
            }
            CounterHands(f, s, ref hand, ref point, ref drawn);
            if (Wrathful(f))
                WrathHands(f, s, ref hand, ref point);
            else
                PrisonHands(f, s, pelvis, size, ref hand);
            if (f.kind == FolkQueen && Offering)
            {
                float lift = Smooth01((courtClock-GemTransfer)/cfg.courtCrown);
                Vector3 goal = new Vector3(.09f*s,.48f,.44f);
                hand = Vector3.Lerp(hand, Vector3.Lerp(goal,new Vector3(.08f*s,.98f,.15f),lift),
                    Smooth01(courtClock/cfg.courtOffer));
            }
            if (f.kind == FolkKing && courtScene==MagicScene && s>0)
            {
                hand = new Vector3(.33f,.64f,.4f);
                point = new Vector3(0,.64f,.76f);
            }
            Vector3 shoulder = pelvis.MultiplyPoint3x4(new Vector3(.27f * s * folkBulk, .5f, 0)),
                tip = pelvis.MultiplyPoint3x4(hand),
                back = pelvis.MultiplyVector(new Vector3(.5f * s, -.35f, -1));
            Vector3 way = tip - shoulder;
            float longest = .545f * size;
            if (way.magnitude > longest)
                tip = shoulder + way.normalized * longest;
            if (f.kind==FolkQueen && s>0 && Offering)
                throneHand = tip + pelvis.MultiplyVector(new Vector3(-.07f+cfg.handRelayX,.06f+cfg.handRelayY,cfg.handRelayZ));
            FolkLimb(
                name + "Arm",
                name + "Fore",
                shoulder,
                tip,
                .28f * size,
                .27f * size,
                back,
                pelvis.MultiplyVector(Vector3.forward),
                s,
                size
            );
            DrawPointing(f, s, shoulder, tip, size);
            Vector3 aim = pelvis.MultiplyVector(point).normalized;
            if (f.kind == FolkLizard)
                DrawSword(
                    tip,
                    aim,
                    pelvis.MultiplyVector(new Vector3(s, 0, .2f)),
                    size,
                    f.phase * .13f + (s > 0 ? .5f : 0)
                );
            else if (f.kind == FolkKing && s > 0)
            {
                Held("kingRod", tip, aim, pelvis.MultiplyVector(Vector3.forward), size);
                if (courtScene==MagicScene) kingWand = tip + aim*size*.52f;
            }
            else if (f.kind == FolkBadger)
                DrawSmithTool(f, s, pelvis, tip, aim, size);
            else if (f.kind == FolkBuffalo)
                DrawRevolver(f, s, pelvis, tip, aim, drawn, gunSpin, size);
        }
    }

    /// <summary>Gegenstand in der Hand, seine Hochachse zeigt nach up.</summary>
    void Held(string id, Vector3 at, Vector3 up, Vector3 front, float size)
    {
        Vector3 face = front - up * Vector3.Dot(front, up);
        parent = Matrix4x4.TRS(
            at,
            Quaternion.LookRotation(
                face.sqrMagnitude > .0004f ? face : Vector3.Cross(up, Vector3.right),
                up
            ),
            Vector3.one * size
        );
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
    }

    /// <summary>Schwert mit leuchtender Klinge, die ständig die Farbe wechselt.</summary>
    void DrawSword(Vector3 at, Vector3 up, Vector3 front, float size, float shift)
    {
        Held("lizHilt", at, up, front, size);
        if (swordMeshes == null)
            PaintSwords();
        float hue = Mathf.Repeat(swordHue + shift, 1);
        Graphics.DrawMesh(
            swordMeshes[Mathf.Min(SwordHues - 1, Whole(hue * SwordHues))],
            parent,
            NightGlow(),
            0,
            viewCamera,
            0,
            null,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false
        );
        if (Dist(at.x - cx, at.z - cz) < 26)
            DrawGlow(at + up * (.45f * size), .75f, .3f, Color.HSVToRGB(hue, .75f, 1));
    }

    /// <summary>Färbt die weiße Klinge in alle Farbstufen ein. Ein Mesh je Farbe spart eigene Materialien.</summary>
    void PaintSwords()
    {
        Mesh plain = meshes["lizBlade"];
        Color32[] white = plain.colors32;
        swordMeshes = new Mesh[SwordHues];
        for (int i = 0; i < SwordHues; i++)
        {
            Color tint = Color.HSVToRGB(i / (float)SwordHues, .72f, 1);
            var painted = new Color32[white.Length];
            for (int j = 0; j < white.Length; j++)
            {
                Color c = white[j];
                painted[j] = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);
            }
            swordMeshes[i] = Instantiate(plain);
            swordMeshes[i].name = "lizBlade" + i;
            swordMeshes[i].colors32 = painted;
        }
    }

    /// <summary>Haltung im Übungskampf: Deckung, Ausholen, Schlag oder gekreuzte Klingen zur Abwehr.</summary>
    void SparHands(Folk f, int s, out Vector3 hand, out Vector3 point)
    {
        float t = SparTime(f, out int beat);
        hand = new Vector3(.3f * s, .4f + .03f * Sin(clock * 5 + s), .36f);
        point = new Vector3(-.28f * s, .9f, .45f);
        if (Attacks(f, beat))
        {
            bool both = LeapBeat(beat);
            if (!both && (beat % 2 == 0 ? 1 : -1) != s)
                return;
            float raise = Curve(Sat(t / .45f)) * (1 - Sat((t - .5f) / .14f)),
                strike = Curve(Sat((t - .5f) / .14f)) * (1 - Curve(Sat((t - .74f) / .26f)));
            hand = Vector3.Lerp(hand, new Vector3(.42f * s, .92f, -.04f), raise);
            point = Vector3.Lerp(point, new Vector3(.3f * s, .7f, -.8f), raise);
            hand = Vector3.Lerp(hand, new Vector3(-.02f * s, .4f, .52f), strike);
            point = Vector3.Lerp(point, new Vector3(-.55f * s, .3f, .85f), strike);
        }
        else
        {
            float block = Curve(Sat((t - .3f) / .25f)) * (1 - Curve(Sat((t - .78f) / .22f)));
            hand = Vector3.Lerp(hand, new Vector3(.17f * s, .55f, .42f), block);
            point = Vector3.Lerp(point, new Vector3(-.75f * s, .8f, .22f), block);
        }
    }

    /// <summary>
    /// Hände der Büffel: über den Holstern lauern, ziehen, schießen mit Rückstoß, Revolver wirbeln, einstecken.
    /// Liefert, wie weit der Revolver gezogen ist.
    /// </summary>
    float BuffaloHands(
        Folk f,
        int s,
        float swing,
        out Vector3 hand,
        out Vector3 point,
        out float spin
    )
    {
        Vector3 holster = new Vector3(.37f * s, -.08f, .06f);
        spin = 0;
        point = Vector3.down;
        if (f.role == RoleTorch)
        {
            // Beide Hände halten den Feuerbaum, die Revolver bleiben in den Holstern
            hand = holster;
            return 0;
        }
        if (f.role != RoleRange)
        {
            // Zum Gruß einmal beide Revolver ziehen und wirbeln
            float greet = Curve(f.notice);
            hand = Vector3.Lerp(
                new Vector3(.42f * s, .02f, .04f + .14f * swing),
                new Vector3(.36f * s, .3f, .36f),
                greet
            );
            point = Vector3.Lerp(Vector3.down, Vector3.forward, greet);
            spin = greet * clock * 11 * s;
            return greet;
        }
        float drill = DrillTime(f),
            ready = Sat((drill - .8f) * 2) * (1 - Sat((drill - 6.8f) * 2)),
            aim = Curve(Sat((drill - 2.45f) / .16f)) * (1 - Curve(Sat((drill - 5.3f) / .25f))),
            twirl = Sat((drill - 5.4f) * 5) * (1 - Sat((drill - 6.45f) * 5));
        float gun = Sat((drill - 2.4f) * 20) * (1 - Sat((drill - 6.7f) * 20));
        hand = Vector3.Lerp(
            new Vector3(.4f * s, .0f, .05f),
            holster + new Vector3(.05f * s, .02f + .012f * Sin(clock * 17 + s), 0),
            ready
        );
        hand = Vector3.Lerp(hand, new Vector3(.24f * s, .46f, .5f), aim);
        point = Vector3.Lerp(point, Vector3.forward, Max(aim, twirl));
        hand = Vector3.Lerp(hand, new Vector3(.38f * s, .3f, .34f), twirl);
        spin = twirl * (drill - 5.4f) * 17;
        int shot = LastShot(drill, out float since);
        if (shot >= 0 && (shot % 2 == 0 ? 1 : -1) == s)
        {
            float recoil = Mathf.Exp(-since * 11);
            hand += new Vector3(0, .07f, -.1f) * recoil;
            point += Vector3.up * (.7f * recoil);
        }
        return gun;
    }

    void DrawRevolver(
        Folk f,
        int s,
        Matrix4x4 pelvis,
        Vector3 hand,
        Vector3 aim,
        float drawn,
        float spin,
        float size
    )
    {
        if (drawn < .5f)
        {
            // Griff nach oben im Holster am Oberschenkel. Dessen Breite soll den Revolver nicht verzerren
            parent =
                folkThighs[(s + 1) / 2]
                * Matrix4x4.TRS(
                    new Vector3(.2f, -.06f, .015f),
                    Rotation(0, 1.5f, 0),
                    new Vector3(BuffaloGun / folkBulk, BuffaloGun, BuffaloGun)
                );
            Put("bufGun", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            return;
        }
        Vector3 up = pelvis.MultiplyVector(Vector3.up);
        parent = Matrix4x4.TRS(
            hand,
            Quaternion.LookRotation(aim, up) * Quaternion.Euler(-spin * Mathf.Rad2Deg, 0, 0),
            Vector3.one * (size * BuffaloGun)
        );
        Put("bufGun", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        DrawCounterShot(f, s, hand + aim * (.34f * size * BuffaloGun));
        if (f.role != RoleRange || f.counter != CounterNone)
            return;
        int shot = LastShot(DrillTime(f), out float since);
        if (shot < 0 || since > .07f || (shot % 2 == 0 ? 1 : -1) != s)
            return;
        // Mündungsfeuer und Leuchtspur bis zur Scheibe
        Vector3 muzzle = hand + aim * (.34f * size * BuffaloGun),
            target =
                RangeTarget(f.index)
                + new Vector3(-.1f, 1.45f + .16f * Sin(shot * 2.6f), .18f * Cos(shot * 2.1f));
        DrawGlow(muzzle, .7f, 1.4f, new Color(1, .8f, .35f));
        Beam(muzzle.x, muzzle.y, muzzle.z, target.x, target.y, target.z, .008f);
    }

    void DrawTailChain(string id, Matrix4x4 pelvis, int count, float length, float t, float lively)
    {
        Matrix4x4 link =
            pelvis * Matrix4x4.TRS(new Vector3(0, -.03f, -.1f), Rotation(0, -.6f, 0), Vector3.one);
        for (int i = 0; i < count; i++)
        {
            float narrow = 1 - .1f * i;
            parent = link * Matrix4x4.Scale(new Vector3(narrow, narrow, 1));
            Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            link *= Matrix4x4.TRS(
                new Vector3(0, 0, -length * .94f),
                Rotation(
                    (.1f + .09f * lively) * Sin(t * (1.6f + lively) - i * .8f),
                    i < 3 ? .05f : .19f,
                    0
                ),
                Vector3.one
            );
        }
    }

    /// <summary>Umhang aus vier Bahnen, die im Gehen nach hinten wehen.</summary>
    void DrawKingCape(Matrix4x4 pelvis, float t, float moving, float seat)
    {
        for (int i = 0; i < 4; i++)
        {
            float side = i - 1.5f,
                blow = .1f + .3f * moving + .05f * Sin(t * (1.8f + 2 * moving) - i * .9f);
            parent =
                pelvis
                * Matrix4x4.TRS(
                    new Vector3(.125f * side, .53f, -.13f + .02f * Abs(side)),
                    Rotation(-.16f * side, blow, .035f * side),
                    new Vector3(1, 1 - .6f * seat, 1)
                );
            Put("kingCape", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
    }

    /// <summary>Rad der Pfauenkönigin. Es steht immer offen und öffnet sich für die Figur ganz.</summary>
    void DrawQueenFan(Matrix4x4 pelvis, float t, float notice, float seat)
    {
        const int feathers = 15;
        float open =
            Lerp(.72f, 1.32f, Curve(Max(notice, story == StoryBind ? Sat(storyTime * 3) : 0)))
            + .03f * Sin(t * .8f);
        for (int row = 0; row < 2; row++)
        for (int i = 0; i < feathers - row; i++)
        {
            float place = (i + .5f * row) / (feathers - 1) * 2 - 1,
                size = (row == 0 ? 1 : .74f) * (1 - .12f * Abs(place));
            parent =
                pelvis
                * Matrix4x4.TRS(
                    new Vector3(
                        .05f * place,
                        .12f + .1f * seat,
                        -.17f - .012f * i % .036f + .03f * row
                    ),
                    Rotation(0, 0, -place * open)
                        * Rotation(0, -.2f + .03f * Sin(t * 2.4f + i * .5f), 0),
                    Vector3.one * size
                );
            Put("queenPlume", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
    }
}

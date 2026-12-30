using UnityEngine;

// Drei weitere Tiere im Ritter-Universum:
//   Frosch-Barde    zupft im Burghof die Laute, hüpft im Takt und bläst beim Singen die Schallblase auf
//   Dachs-Schmied   schmiedet neben der Thronhalle an Esse und Amboss die Schwerter der Eidechsen
//   Burgschnecke    trägt eine kleine Burg als Haus über die Wiese vor dem Graben und versteckt sich darin
// Frosch und Dachs nutzen das Skelett der Burgbewohner (Fernlicht.KnightRendering.cs) und deren Gegenangriff, die
// Schnecke hat eigene Regeln. Modelle: Blender/build_court_models.py. Regler: Debug-Seite Knights.
public sealed partial class Fernlicht
{
    static readonly Vector2 BardSpot = new Vector2(7.2f, 9.7f), // relativ zur Burg
        SmithSpot = new Vector2(-13.7f, -12.1f),
        AnvilSpot = new Vector2(-13.7f, -11.25f),
        ForgeSpot = new Vector2(-16, -12.3f);
    const float BardTurn = -.75f, // blickt zum Weg vom Tor in die Halle
        SongLength = 3.1f, // Dauer von luteRiff (s)
        SongBeat = .5f, // ein Schlag des Lieds (s)
        SmithBeat = 1.05f, // Zeit je Hammerschlag
        SmithHit = .5f; // Anteil davon, bei dem der Hammer trifft
    const int SmithRound = 8; // sechs Schläge, dann begutachtet er zwei Takte lang die Klinge

    static readonly Color BladeHeat = new Color(1, .42f, .08f);

    float bardSong; // Rest des laufenden Lieds (s)
    float bardPause; // Zeit bis zum nächsten Lied (s)
    float smithWork = 1; // 0 = er grüßt die Figur und lässt den Hammer ruhen
    float smithHeat; // Funkenschein am Amboss, klingt von 1 auf 0 ab
    bool frogMet;
    bool badgerMet;
    bool snailMet;

    void PlaceSmithy(System.Action<float, float, float, float, float> block)
    {
        block(AnvilSpot.x, AnvilSpot.y, .75f, .45f, .85f);
        block(ForgeSpot.x, ForgeSpot.y, .95f, 1.15f, 1.9f);
    }

    void ResetCourt()
    {
        upperClock = -1;
        bardSong = 0;
        bardPause = 1.5f;
        smithWork = 1;
        smithHeat = 0;
        frogMet = badgerMet = snailMet = false;
        ResetSnail();
    }

    /// <summary>Stellt die Figur vor eines der drei Tiere (Debug-Menü): 0 Frosch, 1 Dachs, 2 Schnecke.</summary>
    void WarpToCourt(int which)
    {
        if (!InKnightLand)
            JumpToRealm();
        if (!InKnightLand)
            return;
        Vector3 at =
            which == 0 ? new Vector3(RealmX + BardSpot.x, 0, BardSpot.y)
            : which == 1 ? new Vector3(RealmX + SmithSpot.x, 0, SmithSpot.y)
            : snailAt;
        Vector3 from = at + (which == 0 ? new Vector3(-2, 0, 2.2f) : new Vector3(1.6f, 0, 3.4f));
        WarpTo(from.x, from.z, 0);
        yaw = dir = Atan2(at.x - from.x, at.z - from.z);
    }

    /// <summary>Beim ersten Anblick je Besuch sagt die Figur etwas dazu.</summary>
    void TickCourtTalk()
    {
        if (speechTimer > 0 || feedbackTimer > 0 || story != StoryNone || Carried || !InKnightLand)
            return;
        void Meet(ref bool met, Vector3 at, float reach, string key)
        {
            if (met || feedbackTimer > 0 || D(at.x, at.z) > reach)
                return;
            met = true;
            Remark(key, 3.6f);
        }
        Meet(ref frogMet, new Vector3(RealmX + BardSpot.x, 0, BardSpot.y), 4, "feedback.frog");
        Meet(ref badgerMet, new Vector3(RealmX + SmithSpot.x, 0, SmithSpot.y), 4.5f, "feedback.badger");
        Meet(ref snailMet, snailAt, 5.5f, "feedback.snail");
    }

    /// <summary>Hält Barde und Schmied an ihrem Platz, auch nach einem Gegenangriff. Liefert true, wenn er dort steht.</summary>
    bool AtPost(Folk f, Vector2 spot, float heading, float dt)
    {
        float a = RealmX + spot.x - f.at.x,
            c = spot.y - f.at.z,
            far = Dist(a, c);
        if (far > .08f && f.kind == FolkFrog)
        {
            f.dir += Delta(Atan2(a, c) - f.dir) * Sat(dt * 8);
            float step = Min(far, HopPace(f, true, dt) * dt);
            f.at.x += a / far * step;
            f.at.z += c / far * step;
            f.pace = 0;
            return false;
        }
        if (f.kind == FolkFrog)
            HopPace(f, false, dt);
        if (far > .08f)
        {
            float home = Atan2(a, c),
                pace = Min(1.4f, far * 3 + .1f);
            f.dir += Delta(home - f.dir) * Sat(dt * 5);
            f.at.x += a / far * Min(far, pace * dt);
            f.at.z += c / far * Min(far, pace * dt);
            f.pace = Lerp(f.pace, pace, dt * 6);
            f.walked += f.pace * dt;
            return false;
        }
        f.pace = Lerp(f.pace, 0, dt * 9);
        f.dir += Delta(heading - f.dir) * Sat(dt * 4);
        return Abs(Delta(heading - f.dir)) < .3f;
    }

    // ---------------------------------------------------------------- Frosch-Barde

    void TickBard(Folk f, float dt, float near)
    {
        // Zu Zuhörern dreht er sich hin
        float toFigure = Delta(Atan2(x - f.at.x, z - f.at.z) - BardTurn),
            heading = BardTurn + Mathf.Clamp(toFigure, -1.4f, 1.4f) * Curve(f.notice);
        bool ready = AtPost(f, BardSpot, heading, dt);
        bardSong = Max(0, bardSong - dt);
        bardPause -= dt * (1 + f.notice); // vor Publikum spielt er öfter
        if (bardSong > 0 || bardPause > 0 || !ready)
            return;
        bardSong = SongLength;
        bardPause = SongLength + cfg.bardEvery;
        if (near > 26)
            return;
        SoundAt("luteRiff", cfg.bardVolume * cfg.realmVolume, f.at.x, f.at.y + 1, f.at.z);
        if (f.notice > .5f)
            SoundAt("frogSing", .7f * cfg.bardVolume * cfg.realmVolume, f.at.x, f.at.y + 1.4f, f.at.z);
    }

    /// <summary>1, solange er spielt, mit weichem Anfang und Ende.</summary>
    float BardPlays() => Sat(bardSong * 3) * Sat((SongLength - bardSong) * 5);

    // ---------------------------------------------------------------- Dachs-Schmied

    /// <summary>Takt des Schmieds: Nummer des Schlags und Fortschritt darin.</summary>
    float SmithTime(float at, out int beat)
    {
        float t = at * cfg.smithPace / SmithBeat;
        beat = Whole(t);
        return t - beat;
    }

    static bool SmithLooks(int beat) => beat % SmithRound >= SmithRound - 2;

    void TickSmith(Folk f, float dt, float near)
    {
        smithHeat = Max(0, smithHeat - dt * 3.5f);
        bool ready = AtPost(f, SmithSpot, 0, dt);
        smithWork = Mathf.MoveTowards(smithWork, ready && f.notice < .5f ? 1 : 0, dt * 2.2f);
        float now = SmithTime(clock, out int beat),
            last = SmithTime(clock - dt, out int beatBefore);
        if (beat != beatBefore || last >= SmithHit || now < SmithHit || SmithLooks(beat) || smithWork < .9f)
            return;
        smithHeat = 1;
        if (near > 30)
            return;
        Vector3 spark = new Vector3(RealmX + AnvilSpot.x, f.at.y + .9f, AnvilSpot.y);
        SoundAt("anvilHit", cfg.smithVolume * cfg.realmVolume, spark.x, spark.y, spark.z);
        if (cfg.smithSparks > 0)
            Burst(spark.x, spark.y, spark.z, "ember", Whole(cfg.smithSparks), .032f);
    }

    // ---------------------------------------------------------------- Haltung der beiden

    void CourtBody(Folk f, bool busy, ref float jump, ref float lean)
    {
        if (busy)
            return;
        if (f.kind == FolkFrog)
        {
            // Hüpfer auf jeden zweiten Schlag, dazwischen wippt er
            float beat = (SongLength - bardSong) / SongBeat,
                hop = Mathf.Repeat(beat, 2),
                plays = BardPlays();
            jump = cfg.bardHop * plays * (hop < 1 ? Sin(hop * 3.1415927f) : 0);
            lean += plays * .07f * Sin(beat * 3.1415927f);
        }
        else if (f.kind == FolkBadger)
        {
            SmithPose(out float raise, out float down, out float looks);
            lean += .1f + (.24f * down - .1f * raise - .05f * looks) * Curve(smithWork);
        }
    }

    void CourtHead(Folk f, ref float look, ref float nod)
    {
        if (f.counter != CounterNone)
            return;
        if (f.kind == FolkFrog)
        {
            float plays = BardPlays();
            nod -= .22f * plays; // er singt nach oben
            look += .18f * plays * Sin(clock * 3.1415927f / SongBeat);
        }
        else if (f.kind == FolkBadger)
        {
            float work = Curve(smithWork);
            look *= 1 - work;
            nod += .3f * work;
        }
    }

    /// <summary>raise = ausgeholt, down = der Hammer liegt auf, looks = er hält die Klinge prüfend hoch.</summary>
    void SmithPose(out float raise, out float down, out float looks)
    {
        float t = SmithTime(clock, out int beat);
        raise = down = 0;
        looks = 0;
        int step = beat % SmithRound;
        if (SmithLooks(beat))
        {
            float part = (step - (SmithRound - 2) + t) * .5f;
            looks = Curve(Sat(part * 5)) * (1 - Curve(Sat((part - .8f) * 5)));
            return;
        }
        raise = Curve(Sat(t / .38f)) * (1 - Sat((t - .4f) / .1f));
        down = Sat((t - .4f) / .1f) * (1 - Curve(Sat((t - .58f) / .38f)));
    }

    void SmithHands(Folk f, int s, out Vector3 hand, out Vector3 point)
    {
        SmithPose(out float raise, out float down, out float looks);
        float work = Curve(smithWork);
        if (s > 0)
        {
            hand = new Vector3(.27f, .3f, .32f);
            point = new Vector3(-.05f, 1, .55f);
            hand = Vector3.Lerp(hand, new Vector3(.36f, .82f, .04f), raise * work);
            point = Vector3.Lerp(point, new Vector3(-.1f, .8f, -.6f), raise * work);
            hand = Vector3.Lerp(hand, new Vector3(.12f, .2f, .42f), down * work);
            point = Vector3.Lerp(point, new Vector3(-.2f, .2f, 1), down * work);
            // Zum Gruß hebt er den Hammer
            hand = Vector3.Lerp(hand, new Vector3(.4f, .78f + .03f * Sin(clock * 4), .16f), Curve(f.notice) * (1 - work));
            return;
        }
        hand = Vector3.Lerp(new Vector3(-.26f, .12f, .36f), new Vector3(-.2f, .46f, .36f), looks * work);
        point = Vector3.Lerp(new Vector3(.25f, .12f, 1), new Vector3(.3f, .75f, 1), looks * work);
    }

    /// <summary>Rechts der Hammer, links die Zange mit der glühenden Klinge.</summary>
    void DrawSmithTool(Folk f, int s, Matrix4x4 pelvis, Vector3 hand, Vector3 aim, float size)
    {
        if (s > 0)
        {
            // Die Schlagfläche zeigt in Schlagrichtung, also vom ausgeholten Hammer aus nach vorne und unten
            Held("badHammer", hand, aim, pelvis.MultiplyVector(new Vector3(0, -.7f, .7f)), size);
            return;
        }
        Held("badTongs", hand, aim, pelvis.MultiplyVector(Vector3.up), size);
        if (f.counter != CounterNone)
            return;
        Vector3 right = pelvis.MultiplyVector(Vector3.right).normalized,
            grip = hand + aim * (TongsReach * size),
            blade = grip + right * (.2f * size);
        if (Dist(blade.x - RealmX - AnvilSpot.x, blade.z - AnvilSpot.y) < .5f)
            blade.y = Max(blade.y, f.at.y + .83f); // liegt auf der Bahn des Ambosses
        parent = Matrix4x4.TRS(
            blade,
            Quaternion.LookRotation(Vector3.Cross(right, Vector3.up), Vector3.up),
            Vector3.one * size
        );
        DrawTinted("badBlade", BladeHeat, 1.3f + .5f * smithHeat);
        DrawGlow(blade, .8f, .5f + .7f * smithHeat, BladeHeat);
    }

    const float TongsReach = .38f; // Griff bis Maul der Zange

    void DrawSmithy()
    {
        Vector3 anvil = new Vector3(RealmX + AnvilSpot.x, H(RealmX + AnvilSpot.x, AnvilSpot.y), AnvilSpot.y),
            forge = new Vector3(RealmX + ForgeSpot.x, H(RealmX + ForgeSpot.x, ForgeSpot.y), ForgeSpot.y);
        Put("badAnvil", anvil.x, anvil.y, anvil.z, 0, 0, 0, 1, 1, 1, false);
        Put("badForge", forge.x, forge.y, forge.z, 1.5707963f, 0, 0, 1, 1, 1, false);
        if (Dist(anvil.x - cx, anvil.z - cz) > 60)
            return;
        if (smithHeat > 0)
            DrawGlow(anvil + Vector3.up * .9f, 1.5f, smithHeat * smithHeat, new Color(1, .75f, .35f));
        if (cfg.forgeGlow <= 0)
            return;
        Vector3 coals = forge + Rotation(1.5707963f, 0, 0) * ForgeCoals,
            smoke = forge + Rotation(1.5707963f, 0, 0) * ForgeChimney;
        DrawFlames(coals, .24f * cfg.forgeGlow, 4, .13f);
        DrawGlow(
            coals + Vector3.up * .1f,
            1.7f,
            (.75f + .12f * Sin(clock * 7) + .08f * Sin(clock * 11.3f)) * cfg.forgeGlow,
            new Color(1, .5f, .14f)
        );
        for (int i = 0; i < 6; i++)
        {
            float t = Mathf.Repeat(clock * .3f + i / 6f, 1);
            DrawGlow(
                smoke + new Vector3(.25f * t * Sin(i * 2.1f + clock * .5f), 1.7f * t, .4f * t),
                .25f + .7f * t,
                .16f * Sin(t * 3.1415927f),
                new Color(.8f, .8f, .85f)
            );
        }
    }

    static readonly Vector3 ForgeCoals = new Vector3(0, .76f, .1f),
        ForgeChimney = new Vector3(0, 1.75f, -.29f);

    void BardHands(Folk f, int s, out Vector3 hand)
    {
        float plays = BardPlays(),
            strum = Sin(clock * 6.2831853f / SongBeat);
        hand =
            s > 0
                ? new Vector3(.1f + .02f * strum * plays, .16f + .06f * strum * plays, .33f)
                // Die linke Hand wandert am Hals auf und ab
                : new Vector3(-.33f + .05f * plays * Sin(clock * 3.7f), .36f - .02f * plays * Sin(clock * 3.7f), .28f);
    }

    /// <summary>Laute vor dem Bauch, der Hals zeigt nach links oben. Beim Spielen steigen bunte Töne auf.</summary>
    void DrawLute(Folk f, Matrix4x4 pelvis)
    {
        float plays = BardPlays();
        Matrix4x4 lute =
            pelvis
            * Matrix4x4.TRS(
                new Vector3(.05f, .17f, .27f),
                Quaternion.Euler(0, 0, 154 + 3 * plays * Sin(clock * 6)),
                Vector3.one
            );
        parent = lute;
        Put("froLute", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (plays <= 0)
            return;
        Vector3 from = lute.MultiplyPoint3x4(Vector3.zero);
        for (int i = 0; i < 5; i++)
        {
            float t = Mathf.Repeat(clock * .45f + i / 5f, 1);
            DrawGlow(
                from + new Vector3(.45f * Sin(i * 2.4f + clock) * t, .5f + 1.5f * t, .45f * Cos(i * 1.9f + clock) * t),
                .16f,
                1.1f * plays * Sin(t * 3.1415927f),
                Liquids[i % Liquids.Length]
            );
        }
    }

    static readonly Vector3 ThroatAt = new Vector3(0, .03f, .125f);

    /// <summary>Schallblase unter dem Maul. Bezugspunkt ist der Kopf.</summary>
    void DrawThroat(Folk f)
    {
        float plays = BardPlays(),
            size = .35f + .1f * Sin(clock * 2.3f) + 1.05f * plays * Abs(Sin(clock * 3.1415927f / SongBeat));
        Matrix4x4 head = parent;
        Put("froThroat", ThroatAt.x, ThroatAt.y - .02f * size, ThroatAt.z + .02f * size, 0, 0, 0, size, size, size, true);
        parent = head;
    }

    // ---------------------------------------------------------------- Burgschnecke

    static readonly Vector2[] SnailWay =
    {
        new Vector2(-5.5f, 40.8f),
        new Vector2(-10, 39.2f),
        new Vector2(-15.5f, 37.6f),
        new Vector2(-19.5f, 40.6f),
        new Vector2(-15.5f, 41.2f),
        new Vector2(-10, 41.4f),
    };
    const int SnailMarks = 26; // Abdrücke der Schleimspur
    const float SnailMarkGap = .28f; // Abstand zwischen zweien (m)

    Vector3 snailAt;
    Vector3 snailBefore;
    float snailDir;
    float snailDirBefore;
    float snailCrawled; // zurückgelegter Weg, treibt die Kriechwelle
    float snailGo; // geglättetes Tempo
    float snailHidden; // so lange bleibt sie noch im Haus (s)
    float snailIn; // 0 = ganz draußen, 1 = im Haus
    float snailGaze; // Blick der Stielaugen zur Figur (rad)
    int snailStop;
    readonly Vector3[] snailMarks = new Vector3[SnailMarks];
    int snailMarkCount;
    int snailMarkNext;

    float SnailRoom => .85f * cfg.snailSize;

    void ResetSnail()
    {
        Vector2 start = SnailWay[0];
        snailAt = snailBefore = new Vector3(RealmX + start.x, H(RealmX + start.x, start.y), start.y);
        snailDir = snailDirBefore = Atan2(SnailWay[1].x - start.x, SnailWay[1].y - start.y);
        snailCrawled = snailGo = snailHidden = snailIn = snailGaze = 0;
        snailStop = 1;
        snailMarkCount = snailMarkNext = 0;
    }

    void TickSnail(float dt)
    {
        if (!InKnightLand)
            return;
        snailBefore = snailAt;
        snailDirBefore = snailDir;
        float near = D(snailAt.x, snailAt.z),
            side = Delta(Atan2(x - snailAt.x, z - snailAt.z) - snailDir);
        bool sees = near < cfg.folkNotice + 1 && !Carried;
        // Wer angerannt kommt, erschreckt sie. Wer sich langsam nähert, darf sie ansehen
        if (near < cfg.snailShy + SnailRoom && fast && Dist(u, w) > 3 && !Carried)
            ScareSnail(cfg.snailHide);
        snailHidden = Max(0, snailHidden - dt);
        snailIn = Mathf.MoveTowards(snailIn, snailHidden > 0 ? 1 : 0, dt * (snailHidden > 0 ? 5 : .7f));
        snailGaze = Lerp(snailGaze, sees ? Mathf.Clamp(side, -1.2f, 1.2f) : 0, dt * 3);
        Vector2 goal = SnailWay[snailStop];
        float a = RealmX + goal.x - snailAt.x,
            c = goal.y - snailAt.z,
            heading = Atan2(a, c);
        if (Dist(a, c) < .3f)
            snailStop = (snailStop + 1) % SnailWay.Length;
        bool blocked = near < SnailRoom + .7f && Abs(side) < 1;
        float speed = snailIn > .05f || blocked ? 0 : cfg.snailPace;
        snailGo = Lerp(snailGo, speed, dt * 2.5f);
        // Sie schiebt sich in Schüben voran, die Wende kommt nur beim Kriechen voran
        float push = snailGo * (1 + .5f * Sin(snailCrawled * SnailWave));
        snailDir += Delta(heading - snailDir) * Sat(dt * 2.2f * snailGo);
        snailAt.x += Sin(snailDir) * push * dt;
        snailAt.z += Cos(snailDir) * push * dt;
        snailAt.y = H(snailAt.x, snailAt.z);
        snailCrawled += push * dt;
        LeaveSlime();
        // Durch sie hindurch geht es nicht
        if (near >= SnailRoom + .3f || near < .01f || Carried || y - snailAt.y > 1.7f * cfg.snailSize)
            return;
        float shove = (SnailRoom + .3f - near) * .3f / near;
        Resolve(x + (x - snailAt.x) * shove, y, z + (z - snailAt.z) * shove, .304f, 1.859f, true);
        if (solvedFloor > y + .2f)
            return;
        x = solvedX;
        z = solvedZ;
    }

    const float SnailWave = 9; // Kriechwelle (rad je m)

    void LeaveSlime()
    {
        Vector3 at = snailAt - new Vector3(Sin(snailDir), 0, Cos(snailDir)) * (.75f * cfg.snailSize);
        if (snailMarkCount > 0)
        {
            Vector3 last = snailMarks[(snailMarkNext + SnailMarks - 1) % SnailMarks];
            if (Dist(at.x - last.x, at.z - last.z) < SnailMarkGap)
                return;
        }
        at.y = H(at.x, at.z) + .025f;
        snailMarks[snailMarkNext] = at;
        snailMarkNext = (snailMarkNext + 1) % SnailMarks;
        snailMarkCount = Mathf.Min(SnailMarks, snailMarkCount + 1);
    }

    void ScareSnail(float seconds)
    {
        if (snailHidden <= 0)
            SoundAt("snailHide", cfg.snailVolume * cfg.realmVolume, snailAt.x, snailAt.y + .6f, snailAt.z);
        snailHidden = Max(snailHidden, seconds);
    }

    /// <summary>Getroffen verkriecht sie sich doppelt so lange. Zurückschlagen würde sie nie.</summary>
    void StrikeSnail(Vector3 at)
    {
        hit = .157f;
        Sound("hit", .457f);
        Burst(at.x, at.y, at.z, "ember", 6, .07f);
        ScareSnail(cfg.snailHide * 2);
    }

    bool PunchSnail()
    {
        if (
            !InKnightLand
            || D(snailAt.x, snailAt.z) - SnailRoom > cfg.punchReach
            || Abs(snailAt.y - y) > 2
            || Abs(Delta(Atan2(snailAt.x - x, snailAt.z - z) - yaw)) > 1.1f
        )
            return false;
        StrikeSnail(snailAt + Vector3.up * (.9f * cfg.snailSize));
        return true;
    }

    bool SnowballHitsSnail(Vector3 delta)
    {
        Vector3 centre = snailAt + Vector3.up * (.8f * cfg.snailSize);
        if (!InKnightLand || !Crosses(snowballPosition, delta, centre, .8f * cfg.snailSize))
            return false;
        Burst(centre.x, centre.y, centre.z, "flake", 12, .13f);
        StrikeSnail(centre);
        return true;
    }

    // Ansatzpunkte aus Blender/build_court_models.py, im Raum der Schnecke. Die Teile heißen burg*, weil snail* schon der
    // nächtlichen Reifenschnecke gehört
    static readonly Vector3 SnailTailAt = new Vector3(0, 0, -.35f),
        SnailNeckAt = new Vector3(0, 0, .35f),
        SnailHeadAt = new Vector3(0, .5f, .33f), // im Raum des Halses
        SnailEyeAt = new Vector3(.075f, .185f, .105f), // im Raum des Kopfs
        SnailShellAt = new Vector3(0, .4f, -.05f),
        SnailFlagAt = new Vector3(0, 1.405f, -.07f); // im Raum des Hauses

    void DrawSnail()
    {
        Vector3 at = Vector3.Lerp(snailBefore, snailAt, betweenPart);
        if (!InKnightLand || !InView(at.x, at.z, 4) || Dist(at.x - cx, at.z - cz) > 90)
            return;
        DrawSlime();
        float dir = snailDirBefore + Delta(snailDir - snailDirBefore) * betweenPart,
            hide = Curve(snailIn),
            wave = snailCrawled * SnailWave,
            go = Sat(snailGo * 6);
        Matrix4x4 body = Matrix4x4.TRS(at, Rotation(dir, 0, 0), Vector3.one * cfg.snailSize);
        Matrix4x4 Joint(Matrix4x4 from, Vector3 place, Quaternion turn, Vector3 size) =>
            from * Matrix4x4.TRS(place, turn, size);
        void Piece(string id, Matrix4x4 pose)
        {
            parent = pose;
            Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        BeginBright();
        // Die Welle läuft von hinten nach vorne: Schwanz, Fuß und Hals strecken sich nacheinander
        float Stretch(float shift) => 1 + .09f * go * Sin(wave - shift);
        Piece(
            "burgTail",
            Joint(body, SnailTailAt, Rotation(.1f * Sin(wave * .5f) * go, 0, 0), new Vector3(1 - .3f * hide, 1 - .35f * hide, Stretch(0) * (1 - .55f * hide)))
        );
        Piece("burgFoot", Joint(body, Vector3.zero, Quaternion.identity, new Vector3(1, Stretch(3.6f) - .2f * hide, 1)));
        Matrix4x4 neck = Joint(
            body,
            SnailNeckAt - Vector3.forward * (.1f * hide),
            Rotation(.35f * snailGaze * (1 - hide), .05f * Sin(clock * 1.1f), 0),
            new Vector3(1, 1 - .42f * hide, Stretch(2.2f) * (1 - .2f * hide))
        );
        Piece("burgNeck", neck);
        Matrix4x4 head = Joint(
            neck,
            SnailHeadAt, // geduckt schaut nur noch das Gesicht unter dem Haus hervor
            Rotation(.45f * snailGaze + .12f * Sin(clock * .7f), .08f * Sin(clock * .9f), 0),
            new Vector3(1 - .1f * hide, 1 + .4f * hide, 1)
        );
        Piece("burgHead", head);
        for (int s = -1; s <= 1; s += 2)
        {
            // Die Stielaugen tasten einzeln umher und schnurren beim Verstecken zuerst zusammen
            float own = clock * 1.3f + s * 1.4f,
                shy = 1 - .85f * Sat(snailIn * 2.5f);
            Piece(
                "burgEye",
                Joint(
                    head,
                    new Vector3(SnailEyeAt.x * s, SnailEyeAt.y, SnailEyeAt.z),
                    Rotation(.5f * snailGaze, .22f + .14f * Sin(own), -s * (.24f + .1f * Sin(own * 1.7f))),
                    new Vector3(1, shy * (1 + .06f * Sin(own * 2.1f)), 1)
                )
            );
        }
        // Das Haus schaukelt beim Kriechen und sackt beim Verstecken auf den Boden
        Matrix4x4 shell = Joint(
            body,
            SnailShellAt + new Vector3(0, .02f * go * Sin(wave * .5f + 1) - .16f * hide, 0),
            Rotation(0, .035f * go * Sin(wave * .5f), .04f * go * Sin(wave * .25f)),
            Vector3.one
        );
        Piece("burgShell", shell);
        Piece(
            "burgFlag",
            shell * Matrix4x4.TRS(SnailFlagAt, Rotation(.6f + .35f * Sin(clock * 1.9f), 0, .08f * Sin(clock * 5)), Vector3.one)
        );
        EndBright();
    }

    /// <summary>Flache, matt schimmernde Flecken. Die ältesten sind fast eingetrocknet.</summary>
    void DrawSlime()
    {
        if (cfg.snailTrail <= 0 || holoMaterials == null)
            return;
        for (int i = 0; i < snailMarkCount; i++)
        {
            float age = i / (float)SnailMarks;
            Vector3 mark = snailMarks[(snailMarkNext + SnailMarks - 1 - i) % SnailMarks];
            DrawHolo(
                HoloGlow,
                holoQuad,
                Matrix4x4.TRS(mark, Quaternion.Euler(90, i * 40, 0), Vector3.one * (.95f * cfg.snailSize)),
                cfg.snailTrail * (1 - age) * (.26f + .08f * Sin(clock * 1.7f + i * .9f)),
                new Color(.75f, 1, .92f)
            );
        }
    }
}

using UnityEngine;

// Diamantsuche, erster Schritt: Kommt die Figur mit dem UFO vom Gorillaplaneten zurück, hat das Königspaar den Inuit
// gefangen. Er sitzt kopfüber in einer schwebenden, holografischen Eiszelle und hält sich den Kopf, ein Büffel heizt ihm
// mit einem Feuerbaum ein. Der König zeigt immer wieder auf die Zelle, die Königin auf das Banner über ihrem Thron:
// Inuitkopf = Diamant. Modelle: Blender/build_act_models.py. Regler: Debug-Seite "Diamond Quest".
public sealed partial class Fernlicht
{
    static readonly Vector3 CellSpot = new Vector3(-2.55f, 0, KeepZ + .2f); // Zelle, relativ zur Burg
    static readonly Vector3 TorchSpot = new Vector3(-6.55f, 0, KeepZ + .1f); // Büffel mit dem Feuerbaum
    static readonly Vector3 BannerSpot = new Vector3(.95f, 5.75f, KeepZ - 6.05f); // Stange des Banners

    bool inuitJailed; // seit der Rückkehr vom Gorillaplaneten, steht im Spielstand
    bool jailSeen; // die Figur hat ihn bei diesem Besuch schon entdeckt
    float prisonTime; // Takt aus Feuerstoß und Pause
    float torchHeat; // Stärke des Feuerstrahls, 0 bis 1
    float torchSound;
    Vector3 torchTip; // Krone des Feuerbaums, aus dem letzten Bild

    Vector3 CellAt =>
        new Vector3(RealmX, 0, 0)
        + CellSpot
        + Vector3.up
            * (
                H(RealmX + CellSpot.x, CellSpot.z)
                + cfg.cellHeight
                + 1.15f * cfg.cellSize
                + cfg.cellSway * Sin(clock * 1.1f)
            );

    /// <summary>Der König fordert gerade einen neuen Feuerstoß.</summary>
    bool KingDemands => torchHeat < .5f;

    /// <summary>Beginnt die Suche nach dem Diamanten.</summary>
    void JailInuit()
    {
        inuitJailed = true;
        jailSeen = false;
        prisonTime = 0;
        torchHeat = 0;
    }

    void TickPrison(float dt)
    {
        if (!inuitJailed)
            return;
        prisonTime = Mathf.Repeat(
            prisonTime + dt,
            Max(.5f, cfg.torchTime) + Max(0, cfg.torchPause)
        );
        torchHeat = Mathf.MoveTowards(torchHeat, prisonTime < cfg.torchTime ? 1 : 0, dt * 2.4f);
        Vector3 cell = CellAt;
        float near = Dist(x - cell.x, z - cell.z);
        TickCell(dt, near);
        torchSound -= dt;
        if (torchHeat > .3f && torchSound <= 0 && near < 30)
        {
            torchSound = 1.15f;
            SoundAt("fireBurst", .35f * cfg.realmVolume, cell.x, cell.y, cell.z);
            SoundAt("icecrack", .22f * cfg.realmVolume, cell.x, cell.y, cell.z);
        }
        // Schmelzwasser tropft von der Zelle
        if (near < 40 && Whole(clock * 9) != Whole((clock - dt) * 9))
        {
            Particle f = motes[slot];
            slot = (slot + 1) % motes.Count;
            (f.id, f.x, f.y, f.z) = (
                "flake",
                cell.x + Rand(-.7f, .7f) * cfg.cellSize,
                cell.y - 1.05f * cfg.cellSize,
                cell.z + Rand(-.7f, .7f) * cfg.cellSize
            );
            (f.u, f.v, f.w) = (0, -.6f, 0);
            f.ttl = .8f;
            f.size = Rand(.015f, .035f);
        }
        if (jailSeen || near > 13 || Carried || story != StoryNone || speechTimer > 0)
            return;
        jailSeen = true;
        Remark("feedback.jailed", 4.5f);
    }

    /// <summary>Der Büffel steht breit da und richtet den Baum auf die Zelle.</summary>
    void AimFireTree(Folk f, float dt)
    {
        Vector3 cell = CellAt;
        // In der Pause schaut er zum König, ob er weitermachen soll
        float heading = Atan2(cell.x - f.at.x, cell.z - f.at.z);
        f.dir += Delta(heading - f.dir) * Sat(dt * 4);
        f.pace = Lerp(f.pace, 0, dt * 6);
    }

    /// <summary>Richtung vom Hof in das Becken eines Bewohners.</summary>
    static Vector3 Toward(Matrix4x4 pelvis, Vector3 from, Vector3 to) =>
        pelvis.inverse.MultiplyVector(to - from).normalized;

    Vector3 BannerMiddle =>
        new Vector3(RealmX, 0, 0) + BannerSpot + Vector3.down * (.8f * cfg.bannerSize);

    /// <summary>Hände von König, Königin und Büffel während der Folter. hand gilt im Raum des Beckens.</summary>
    void PrisonHands(Folk f, int s, Matrix4x4 pelvis, float size, ref Vector3 hand)
    {
        if (courtScene != 0 || !inuitJailed || f.counter != CounterNone)
            return;
        var shoulder = new Vector3(.27f * s * folkBulk, .5f, 0);
        Vector3 root = pelvis.MultiplyPoint3x4(shoulder);
        if (f.role == RoleTorch)
        {
            hand = FireTreeAt(pelvis, s > 0 ? .1f : .5f);
            return;
        }
        if (f.role != RoleThrone || f.seat < .5f)
            return;
        float seat = Curve(Sat(f.seat * 2 - 1));
        if (f.kind == FolkKing && s < 0)
        {
            // Der Arm bleibt auf die Zelle gerichtet. Stockt das Feuer, stößt er ihn ungeduldig vor.
            float jab = KingDemands ? Abs(Sin(clock * 6)) : .25f + .25f * Sin(clock * 1.7f);
            Vector3 way = Toward(pelvis, root, CellAt);
            hand = Vector3.Lerp(hand, shoulder + way * (.4f + .14f * jab), seat);
        }
        else if (f.kind == FolkQueen && s > 0)
        {
            // Nach schräg hinten oben zum Banner, der Arm wippt dabei
            Vector3 way = (
                Toward(pelvis, root, BannerMiddle) + new Vector3(.5f, 0, .55f)
            ).normalized;
            hand = Vector3.Lerp(hand, shoulder + way * (.5f + .04f * Sin(clock * 3.4f)), seat);
        }
    }

    /// <summary>Ausgestreckter Finger der zeigenden Hand.</summary>
    void DrawPointing(Folk f, int s, Vector3 shoulder, Vector3 tip, float size)
    {
        if (
            courtScene != 0 || !inuitJailed
            || f.role != RoleThrone
            || f.seat < .9f
            || f.counter != CounterNone
            || Wrathful(f)
            || s != (f.kind == FolkKing ? -1 : 1)
        )
            return;
        Vector3 goal = f.kind == FolkKing ? CellAt : BannerMiddle;
        Held(
            f.kind == FolkKing ? "actFingerKing" : "actFingerQueen",
            tip,
            (goal - tip).normalized,
            Vector3.forward,
            size
        );
    }

    /// <summary>Der König sieht zur Zelle, zwischendurch zum Büffel. Die Königin blickt zum Banner und zur Figur.</summary>
    void PrisonHead(Folk f, ref float look, ref float nod)
    {
        if (courtScene != 0 || !inuitJailed || f.counter != CounterNone || Wrathful(f))
            return;
        if (f.role == RoleTorch)
        {
            // In der Pause wandert der Blick zum König
            look = -.1f + 1.1f * (1 - torchHeat);
            nod += .05f * Sin(clock * 9) * torchHeat;
            return;
        }
        if (f.role != RoleThrone || f.seat < .9f)
            return;
        float glance = Curve(Sat(Sin(clock * .9f) * 3 - 1));
        if (f.kind == FolkKing)
        {
            Vector3 cell = CellAt;
            float side = Atan2(cell.x - f.at.x, cell.z - f.at.z) - f.dir;
            look = Lerp(Delta(side), look, .8f * glance);
            nod -= .12f * (1 - glance);
        }
        else
        {
            look = Lerp(.45f, look, glance);
            nod -= .4f * (1 - glance);
        }
    }

    // ---------------------------------------------------------------- Feuerbaum

    /// <summary>Punkt auf dem Stamm im Raum des Beckens, along in Metern ab der Wurzel.</summary>
    Vector3 FireTreeAt(Matrix4x4 pelvis, float along)
    {
        var root = new Vector3(.2f, .12f, .12f);
        Vector3 way = Toward(pelvis, pelvis.MultiplyPoint3x4(root), CellAt);
        return root + way * along;
    }

    void DrawFireTree(Matrix4x4 pelvis, float size)
    {
        Vector3 foot = pelvis.MultiplyPoint3x4(FireTreeAt(pelvis, -.12f)),
            way = (CellAt - foot).normalized;
        float recoil = .02f * torchHeat * Sin(clock * 41);
        foot -= way * recoil;
        Held("fireTree", foot, way, Vector3.up, size * cfg.torchTree);
        torchTip = foot + way * (1.32f * size * cfg.torchTree);
        // Seine Blätter brennen immer ein wenig
        DrawFlames(torchTip - way * .25f, .34f * cfg.torchTree, 4, .16f);
        DrawGlow(torchTip, 1.8f, .6f, new Color(1, .55f, .2f));
    }

    /// <summary>Der Feuerstrahl: Zungen fliegen von der Krone zur Zelle und schlagen an ihr auseinander.</summary>
    void DrawFireStream()
    {
        float power = torchHeat * cfg.torchFlame;
        if (power < .03f)
            return;
        Vector3 cell = CellAt,
            way = cell - torchTip,
            along = way.normalized,
            side = Vector3.Cross(Vector3.up, along).normalized,
            up = Vector3.Cross(along, side);
        float reach = Max(.2f, way.magnitude - .82f * cfg.cellSize);
        const int tongues = 26;
        for (int i = 0; i < tongues; i++)
        {
            float t = Mathf.Repeat(clock * 1.9f + i / (float)tongues, 1),
                turn = i * 2.4f + clock * 3,
                wide = .05f + .3f * t * t,
                splash = Curve(Sat((t - .72f) / .28f));
            Vector3 off = side * Cos(turn) + up * Sin(turn),
                at = torchTip + along * (reach * Min(1, t / .8f)) + off * (wide + .55f * splash);
            float grow = power * (.3f + .5f * Sin(Min(1, t * 1.05f) * 3.1415927f));
            parent = Matrix4x4.TRS(
                at,
                Quaternion.FromToRotation(Vector3.up, along + off * (.25f + 1.6f * splash)),
                new Vector3(grow * .8f, grow * 1.5f, grow * .8f)
            );
            DrawGlowing("emberFlame");
        }
        for (int i = 0; i < 3; i++)
            DrawGlow(
                torchTip + along * (reach * (.3f + .35f * i)),
                1.5f + .3f * i,
                .4f * power,
                new Color(1, .5f, .15f)
            );
        // Glut auf der angestrahlten Seite der Zelle
        DrawGlow(
            cell - along * (.7f * cfg.cellSize),
            2.4f * cfg.cellSize,
            (.7f + .15f * Sin(clock * 23)) * power,
            new Color(1, .42f, .12f)
        );
    }

    // ---------------------------------------------------------------- Zelle und Banner

    readonly System.Collections.Generic.HashSet<string> cellReady = new System.Collections.Generic.HashSet<string>();

    /// <summary>Eisflächen des Hologramms. Jede Fläche bekommt über die UVs ihre eigene Helligkeit.</summary>
    Mesh CellShell() => IceShell("cellShell");

    Mesh IceShell(string id)
    {
        if (!meshes.TryGetValue(id, out Mesh shell) || !cellReady.Add(id))
            return shell;
        Vector3[] points = shell.vertices;
        int[] corners = shell.triangles;
        var shine = new Vector2[points.Length];
        for (int i = 0; i < corners.Length; i += 3)
        {
            Vector3 a = points[corners[i]],
                n =
                    Vector3
                        .Cross(points[corners[i + 1]] - a, points[corners[i + 2]] - a)
                        .normalized;
            float facet =
                    Mathf.Round(n.x * 9) + 7 * Mathf.Round(n.y * 9) + 31 * Mathf.Round(n.z * 9),
                bright = .42f + .4f * Hash(facet);
            for (int k = 0; k < 3; k++)
                // Zu den Ecken hin heller, wie Licht in geschliffenem Eis
                shine[corners[i + k]] = new Vector2(
                    .5f + .5f * (1 - bright - (k == 0 ? .12f : 0)),
                    .5f
                );
        }
        shell.uv = shine;
        return shell;
    }

    /// <summary>Alles, was zur Gefangenschaft gehört, außer König, Königin und Büffel selbst.</summary>
    void DrawPrison()
    {
        if (courtScene>=MagicScene || !inuitJailed || !InRealm || cz > 600)
            return;
        Matrix4x4 before = parent;
        if (!Offering) DrawBanner();
        Vector3 at = CellAt;
        if (Dist(at.x - cx, at.z - cz) > 80)
        {
            parent = before;
            return;
        }
        float size = cfg.cellSize,
            spin = clock * cfg.cellSpin;
        Matrix4x4 cell = Matrix4x4.TRS(
            at,
            Rotation(spin, .03f * Sin(clock * .8f), .03f * Cos(clock * .7f)),
            Vector3.one * size
        );
        cell *= CellWobble();
        BeginBright();
        DrawCaptive(cell);
        parent = cell;
        Put("cellFrame", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        EndBright();
        // Kristalle kreisen um die Zelle
        for (int i = 0; i < 10 && cfg.cellFrost > .01f; i++)
        {
            float turn = i * .6283f - clock * .5f,
                high = .95f * Sin(i * 2.3f + clock * .4f);
            parent =
                cell
                * Matrix4x4.TRS(
                    new Vector3(1.28f * Sin(turn), high, 1.28f * Cos(turn)),
                    Rotation(clock + i, i, clock * .7f),
                    Vector3.one * (.2f * cfg.cellFrost)
                );
            Put("iceShard", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        if (CellShell() is Mesh shell)
        {
            float flicker = flashes ? 1 - .12f * Hash(Mathf.Floor(clock * 14)) : 1;
            DrawHolo(HoloGlow, shell, cell, cfg.cellGlow * flicker, new Color(.45f, .85f, 1));
            // Zweite, etwas größere Hülle: Kältenebel, der bei Hitze wegdampft
            DrawHolo(
                HoloGlow,
                shell,
                cell * Matrix4x4.Scale(Vector3.one * (1.05f + .02f * Sin(clock * 2))),
                .3f * cfg.cellGlow * cfg.cellFrost * (1 - .6f * torchHeat),
                new Color(.7f, .95f, 1)
            );
        }
        DrawGlow(at, 4.4f * size, .3f * cfg.cellGlow, new Color(.4f, .8f, 1));
        // Schwebestrahl unter der Zelle
        for (int i = 0; i < 4; i++)
            DrawGlow(
                at + Vector3.down * (1.25f * size + .32f * i),
                (.95f - .16f * i) * size,
                .3f * cfg.cellGlow,
                new Color(.35f, .8f, 1)
            );
        // Dampf, wo das Feuer auf das Eis trifft
        for (int i = 0; i < 7 && torchHeat > .1f; i++)
        {
            float t = Mathf.Repeat(clock * .55f + i / 7f, 1);
            DrawGlow(
                at
                    + new Vector3(
                        -.75f * size + .2f * Sin(i * 2.1f + clock),
                        size * (.1f + 1.7f * t),
                        .3f * Cos(i * 1.7f)
                    ),
                size * (.35f + .8f * t),
                .22f * torchHeat * Sin(t * 3.1415927f),
                new Color(.85f, .93f, 1)
            );
        }
        DrawFireStream();
        parent = before;
    }

    /// <summary>Der Inuit sitzt kopfüber in der Zelle und hält sich mit beiden Händen den Kopf.</summary>
    void DrawCaptive(Matrix4x4 cell)
    {
        float pain = cfg.cellAgony * (.45f + .55f * torchHeat),
            shiver = .012f * pain * Sin(clock * 37),
            rock = .1f * pain * Sin(clock * 2.3f);
        // Sitz oben, Kopf unten
        Matrix4x4 seat =
            cell
            * Matrix4x4.TRS(
                new Vector3(shiver, .42f, .08f),
                Quaternion.Euler(0, 0, 180) * Quaternion.Euler(rock * 57, 0, 0),
                Vector3.one * .92f
            );
        parent = seat;
        for (int s = -1; s <= 1; s += 2)
        {
            // Beine angezogen, sie strampeln schwach
            float kick = .16f * pain * Sin(clock * 3.1f + 1.6f * s),
                thigh = -1.75f + kick,
                shin = .32f - kick;
            Part("thigh2", .127f * s, -.051f, 0, thigh, .06f * s);
            Vector3 knee = new Vector3(.127f * s, -.051f, 0) + Bone(.413f, thigh, .06f * s);
            Part("shin2", knee.x, knee.y, knee.z, shin, 0);
        }
        parent = seat;
        Part("body2", 0, 0, 0, .12f, 0);
        DrawPenguinBelly(.12f, 1);
        Part("harness2", 0, 0, 0, .12f, 0);
        float shake = .22f * pain * Sin(clock * 5.3f);
        Matrix4x4 head =
            seat
            * Matrix4x4.TRS(
                new Vector3(0, .745f, .12f),
                Rotation(shake, .3f + .1f * Sin(clock * 2.3f), .08f * Sin(clock * 3)),
                Vector3.one
            );
        parent = Matrix4x4.identity;
        DrawPenguinHead("head2Sad", head, .16f + .3f * pain * Abs(Sin(clock * 2.3f)));
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hand = seat.inverse.MultiplyPoint3x4(
                head.MultiplyPoint3x4(new Vector3(.215f * s, .15f, .1f))
            );
            parent = seat;
            Reach(
                "upper2",
                "fore2",
                new Vector3(.277f * s, .43f, .05f),
                hand,
                .297f,
                .285f,
                new Vector3(1.1f * s, -.35f, .55f),
                Vector3.zero,
                1,
                false
            );
        }
        parent = cell;
    }

    /// <summary>Banner über dem Thron der Königin: Inuitkopf = Diamant, ohne ein Wort Text.</summary>
    void DrawBanner()
    {
        float sway = .035f * cfg.bannerSway * Sin(clock * 1.1f);
        parent = Matrix4x4.TRS(
            new Vector3(RealmX, 0, 0) + BannerSpot,
            Rotation(0, -.1f + sway, .4f * sway),
            Vector3.one * cfg.bannerSize
        );
        Matrix4x4 cloth = parent;
        BeginBright();
        Put("actBanner", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        // Der Kopf ist derselbe wie beim Inuit selbst, nur flach wie ein Wappen
        DrawPenguinHead("head2", Matrix4x4.TRS(new Vector3(.78f, -1.02f, .07f), Quaternion.identity, new Vector3(1.3f, 1.3f, .5f)), 0);
        // Der Diamant dreht sich und funkelt
        parent = cloth * Matrix4x4.Translate(new Vector3(-.78f, -.8f, .16f));
        Put("actDiamond", 0, 0, 0, .7f * Sin(clock * .9f), 0, 0, 1, 1, 1, true);
        EndBright();
        Vector3 gem = cloth.MultiplyPoint3x4(new Vector3(-.78f, -.7f, .4f));
        DrawGlow(gem, 1.5f, .35f + .15f * Sin(clock * 2.6f), new Color(.6f, .95f, 1));
        float twinkle = Sat(Sin(clock * 1.9f) * 4 - 3);
        if (twinkle > 0)
            DrawGlow(gem + new Vector3(.16f, .12f, .05f), .7f * twinkle, 1.2f, Color.white);
        parent = cloth;
    }

    // ---------------------------------------------------------------- Debug-Menü

    void DrawPrisonTools()
    {
        ToolNote(
            "Starts by itself when the UFO brings you back to the castle. The king keeps the fire going, the banner shows the price."
        );
        DrawGrid(("Inuit is captured", inuitJailed, () =>
            {
                if (inuitJailed)
                    inuitJailed = false;
                else
                    JailInuit();
                if (InRealm)
                    PopulateRealm();
            }), ("Go to the ice cell", false, JumpToPrison), ("Hit the ice cell", story == StoryShove, () =>
            {
                if (!inuitJailed || !InKnightLand)
                    JumpToPrison();
                StrikeCell();
            }));
        DrawCraftTools();
    }

    void JumpToPrison()
    {
        if (state != StatePlaying && state != StatePaused || Visiting || Flinging)
            return;
        ResetStory();
        JailInuit();
        if (!InRealm)
            EnterRealm();
        else
            PopulateRealm();
        dragonAct = DragonNone;
        ufoParked = ufoKey = true; // damit es einen Heimweg gibt
        WarpTo(RealmX + .6f, KeepZ + 5.4f, 0);
        yaw = dir = 3.1415927f;
    }
}

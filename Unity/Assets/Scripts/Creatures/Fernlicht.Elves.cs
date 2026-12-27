using UnityEngine;

// Vier Elfen begleiten die Figur, sobald sie mit der Winterkleidung ins Winterbiom kommt. Je zwei tragen links und rechts
// von ihr eine Feuerstelle, in jeder sitzt ein kleiner Feuerelefant und wärmt sie. Regler: Debug-Seite Climate.
// Modelle: Blender/build_saga_models.py, Funktion elves.
public sealed partial class Fernlicht
{
    /// <summary>Eine Feuerstelle mit ihren beiden Trägern.</summary>
    class ElfCart
    {
        public int side; // -1 = links, 1 = rechts
        public Vector3 at; // Boden unter der Feuerstelle
        public Vector3 before;
        public float dir;
        public float pace;
        public float stride;
    }

    readonly ElfCart[] elfCarts =
    {
        new ElfCart { side = -1 },
        new ElfCart { side = 1 },
    };
    bool elvesOut; // sie sind bei der Figur
    float elvesLeaving = 99; // Sekunden, seit sie umgekehrt sind, 99 = nicht da
    float elfWarmth; // Wärme der Feuerstellen an der Figur, 0 bis 1
    float elfGiggleTimer;
    float hearthTimer;

    void CallBackElves()
    {
        elvesOut = false;
        elvesLeaving = 99;
        elfWarmth = 0;
    }

    bool ElvesWanted =>
        cfg.elves > .5f
        && coat
        && biome == BiomeSnow
        && !InRealm
        && !DragonHolds
        && state == StatePlaying;

    void TickElves(float dt)
    {
        if (ElvesWanted && !elvesOut)
        {
            elvesOut = true;
            elvesLeaving = 0;
            elfGiggleTimer = 1.2f;
            // Sie kommen von hinten angelaufen
            foreach (ElfCart cart in elfCarts)
            {
                float a = x - Sin(yaw) * 15 + Cos(yaw) * 2.6f * cart.side,
                    c = z - Cos(yaw) * 15 - Sin(yaw) * 2.6f * cart.side;
                cart.at = cart.before = new Vector3(a, H(a, c), c);
                cart.dir = yaw;
                cart.pace = 0;
            }
        }
        else if (!ElvesWanted && elvesOut)
        {
            elvesOut = false;
            elvesLeaving = 0;
        }
        if (!elvesOut)
            elvesLeaving += dt;
        bool shown = ElvesShown;
        float near = 0;
        if (shown)
            foreach (ElfCart cart in elfCarts)
            {
                MoveCart(cart, dt);
                near = Max(near, Sat((6 - D(cart.at.x, cart.at.z)) / 2.5f));
            }
        elfWarmth = Lerp(elfWarmth, elvesOut ? near : 0, dt * 1.5f);
        if (!shown || !elvesOut)
            return;
        // Der Feuerelefant wärmt: keine Kälte mehr und langsam kehrt Kraft zurück
        if (life > 0 && life < maxLife)
            life = Min(maxLife, life + cfg.elfWarmth * elfWarmth * dt);
        elfGiggleTimer -= dt;
        if (elfGiggleTimer <= 0)
        {
            elfGiggleTimer = Rand(9, 21);
            ElfCart cart = elfCarts[Rand(0, 1) < .5f ? 0 : 1];
            SoundAt("elfGiggle", .4f * cfg.elfVolume, cart.at.x, cart.at.y + 1, cart.at.z);
        }
        hearthTimer -= dt;
        if (hearthTimer > 0)
            return;
        hearthTimer = 1.75f;
        foreach (ElfCart cart in elfCarts)
            SoundAt("hearthFire", .3f * cfg.elfVolume, cart.at.x, cart.at.y + .7f, cart.at.z);
    }

    bool ElvesShown => elvesOut || elvesLeaving < 5;

    void MoveCart(ElfCart cart, float dt)
    {
        cart.before = cart.at;
        float heading = walkRate > .4f ? dir : cart.dir,
            gap = cfg.elfDistance;
        Vector3 goal = new Vector3(
            x + Cos(heading) * gap * cart.side + Sin(heading) * .5f,
            0,
            z - Sin(heading) * gap * cart.side + Cos(heading) * .5f
        );
        if (!elvesOut)
            // Fertig: Sie laufen davon und verschwinden hinter dem Schneetreiben
            goal =
                cart.at
                + new Vector3(Sin(yaw + 3 + cart.side * .6f), 0, Cos(yaw + 3 + cart.side * .6f))
                    * 9;
        else if (InIgloo(goal.x, goal.z, 2.2f) || InIgloo(x, z, 1))
        {
            // Vor dem Iglu warten sie neben dem Eingang
            goal = new Vector3(IglooX + 5.6f * cart.side, 0, IglooZ + 4.5f);
        }
        Vector3 way = goal - cart.at;
        way.y = 0;
        float far = way.magnitude,
            speed = Mathf.Clamp(far * 2.4f, 0, Max(6.5f, walkRate + 2.5f));
        if (far < .12f)
            speed = 0;
        cart.pace = Lerp(cart.pace, speed, dt * 7);
        if (far > .01f)
            cart.at += way / far * Min(far, cart.pace * dt);
        cart.at.y = Lerp(cart.at.y, Max(H(cart.at.x, cart.at.z), -.95f), dt * 14);
        cart.stride += cart.pace * dt * 5.2f;
        float wanted = cart.pace > .5f ? Atan2(way.x, way.z) : dir;
        cart.dir += Delta(wanted - cart.dir) * Sat(dt * 5);
        if (Dist(cart.at.x - x, cart.at.z - z) > 45)
            elvesLeaving = 99;
        if (elvesLeaving > 90 && elvesOut) // nach einem Ortswechsel gleich nachkommen
            elvesOut = false;
    }

    void DrawElves()
    {
        if (!ElvesShown)
            return;
        BeginBright();
        float fadeOut = elvesOut ? 1 : Sat((5 - elvesLeaving) * 1.4f);
        foreach (ElfCart cart in elfCarts)
        {
            Vector3 at = Vector3.Lerp(cart.before, cart.at, betweenPart);
            if (!InView(at.x, at.z, 3))
                continue;
            float moving = Sat(cart.pace * .5f),
                bob = .025f * Abs(Sin(cart.stride)) * moving,
                sway = .025f * Sin(cart.stride) * moving,
                size = Max(.01f, fadeOut);
            Matrix4x4 cartPose = Matrix4x4.TRS(at, Rotation(cart.dir, 0, sway), Vector3.one * size);
            const float hearth = .8f, // Größe der Feuerstelle
                raised = .3f; // Traghöhe
            Matrix4x4 frame =
                cartPose
                * Matrix4x4.TRS(
                    new Vector3(0, raised + bob, 0),
                    Quaternion.identity,
                    Vector3.one * hearth
                );
            parent = frame;
            Put("elfHearth", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            DrawEmberElephant(frame, cart.side);
            for (int end = -1; end <= 1; end += 2)
                DrawElf(cartPose, end, cart, bob, (raised + .36f * hearth + bob));
        }
        EndBright();
        foreach (ElfCart cart in elfCarts)
        {
            Vector3 fire = cart.at + Vector3.up * .72f;
            DrawGlow(
                fire,
                2.6f * fadeOut,
                (.42f + .06f * Sin(clock * 9 + cart.side)) * fadeOut,
                new Color(1, .55f, .18f)
            );
        }
        // Warme Funken ziehen von den Feuerstellen zur Figur
        for (int i = 0; i < 10 && elfWarmth > .1f; i++)
        {
            ElfCart cart = elfCarts[i % 2];
            float t = Mathf.Repeat(clock * .45f + i * .1f, 1);
            Vector3 spot =
                Vector3.Lerp(cart.at + Vector3.up * .8f, new Vector3(x, y + 1.1f, z), t)
                + new Vector3(
                    .15f * Sin(clock * 3 + i),
                    .35f * Sin(t * 3.14f),
                    .15f * Cos(clock * 2.6f + i)
                );
            Obj("ember", spot.x, spot.y, spot.z, clock + i, .035f * elfWarmth * Sin(t * 3.14f));
        }
    }

    /// <summary>Ein Elf. end: 1 = vorderer Träger, -1 = hinterer. grip ist die Höhe der Tragestangen.</summary>
    void DrawElf(Matrix4x4 cartPose, int end, ElfCart cart, float bob, float grip)
    {
        const float size = 1.25f;
        float phase = cart.stride + (end > 0 ? 0 : 1.6f),
            moving = Sat(cart.pace * .5f),
            still = 1 - moving;
        Matrix4x4 stand =
            cartPose
            * Matrix4x4.TRS(
                new Vector3(0, .34f * size + .02f * Abs(Sin(phase)) * moving, 1.02f * end),
                Rotation(0, .08f * moving, .05f * Sin(phase) * moving),
                Vector3.one * size
            );
        parent = stand;
        Put("elfBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        // Neugieriger Blick: mal zur Figur, mal zum Partner, der Hut wippt mit
        float look =
            (.55f * Sin(clock * .7f + end + cart.side) + .35f * -cart.side) * (.4f + .6f * still);
        Put(
            "elfHead",
            0,
            .29f,
            0,
            look,
            .05f * Sin(clock * 1.9f + end) - .06f,
            .1f * Sin(clock * 1.1f + 2 * end),
            1,
            1,
            1,
            true
        );
        for (int s = -1; s <= 1; s += 2)
        {
            float leg = .62f * Sin(phase + (s > 0 ? 0 : 3.1415927f)) * moving;
            Put("elfLeg", .062f * s, .0f, 0, .1f * s, -leg, 0, 1, 1, 1, true);
            // Beide Hände an den Stangen
            Vector3 shoulder = new Vector3(.115f * s, .23f, 0),
                hand = stand.inverse.MultiplyPoint3x4(
                    cartPose.MultiplyPoint3x4(new Vector3(.376f * s, grip, .8f * end))
                );
            Matrix4x4 before = parent;
            Vector3 way = hand - shoulder;
            parent =
                before
                * Matrix4x4.TRS(
                    shoulder,
                    Quaternion.FromToRotation(Vector3.down, way),
                    new Vector3(1, way.magnitude / .26f, 1)
                );
            Put("elfArm", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            parent = before;
        }
    }

    /// <summary>Der Feuerelefant wedelt mit den Ohren, hebt den Rüssel und pustet Wärme zur Figur.</summary>
    void DrawEmberElephant(Matrix4x4 frame, int side)
    {
        float puff = Sat(Sin(clock * 1.4f + side) * 3 - 1.4f),
            breath = 1 + .03f * Sin(clock * 5 + side);
        // Er sitzt schräg im Kamin und schaut zur Figur
        Matrix4x4 seat =
            frame
            * Matrix4x4.TRS(
                new Vector3(0, .17f, 0),
                Rotation(-side * .55f, 0, 0),
                new Vector3(1.05f, 1.05f * breath, 1.05f)
            );
        parent = seat;
        DrawGlowing("emberPhant");
        for (int s = -1; s <= 1; s += 2)
        {
            parent =
                seat
                * Matrix4x4.TRS(
                    new Vector3(.07f * s, .3f, .03f),
                    Rotation(s * (.35f + .4f * Sin(clock * 6 + side)), 0, 0),
                    new Vector3(s, 1, 1)
                );
            DrawGlowing("emberEar");
        }
        Matrix4x4 link =
            seat
            * Matrix4x4.TRS(
                new Vector3(0, .265f, .13f),
                Rotation(0, .55f - 1.1f * puff, 0),
                Vector3.one
            );
        for (int i = 0; i < 5; i++)
        {
            parent = link * Matrix4x4.Scale(Vector3.one * (1 - .11f * i));
            DrawGlowing("emberTrunk");
            link *= Matrix4x4.TRS(
                new Vector3(0, 0, .052f),
                Rotation(
                    .12f * Sin(clock * 3 + i),
                    .2f - .42f * puff + .06f * Sin(clock * 4 + i),
                    0
                ),
                Vector3.one
            );
        }
        Vector3 tip = link.MultiplyPoint3x4(Vector3.zero);
        if (puff > .05f)
            DrawFlames(tip, .13f * puff, 2, .015f);
        for (int i = 0; i < 4; i++)
        {
            float a = (i % 2 == 0 ? -1 : 1) * .17f,
                c = i < 2 ? -.13f : .13f;
            DrawFlames(frame.MultiplyPoint3x4(new Vector3(a, .13f, c)), .3f, 1, 0);
        }
    }
}

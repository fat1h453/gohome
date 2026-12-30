using UnityEngine;

// Vier Elfen begleiten die Figur, sobald sie mit der Winterkleidung ins Winterbiom kommt. Sie fliegen mit Feenflügeln, je
// zwei halten gemeinsam einen Kamin und folgen ihr links und rechts. In jedem Kamin sitzt ein kleiner Feuerelefant und
// wärmt sie. Regler: Debug-Seite Elves.
// Modelle: Blender/build_saga_models.py, Funktion elves.
public sealed partial class Fernlicht
{
    /// <summary>Eine Feuerstelle mit ihren beiden Trägern.</summary>
    class ElfCart
    {
        public int side; // -1 = links, 1 = rechts
        public Vector3 at; // Füße der Elfen, schwebt über dem Boden
        public Vector3 before;
        public float dir;
        public float pace;
        public float stride; // Takt der baumelnden Beine
        public float bank; // Schräglage in der Kurve
    }

    readonly ElfCart[] elfCarts =
    {
        new ElfCart { side = -1 },
        new ElfCart { side = 1 },
    };
    bool elvesOut; // sie sind bei der Figur
    float elvesLeaving = 99; // Sekunden, seit sie umgekehrt sind, 99 = nicht da
    float elfWarmth; // Wärme der Feuerstellen an der Figur, 0 bis 1
    float elfHeading; // Richtung, hinter der sie herfliegen, folgt der Figur träge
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
        && !Carried
        && state == StatePlaying;

    void TickElves(float dt)
    {
        if (ElvesWanted && !elvesOut)
        {
            elvesOut = true;
            elvesLeaving = 0;
            elfGiggleTimer = 1.2f;
            elfHeading = yaw;
            // Sie kommen von hinten herangeflogen
            foreach (ElfCart cart in elfCarts)
            {
                float a = x - Sin(yaw) * 15 + Cos(yaw) * 2.6f * cart.side,
                    c = z - Cos(yaw) * 15 - Sin(yaw) * 2.6f * cart.side;
                cart.at = cart.before = new Vector3(a, H(a, c) + 4.5f, c);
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
        elfHeading += Delta(dir - elfHeading) * Sat(dt * 2.6f);
        if (shown)
            foreach (ElfCart cart in elfCarts)
            {
                MoveCart(cart, dt);
                near = Max(near, Sat((6 - D(cart.at.x, cart.at.z)) / 2.5f));
            }
        elfWarmth = Lerp(elfWarmth, elvesOut ? near : 0, dt * 1.5f);
        if (!shown || !elvesOut)
            return;
        // Der Feuerelefant wärmt: Die Kälte sinkt auf den gewöhnlichen Klimaschaden, siehe World/Fernlicht.Climate.cs
        if (life > 0 && life < maxLife)
            life = Min(maxLife, life + cfg.elfHeal * elfWarmth * dt);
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
        float ahead = Sin(elfHeading),
            along = Cos(elfHeading);
        // Hinter der Figur, das eine Paar links, das andere rechts
        Vector3 goal = new Vector3(
            x + along * cfg.elfDistance * cart.side - ahead * cfg.elfBehind,
            0,
            z - ahead * cfg.elfDistance * cart.side - along * cfg.elfBehind
        );
        float high = cfg.elfHeight;
        if (!elvesOut)
        {
            // Fertig: Sie steigen auf und verschwinden hinter dem Schneetreiben
            goal =
                cart.at
                + new Vector3(Sin(yaw + 3 + cart.side * .6f), 0, Cos(yaw + 3 + cart.side * .6f))
                    * 9;
            high += 3 + 2 * elvesLeaving;
        }
        else if (InIgloo(goal.x, goal.z, 2.2f) || InIgloo(x, z, 1))
        {
            // Vor dem Iglu warten sie neben dem Eingang
            goal = new Vector3(IglooX + 5.6f * cart.side, 0, IglooZ + 4.5f);
        }
        Vector3 way = goal - cart.at;
        way.y = 0;
        float far = way.magnitude,
            speed = Mathf.Clamp(far * 2.4f, 0, Max(cfg.elfSpeed, walkRate + 2.5f));
        if (far < .12f)
            speed = 0;
        cart.pace = Lerp(cart.pace, speed, dt * 5);
        if (far > .01f)
            cart.at += way / far * Min(far, cart.pace * dt);
        // Über Hügel und Hindernisse hinweg, und mit der Figur in die Höhe, wenn sie springt
        float floor = Max(Max(H(cart.at.x, cart.at.z), -.95f), y - .4f);
        cart.at.y = Lerp(
            cart.at.y,
            floor + high + cfg.elfSway * Sin(clock * 2.1f + cart.side * 1.3f),
            dt * 4.5f
        );
        cart.stride += (1.2f + cart.pace) * dt * 2.2f;
        float wanted = cart.pace > .8f ? Atan2(way.x, way.z) : elfHeading,
            turn = Delta(wanted - cart.dir) * Sat(dt * 4);
        cart.dir += turn;
        cart.bank = Lerp(cart.bank, Mathf.Clamp(-turn / dt * .16f, -.35f, .35f), dt * 5);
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
                bob = .02f * Sin(clock * 3.3f + cart.side),
                size = Max(.01f, fadeOut);
            Matrix4x4 cartPose = Matrix4x4.TRS(
                at,
                Rotation(cart.dir, .13f * moving, cart.bank),
                Vector3.one * size
            );
            const float raised = .12f; // Traghöhe über dem Boden der Gruppe
            float hearth = cfg.elfHearth;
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
            {
                float grip = raised + .36f * hearth + bob;
                DrawElf(cartPose, end, cart, grip);
                DrawFairyDust(cartPose, end, cart, size, ElfFlight(grip));
            }
        }
        EndBright();
        foreach (ElfCart cart in elfCarts)
        {
            Vector3 fire = cart.at + Vector3.up * (.9f * cfg.elfHearth);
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

    /// <summary>0 = klein wie eine Fee, der Kamin hängt an Schnüren. 1 = groß genug, um die Stangen selbst zu fassen.</summary>
    float ElfTall => Sat((cfg.elfSize - .6f) * 2);

    /// <summary>Höhe des Beckens. Kleine Elfen fliegen über den Stangen, große stehen dazwischen.</summary>
    float ElfFlight(float grip) =>
        Lerp(grip + .3f + .3f * cfg.elfSize, .34f * cfg.elfSize, ElfTall);

    /// <summary>Ein fliegender Elf. end: 1 = vorderer Träger, -1 = hinterer. grip ist die Höhe der Tragestangen.</summary>
    void DrawElf(Matrix4x4 cartPose, int end, ElfCart cart, float grip)
    {
        float size = Max(.05f, cfg.elfSize),
            tall = ElfTall,
            wide = cfg.elfHearth / .8f; // die Stangen wachsen mit dem Kamin
        float phase = cart.stride + (end > 0 ? 0 : 1.6f),
            moving = Sat(cart.pace * .35f),
            still = 1 - moving;
        // Im Flug liegt er schräg in der Luft
        Matrix4x4 stand =
            cartPose
            * Matrix4x4.TRS(
                new Vector3(
                    0,
                    ElfFlight(grip) + .025f * Sin(clock * 3.3f + end),
                    Lerp(.84f, 1.02f, tall) * end * wide
                ),
                Rotation(0, .1f + .34f * moving, .04f * Sin(phase)),
                Vector3.one * size
            );
        parent = stand;
        Put("elfBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        DrawFairyWings(end + cart.side * 2);
        parent = stand;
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
            // Die Beine baumeln und wehen im Flug nach hinten
            float leg = .16f * Sin(phase + (s > 0 ? 0 : 1.9f)) - .12f - .42f * moving;
            Put("elfLeg", .062f * s, 0, 0, .1f * s, -leg, 0, 1, 1, 1, true);
            // Beide Hände an den Stangen
            Vector3 shoulder = new Vector3(.115f * s, .23f, 0),
                hand = stand.inverse.MultiplyPoint3x4(
                    cartPose.MultiplyPoint3x4(new Vector3(.376f * s * wide, grip, .8f * end * wide))
                );
            Matrix4x4 before = parent;
            Vector3 way = hand - shoulder;
            float reach = Lerp(Min(.26f, way.magnitude), way.magnitude, tall);
            if (tall < 1) // Schnur von der Hand zur Stange
                Strand("actCord", shoulder + way.normalized * reach * .96f, hand, .016f);
            parent =
                before
                * Matrix4x4.TRS(
                    shoulder,
                    Quaternion.FromToRotation(Vector3.down, way),
                    new Vector3(1, reach / .26f, 1)
                );
            Put("elfArm", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            parent = before;
        }
    }

    /// <summary>Gerades Band zwischen zwei Punkten im aktuellen Bezugssystem. Das Modell ist 1 lang nach -y.</summary>
    void Strand(string id, Vector3 from, Vector3 to, float wide)
    {
        Vector3 way = to - from;
        if (way.sqrMagnitude < .000001f)
            return;
        Matrix4x4 before = parent;
        parent =
            before
            * Matrix4x4.TRS(
                from,
                Quaternion.FromToRotation(Vector3.down, way),
                new Vector3(wide, way.magnitude, wide)
            );
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = before;
    }

    /// <summary>Zwei Feenflügel am Rücken, sie schlagen schnell und schimmern. Bezugspunkt ist der Rumpf.</summary>
    void DrawFairyWings(int number)
    {
        Matrix4x4 body = parent;
        float beat = Sin(clock * cfg.elfWingBeat * 6.2831853f + number * 1.7f);
        for (int s = -1; s <= 1; s += 2)
        {
            parent =
                body
                * Matrix4x4.TRS(
                    new Vector3(.028f * s, .19f, -.1f),
                    Rotation(s * (.5f + .62f * beat), -.12f, 0),
                    new Vector3(s, 1, 1) * cfg.elfWingSize
                );
            Put("elfWing", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        parent = body;
    }

    /// <summary>Feenstaub: Funken, die hinter einem Elf zurückbleiben und herabsinken.</summary>
    void DrawFairyDust(Matrix4x4 cartPose, int end, ElfCart cart, float size, float height)
    {
        if (cfg.elfDust <= .01f)
            return;
        for (int i = 0; i < 5; i++)
        {
            float t = Mathf.Repeat(clock * .55f + i * .2f + end * .13f, 1);
            Vector3 spot = cartPose.MultiplyPoint3x4(
                new Vector3(
                    .22f * cfg.elfSize * Sin(i * 2.4f + clock),
                    height + .1f * cfg.elfSize - .6f * t * t,
                    1.02f * end - .2f - (.25f + .5f * Sat(cart.pace * .3f)) * t
                )
            );
            Obj(
                "kitGlowSpark",
                spot.x,
                spot.y,
                spot.z,
                clock * 3 + i,
                .028f * cfg.elfDust * size * Sin(t * 3.1415927f)
            );
        }
    }

    /// <summary>
    /// Der Feuerelefant wedelt mit den Ohren und richtet seinen langen Rüssel auf die Figur, aus der Spitze kommt eine
    /// kleine Feuer- und Wärmequelle.
    /// </summary>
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
        Vector3 tip = seat.MultiplyPoint3x4(new Vector3(0, .265f, .13f)),
            target = new Vector3(x, y + 1.05f, z),
            start = seat.MultiplyVector(new Vector3(0, .55f, 1)).normalized;
        float size = seat.GetColumn(2).magnitude;
        const int links = 8;
        for (int i = 0; i < links; i++)
        {
            // Erst nach oben aus dem Kamin, dann in weichem Bogen zur Figur, die Spitze wippt mit dem Atem
            float along = i / (links - 1f);
            Vector3 way = Vector3
                .Slerp(start, (target - tip).normalized, Curve(Sat(along * 1.5f)))
                .normalized;
            way +=
                new Vector3(
                    Sin(clock * 3 + i * .7f + side),
                    1.3f * Sin(clock * 4 + i * .6f),
                    Cos(clock * 2.6f + i * .7f)
                ) * (.07f * along);
            float wide = size * (1 - .055f * i),
                far = .052f * size * cfg.emberTrunk;
            parent = Matrix4x4.TRS(
                tip,
                Quaternion.LookRotation(way),
                new Vector3(wide, wide, size * cfg.emberTrunk)
            );
            DrawGlowing("emberTrunk");
            tip += way.normalized * far;
        }
        DrawEmberJet(tip, target, (.55f + .45f * puff) * cfg.emberJet * Sat(elfWarmth * 3), side);
        for (int i = 0; i < 4; i++)
        {
            float a = (i % 2 == 0 ? -1 : 1) * .17f,
                c = i < 2 ? -.13f : .13f;
            DrawFlames(frame.MultiplyPoint3x4(new Vector3(a, .13f, c)), .3f, 1, 0);
        }
    }

    /// <summary>Kleiner Feuerstrahl aus der Rüsselspitze. Vor der Figur wird er zu warmer, schimmernder Luft.</summary>
    void DrawEmberJet(Vector3 tip, Vector3 target, float power, int side)
    {
        Vector3 way = target - tip;
        float gap = way.magnitude;
        if (power < .03f || gap < .3f || gap > 9)
            return;
        Vector3 along = way / gap,
            across = Vector3.Cross(Vector3.up, along).normalized,
            up = Vector3.Cross(along, across);
        float reach = Max(.25f, (gap - .35f) * cfg.emberReach);
        const int tongues = 11;
        for (int i = 0; i < tongues; i++)
        {
            float t = Mathf.Repeat(clock * 1.5f + i / (float)tongues, 1),
                turn = i * 2.4f + clock * 4 + side,
                wide = .015f + .09f * t * t,
                grow = power * (.09f + .17f * Sin(Sat(t * 1.1f) * 3.1415927f)) * Sat((1 - t) * 4);
            parent = Matrix4x4.TRS(
                tip + along * (reach * t) + (across * Cos(turn) + up * Sin(turn)) * wide,
                Quaternion.FromToRotation(Vector3.up, along),
                new Vector3(grow * .75f, grow * 1.7f, grow * .75f)
            );
            DrawGlowing("emberFlame");
        }
        DrawGlow(tip, .5f * Sat(power), .8f, new Color(1, .6f, .2f));
        for (int i = 0; i < 5; i++)
        {
            float t = Mathf.Repeat(clock * .8f + i * .2f, 1);
            DrawGlow(
                Vector3.Lerp(tip + along * (reach * .5f), target, t)
                    + up * (.05f * Sin(clock * 7 + i)),
                (.35f + .75f * t) * Sat(power),
                .3f * Sin(t * 3.1415927f) * power,
                new Color(1, .5f, .16f)
            );
        }
    }
}

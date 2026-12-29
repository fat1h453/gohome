using UnityEngine;

// Das Känguru im Dschungel. Es springt ohne Pause mit dem Seil, auch nachts. Wer sich nähert, bekommt einen Tritt mit
// beiden Beinen und fliegt nach hinten. Nur wer von hinten anschleicht und einmal zuschlägt, setzt es außer Gefecht;
// dann liegt das Seil da (siehe Fernlicht.Drops.cs). Von vorne prallen Schläge ab, Schneebälle immer.
//
// stride zählt die Sprünge, kick ist die Zeit im laufenden Tritt (0 = keiner). Modelle: Blender/build_kangaroo.py.
// Werte: Debug-Menü, Seiten Kangaroo und Kangaroo Rope.
public sealed partial class Fernlicht
{
    const float KangStance = .3f; // Anteil eines Sprungs, in dem die Füße am Boden sind
    const float KangThigh = .34f,
        KangShin = .37f,
        KangArm = .18f,
        KangHand = .19f; // wie in Blender/build_kangaroo.py
    const float KangSnap = .09f, // so schnell schießen die Beine vor (s)
        KangHold = .27f, // so lange bleiben sie gestreckt
        KangBack = .4f; // danach setzt es sie wieder ab

    float kickAir = 0; // Rest des Flugs nach einem Tritt: Die Figur lässt sich in der Luft kaum lenken (s)

    /// <summary>Zeit vom Beginn des Ausholens bis das Känguru wieder springt.</summary>
    float KangKickSpan => cfg.kangWind + KangHold + KangBack;

    /// <summary>Blick des Tiers zur Spielfigur: 1 = genau hin, -1 = genau weg.</summary>
    float FacesPlayer(Animal e) =>
        ((x - e.x) * Sin(e.dir) + (z - e.z) * Cos(e.dir)) / Max(.05f, D(e.x, e.z));

    /// <summary>Die Figur steht im Rücken des Kängurus.</summary>
    bool BehindKangaroo(Animal e) => FacesPlayer(e) < -Cos(cfg.kangBlind * .5f * Mathf.Deg2Rad);

    /// <summary>Sieht vor sich alles, hinter sich hört es nur, wer nicht schleicht.</summary>
    bool KangarooNotices(Animal e, float dis)
    {
        if (
            invul >= 1.53f
            || Peaceful(e)
            || Abs(y - e.y) > 2.6f
            || Zone(x, z) != SpeciesOf(e).biome
            || Dist(x - e.ox, z - e.oz) > cfg.kangLeash
        )
            return false;
        if (e.angry)
            return dis < cfg.kangSense * 1.4f;
        bool sees = dis < cfg.kangSense && !BehindKangaroo(e),
            hears = dis < cfg.kangHear && !sneak && (walkRate > .4f || !grounded);
        return sees || hears;
    }

    /// <summary>Ein Schritt des Kängurus. Liefert false für alle anderen Tiere.</summary>
    bool KangarooLife(int index, Animal e, float dis, float nightLevel, float dt)
    {
        if (e.kind != KindKangaroo)
            return false;
        e.flash = Max(0, e.flash - dt);
        e.timer -= dt;
        e.voice -= dt;
        e.alert = Max(0, e.alert - dt);
        if (dis > Max(57, cfg.seeAnimals))
            return true;
        bool notices = KangarooNotices(e, dis);
        if (notices && !e.angry)
        {
            e.alert = .8f;
            SoundAt("alert", .5f, e.x, e.y + 1, e.z);
        }
        e.angry = notices;
        if (e.voice <= 0 && dis < 16)
        {
            SoundAt("kangaroo", e.angry ? .5f : .25f, e.x, e.y + 1.3f, e.z);
            e.voice = Rand(4, 9);
        }
        if (e.kick > 0)
            TickKick(e, dis, nightLevel, dt);
        else
            SkipRope(index, e, dis, dt);
        float dx = .5f * Sin(e.dir),
            dz = .5f * Cos(e.dir);
        e.y = H(e.x, e.z);
        e.slope = Lerp(
            e.slope,
            Mathf.Clamp(H(e.x - dx, e.z - dz) - H(e.x + dx, e.z + dz), -.35f, .35f),
            dt * 8
        );
        return true;
    }

    /// <summary>Seilspringen am Platz, langsam wandernd oder auf die Figur zu. In der Luft kommt es voran.</summary>
    void SkipRope(int index, Animal e, float dis, float dt)
    {
        float before = e.stride;
        e.stride += dt / Max(.2f, e.angry ? cfg.kangBeat * .8f : cfg.kangBeat);
        float phase = Loop(e.stride, 1);
        bool ground = phase < KangStance;
        if (dis < 34)
        {
            if (Whole(before + 1 - KangStance) != Whole(e.stride + 1 - KangStance))
                SoundAt("kangHop", cfg.kangHopVolume, e.x, e.y + .3f, e.z);
            if (Whole(before) != Whole(e.stride))
            {
                SoundAt("kangLand", cfg.kangHopVolume * .6f, e.x, e.y, e.z);
                Burst(e.x, e.y + .06f, e.z, "coal", 2, .035f);
            }
        }
        Vector3 goal;
        float speed;
        if (e.angry)
        {
            goal = new Vector3(x, 0, z);
            speed = cfg.kangChase * Sat((dis - cfg.kangReach * .7f) * 2);
            if (ground && e.timer <= 0 && dis < cfg.kangReach && FacesPlayer(e) > .8f && grapple <= 0)
            {
                e.kick = dt;
                SoundAt("kangarooAtk", .6f, e.x, e.y + 1.2f, e.z);
                return;
            }
            TurnTo(e, Atan2(x - e.x, z - e.z), cfg.kangTurnFast, dt);
        }
        else
        {
            e.playPause -= dt;
            if (e.playPause <= 0)
            {
                // Der Name täuscht nicht: Es bleibt immer in der Nähe seines Platzes
                float turn = Rand(0, 6.283f),
                    far = Rand(0, cfg.kangRoam);
                e.playTo = new Vector3(e.ox + Sin(turn) * far, 0, e.oz + Cos(turn) * far);
                e.playPause = cfg.kangTurnPause * Rand(.7f, 1.3f);
            }
            goal = e.playTo;
            float left = Dist(goal.x - e.x, goal.z - e.z);
            speed = cfg.kangStroll * Sat(left - .4f);
            if (left > .5f)
                TurnTo(e, Atan2(goal.x - e.x, goal.z - e.z), cfg.kangTurnSlow, dt);
        }
        if (ground)
            speed = 0;
        Species species = SpeciesOf(e);
        Vector2 apart = KeepApart(index, species) * .4f;
        float dx = (Sin(e.dir) * speed + apart.x) * dt,
            dz = (Cos(e.dir) * speed + apart.y) * dt;
        if (!NightStep(e, species, dx, dz) && !NightStep(e, species, dx, 0))
            NightStep(e, species, 0, dz);
        e.pace = Lerp(e.pace, Sat(speed / 3), dt * 8);
    }

    /// <summary>Tritt: auf den Schwanz stützen, beide Beine anziehen, vorschnellen lassen, wieder absetzen.</summary>
    void TickKick(Animal e, float dis, float nightLevel, float dt)
    {
        float before = e.kick;
        e.kick += dt;
        float strike = cfg.kangWind;
        e.windSpan = strike;
        e.wind = Max(0, strike - e.kick);
        if (e.kick < strike * .8f)
            TurnTo(e, Atan2(x - e.x, z - e.z), cfg.kangTurnFast, dt);
        if (before < strike && e.kick >= strike)
        {
            bool lands =
                dis < cfg.kangReach + .5f
                && Abs(y - e.y) < 1.5f
                && FacesPlayer(e) > .6f
                && !Peaceful(e);
            SoundAt("kangKick", cfg.kangKickVolume * (lands ? 1 : .6f), e.x, e.y + 1, e.z);
            if (lands)
                KickPlayer(e, nightLevel);
        }
        if (e.kick < KangKickSpan)
            return;
        e.kick = 0;
        e.wind = 0;
        e.timer = cfg.kangPause;
    }

    /// <summary>Die Figur fliegt nach hinten. Der Schild fängt den Schaden ab, den Schwung nur zum Teil.</summary>
    void KickPlayer(Animal e, float nightLevel)
    {
        bool hits = state == StatePlaying && invul <= 0 && grapple <= 0;
        float let = ShieldPass(e.id, new Vector3(e.x, e.y + .8f, e.z));
        Bite(e, nightLevel);
        if (!hits || state != StatePlaying)
            return;
        float away = Atan2(x - e.x, z - e.z),
            push = cfg.kangPush * Lerp(cfg.kangShield, 1, let);
        u = Sin(away) * push;
        w = Cos(away) * push;
        v = cfg.kangLift * Lerp(cfg.kangShield, 1, let);
        dir = away + 3.1415927f; // fliegt rückwärts, das Känguru im Blick
        grounded = false;
        ascent = hopping = false;
        kickAir = 2.5f;
        shake = Max(shake, .3f);
        Burst(x, y + 1, z, "ember", 12, .09f);
    }

    /// <summary>
    /// Faustschlag auf das Känguru. Liefert true, wenn er sitzt: Von hinten geht es mit einem Schlag KO, von vorne
    /// blockt es und tritt gleich zurück.
    /// </summary>
    bool PunchLands(Animal e)
    {
        if (e.kind != KindKangaroo)
            return true;
        if (BehindKangaroo(e))
        {
            e.health = Mathf.Min(e.health, .001f);
            e.kick = 0;
            SoundAt("kangOut", .7f, e.x, e.y + 1, e.z);
            return true;
        }
        StartleKangaroo(e);
        return false;
    }

    /// <summary>Getroffen, aber nicht verletzt: Es dreht sich um und will treten.</summary>
    void StartleKangaroo(Animal e)
    {
        e.angry = true;
        e.alert = .8f;
        e.timer = 0;
        SoundAt("kangaroo", .6f, e.x, e.y + 1.2f, e.z);
        Burst(e.x, e.y + 1, e.z, "flake", 6, .06f);
    }

    /// <summary>Neben das Känguru, ein paar Schritte in seinem Rücken (Debug-Menü).</summary>
    void WarpToKangaroo()
    {
        foreach (Animal e in creatures)
            if (e.kind == KindKangaroo)
            {
                WarpTo(e.x - 5 * Sin(e.dir), e.z - 5 * Cos(e.dir), 0);
                yaw = dir = e.dir;
                return;
            }
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Anteil, mit dem ein besiegtes Tier noch benommen daliegt, bevor es flieht.</summary>
    float DazeOf(Animal e, float span) =>
        e.health > 0 || e.death <= 0
            ? 0
            : Curve(Sat((BurrowSeconds + span - e.death) * 3)) * Curve(Sat((e.death - BurrowSeconds) * 2.5f));

    void DrawKangaroo(Animal e, Pose p, float sink)
    {
        float daze = DazeOf(e, cfg.kangOut);
        p.fallen = daze;
        float t = Loop(e.stride, 1),
            air = Sat((t - KangStance) / (1 - KangStance)),
            squat = t < KangStance ? Sin(3.14159f * t / KangStance) : 0;
        // Tritt: act = Haltung auf dem Schwanz, thrust = gestreckte Beine
        float set = Curve(Sat((e.kick - cfg.kangWind - KangHold) / KangBack)),
            act = e.kick <= 0 ? 0 : Curve(Sat(e.kick / Max(.05f, cfg.kangWind * .7f))) * (1 - set),
            thrust = e.kick <= 0 ? 0 : Curve(Sat((e.kick - cfg.kangWind) / KangSnap)) * (1 - set);
        float free = (1 - act) * (1 - daze),
            jump = 4 * air * (1 - air) * cfg.kangHeight * free,
            rise = (1 - 2 * air) * (air > 0 && air < 1 ? 1 : 0) * free; // 1 steigt, -1 fällt
        squat *= free;
        Stand(e, p, 0, .15f, sink, cfg.kangSize);
        Matrix4x4 ground = parent;
        float tilt = .2f + .24f * squat - .1f * rise - .55f * act - .4f * thrust + .1f * e.pace;
        Matrix4x4 trunk = Tilted(
            .62f - .13f * squat + jump + .1f * act + .008f * Sin(p.time * 3) * act,
            -.04f - .1f * act + .06f * thrust,
            tilt,
            .03f * Sin(p.time * 1.7f) * act,
            Vector3.zero
        );
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hip = trunk.MultiplyPoint3x4(new Vector3(.125f * s, -.05f, 0));
            float tuck = Sin(3.14159f * air) * free;
            var foot = new Vector3(hip.x, .07f + jump * 1.12f + .05f * tuck, -.13f - .1f * tuck);
            foot = Vector3.Lerp(foot, new Vector3(hip.x, hip.y + .12f, .3f), act);
            foot = Vector3.Lerp(foot, new Vector3(hip.x, hip.y + .3f, hip.z + .66f), thrust);
            foot.z += .16f * daze * s;
            Vector3 ankle = Limb("kangThigh", "kangShin", hip, foot, KangThigh, KangShin, 1, s);
            float toes = .75f * tuck + .35f * Sat(rise * 3) - 1.25f * act - .1f * thrust + .5f * daze;
            Put("kangFoot", ankle.x, ankle.y, ankle.z, .08f * s, toes, 0, s, 1, 1, true);
        }

        parent = ground * trunk;
        Matrix4x4 body = parent;
        Put("kangBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        // Der Schwanz hebt sich im Flug aus der Bahn des Seils und trägt es beim Tritt
        float lift = -.42f + .75f * Sin(3.14159f * air) * free + .35f * act + .1f * thrust + .3f * daze;
        Joint("kangTail", 0, -.06f, -.16f, .1f * Sin(p.time * 1.6f) * free, lift, 0);
        Put("kangTip", 0, 0, -.36f, .16f * Sin(p.time * 1.6f - .8f) * free, .45f + .3f * rise, 0, 1, 1, 1, true);

        parent = body;
        DrawRopeArms(e, t, act, thrust, daze);

        parent = body;
        Joint(
            "kangHead",
            0,
            .665f,
            .05f,
            .12f * Sin(p.time * .9f) * p.still * (1 - e.look.angry),
            -tilt + .08f - .12f * rise + .2f * act + .35f * daze + .3f * p.recoil,
            .25f * daze * Sin(p.time * 4)
        );
        Matrix4x4 head = parent;
        Eyes(p, .083f, .118f, .066f);
        for (int s = -1; s <= 1; s += 2)
        {
            // Die Ohren wippen dem Sprung nach, beim Drohen legt es sie an
            parent = head;
            Put(
                "kangEar",
                .043f * s,
                .135f,
                -.015f,
                .15f * s,
                -.12f - .5f * rise - .7f * act - .8f * daze,
                -.1f * s,
                s,
                1,
                1,
                true
            );
        }
        if (daze > .05f)
        {
            Vector3 top = head.MultiplyPoint3x4(new Vector3(0, .3f, 0));
            for (int i = 0; i < 5; i++)
            {
                float turn = clock * 4 + i * 1.2566f;
                Obj(
                    "light",
                    top.x + .3f * Sin(turn),
                    top.y + .05f * Sin(turn * 2),
                    top.z + .3f * Cos(turn),
                    turn,
                    .05f * daze
                );
            }
        }
    }

    /// <summary>Arme und Seil. Der Bogen kommt von hinten über den Kopf und läuft in der Luft unter den Füßen durch.</summary>
    void DrawRopeArms(Animal e, float t, float act, float thrust, float daze)
    {
        Matrix4x4 body = parent;
        const float middle = (1 + KangStance) * .5f;
        float swing = 6.2832f * (t - middle);
        // Beim Tritt liegt das Seil hinter ihm, damit die Beine frei sind
        swing += Delta(2.2f + .12f * Sin(clock * 5) - swing) * Max(act, daze);
        var grip = new Vector3(
            .36f,
            .3f + .035f * Cos(swing) + .1f * act,
            .2f + .035f * Sin(swing) - .06f * thrust
        );
        for (int s = -1; s <= 1; s += 2)
        {
            var shoulder = new Vector3(.145f * s, .47f, .03f);
            var hand = new Vector3(grip.x * s, grip.y, grip.z);
            Vector3 way = hand - shoulder;
            float span = Mathf.Min(way.magnitude, (KangArm + KangHand) * .995f);
            way = way.normalized;
            float along = (KangArm * KangArm + span * span - KangHand * KangHand) / (2 * span);
            Vector3 pole = new Vector3(.5f * s, -.8f, -.6f);
            pole = (pole - way * Vector3.Dot(pole, way)).normalized;
            Vector3 elbow = shoulder + way * along + pole * Sqrt(Max(0, KangArm * KangArm - along * along));
            ArmPiece("kangArm", shoulder, elbow, body, s);
            ArmPiece("kangHand", elbow, shoulder + way * span, body, s);
        }
        parent = body;
        if (e == ropeCarrier)
            Put("kangRope", 0, grip.y, grip.z, 0, swing, 0, 1, cfg.kangRope, 1, true);
    }

    void ArmPiece(string id, Vector3 from, Vector3 to, Matrix4x4 body, int side)
    {
        parent = body * Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.down, to - from), new Vector3(side, 1, 1));
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
    }
}

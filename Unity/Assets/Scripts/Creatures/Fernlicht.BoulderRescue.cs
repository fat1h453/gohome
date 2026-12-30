using UnityEngine;

// Der Gorilla liegt halb unter einem runden Riesenfelsen beim Bananenbaum. Die Affen stemmen und zerren daran. Mit der
// Angelrute schleudert die Spielfigur den Felsen in den Himmel, bis er nicht mehr zu sehen ist. Ablauf in Sekunden
// seit dem Druck auf E, siehe TickFling. Danach bricht die Angel, siehe Player/Fernlicht.RodBreak.cs.
// Werte: Debug-Menü, Seite Jungle.
public sealed partial class Fernlicht
{
    const float FlingCast = .5f, // die Rute holt aus
        FlingHook = 1, // der Haken sitzt
        FlingWhip = 2.7f, // die Rute schnellt zurück
        FlingFree = 3.5f, // der Gorilla steht auf
        FlingEnd = 6.8f;

    // Neigung der Rute: ausholen, werfen, stemmen, hochreißen, nachfedern
    static readonly float[] flingTrack =
    {
        0,
        .35f,
        .5f,
        -.8f,
        .74f,
        1.2f,
        1,
        .95f,
        1.3f,
        .75f,
        2.55f,
        .1f,
        2.8f,
        -1.05f,
        3.4f,
        -.7f,
        4.4f,
        .3f,
    };

    // Biegung der Rute nach vorne (rad über die ganze Länge)
    static readonly float[] flingBendTrack =
    {
        0,
        0,
        .5f,
        -.35f,
        .74f,
        .3f,
        1,
        0,
        1.4f,
        .8f,
        2.55f,
        2.1f,
        2.72f,
        1.5f,
        2.85f,
        -.5f,
        3,
        .35f,
        3.2f,
        -.15f,
        3.5f,
        0,
    };

    float flingClock = -1; // Sekunden seit Beginn, negativ = läuft nicht
    float flingView = 0; // Anteil der Kamera, die dem Felsen nachschaut
    bool boulderSeen = false; // die Figur hat ihn schon kommentiert
    float boulderHeight = 0; // Höhe über seinem Platz
    float skyFlash = 0; // Restzeit des Funkelns am Himmel

    bool Flinging => flingClock >= 0;

    /// <summary>Der Felsen liegt auf dem Gorilla und ist ein Hindernis.</summary>
    bool BoulderDown => BoulderScene && flingClock < FlingWhip;

    bool boulderTime = true; // die Szene ist gerade zu sehen
    bool boulderHold; // Sprung aus dem Debug-Menü: zeigt sie zu jeder Zeit
    float boulderWait; // Sekunden, die der Wechsel schon auf einen unbeobachteten Moment wartet

    /// <summary>Der Gorilla liegt unter dem Felsen. Nur am Tag, das Zeitfenster steht auf der Debug-Seite Jungle.</summary>
    bool BoulderScene => ending == EndingTold && (boulderTime || Flinging);

    /// <summary>Uhrzeit in Stunden, Mittag ist dayPhase 0.</summary>
    float HourNow => Mathf.Repeat(dayPhase + .5f, 1) * 24;

    bool InBoulderHours =>
        boulderHold
        || (
            dayMode != 0 ? dayMode == 1
            : cfg.boulderFrom <= cfg.boulderTo
                ? HourNow >= cfg.boulderFrom && HourNow < cfg.boulderTo
            : HourNow >= cfg.boulderFrom || HourNow < cfg.boulderTo
        );

    /// <summary>
    /// Beginnt oder beendet die Szene zu ihrer Uhrzeit. Der Felsen soll nicht vor den Augen der Figur erscheinen oder
    /// verschwinden, höchstens nach einer halben Minute Warten.
    /// </summary>
    void TickBoulderHours(float dt)
    {
        if (ending != EndingTold)
            boulderHold = false;
        if (Flinging || boulderTime == InBoulderHours)
        {
            boulderWait = 0;
            return;
        }
        boulderWait += dt;
        Vector3 at = BoulderRest();
        bool seen = D(at.x, at.z) < 60 && Ahead(at.x, at.z) > -3 && InView(at.x, at.z, 3);
        if (ending == EndingTold && seen && boulderWait < 30)
            return;
        boulderTime = !boulderTime;
        if (ending != EndingTold || D(at.x, at.z) > 60)
            return;
        for (int i = 0; i < 3; i++)
            Burst(at.x, at.y - .5f + .5f * i, at.z, i == 1 ? "coal" : "ember", 16, .13f);
        JungleSound("boulderRub", 1, at.x, at.y, at.z);
    }

    const float TrapTurn = 3.74f; // Blickrichtung des Gorillas, von den Bananenstauden weg

    /// <summary>Mitte des Felsens auf dem Rücken des Gorillas.</summary>
    Vector3 BoulderRest()
    {
        float back = .25f + cfg.boulderSize * .62f,
            a = apeX - Sin(TrapTurn) * back,
            c = apeZ - Cos(TrapTurn) * back;
        return new Vector3(a, H(a, c) + cfg.boulderSize * .86f, c);
    }

    void ResetBoulder()
    {
        flingClock = -1;
        flingView = boulderHeight = skyFlash = 0;
        ClearRodBits();
        boulderSeen = false;
        boulderTime = InBoulderHours;
        if (ending != EndingTold)
            return;
        for (int i = 0; i < creatures.Count; i++)
            if (creatures[i].kind == KindGorilla || creatures[i].kind == KindMonkey)
                Revive(i);
    }

    /// <summary>Hindernis des Felsens. Er liegt nur, solange BoulderDown gilt, siehe Exists.</summary>
    void PlaceBoulder()
    {
        Vector3 at = BoulderRest();
        float width = cfg.boulderSize * 1.5f;
        Box(
            "boulder",
            at.x,
            at.y - cfg.boulderSize,
            at.z,
            width,
            cfg.boulderSize * 1.9f,
            width,
            TrapTurn
        );
    }

    /// <summary>Steht die Figur so am Felsen, dass die Angel ihn erreicht? Ausgelöst wird mit der Angriffstaste.</summary>
    bool BoulderInReach()
    {
        if (!BoulderScene || Flinging || !rod || !grounded)
            return false;
        Vector3 at = BoulderRest();
        return D(at.x, at.z) <= cfg.flingReach && Abs(y - H(at.x, at.z)) <= 2.5f;
    }

    void StartFling()
    {
        flingClock = 0;
        ClearRodBits();
        rodInHand = true;
        castRun = -1;
        KeepPortraitOutfit();
        gesture = GestureNone;
        jump = shoot = tap = aim = sneak = false;
    }

    /// <summary>Kommentar beim ersten Anblick. Läuft in TickJungle.</summary>
    void TickBoulder(float dt)
    {
        skyFlash = Max(0, skyFlash - dt);
        TickBoulderHours(dt);
        if (!BoulderScene || boulderSeen || Visiting || speechTimer > 0)
            return;
        Vector3 at = BoulderRest();
        if (D(at.x, at.z) > 13)
            return;
        boulderSeen = true;
        Speak(rod ? SayBoulder : SayNeedRod);
    }

    /// <summary>Schleudert den Felsen. Läuft vor Travel und hält die Figur solange auf der Stelle.</summary>
    void TickFling(float dt)
    {
        bool watching = Flinging && flingClock > FlingWhip - .1f && flingClock < FlingEnd - 1.1f;
        flingView = Mathf.MoveTowards(flingView, watching ? 1 : 0, dt / (watching ? .4f : 1));
        TickRodBits(dt);
        if (!Flinging)
            return;
        float before = flingClock;
        flingClock += dt * cfg.flingSpeed;
        bool Reached(float moment) => before < moment && flingClock >= moment;
        Vector3 at = BoulderRest();
        moveX = moveZ = 0;
        jump = tap = shoot = aim = fast = sneak = false;
        invul = Max(invul, 1.6f);
        dir += Delta(Atan2(at.x - x, at.z - z) - dir) * Sat(dt * 9);
        // Von schräg hinten sieht man Rute, Schnur und Felsen
        if (flingClock < FlingWhip)
            yaw += Delta(dir - .62f - yaw) * Sat(dt * 3);
        if (Reached(FlingCast))
            Sound("snowThrow", .5f);
        if (Reached(FlingHook))
        {
            Sound("rope", .7f);
            JungleSound("rodCreak", 1, x, y + 1.6f, z);
            Burst(at.x, at.y + .3f, at.z, "ember", 14, .08f);
        }
        if (Reached(FlingHook + .9f))
            JungleSound("boulderRub", 1, at.x, at.y, at.z);
        if (Reached(FlingWhip))
        {
            JungleSound("rodFling", 1.3f, at.x, at.y, at.z);
            shake = Max(shake, .3f);
            for (int i = 0; i < 3; i++)
                Burst(at.x, at.y - .7f + .4f * i, at.z, i == 1 ? "coal" : "ember", 18, .13f);
        }
        // Erst nur ein Zittern und ein Stück nach oben, dann mit der ganzen Kraft der Rute
        float up = flingClock - FlingWhip,
            lifted = boulderHeight;
        boulderHeight =
            up <= 0
                ? .3f * Curve(Sat((flingClock - FlingHook - .3f) / 1.3f))
                : .3f + cfg.flingForce * up + .3f * cfg.flingForce * up * up;
        if (lifted < cfg.flingHeight && boulderHeight >= cfg.flingHeight)
        {
            skyFlash = 1;
            Sound("skyPing", .8f * cfg.jungleVolume);
        }
        if (Reached(FlingEnd - 1.1f))
        {
            ending = EndingFreed;
            Advance(stage);
            StartJungleScene(SceneThanks);
        }
        if (RodBreaks && rod && (Reached(cfg.rodSnapAt) || flingClock >= FlingEnd))
            SnapRod();
        if (flingClock >= FlingEnd)
            flingClock = -1;
    }

    /// <summary>Kamera: fliegt durch das Blätterdach nach oben und schaut dem Felsen nach, bis er verschwindet.</summary>
    void FlingCamera()
    {
        if (flingView <= .001f)
            return;
        float q = Curve(flingView),
            heading = ang,
            nod = pan;
        Vector3 at = BoulderRest();
        cy = Lerp(cy, y + 19, q);
        LookAt(at.x, at.y + Min(boulderHeight, cfg.flingHeight), at.z);
        ang = heading + Delta(ang - heading) * q;
        pan = Mathf.LerpUnclamped(nod, Max(pan, -1.25f), q);
        fov = Lerp(fov, 62, q);
    }

    // ---------------------------------------------------------------- Tiere am Felsen

    /// <summary>Anstrengung des Gorillas: Er stemmt sich hoch, zittert und sackt wieder zusammen.</summary>
    float TrapEffort()
    {
        float t = Loop(clock / 4.4f, 1);
        return Curve(Sat(t * 5)) * (1 - Curve(Sat((t - .42f) * 7)));
    }

    void TickTrapped(Animal e, ref Mood goal)
    {
        e.x = apeX;
        e.z = apeZ;
        e.y = H(apeX, apeZ);
        e.dir = TrapTurn;
        e.pace = 0;
        e.slope = Lerp(e.slope, 0, .05f);
        bool free = flingClock > FlingFree;
        goal.prone = free ? 0 : 1;
        if (e.mood.prone == 0 && !free)
            e.mood.prone = 1; // beim ersten Anblick liegt er schon
        goal.effort = free ? 0 : Max(TrapEffort(), Flinging && flingClock > FlingHook ? 1 : 0);
        goal.up = free && flingClock > FlingFree + 1.5f ? 1 : 0;
        if (e.voice > 0 || D(e.x, e.z) > 26)
            return;
        if (!free && TrapEffort() > .1f)
        {
            JungleSound("gorillaPlea", .9f, e.x, e.y + .6f, e.z);
            e.voice = 4;
        }
    }

    /// <summary>Ein Affe am Felsen: schieben, zerren, zwischendurch aufgeregt hüpfen.</summary>
    void TickHelper(int index, Animal e, ref Mood goal, float dt)
    {
        int place = 0,
            count = 0;
        for (int i = 0; i < creatures.Count; i++)
            if (creatures[i].kind == KindMonkey && !Crafting(creatures[i]))
            {
                if (i < index)
                    place++;
                count++;
            }
        Vector3 rock = BoulderRest();
        // Rund um den Felsen, nur vor dem Gorilla bleibt frei
        float spread = count < 2 ? 0 : (place / (count - 1f) - .5f) * 3.6f,
            turn = TrapTurn + 3.1415927f + spread,
            ring = cfg.boulderSize * .92f + .5f,
            tx = rock.x + Sin(turn) * ring,
            tz = rock.z + Cos(turn) * ring,
            gap = Dist(tx - e.x, tz - e.z);
        if (gap > 9 && !(Ahead(tx, tz) > -2 && D(tx, tz) < 70 && InView(tx, tz, 2)))
        {
            PutAnimal(e, tx, tz);
            gap = 0;
        }
        if (Flinging && flingClock > FlingHook)
        {
            // Zurücktreten und staunen, danach jubeln
            float away = ring + 1.7f;
            bool cheer = flingClock > FlingWhip + .3f;
            if (Dist(e.x - rock.x, e.z - rock.z) < away - .2f && !cheer)
                WalkFriend(
                    index,
                    e,
                    rock.x + Sin(turn) * (away + 1),
                    rock.z + Cos(turn) * (away + 1),
                    3.4f,
                    dt
                );
            else
                FaceFriend(e, rock.x, rock.z, dt);
            goal.up = goal.hop = cheer ? 1 : 0;
        }
        else if (gap > (e.arrived ? .9f : .35f))
        {
            e.arrived = false;
            WalkFriend(index, e, tx, tz, Mathf.Clamp(gap * 2, 1, 4.6f), dt);
        }
        else
        {
            e.arrived = true;
            FaceFriend(e, rock.x, rock.z, dt);
            float beat = Loop(clock * .16f + place * .37f, 1);
            if (beat > .8f)
                goal.hop = goal.up = 1;
            else if ((place + Whole(clock * .16f + place * .37f)) % 2 == 0)
                goal.push = 1;
            else
                goal.pull = 1;
        }
        if (e.voice > 0 || D(e.x, e.z) > 24)
            return;
        bool rub = goal.push > 0 && joyPause <= 0;
        JungleSound(rub ? "boulderRub" : "monkey", rub ? .5f : .3f, rock.x, rock.y, rock.z);
        e.voice = Rand(2.2f, 4.2f);
        joyPause = 1.2f;
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Riesenfelsen, seine Schnur und das Funkeln, mit dem er am Himmel verschwindet.</summary>
    void DrawBoulder()
    {
        DrawRodBits();
        Vector3 at = BoulderRest();
        if (skyFlash > 0)
        {
            float size = 5.5f * Sin(3.1415927f * Sat(skyFlash));
            Vector3 sky =
                new Vector3(cx, cy, cz)
                + (at + Vector3.up * cfg.flingHeight - new Vector3(cx, cy, cz)).normalized * 200;
            Put("flake", sky.x, sky.y, sky.z, clock, 0, 0, size, size * 2.4f, size, false);
            Put(
                "flake",
                sky.x,
                sky.y,
                sky.z,
                clock,
                0,
                1.5707963f,
                size * .6f,
                size * 2.4f,
                size * .6f,
                false
            );
        }
        if (
            !BoulderScene
            || boulderHeight > cfg.flingHeight
            || D(at.x, at.z) > cfg.seeProps && !Flinging
        )
            return;
        float work = Flinging && flingClock > FlingHook ? 1 : .35f + .65f * TrapEffort(),
            size0 = cfg.boulderSize,
            up = Max(0, flingClock - FlingWhip),
            shiver = up > 0 ? 0 : .012f * work;
        Put(
            "kitBoulder",
            at.x + shiver * Sin(clock * 41),
            at.y + boulderHeight + shiver * Sin(clock * 53),
            at.z + shiver * Cos(clock * 47),
            .7f,
            .025f * work * Sin(clock * 1.43f) + 3.2f * up,
            .02f * work * Sin(clock * 1.9f) + 1.7f * up,
            size0,
            size0,
            size0,
            false
        );
    }

    /// <summary>Schnur zwischen Rutenspitze und Felsen.</summary>
    void DrawFlingLine()
    {
        float fly = Sat((flingClock - .6f) / (FlingHook - .6f)),
            back = Sat((flingClock - FlingWhip - .12f) / .4f);
        if (fly <= 0 || back >= 1 || rodHold < .9f)
            return;
        Vector3 rock = BoulderRest() + Vector3.up * Min(boulderHeight, 26);
        Vector3 toRod = (rodTip - rock).normalized;
        Vector3 end = Vector3.Lerp(rodTip, rock + toRod * cfg.boulderSize * .93f, fly);
        end += Vector3.up * (1.3f * Sin(fly * 3.1415927f));
        end = Vector3.Lerp(end, rodTip + Vector3.up * 1.5f, back);
        // Unter Zug ist die Schnur gerade und zittert
        float tight = Sat((flingClock - FlingHook) * 2.2f),
            sag = .35f * (1 - tight) + .8f * back;
        Vector3 last = rodTip;
        for (int i = 1; i <= 8; i++)
        {
            float t = i / 8f;
            Vector3 next = Vector3.Lerp(rodTip, end, t) - Vector3.up * (sag * 4 * t * (1 - t));
            next.y += .02f * tight * (1 - back) * Sin(clock * 90 + i * 2) * Sin(t * 3.1415927f);
            Beam(last.x, last.y, last.z, next.x, next.y, next.z, .011f);
            last = next;
        }
        if (fly >= 1 && back <= 0)
            Obj("grapnel", end.x, end.y - .1f, end.z, dir, .7f);
    }

    /// <summary>
    /// Gebogene Rute aus einem Griff und acht Stücken, nur beim Schleudern. Bezugspunkt ist der Oberkörper.
    /// </summary>
    void DrawBentRod(Vector3 place, Quaternion turn)
    {
        const float foot = -.27f,
            length = 1.29f / 8;
        Matrix4x4 torso = parent;
        parent = torso * Matrix4x4.TRS(place, turn, Vector3.one);
        rodGripAt = parent;
        rodGripSeen = true;
        Part("kitRodGrip", 0, 0, 0, 0, 0);
        float bend = Track(flingBendTrack, flingClock) + RodCrackBend();
        if (flingClock > FlingHook + .3f && flingClock < FlingWhip)
            bend += .05f * Sin(clock * 47);
        parent *= Matrix4x4.Translate(new Vector3(0, foot, 0));
        for (int i = 0; i < 8; i++)
        {
            // Zur Spitze hin biegt sie sich stärker
            parent *= Matrix4x4.Rotate(Rotation(0, bend * (.05f + .021f * i), 0));
            float thick = Lerp(.019f, .006f, i / 7f);
            Put("kitRodSeg", 0, 0, 0, 0, 0, 0, thick, length * 1.03f, thick, true);
            parent *= Matrix4x4.Translate(new Vector3(0, length, 0));
        }
        rodTip = parent.MultiplyPoint3x4(Vector3.zero);
        parent = torso;
    }

    /// <summary>Körper beim Schleudern: Hände an der Rute, gegen den Zug nach hinten gelehnt, dann das Hochreißen.</summary>
    void PoseFling()
    {
        if (!Flinging)
            return;
        float strain =
                Curve(Sat((flingClock - FlingHook) * 2))
                * (1 - Curve(Sat((flingClock - FlingWhip) * 6))),
            whip =
                Sat((flingClock - FlingWhip + .1f) * 9)
                * (1 - Curve(Sat((flingClock - FlingWhip - .3f) * 1.6f)));
        torsoLean.goal -= (.34f + .03f * Sin(clock * 37)) * strain + .3f * whip;
        hipFront.goal -= .16f * strain;
        hipHeight.goal -= .15f * strain - .03f * whip;
        headNod.goal -= .3f * whip;
    }
}

using UnityEngine;

// Beute der Tiere für die Quest: Ein Affe lässt das Seil fallen, der Gorilla die Sprungstiefel. Beides sieht man schon
// am lebenden Tier. Das Seil trägt immer nur ein Affe (ropeCarrier), die anderen haben keins. Am Boden schwebt, dreht
// und leuchtet jedes Fundstück.
// TickDrops sieht nach, welche Tiere gerade besiegt wurden. Der Ablauf des Sterbens spielt dabei keine Rolle:
// Wer ihn umbaut, ruft DropLoot auf, sobald das Tier seine Beute verlieren soll. Mehrfach schadet nicht.
public sealed partial class Fernlicht
{
    const float DropSeconds = .6f; // so lange fällt ein Gegenstand vom Tier auf den Boden

    bool ropeDropped = false; // ein Seil liegt in der Welt
    Vector3 ropeDrop; // Fundort des Seils, am Boden
    Vector3 ropeFrom; // von hier fällt es
    float ropeDropClock = 0; // Zeitpunkt des Fallenlassens (Spieluhr)
    int emptyMonkeys = 0; // besiegte Affen ohne Seil seit dem letzten Fund
    Animal ropeCarrier; // dieser Affe trägt das Seil sichtbar bei sich

    bool bootsDropped = false; // die Sprungstiefel liegen in der Welt
    Vector3 bootsDrop;
    Vector3 bootsFrom;
    float bootsDropClock = 0;

    /// <summary>Der Greifhaken ist gebaut. Nur diese Eigenschaft entscheidet über alles, was mit ihm zu tun hat.</summary>
    bool HasGrapple => ropes >= 3;

    /// <summary>Die Biene ist unterwegs. Mit fertigem Greifhaken gibt es weder Biene noch Stachel.</summary>
    bool BeeOut => beePresent && !HasGrapple;

    /// <summary>
    /// Bringt Seil, Stachel und Questschritt in Einklang, auch bei alten Spielständen mit zwei Seilen. ropes ist
    /// danach 0 = nichts, 1 = Seil dabei oder 3 = Greifhaken gebaut.
    /// </summary>
    void SettleGrapple()
    {
        bool built = stage >= StageGrapple && stage < StageSuit || ropes > 0 && stinger;
        if (built)
        {
            ropes = 3;
            stinger = true;
            stage = Mathf.Max(stage, StageGrapple);
        }
        else if (ropes > 0)
        {
            ropes = 1;
            stage = Mathf.Max(stage, StageRopes);
        }
    }

    /// <summary>Vergisst liegende Beute, zum Beispiel in einer neuen Welt.</summary>
    void ResetDrops()
    {
        ropeDropped = bootsDropped = bananaDropped = antennaDropped = false;
        EndGift();
        ropeCarrier = inventor = null;
        emptyMonkeys = 0;
        stowFlights.Clear();
        CancelFusion();
        skySparks.Clear();
        foreach (Animal e in creatures)
            e.looted = false;
    }

    /// <summary>
    /// Wer die Stiefel schon hat, trifft nach dem Laden nicht sofort wieder auf den Gorilla, er kommt später zurück. Ohne
    /// Stiefel ist er immer da, auch in alten Spielständen, in denen er die Angel schon verloren hatte.
    /// </summary>
    void RestGorilla()
    {
        if (!boots || JunglePeace) // unter dem Felsen und als Freund ist er immer da
            return;
        creatures[13].health = 0;
        creatures[13].looted = true;
        StartRespawn(creatures[13]);
    }

    /// <summary>Sucht frisch besiegte Tiere und lässt ihre Beute fallen.</summary>
    void TickDrops(float dt)
    {
        ChooseCarrier();
        ChooseInventor();
        TickStow(dt);
        TickVines(dt);
        TickStarSky(dt);
        TickBanana(dt);
        TickAntenna(dt);
        TickElves(dt);
        TickParts(dt);
        foreach (Animal e in creatures)
        {
            if (e.health > 0)
            {
                e.looted = false;
                continue;
            }
            FallFromLeap(e, dt);
            if (!e.looted && e.death > 0)
                DropLoot(e);
        }
    }

    /// <summary>Das Tier verliert seine Beute, höchstens einmal je Niederlage.</summary>
    void DropLoot(Animal e)
    {
        if (e.looted)
            return;
        e.looted = true;
        DropPart(e);
        if (e.kind == KindMonkey)
            MaybeDropRope(e);
        else if (e.kind == KindGorilla)
            DropBoots(e);
        else if (e.kind == KindSquid)
            DropBanana(e);
        else if (e.kind == KindYeti)
            DropAntenna(e);
    }

    /// <summary>
    /// Der Affe mit dem Seil verliert es. Es liegt immer nur eins in der Welt, und wer eins hat, braucht kein zweites.
    /// Unter 100 % kann er damit entkommen, dann trägt es ein anderer. Nach einigen Fehlversuchen fällt es sicher.
    /// </summary>
    void MaybeDropRope(Animal monkey)
    {
        if (ropes > 0 || ropeDropped || cfg.ropeChance <= 0 || monkey != ropeCarrier)
            return;
        ropeCarrier = null;
        bool certain = cfg.ropeCertain > 0 && emptyMonkeys + 1 >= cfg.ropeCertain;
        if (!certain && Random.Range(0f, 100f) >= cfg.ropeChance)
        {
            emptyMonkeys++;
            return;
        }
        emptyMonkeys = 0;
        ropeDropped = true;
        ropeFrom = new Vector3(monkey.x, monkey.y + 1, monkey.z);
        ropeDrop = LootPlace(monkey);
        ropeDropClock = clock;
        Sound("reward", .4f);
        Burst(monkey.x, monkey.y + 1, monkey.z, "light", 14, .1f);
        Feedback(Txt("feedback.monkey"), 2.2f, true);
    }

    /// <summary>Gibt das Seil einem lebenden Affen, dem nächsten bei der Spielfigur. Er behält es, bis er besiegt ist.</summary>
    void ChooseCarrier()
    {
        if (ropes > 0 || ropeDropped || cfg.ropeChance <= 0)
        {
            ropeCarrier = null;
            return;
        }
        if (ropeCarrier != null)
            return;
        float nearest = 1e9f;
        foreach (Animal e in creatures)
        {
            if (e.kind != KindMonkey || e.health <= 0 || D(e.x, e.z) >= nearest)
                continue;
            nearest = D(e.x, e.z);
            ropeCarrier = e;
        }
    }

    /// <summary>Der besiegte Gorilla verliert seine Sprungstiefel. Danach trägt er keine mehr.</summary>
    void DropBoots(Animal gorilla)
    {
        if (boots || bootsDropped)
            return;
        bootsDropped = true;
        bootsFrom = new Vector3(gorilla.x, gorilla.y + .3f, gorilla.z);
        bootsDrop = LootPlace(gorilla);
        bootsDropClock = clock;
        Sound("reward", .4f);
        Sound("bootSpring", .5f);
        Burst(gorilla.x, gorilla.y + .4f, gorilla.z, "kitGlowSpark", 18, .07f);
        Feedback(Txt("feedback.gorilla"), 2.2f, true);
    }

    /// <summary>Freier Platz auf dem Boden neben dem Tier, zur Spielfigur hin und nie unter Wasser.</summary>
    Vector3 LootPlace(Animal e)
    {
        float toPlayer = Atan2(x - e.x, z - e.z);
        for (int i = 0; i < 8; i++)
        {
            float turn = toPlayer + (i % 2 == 0 ? 1 : -1) * (.5f + .45f * i),
                gap = SpeciesOf(e).radius + .8f;
            float a = e.x + Sin(turn) * gap,
                c = e.z + Cos(turn) * gap;
            Resolve(a, H(a, c), c, .45f, 1, false);
            if (Dist(solvedX - a, solvedZ - c) < .05f && H(a, c) > -.9f && Edge(a, c) < -3)
                return new Vector3(a, H(a, c), c);
        }
        return new Vector3(e.x, Max(H(e.x, e.z), -.95f), e.z);
    }

    /// <summary>Ort eines fallenden Gegenstands: ein Bogen vom Tier zum Fundort.</summary>
    Vector3 Falling(Vector3 from, Vector3 to, float since)
    {
        float t = Sat((clock - since) / DropSeconds);
        return Vector3.Lerp(from, to, t) + Vector3.up * (1.1f * Sin(t * 3.1415927f));
    }

    /// <summary>
    /// Schwebende Beute: Sie dreht sich über dem Fundort, schwankt und steigt auf und ab. since ist der Zeitpunkt des
    /// Fallenlassens, settled wächst danach von 0 auf 1.
    /// </summary>
    Vector3 Hover(Vector3 at, float since, out float turn, out float sway, out float settled)
    {
        settled = Curve(Sat((clock - since - DropSeconds * .6f) / .9f));
        turn = (clock - since) * cfg.lootSpin;
        sway = .24f * Sin(clock * 1.7f) * settled;
        return at + Vector3.up * ((cfg.lootHeight + .11f * Sin(clock * 2.3f)) * settled);
    }

    /// <summary>Zeichnet Seil und Stiefel, die ein Tier verloren hat.</summary>
    void DrawDrops()
    {
        if (ropeDropped)
        {
            Vector3 at = Hover(
                Falling(ropeFrom, ropeDrop, ropeDropClock),
                ropeDropClock,
                out float turn,
                out float sway,
                out float settled
            );
            Put("rope", at.x, at.y, at.z, turn, .5f * settled + sway, sway, .8f, .8f, .8f, false);
            LootGlow(ropeDrop, at + Vector3.up * .15f, "ember");
        }
        if (bootsDropped)
        {
            Vector3 at = Hover(
                Falling(bootsFrom, bootsDrop, bootsDropClock),
                bootsDropClock,
                out float turn,
                out float sway,
                out float settled
            );
            for (int side = -1; side <= 1; side += 2)
            {
                float a = .24f * side;
                DrawLooseBoot(
                    at + new Vector3(a * Cos(turn), .04f + sway * side * .5f, -a * Sin(turn)),
                    turn + .35f - .3f * side
                );
            }
            LootGlow(bootsDrop, at + Vector3.up * .25f, "kitGlowSpark");
        }
        DrawBananaInWorld();
        DrawBeaconWaves();
    }

    /// <summary>
    /// Leuchten eines Fundstücks: ein Ring am Boden, ein pulsierender Schein um das Stück und Funken, die darum
    /// aufsteigen. So sieht man es auch im hohen Gras.
    /// </summary>
    void LootGlow(Vector3 at, Vector3 middle, string spark)
    {
        float pulse = 1 + .16f * Sin(clock * 3.1f);
        Obj("ring", at.x, at.y + .06f, at.z, clock, .55f * pulse);
        for (int i = 0; i < 8; i++)
        {
            float turn = clock * 2.2f + i * .7854f,
                tilt = Sin(clock * 1.3f + i * 1.9f);
            Obj(
                "light",
                middle.x + .5f * Sin(turn),
                middle.y + .3f * tilt,
                middle.z + .5f * Cos(turn),
                turn,
                .034f * pulse
            );
        }
        for (int i = 0; i < 5; i++)
        {
            float turn = clock * 1.3f + i * 1.2566f,
                rise = Loop(clock * .35f + i * .2f, 1);
            Obj(
                spark,
                at.x + .55f * Sin(turn),
                at.y + .25f + 1.5f * rise,
                at.z + .55f * Cos(turn),
                turn,
                .055f * Sin(rise * 3.1415927f)
            );
        }
    }
}

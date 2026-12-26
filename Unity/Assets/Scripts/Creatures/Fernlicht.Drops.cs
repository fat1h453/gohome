using UnityEngine;

// Beute der Tiere für die Quest: Ein Affe lässt das Seil fallen, der Gorilla die Sprungstiefel.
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
        ropeDropped = bootsDropped = false;
        emptyMonkeys = 0;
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
        creatures[13].respawn = cfg.respawnTime;
    }

    /// <summary>Sucht frisch besiegte Tiere und lässt ihre Beute fallen.</summary>
    void TickDrops(float dt)
    {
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
        if (e.kind == KindMonkey)
            MaybeDropRope(e);
        else if (e.kind == KindGorilla)
            DropBoots(e);
    }

    /// <summary>
    /// Vielleicht hatte dieser Affe das Seil. Es liegt immer nur eins in der Welt, und wer eins hat, braucht kein
    /// zweites. Nach einigen Fehlversuchen kommt es sicher, damit Pech niemanden aufhält.
    /// </summary>
    void MaybeDropRope(Animal monkey)
    {
        if (ropes > 0 || ropeDropped || cfg.ropeChance <= 0)
            return;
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

    /// <summary>Zeichnet Seil und Stiefel, die am Boden liegen, mit einem ruhigen Leuchten.</summary>
    void DrawDrops()
    {
        if (ropeDropped)
        {
            Vector3 at = Falling(ropeFrom, ropeDrop, ropeDropClock);
            Obj("rope", at.x, at.y, at.z, .5f, .8f);
            LootGlow(ropeDrop, "ember");
        }
        if (bootsDropped)
        {
            Vector3 at = Falling(bootsFrom, bootsDrop, bootsDropClock);
            for (int side = -1; side <= 1; side += 2)
                DrawLooseBoot(at + new Vector3(.24f * side, .04f, .05f * side), .35f - .3f * side);
            LootGlow(bootsDrop, "kitGlowSpark");
        }
    }

    /// <summary>Funken, die über einem Fundstück kreisen. So sieht man es auch im hohen Gras.</summary>
    void LootGlow(Vector3 at, string spark)
    {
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

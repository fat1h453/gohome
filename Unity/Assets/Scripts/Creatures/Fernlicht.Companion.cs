using UnityEngine;

// Der Gorilla als Begleiter: E bei ihm schaltet das Folgen ein und aus. Er läuft seitlich hinter der Spielfigur, springt
// über Schluchten und auf Plattformen nach und taucht, wenn er abgehängt wurde, hinter der Kamera wieder auf. Er
// bekämpft jedes Tier, das die Figur angreift, in jedem Biom. Werte: Debug-Menü, Seite Jungle.
//
// Anschluss für neue Tiere: Es genügt, wenn sie beim Angriff angry setzen und Schaden über health nehmen. Was der Hieb
// bewirkt, steht in ApeHits. So lässt sich auch ein Gegner besiegen, den Schneebälle nicht verletzen (Jeti).
public sealed partial class Fernlicht
{
    const float ApeArm = 2.5f; // so weit reicht sein Hieb (m)

    Animal apeFoe; // Tier, das er gerade bekämpft
    bool apeRunning = false; // er holt auf, sonst steht er bei der Figur
    float apeStuck = 0; // so lange kommt er schon nicht voran (s)
    float apeHopPause = 0; // Pause bis zum nächsten Sprung

    void ResetCompanion()
    {
        apeFoe = null;
        apeRunning = false;
        apeStuck = apeHopPause = 0;
    }

    /// <summary>Der Gorilla ist gerade Begleiter und lebt.</summary>
    bool ApeWith => apeFollows && ending == EndingFreed;

    /// <summary>Dieses Tier greift die Spielfigur an, der Gorilla geht dazwischen.</summary>
    bool AttacksPlayer(Animal e) =>
        e != null
        && e.health > 0
        && (e.angry || e.wind > 0)
        && !Peaceful(e)
        && D(e.x, e.z) < cfg.apeGuard;

    /// <summary>Bietet E beim Gorilla an.</summary>
    void OfferFollow()
    {
        if (ending != EndingFreed || Flinging)
            return;
        Animal ape = Ape();
        if (ape == null || ape.health <= 0 || ape.leapSpan > 0 || Abs(ape.y - y) > 2.2f)
            return;
        // Als Begleiter steht er oft in der Nähe, dort soll er andere Aktionen nicht verdecken
        if (action != ActionNone || D(ape.x, ape.z) > cfg.apeTalk)
            return;
        action = ActionFollow;
        promptX = ape.x;
        promptY = ape.y + 2.35f;
        promptZ = ape.z;
    }

    void ToggleFollow()
    {
        Animal ape = Ape();
        apeFollows = !apeFollows;
        ResetCompanion();
        dir = Atan2(ape.x - x, ape.z - z);
        JungleSound("gorillaHappy", .8f, ape.x, ape.y + 1.2f, ape.z);
        ape.mood.up = apeFollows ? .3f : 0;
        if (
            Feedback(
                apeFollows
                    ? Txt("feedback.follow", Txt(usingPad ? "prompt.pad" : "prompt.key"))
                    : Txt("feedback.stay"),
                2.6f,
                true,
                true
            )
        )
            speaker = 0;
    }

    /// <summary>Ein Schritt als Begleiter: kämpfen, nachkommen oder neben der Figur warten.</summary>
    void Accompany(int index, Animal e, float nightLevel, ref Mood goal, float dt)
    {
        apeHopPause = Max(0, apeHopPause - dt);
        if (apeEating >= 0)
        {
            ShowSteps(e, 0, dt);
            return;
        }
        if (e.leapSpan > 0)
        {
            TickApeHop(e, nightLevel, dt);
            return;
        }
        if (e.leapRest > 0)
        {
            e.leapRest -= dt;
            ShowSteps(e, 0, dt);
            return;
        }
        apeFoe = AttacksPlayer(apeFoe) ? apeFoe : FindFoe();
        if (e.wind > 0 || apeFoe != null)
        {
            Defend(index, e, nightLevel, dt);
            return;
        }
        Vector3 post = ApePost();
        float gap = Dist(post.x - e.x, post.z - e.z),
            away = D(e.x, e.z);
        if (grapple > 0)
        {
            FaceFriend(e, x, z, dt); // er springt nach, sobald die Figur steht
            return;
        }
        // Abgehängt: außer Sicht verschwinden und hinter der Kamera wieder auftauchen
        if (away > cfg.apeLost || away > 14 && apeStuck > 1.2f)
        {
            if (ArriveUnseen(e, 9, true) || ArriveUnseen(e, 5, true))
            {
                apeStuck = 0;
                apeRunning = true;
                return;
            }
        }
        // Steht er im Weg, geht er zur Seite
        bool blocking = away < 1.9f && Dist(u, w) > .4f || away < 1.25f;
        if (blocking)
        {
            float side = Delta(Atan2(e.x - x, e.z - z) - dir) < 0 ? -1.5f : 1.5f;
            WalkFriend(
                index,
                e,
                e.x + Sin(dir + side) * 2,
                e.z + Cos(dir + side) * 2,
                4.2f,
                dt,
                true
            );
            return;
        }
        apeRunning = gap > (apeRunning ? 1.1f : cfg.apeGap);
        if (!apeRunning)
        {
            FaceFriend(e, x, z, dt);
            apeStuck = 0;
            if (e.voice <= 0 && away < 12)
            {
                JungleSound("gorillaHappy", .22f, e.x, e.y + 1, e.z);
                e.voice = Rand(9, 18);
            }
            return;
        }
        // Mit der Figur Schritt halten, beim Aufholen schneller
        float speed = Mathf.Clamp(gap * 1.5f, 1.6f, Max(cfg.apeRun, Dist(u, w) + 1.5f));
        float travel = WalkFriend(index, e, post.x, post.z, speed, dt, true);
        apeStuck = travel < speed * dt * .3f ? apeStuck + dt : Max(0, apeStuck - dt);
        if (
            apeHopPause <= 0
            && (apeStuck > .45f || Abs(post.y - e.y) > 2.4f && gap < 24)
            && HopTo(e, post, 3)
        )
            apeStuck = 0;
    }

    /// <summary>
    /// Platz neben der Figur: links hinter ihr, damit er die Sicht nicht verdeckt. Ist sie im Iglu, wartet er draußen.
    /// Steht sie auf einem Stamm oder Dach, wartet er unten.
    /// </summary>
    Vector3 ApePost()
    {
        float a = x - Sin(dir) * 1.1f - Cos(dir) * 2.5f,
            c = z - Cos(dir) * 1.1f + Sin(dir) * 2.5f;
        if (InIgloo(x, z, 1))
        {
            a = IglooX - 2.6f;
            c = IglooZ + 9;
        }
        if (Edge(a, c) > -4)
        {
            a = x;
            c = z;
        }
        return new Vector3(a, H(a, c), c);
    }

    /// <summary>Nächstes Tier, das die Figur angreift. Wer gerade ausholt, geht vor.</summary>
    Animal FindFoe()
    {
        Animal best = null;
        float nearest = 999;
        void Try(Animal e)
        {
            if (!AttacksPlayer(e))
                return;
            float distance = D(e.x, e.z) - (e.wind > 0 ? 5 : 0);
            if (distance >= nearest)
                return;
            nearest = distance;
            best = e;
        }
        foreach (Animal e in creatures)
            Try(e);
        if (diver >= 0)
            Try(birds[diver]);
        return best;
    }

    /// <summary>Halbmesser eines Gegners. Vögel stehen nicht in der Artentabelle.</summary>
    float FoeRadius(Animal foe) => foe.kind == KindBird ? .2f : SpeciesOf(foe).radius;

    /// <summary>Läuft oder springt zum Angreifer und schlägt mit beiden Fäusten zu.</summary>
    void Defend(int index, Animal e, float nightLevel, float dt)
    {
        Animal foe = apeFoe;
        float gap = foe == null ? 99 : Dist(foe.x - e.x, foe.z - e.z),
            height = foe == null ? 0 : foe.y - e.y,
            reach = ApeArm + (foe == null ? 0 : FoeRadius(foe));
        if (e.wind > 0)
        {
            e.wind -= dt;
            if (foe != null)
                FaceFriend(e, foe.x, foe.z, dt);
            if (e.wind > 0)
                return;
            e.wind = 0;
            e.recovery = .33f;
            JungleSound("apeStrike", 1, e.x, e.y + 1, e.z);
            if (foe != null && gap < reach + .8f && Abs(height) < 4)
                ApeHits(e, foe, nightLevel);
            return;
        }
        if (gap < reach && Abs(height) < 4)
        {
            FaceFriend(e, foe.x, foe.z, dt);
            if (e.timer > 0)
                return;
            e.wind = e.windSpan = .42f;
            e.timer = cfg.apeRest;
            SoundAt("gorillaAtk", .5f, e.x, e.y + 1, e.z);
            return;
        }
        if (gap > 6.5f && gap < 20 && apeHopPause <= 0 && LeapAt(e, foe))
            return;
        float travel = WalkFriend(index, e, foe.x, foe.z, cfg.apeRun, dt, true);
        apeStuck = travel < cfg.apeRun * dt * .3f ? apeStuck + dt : 0;
        if (apeStuck > .8f && !LeapAt(e, foe))
        {
            apeFoe = null;
            ArriveUnseen(e, 6, true);
            apeStuck = 0;
        }
    }

    /// <summary>
    /// Ein Hieb des Gorillas trifft. Er wirkt auf jedes Tier, auch auf solche, denen Schneebälle nichts ausmachen.
    /// </summary>
    void ApeHits(Animal ape, Animal foe, float nightLevel, float power = -1)
    {
        float middle = foe.y + (foe.kind == KindBird ? 0 : SpeciesOf(foe).centre);
        foe.health -= power < 0 ? ApeBlow(foe) : Min(power, ApeBlow(foe));
        foe.flash = .3f;
        foe.wind = 0;
        Burst(foe.x, middle, foe.z, "ember", 14, .13f);
        SoundAt("hit", .6f, foe.x, middle, foe.z);
        if (foe.health > 0)
        {
            if (foe.kind == KindYeti && !apeIce)
                YetiStrikesBack(ape, foe);
            return;
        }
        foe.health = 0;
        MaybeDropStar(foe, middle);
        if (foe.kind == KindBird)
        {
            foe.death = BirdFall;
            StartRespawn(foe);
            if (diver >= 0 && birds[diver] == foe)
                EndDive();
            return;
        }
        foe.death = 3.24f;
        StartRespawn(foe);
        foe.recovery = 0;
        foe.angry = false;
    }

    /// <summary>Weiter Sprung an einen freien Platz neben dem Ziel, auch auf eine Plattform.</summary>
    bool HopTo(Animal e, Vector3 goal, float beside)
    {
        apeHopPause = .6f;
        for (int i = 0; i < 12; i++)
        {
            float turn =
                    Atan2(e.x - goal.x, e.z - goal.z)
                    + (i % 2 == 0 ? 1 : -1) * .55f * ((i + 1) / 2),
                gap = i == 0 ? .1f : beside * (i < 7 ? 1 : .6f),
                a = goal.x + Sin(turn) * gap,
                c = goal.z + Cos(turn) * gap;
            if (!FreeSpot(e, a, c, true) || Dist(a - x, c - z) < 1.4f)
                continue;
            float length = Dist(a - e.x, c - e.z),
                rise = Max(0, H(a, c) - e.y);
            if (length > 34)
                return false;
            e.leapFrom = new Vector3(e.x, e.y, e.z);
            e.leapTo = new Vector3(a, H(a, c), c);
            // Mit den Sprungstiefeln geht es im selben Verhältnis höher hinaus wie beim Angriff
            e.leapHeight =
                (1.4f + length * .16f)
                    * (WearsBoots(e) ? ApeLeapHeight(e) / Max(1, cfg.apeLeapBare) : 1)
                + rise * .5f;
            e.leapSpan = Max(.45f, length / 15 + rise * .03f);
            e.leapTime = 0;
            e.leapFoe = null;
            e.dir = Atan2(a - e.x, c - e.z);
            apeHopPause = 1.6f;
            SoundAt("gorillaAtk", .3f, e.x, e.y + 1, e.z);
            return true;
        }
        return false;
    }

    /// <summary>Angriffssprung: Er landet dort, wo sein Ziel dann steht, siehe LandOnFoe.</summary>
    bool LeapAt(Animal e, Animal foe)
    {
        if (!HopTo(e, new Vector3(foe.x, H(foe.x, foe.z), foe.z), 1.8f))
            return false;
        e.leapFoe = foe;
        return true;
    }

    /// <summary>Im Flug bleibt er auf sein Ziel gerichtet, auch wenn es davonläuft.</summary>
    void SteerLeap(Animal e)
    {
        Animal foe = e.leapFoe;
        if (foe == null || foe.health <= 0)
            return;
        float a = foe.x - e.leapFrom.x,
            c = foe.z - e.leapFrom.z,
            far = Max(.1f, Dist(a, c)),
            gap = Min(far, FoeRadius(foe) + .9f);
        var goal = new Vector3(foe.x - a / far * gap, 0, foe.z - c / far * gap);
        if (!FreeSpot(e, goal.x, goal.z, true)) // dann bleibt es beim geplanten Platz, die Wucht reicht trotzdem hin
            return;
        goal.y = H(goal.x, goal.z);
        e.leapTo = goal;
        e.dir = Atan2(foe.x - e.x, foe.z - e.z);
    }

    /// <summary>Landung auf einem Tier: Das Ziel wird immer getroffen, die Stoßwelle verletzt alle Tiere ringsum.</summary>
    void LandOnFoe(Animal e, float nightLevel)
    {
        Animal foe = e.leapFoe;
        e.leapFoe = null;
        if (foe == null)
            return;
        JungleSound("apeStrike", 1, e.x, e.y + 1, e.z);
        SoundAt("fall", .6f, e.x, e.y + .3f, e.z);
        var ground = new Vector3(e.x, H(e.x, e.z) + .08f, e.z);
        DampingBlast(ground, 26, Max(1, cfg.apeSlamRadius * .5f));
        float away = D(e.x, e.z);
        if (away < 16)
            shake = Max(shake, .2f * (1 - away / 16));
        if (foe.health > 0)
            ApeHits(e, foe, nightLevel);
        foreach (Animal other in creatures)
            if (
                other != foe
                && other != e
                && other.health > 0
                && other.kind != KindFish
                && !Peaceful(other)
                && !NightHidden(other)
                && Dist(other.x - e.x, other.z - e.z) < cfg.apeSlamRadius + SpeciesOf(other).radius
                && Abs(other.y - e.y) < 4
            )
                ApeHits(e, other, nightLevel, cfg.apeSlamPower);
    }

    /// <summary>Flug und Landung, ohne Ziel auch ohne Stoßwelle.</summary>
    void TickApeHop(Animal e, float nightLevel, float dt)
    {
        e.leapTime += dt;
        SteerLeap(e);
        float t = Sat(e.leapTime / e.leapSpan);
        Vector3 at = Vector3.Lerp(e.leapFrom, e.leapTo, t);
        e.x = at.x;
        e.z = at.z;
        e.y = at.y + 4 * e.leapHeight * t * (1 - t);
        e.pace = 0;
        if (t < 1)
            return;
        e.leapSpan = 0;
        e.leapRest = .3f;
        e.y = Max(H(e.x, e.z), cfg.apeWade);
        SoundAt("thump", .7f, e.x, e.y, e.z);
        Burst(e.x, e.y + .1f, e.z, biome == BiomeSnow ? "flake" : "ember", 9, .08f);
        LandOnFoe(e, nightLevel);
    }

    /// <summary>Folgen ausgeschaltet: zurück zum Bananenbaum. Außer Sicht nimmt er die Abkürzung.</summary>
    void GoHome(int index, Animal e, float dt)
    {
        bool seen = D(e.x, e.z) < 60 && Ahead(e.x, e.z) > -1 && InView(e.x, e.z, 2);
        if (!seen && D(e.x, e.z) > 12 || D(e.x, e.z) > 60)
        {
            PutAnimal(e, e.ox, e.oz);
            return;
        }
        float before = apeStuck,
            travel = WalkFriend(index, e, e.ox, e.oz, cfg.apeRun * .7f, dt, true);
        apeStuck = travel < dt ? before + dt : 0;
        // An einer Schlucht oder einem Hindernis springt er weiter in Richtung Heimat
        if (apeStuck < .5f)
            return;
        float turn = Atan2(e.ox - e.x, e.oz - e.z);
        for (float far = 9; far <= 30; far += 7)
            if (HopTo(e, new Vector3(e.x + Sin(turn) * far, 0, e.z + Cos(turn) * far), 2.5f))
                break;
        apeStuck = 0;
    }
}

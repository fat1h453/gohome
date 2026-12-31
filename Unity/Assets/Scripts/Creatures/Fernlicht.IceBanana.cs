using UnityEngine;

// Eisbanane: Der besiegte Königstintenfisch übergibt sie (Fernlicht.BananaGift.cs), sie hängt danach unten am Rucksack.
// Kommt die Figur damit zum verbündeten Gorilla, nimmt er sie von selbst und isst sie. Ihm wachsen zwei Eisarme, er wird kräftiger und größer und
// kann erst damit den Jeti besiegen. Vorher verliert er gegen ihn, bohrt sich ein und taucht an seinem Bananenbaum auf.
// Regler: Debug-Seite Jungle.
public sealed partial class Fernlicht
{
    const float EatSeconds = 3.4f, // Banane nehmen und in drei Bissen essen
        EatFlight = .8f, // so lange fliegt sie vom Rucksack in seine Hand
        IceGrowSeconds = 1.8f;

    bool bananaOwned; // hängt am Rucksack
    bool bananaDropped; // liegt in der Welt oder wird gerade angeboten
    Vector3 bananaDrop;
    Vector3 bananaFrom;
    float bananaDropClock;
    bool apeIce; // der Gorilla hat die Eisarme
    float apeEating = -1; // Sekunden seit dem Griff nach der Banane, -1 = isst nicht
    float apeIceGrown; // Wachstum der Eisarme, 0 bis 1
    Vector3 bananaTaken; // Platz am Rucksack, als er sie nahm

    void ResetBanana()
    {
        bananaOwned = bananaDropped = apeIce = false;
        EndGift();
        apeEating = -1;
        apeIceGrown = 0;
    }

    /// <summary>Der besiegte Königstintenfisch bietet die Eisbanane an, solange sie noch gebraucht wird.</summary>
    void DropBanana(Animal squid)
    {
        if (bananaOwned || bananaDropped || apeIce || apeEating >= 0)
            return;
        bananaDropped = true;
        bananaFrom = new Vector3(squid.x, squid.y + 1.4f, squid.z);
        StartGift(squid);
        bananaDropClock = clock;
        Sound("reward", .45f);
        Burst(squid.x, squid.y + 1.4f, squid.z, "kitGlowFlake", 18, .08f);
        Remark("feedback.squid", 2.6f);
    }

    void TakeBanana()
    {
        StartStow("banana", GiftPlace());
        bananaOwned = true;
        bananaDropped = false;
        Sound("take", .7f);
        Sound("icecrack", .4f);
        Remark(ending == EndingFreed ? "feedback.banana" : "feedback.bananaEarly", 3.4f);
    }

    /// <summary>Übergabe, Essen und Wachsen. Läuft aus TickDrops.</summary>
    void TickBanana(float dt)
    {
        if (bananaDropped && bananaGiver == null && Touches(bananaDrop, bananaDropClock))
            TakeBanana();
        // Beim Kraftmoment schießen sie heraus, siehe Fernlicht.ApePower.cs
        apeIceGrown = Mathf.MoveTowards(
            apeIceGrown,
            apeIce ? 1 : 0,
            dt / (apeEating >= 0 ? .22f : IceGrowSeconds)
        );
        Animal ape = Ape();
        if (ape == null)
            return;
        if (apeEating < 0)
        {
            if (
                !bananaOwned
                || Stowing("banana")
                || ending != EndingFreed
                || ape.health <= 0
                || ape.leapSpan > 0
                || ape.wind > 0
                || ape.mood.sleep > .1f
                || Flinging
                || D(ape.x, ape.z) > cfg.apeEatNear
                || Abs(ape.y - y) > 2.5f
            )
                return;
            bananaTaken = StowPoint("banana");
            bananaOwned = false;
            apeEating = 0;
            JungleSound("gorillaHappy", .8f, ape.x, ape.y + 1.2f, ape.z);
            return;
        }
        float before = apeEating;
        apeEating += dt;
        ape.dir += Delta(Atan2(x - ape.x, z - ape.z) - ape.dir) * Sat(dt * 5);
        ape.pace = Lerp(ape.pace, 0, dt * 8);
        Vector3 mouth = ApeMouth(ape);
        if (before < EatFlight + .3f && apeEating >= EatFlight + .3f)
            SoundAt("iceMunch", .9f, mouth.x, mouth.y, mouth.z);
        for (int bite = 0; bite < 3; bite++)
        {
            float at = EatFlight + .3f + .36f * bite;
            if (before < at && apeEating >= at)
                Burst(mouth.x, mouth.y, mouth.z, "kitGlowFlake", 7, .05f);
        }
        TickApePower(ape, before);
    }

    static Vector3 ApeMouth(Animal ape) =>
        new Vector3(
            ape.x + Mathf.Sin(ape.dir) * .95f,
            ape.y + 1.75f,
            ape.z + Mathf.Cos(ape.dir) * .95f
        );

    /// <summary>Größe des Gorillas. Mit den Eisarmen wächst er mit.</summary>
    float apeActSize = 1; // Größe des gerade gezeichneten Gorillas der Reise
    float ApeSize => apeActSize * Lerp(1, cfg.apeIceSize, Curve(apeIceGrown));

    /// <summary>Schaden je Hieb. Gegen den Jeti richtet er ohne die Eisarme nichts aus.</summary>
    float ApeBlow(Animal foe) =>
        foe.kind == KindYeti && !apeIce ? 0 : cfg.apePower * (apeIce ? cfg.apeIcePower : 1);

    /// <summary>
    /// Der Gorilla hat dem Jeti ohne Eisarme eine verpasst: Der lacht nur und schlägt zurück. Nach einigen Hieben ist der
    /// Gorilla besiegt.
    /// </summary>
    void YetiStrikesBack(Animal ape, Animal yeti)
    {
        LaughAtSnowball(yeti);
        ape.health -= ape.life / Max(1, Mathf.RoundToInt(cfg.yetiBeatsApe));
        ape.flash = .3f;
        SoundAt("sawHands", .6f, ape.x, ape.y + 1.2f, ape.z);
        Burst(ape.x, ape.y + 1.3f, ape.z, "flake", 14, .11f);
        if (ape.health > .01f)
            return;
        ape.health = 0;
        ape.looted = true; // Beute verliert er nur im Kampf gegen die Figur
        ape.death = 3.24f;
        ape.wind = ape.recovery = 0;
        StartRespawn(ape);
        apeFollows = false; // danach wartet er wieder am Bananenbaum
        ResetCompanion();
        JungleSound("gorillaPlea", .9f, ape.x, ape.y + 1, ape.z);
        Remark("feedback.apeBeaten", 4);
    }

    /// <summary>Banane am unteren Ende des Rucksacks, am Boden oder auf dem Weg zum Gorilla.</summary>
    void DrawBananaInWorld()
    {
        if (bananaDropped && bananaGiver != null)
            DrawGift();
        else if (bananaDropped)
        {
            Vector3 at = Hover(
                Falling(bananaFrom, bananaDrop, bananaDropClock),
                bananaDropClock,
                out float turn,
                out float sway,
                out float settled
            );
            Put(
                "iceBanana",
                at.x,
                at.y + .5f,
                at.z,
                turn,
                .35f + sway,
                sway,
                1.25f,
                1.25f,
                1.25f,
                false
            );
            LootGlow(bananaDrop, at + Vector3.up * .2f, "kitGlowFlake");
        }
        Animal ape = apeEating >= 0 ? Ape() : null;
        if (ape != null)
            DrawIceBurst(ape);
        if (ape == null || apeEating > EatFlight + 1.1f)
            return;
        float t = Curve(Sat(apeEating / EatFlight)),
            left = 1 - .3f * Sat(Whole((apeEating - EatFlight - .3f) / .36f) + 1);
        Vector3 goal = ApeMouth(ape) + Vector3.up * .25f,
            fly = Vector3.Lerp(bananaTaken, goal, t) + Vector3.up * (.9f * Sin(t * 3.1415927f));
        float size = apeEating < EatFlight + .3f ? 1 : left;
        Put(
            "iceBanana",
            fly.x,
            fly.y,
            fly.z,
            ape.dir + (1 - t) * 6,
            -.5f * t,
            0,
            size,
            size,
            size,
            false
        );
    }

    /// <summary>Teil von DrawCarried: Die Banane baumelt unten am Rucksack.</summary>
    void DrawBananaOnPack(float swing)
    {
        if (!bananaOwned || Stowing("banana"))
            return;
        Vector3 at = BananaPlace;
        Put(
            "iceBanana",
            at.x,
            at.y,
            at.z,
            .5f,
            .1f + .12f * swing,
            .07f * swing,
            .82f,
            .82f,
            .82f,
            true
        );
    }

    /// <summary>Die beiden zusätzlichen Arme aus Eis sitzen unter den Schultern und schlagen versetzt mit zu.</summary>
    void DrawIceArms(Pose p, Matrix4x4 trunk, float raise, float rear, ApePower power)
    {
        float grown = Curve(apeIceGrown);
        if (grown < .02f)
            return;
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 shoulder = trunk.MultiplyPoint3x4(new Vector3(.62f * s, .08f, .02f)),
                rest = trunk.MultiplyPoint3x4(
                    new Vector3(
                        (1.12f + .04f * Sin(p.time * 1.7f + s)) * s,
                        .3f + .06f * Sin(p.time * 1.7f + s) + .05f * Sin(p.step + s) * p.pace,
                        .72f
                    )
                ),
                high = trunk.MultiplyPoint3x4(new Vector3(1.2f * s, 1.05f, .5f));
            Vector3 hand = Vector3.Lerp(rest, high, Max(raise, rear * .7f));
            hand = Vector3.Lerp(hand, new Vector3(.62f * s, .5f, 1.35f), p.strike);
            hand = Vector3.Lerp(
                hand,
                trunk.MultiplyPoint3x4(new Vector3(.7f * s, -.75f, .1f)),
                p.fallen
            );
            if (power.on)
            {
                // Muskelpose: Die Eisarme spannen sich vor dem Bauch, die Fäuste gegeneinander
                Vector3 flex = trunk.MultiplyPoint3x4(
                    new Vector3((.3f + .015f * Sin(clock * 31)) * s, -.02f, 1.02f)
                );
                hand = Vector3.Lerp(hand, flex, power.flex);
                // Beim Hervorschießen schnellen sie weit zur Seite und federn zurück
                hand = Vector3.Lerp(
                    hand,
                    trunk.MultiplyPoint3x4(new Vector3(1.95f * s, .55f, .3f)),
                    power.burst
                );
            }
            // Beim Wachsen schieben sie sich aus dem Körper
            hand = Vector3.Lerp(shoulder + (hand - shoulder) * .15f, hand, grown);
            Matrix4x4 before = parent;
            Reach(
                "iceArm",
                "iceWrist",
                shoulder,
                hand,
                .656f,
                .8f,
                trunk.MultiplyVector(new Vector3(1.3f * s, -.9f, -.1f)),
                Vector3.zero,
                s,
                false
            );
            parent = before;
        }
    }
}

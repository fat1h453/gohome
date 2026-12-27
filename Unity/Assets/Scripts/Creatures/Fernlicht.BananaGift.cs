using UnityEngine;

// Übergabe der Eisbanane: Der besiegte Königstintenfisch flieht nicht. Er geht wie ein besiegter Ritter auf die Knie, legt
// sein Zepter ab und streckt der Figur die Banane mit zwei Armen entgegen. Kommt sie näher, hat sie die Banane, danach
// bohrt er sich ein. Erst ab dann läuft seine Zeit bis zur Wiederkehr.
// Solange er kniet, gilt bananaDropped, und bananaDrop ist der Boden unter seinen Händen. Eine Banane ohne bananaGiver
// liegt wie andere Beute auf dem Boden, das gibt es noch in alten Spielständen und über das Debug-Menü.
// Regler: Debug-Seite Animals, King squid.
public sealed partial class Fernlicht
{
    const float KneelReady = .85f; // ab hier hält er die Banane hin
    static readonly Vector3 GiftHands = new Vector3(0, .98f, 1.12f); // Platz der Banane vor dem knienden Tier

    Animal bananaGiver; // kniet gerade mit der Eisbanane oder steht nach der Übergabe noch kurz da
    float giveClock; // Sekunden seit dem Niederknien
    float giveLeaving; // Sekunden seit der Übergabe
    Vector3 giftAt; // die Banane in seinen Händen, aus dem letzten Bild
    bool giftShown; // giftAt stammt aus diesem Bild
    MaterialPropertyBlock giftBlock; // die Banane leuchtet auch nachts

    /// <summary>Wie weit das Tier kniet: 0 = steht, 1 = kniet ganz. Nach der Übergabe richtet es sich wieder auf.</summary>
    float KneelOf(Animal e) =>
        e != bananaGiver
            ? 0
            : Curve(Sat(giveClock / Max(.05f, cfg.squidKneelTime)))
                * (1 - Curve(Sat((giveLeaving / Max(.05f, cfg.squidLeaveTime) - .4f) / .55f)));

    /// <summary>Wie weit es die Arme mit der Banane ausstreckt. Nach der Übergabe sinken sie.</summary>
    float OfferOf(Animal e) =>
        e != bananaGiver
            ? 0
            : Curve(Sat((giveClock / Max(.05f, cfg.squidKneelTime) - .45f) / .55f))
                * (1 - Curve(Sat(giveLeaving * 2.2f)));

    void StartGift(Animal squid)
    {
        bananaGiver = squid;
        giveClock = giveLeaving = 0;
        squid.death = BurrowSeconds; // hält den Ablauf der Niederlage vor der Flucht an
        squid.night.shown = 1;
        if (squid.respawn < 0)
            StartRespawn(squid); // sonst gilt er am Tag als nicht vorhanden
        squid.angry = false;
        squid.y = H(squid.x, squid.z);
        PlaceGift();
    }

    void EndGift() => bananaGiver = null;

    /// <summary>Nach dem Laden kniet das Tier wieder, wo es beim Speichern war.</summary>
    void RestoreGift(bool kneeling)
    {
        EndGift();
        if (!kneeling || !bananaDropped)
            return;
        foreach (Animal e in creatures)
        {
            if (e.kind != KindSquid || e.health > 0)
                continue;
            StartGift(e);
            giveClock = 99;
            return;
        }
    }

    /// <summary>Boden unter den ausgestreckten Armen.</summary>
    void PlaceGift()
    {
        Animal e = bananaGiver;
        float a = e.x + Sin(e.dir) * GiftHands.z,
            c = e.z + Cos(e.dir) * GiftHands.z;
        bananaDrop = new Vector3(a, Max(e.y, H(a, c)), c);
    }

    /// <summary>
    /// Ein Schritt des knienden Tiers. Liefert false, sobald es sich eingraben soll: Dann gilt wieder der gewöhnliche
    /// Ablauf der Niederlage, ohne die Flucht davor.
    /// </summary>
    bool TickGift(Animal e, float dt)
    {
        if (e != bananaGiver)
            return false;
        NightState n = e.night;
        n.hop = n.hop > .02f && n.hop < 1 ? n.hop + 1.6f * dt : 0; // ein begonnener Sprung endet noch
        n.hopSize = Lerp(n.hopSize, 0, dt * 3);
        e.pace = Lerp(e.pace, 0, dt * 8);
        e.slope = Lerp(e.slope, 0, dt * 6);
        e.flash = Max(0, e.flash - dt);
        giveClock += dt;
        if (bananaDropped)
        {
            TurnTo(e, Atan2(x - e.x, z - e.z), 2.6f, dt);
            PlaceGift();
            if (
                state == StatePlaying
                && giveClock > cfg.squidKneelTime * KneelReady
                && D(e.x, e.z) < cfg.bananaReach
                && Abs(y - e.y) < 3
            )
                TakeBanana();
            return true;
        }
        giveLeaving += dt;
        if (giveLeaving < cfg.squidLeaveTime)
            return true;
        EndGift();
        e.death = BurrowSeconds - FleeSeconds;
        StartRespawn(e);
        return false;
    }

    /// <summary>Hier beginnt der Flug zum Rucksack: aus seinen Händen oder vom Boden.</summary>
    Vector3 GiftPlace()
    {
        if (bananaGiver == null)
            return bananaDrop + Vector3.up * cfg.lootHeight;
        Animal e = bananaGiver;
        return new Vector3(e.x, e.y, e.z)
            + Quaternion.Euler(0, e.dir * Mathf.Rad2Deg, 0) * (GiftHands * SquidSize);
    }

    /// <summary>
    /// Die beiden Arme, die sonst Zepter und Boden halten, strecken die Banane vor. ground ist der Bezugspunkt am
    /// Boden, right und left sind die Stellen, an denen die Arme sonst enden.
    /// </summary>
    void DrawGiftArms(Animal e, Matrix4x4 ground, float bell, Vector3 right, Vector3 left)
    {
        float offer = OfferOf(e);
        parent = ground;
        for (int side = -1; side <= 1; side += 2)
        {
            var shoulder = new Vector3(.33f * side, bell + .32f, .16f);
            Vector3 rest = side > 0 ? right : left,
                hand = GiftHands + new Vector3(.2f * side, -.07f + .02f * Sin(clock * 2.1f), -.05f),
                tip = Vector3.Lerp(rest, hand, offer),
                elbow =
                    Vector3.Lerp(shoulder, tip, .5f)
                    + new Vector3(.24f * side, -.2f, .05f) * Lerp(1, .8f, offer);
            TentaclePart("squidArm", shoulder, elbow, .42f);
            TentaclePart("squidTip", elbow, tip, .4f);
        }
        if (!bananaDropped)
            return;
        giftAt = ground.MultiplyPoint3x4(
            Vector3.Lerp(new Vector3(0, bell + .3f, .5f), GiftHands, offer)
                + Vector3.up * (.02f * Sin(clock * 2.1f))
        );
        giftShown = true;
    }

    /// <summary>Die Banane auf seinen Händen. Sie leuchtet wie andere Beute.</summary>
    void DrawGift()
    {
        if (!giftShown)
            return;
        giftShown = false;
        Animal e = bananaGiver;
        float size = 1.25f * Curve(Sat(OfferOf(e) * 2.5f));
        if (size <= .01f)
            return;
        // Liegt quer auf beiden Händen, um ihre eigene Mitte gedreht
        if (meshes.TryGetValue("iceBanana", out Mesh mesh))
        {
            giftBlock ??= new MaterialPropertyBlock();
            giftBlock.SetFloat("_Fill", Lerp(.35f, .12f, daylight));
            forcedGlow = giftBlock;
            parent =
                Matrix4x4.TRS(giftAt, Rotation(e.dir, 0, 1.45f), Vector3.one * size)
                * Matrix4x4.Translate(-mesh.bounds.center);
            Put("iceBanana", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            forcedGlow = null;
        }
        LootGlow(bananaDrop, giftAt, "kitGlowFlake");
    }
}

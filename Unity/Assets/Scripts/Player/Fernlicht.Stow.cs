using System.Collections.Generic;
using UnityEngine;

// Aufheben ohne Taste: Wer einen fallengelassenen Gegenstand berührt, hat ihn. Er fliegt dann sichtbar an seinen Platz am
// Rückengerät, erst dort hängt er wie gewohnt. Regler: Debug-Seite Gear.
//
// Ein neuer Gegenstand braucht eine Zeile in StowPlace, eine in DrawStow und den Aufruf StartStow beim Aufheben. Wer ihn am
// Körper zeichnet, fragt vorher Stowing ab.
public sealed partial class Fernlicht
{
    class StowFlight
    {
        public string item;
        public Vector3 from;
        public float time;
    }

    readonly List<StowFlight> stowFlights = new List<StowFlight>();

    /// <summary>Der Gegenstand ist noch unterwegs zum Rückengerät.</summary>
    bool Stowing(string item)
    {
        foreach (StowFlight flight in stowFlights)
            if (flight.item == item)
                return true;
        return false;
    }

    void StartStow(string item, Vector3 from)
    {
        stowFlights.RemoveAll(flight => flight.item == item);
        if (cfg.stowTime > .02f)
            stowFlights.Add(new StowFlight { item = item, from = from });
    }

    /// <summary>Berührt die Figur einen Gegenstand, der nicht mehr fällt?</summary>
    bool Touches(Vector3 at, float droppedAt) =>
        state == StatePlaying
        && clock - droppedAt > DropSeconds
        && (WithinPickup(at) || MagnetCollects(Hover(at, droppedAt, out _, out _, out _)));

    bool WithinPickup(Vector3 at) =>
        D(at.x, at.z) < cfg.pickupReach && y < at.y + 2.2f && y > at.y - 2;

    /// <summary>Hebt berührte Beute auf und bewegt alles, was gerade zum Rückengerät fliegt.</summary>
    void TickStow(float dt)
    {
        TickFusion(dt);
        if (ropeDropped && Touches(ropeDrop, ropeDropClock))
            TakeRope();
        if (bootsDropped && Touches(bootsDrop, bootsDropClock))
            TakeBoots();
        if (stingDropped && (stinger || HasGrapple)) // kam auf anderem Weg dazu, etwa im Debug-Menü
            stingDropped = false;
        if (stingDropped && Touches(stingDrop, stingDropClock + StingLies))
            TakeSting();
        for (int i = stowFlights.Count - 1; i >= 0; i--)
        {
            StowFlight flight = stowFlights[i];
            flight.time += dt / Max(.02f, cfg.stowTime);
            if (flight.time < 1)
                continue;
            stowFlights.RemoveAt(i);
            Sound("take", .35f * cfg.pickupVolume);
            Vector3 at = StowPoint(flight.item);
            PickupBurst(at, "light", 7, .045f);
        }
    }

    void TakeRope()
    {
        StartStow("rope", ropeDrop + Vector3.up * cfg.lootHeight);
        ropes = 1;
        ropeDropped = false;
        Sound("take", .71f * cfg.pickupVolume);
        Feedback(Txt("feedback.rope"), 2.1f, true);
        PickupBurst(ropeDrop + Vector3.up * .4f, "ember", 12, .096f);
        if (stinger)
            Assemble();
        else
            Advance(Mathf.Max(stage, StageRopes));
    }

    void TakeSting()
    {
        StartStow("sting", stingDrop + Vector3.up * (cfg.lootHeight + .15f));
        stinger = true;
        stingDropped = false;
        Sound("take", .71f * cfg.pickupVolume);
        Feedback(Txt("feedback.sting"), 2.1f, true);
        PickupBurst(stingDrop + Vector3.up * .4f, "ember", 12, .096f);
        if (ropes > 0)
            Assemble();
        else
            Advance(stage);
    }

    /// <summary>Funken beim Aufheben und beim Ankommen am Rückengerät.</summary>
    void PickupBurst(Vector3 at, string id, int count, float size) =>
        Burst(at.x, at.y, at.z, id, Mathf.RoundToInt(count * cfg.pickupPower), size * Lerp(.6f, 1, Sat(cfg.pickupPower)));

    void TakeBoots()
    {
        StartStow("boots", bootsDrop + Vector3.up * cfg.lootHeight);
        boots = true;
        bootsDropped = false;
        Sound("take", .7f * cfg.pickupVolume);
        Sound("bootSpring", .5f * cfg.pickupVolume);
        Feedback(Txt("feedback.boots"), 3, true);
        Advance(stage);
    }

    /// <summary>Platz am Körper, relativ zum Oberkörper. Er passt zu DrawCarried.</summary>
    Vector3 StowPlace(string item) =>
        item switch
        {
            "rope" or "grapple" => new Vector3(0, -.03f, -.365f), // unter dem Rückengerät, siehe Fernlicht.PackRope.cs
            "sting" => new Vector3(.246f, .027f, -.161f),
            "rod" => new Vector3(.25f, .42f, -.33f),
            "boots" => new Vector3(0, -.72f, 0),
            "banana" => BananaPlace,
            "antenna" => new Vector3(.09f, .75f, -.36f),
            "shield" => new Vector3(-.42f, .1f, .1f),
            "diamond" => new Vector3(0, .84f, -.44f), // schwebt über dem Rückengerät
            _ => new Vector3(0, .3f, -.4f),
        };

    Vector3 StowPoint(string item) => torsoMatrix.MultiplyPoint3x4(StowPlace(item));

    /// <summary>Zeichnet die fliegenden Gegenstände auf einem Bogen, der sich um die Figur legt.</summary>
    bool PackShowsGem =>
        craft == CraftDone && craftAct == ActNone && !Stowing("diamond") && returnStage < GemGiven && courtScene == 0;

    /// <summary>Der Diamant im Inventar schwebt sichtbar über dem Rucksack, dreht sich, glänzt und blitzt.</summary>
    void DrawPackJewel()
    {
        if (!PackShowsGem || cfg.gemSize <= 0)
            return;
        Vector3 at = StowPoint("diamond")
            + Vector3.up * (cfg.gemHigh + cfg.gemBob * Sin(clock * 2.2f));
        BeginBright();
        parent = Matrix4x4.TRS(
            at,
            Quaternion.Euler(0, clock * cfg.gemTurn, 0) * Quaternion.Euler(9, 0, 0),
            Vector3.one * cfg.gemSize
        );
        Put("taleDiamond", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        EndBright();
        DrawGlow(at, 2.6f * cfg.gemSize, .5f * cfg.gemShine, new Color(.45f, .85f, 1));
        // Kurze Blitze an wechselnden Kanten, ohne Blitzlicht nur ein ruhiges Funkeln
        for (int i = 0; i < 3; i++)
        {
            float beat = clock * cfg.gemSparkle + i * .37f,
                q = beat - Mathf.Floor(beat),
                flash = flashes ? Mathf.Pow(Sat(1 - q * 3.2f), 2) : .22f;
            float a = 6.283f * Scatter(Whole(beat) % 97 + 13 * i);
            Vector3 edge = at + new Vector3(Cos(a), .25f * Sin(a * 3), Sin(a)) * (.42f * cfg.gemSize);
            DrawGlow(edge, (.5f + 1.1f * flash) * cfg.gemSize, 1.5f * flash * cfg.gemShine, Color.white);
        }
    }

    void DrawStow()
    {
        DrawPackJewel();
        foreach (StowFlight flight in stowFlights)
        {
            float t = Curve(Sat(flight.time));
            Vector3 goal = StowPoint(flight.item),
                middle =
                    (flight.from + goal) * .5f
                    + Vector3.up * (1.1f + .25f * (goal - flight.from).magnitude),
                at = Vector3.Lerp(
                    Vector3.Lerp(flight.from, middle, t),
                    Vector3.Lerp(middle, goal, t),
                    t
                );
            float turn = dir + (1 - t) * 9;
            switch (flight.item)
            {
                case "rope":
                    Put("rope", at.x, at.y, at.z, turn, 1.2f * t, .2f, .45f, .45f, .45f, false);
                    break;
                case "grapple":
                    DrawGrappleDone(Matrix4x4.TRS(at, Rotation(turn, 0, -.37f * t), Vector3.one * Lerp(.9f, .45f, t)));
                    break;
                case "sting":
                    Put("sting", at.x, at.y, at.z, turn, .27f * t, .119f * t, 1, 1, 1, false);
                    break;
                case "rod":
                    Put("fishingRod", at.x, at.y, at.z, turn, 1 - t, 0, 1, 1, 1, false);
                    break;
                case "banana":
                    Put("iceBanana", at.x, at.y + .2f, at.z, turn, .5f, 0, .9f, .9f, .9f, false);
                    break;
                case "antenna":
                    Put(
                        "kitMastNew",
                        at.x,
                        at.y,
                        at.z,
                        turn,
                        1.4f * (1 - t),
                        0,
                        2 - t,
                        2 - t,
                        2 - t,
                        false
                    );
                    break;
                case "shield":
                    DrawTurtle(
                        Matrix4x4.TRS(at, Rotation(turn, 0, 0), Vector3.one * cfg.shieldSize),
                        2
                    );
                    break;
                case "diamond":
                    Put("taleDiamond", at.x, at.y, at.z, turn, 0, 0, .3f, .3f, .3f, false);
                    break;
                case "ufoKey":
                    ShowUfoKey(at, cfg.keySize * (1 - .55f * t));
                    break;
                case "boots":
                    for (int side = -1; side <= 1; side += 2)
                        DrawLooseBoot(
                            at
                                + new Vector3(
                                    .13f * side * Cos(turn),
                                    -.1f,
                                    -.13f * side * Sin(turn)
                                ),
                            turn
                        );
                    break;
            }
            for (int i = 1; i < 5; i++)
            {
                // Lichtspur hinter dem Gegenstand
                float p = Sat(t - .05f * i);
                Vector3 trail = Vector3.Lerp(
                    Vector3.Lerp(flight.from, middle, p),
                    Vector3.Lerp(middle, goal, p),
                    p
                );
                Obj("light", trail.x, trail.y, trail.z, turn + i, (.05f - .008f * i) * cfg.pickupPower);
            }
        }
    }
}

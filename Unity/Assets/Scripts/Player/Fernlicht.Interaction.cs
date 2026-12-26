using UnityEngine;

// Interaktionen mit Umgebung, Quest und Gegenständen.
public sealed partial class Fernlicht
{
    float promptX = 0; // Ort des Tastenhinweises
    float promptY = 0;
    float promptZ = 0;
    float ex = 0; // Bildschirmposition des Tastenhinweises
    float ey = 0;
    bool showKey = false; // Tastenhinweis ist sichtbar

    /// <summary>Prüft, ob die Biene gefangen werden kann: geduckt, von hinten und nah genug.</summary>
    bool CanCatch()
    {
        return BeeOut
            && !stinger
            && flee <= 0
            && sneak
            && grounded
            && D(beeX, beeZ) < 2.57f
            && BeeView() < -.41f
            && Exposed();
    }

    /// <summary>Schlägt eine Aktion vor, wenn sie erreichbar und näher als die bisherige ist.</summary>
    void Offer(int choice, float a, float b, float c)
    {
        if (D(a, c) > 2.24f || Abs(b - y) > 3.4f)
            return;
        if (action != ActionNone && D(promptX, promptZ) < D(a, c))
            return;
        if (
            choice != ActionGrapple
            && choice != ActionChest
            && choice != ActionFish
            && choice != ActionTakeRod
            && choice != ActionTakeBoots
            && choice != ActionRopeA
            && choice != ActionTalk
            && choice != ActionDeliverFish
            && choice != ActionSit
            && Segment(x, y + 1.33f, z, a - x, b - y - 1.33f, c - z, .013f, false) < .874f
        )
            return;
        action = choice;
        promptX = a;
        promptY = b;
        promptZ = c;
    }

    /// <summary>Ermittelt Heilstation und mögliche Aktion in der Nähe.</summary>
    void Nearby()
    {
        action = ActionNone;
        nearestFire = -1;
        for (int i = 0; i < fires.Count; i++)
            if (D(fires[i].x, fires[i].z) < cfg.healArea)
                nearestFire = i;
        if (grapple > 0 || state != StatePlaying || Flinging)
            return;
        if (Visiting)
        {
            if (visitStep == VisitTalk)
            {
                action = ActionNextLine;
                promptX = IglooX;
                promptY = iglooFloor + .5f;
                promptZ = IglooZ + .55f;
            }
            return;
        }
        OfferFling();
        if (action == ActionFling)
            return;
        if (CanCatch() && D(beeX, beeZ) < 2.24f)
        {
            action = ActionCatchBee;
            promptX = beeX;
            promptY = beeY + .82f;
            promptZ = beeZ;
            return;
        }
        float chestFloor = H(boxX, boxZ);
        if (
            !coat // allein der Anzug zählt: Der Questschritt kann hinter dem Greifhaken zurückliegen
            && D(boxX, boxZ) < 3.25f
            && Abs(y - chestFloor) < 3.2f
        )
        {
            action = ActionChest;
            promptX = boxX;
            promptY = chestFloor + 1.18f;
            promptZ = boxZ;
            return;
        }
        // Nur wer oben auf der Felsnadel steht, erreicht die Angel
        if (!rod && y > dropY - 1 && D(dropX, dropZ) < 3.2f)
        {
            Offer(ActionTakeRod, dropX, dropY + .8f, dropZ);
            if (action == ActionTakeRod)
                return;
        }
        if (rod)
        {
            int fish = NearestFish();
            if (fish >= 0 && D(creatures[fish].x, creatures[fish].z) < cfg.fishing)
            {
                Animal target = creatures[fish];
                Offer(ActionFish, target.x, target.y + .72f, target.z);
                if (action == ActionFish)
                    return;
            }
        }
        if (ropeDropped)
            Offer(ActionRopeA, ropeDrop.x, ropeDrop.y + 1, ropeDrop.z);
        if (bootsDropped)
            Offer(ActionTakeBoots, bootsDrop.x, bootsDrop.y + .9f, bootsDrop.z);
        OfferChair();
        if (dialog == 0 && action != ActionSit && !inuitBedtime) // nachts schläft er im Iglu
        {
            Vector3 host = HostAt();
            Offer(
                stage >= StageFish && ending == EndingNone && laser ? ActionDeliverFish : ActionTalk,
                host.x,
                host.y + HostHead + .72f,
                host.z
            );
        }
        if (action == ActionNone && nearestFire >= 0 && speechTimer <= 0)
        {
            Thing p = fires[nearestFire];
            Offer(ActionStation, p.x, p.y + 1.48f, p.z);
        }
        if (action == ActionNone)
            OfferGrapple();
        OfferFollow();
        OfferTerminal();
        OfferStar();
    }

    /// <summary>Baut den Greifhaken aus Seil und Stachel zusammen.</summary>
    void Assemble()
    {
        ropes = 3;
        ropeDropped = false;
        Advance(Mathf.Max(stage, StageGrapple));
        Sound("rope", .65f);
        Speak(2);
    }

    /// <summary>Führt die angebotene Aktion aus.</summary>
    void Interact()
    {
        switch (action)
        {
            case ActionSit:
                StartVisit();
                return;
            case ActionNextLine:
                NextVisitLine();
                return;
            case ActionFling:
                StartFling();
                return;
            case ActionFollow:
                ToggleFollow();
                return;
        }
        Vector3 host = HostAt();
        if (action > 0 && action != ActionTalk && action != ActionDeliverFish)
            hand = .54f;
        if (action == ActionTalk || action == ActionDeliverFish)
            dir = Atan2(host.x - x, host.z - z);
        if (action == ActionNone && D(host.x, host.z) < 3.6f && dialog != 0)
            return;
        if (action == ActionGrapple || action == ActionGrappleReturn)
        {
            Tether();
            return;
        }
        if (action == ActionSave)
        {
            UseTerminal();
            return;
        }
        if (action == ActionTakeStar)
        {
            LiftStar();
            return;
        }
        if (action == ActionStation)
        {
            if (Feedback(Txt("feedback.air"), 2.2f, true, true))
                speaker = 0;
        }
        if (action == ActionRopeA)
        {
            ropes = 1;
            ropeDropped = false;
            Sound("take", .71f);
            Feedback(Txt("feedback.rope"), 2.1f, true);
            Burst(x, y + .4f, z, "ember", 12, .096f);
            if (stinger)
                Assemble();
            else
                Advance(Mathf.Max(stage, StageRopes));
        }
        else if (action == ActionCatchBee && CanCatch())
        {
            Burst(beeX, beeY, beeZ, "light", 19, .11f);
            Sound("hit", .65f);
            DropBee();
            beePresent = false;
            beeRespawn = cfg.respawnTime;
            stinger = true;
            if (ropes > 0)
                Assemble();
        }
        else if (action == ActionChest)
        {
            coat = true;
            Feedback(Txt("feedback.suit"), 2.1f, true);
            Sound("take", .72f);
            Advance(Mathf.Max(stage, StageSuit));
        }
        else if (action == ActionFish)
        {
            FishWithRod();
        }
        else if (action == ActionTakeRod)
        {
            rod = true;
            Sound("take", .7f);
            Feedback(Txt("feedback.rod"), 2, true);
            // Ohne Handschuh bleibt der Questschritt stehen, sonst gälte er nach dem Laden als gefunden
            Advance(laser ? Mathf.Max(stage, StageRod) : stage);
        }
        else if (action == ActionTakeBoots)
        {
            boots = true;
            bootsDropped = false;
            Sound("take", .7f);
            Sound("bootSpring", .5f);
            Feedback(Txt("feedback.boots"), 3, true);
            Advance(stage);
        }
        else if (action == ActionTalk)
        {
            dialog = 1;
            // Der Handschuh setzt den Anzug voraus, sonst überspringt man Herbst und Wüste
            if (ending != EndingNone)
                Feedback(HostReminder(), 3.4f, true, true);
            else if (!coat)
                Feedback(Txt("inuit.noSuit"), 3.2f, true, true);
            else if (!laser)
            {
                laser = true;
                Advance(Mathf.Max(stage, StageGlove));
                Feedback(Txt("inuit.glove"), 3.5f, true, true);
            }
            else
                Feedback(Txt("inuit.waiting"), 2.4f, true, true);
        }
        else if (action == ActionDeliverFish)
        {
            DeliverFish();
        }
        if (dialog != 0)
            ceremony = 0;
    }

    /// <summary>Nächster lebender Fisch oder -1.</summary>
    int NearestFish()
    {
        int best = -1;
        float distance = 999;
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal fish = creatures[i];
            if (fish.kind != KindFish || fish.health <= 0)
                continue;
            float d = D(fish.x, fish.z);
            if (d < distance)
            {
                distance = d;
                best = i;
            }
        }
        return best;
    }

    /// <summary>Fängt den nächsten Fisch mit der Angel.</summary>
    void FishWithRod()
    {
        int index = NearestFish();
        if (index < 0)
            return;
        Animal fish = creatures[index];
        if (D(fish.x, fish.z) > cfg.fishing)
            return;
        fish.health = 0;
        fish.death = 0;
        fish.respawn = cfg.respawnTime;
        catchTime = .82f;
        fishIndex = index;
        fx = fish.x;
        fy = -.89f;
        fz = fish.z;
        Sound("splash", .78f);
        Feedback(Txt("feedback.fish"), 1.8f, true);
        Advance(Mathf.Max(stage, StageFish));
    }
}

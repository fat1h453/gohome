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
        return stage <= StageRopes
            && beePresent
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
            && choice != ActionTalk
            && choice != ActionDeliverFish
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
        if (grapple > 0 || state >= StateEnding)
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
            stage >= StageGrapple
            && stage < StageSuit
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
        if (rodDropped && !rod && D(dropX, dropZ) < 3.2f)
        {
            Offer(ActionTakeRod, dropX, H(dropX, dropZ) + .8f, dropZ);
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
        if (Exists("spoolA"))
            Offer(ActionRopeA, ropeAX, H(ropeAX, ropeAZ) + 1.4f, ropeAZ);
        if (Exists("spoolB"))
            Offer(ActionRopeB, ropeBX, H(ropeBX, ropeBZ) + 1.4f, ropeBZ);
        if (dialog == 0)
            Offer(
                stage >= StageFish && laser ? ActionDeliverFish : ActionTalk,
                nx,
                H(nx, nz) + 2.32f,
                nz
            );
        if (action == ActionNone && nearestFire >= 0 && speechTimer <= 0)
        {
            Thing p = fires[nearestFire];
            Offer(ActionStation, p.x, p.y + 1.48f, p.z);
        }
        if (action == ActionNone && ropes >= 3 && latch <= 0)
        {
            for (int i = 0; i <= peaks.Count; i++)
            {
                Thing p = Anchor(i);
                if (Abs(y - p.y) < 2.12f && D(p.x, p.z) < 4.4f)
                {
                    int target = TetherTarget();
                    if (target >= 0)
                    {
                        Thing next = Anchor(target);
                        action = ActionGrapple;
                        promptX = next.x;
                        promptY = next.y + 2.86f;
                        promptZ = next.z;
                    }
                }
            }
            if (action == ActionNone && DX(x, z) >= 87)
            {
                for (int i = 0; i < peaks.Count; i++)
                {
                    Thing p = peaks[i];
                    if (
                        D(p.x, p.z) < 34
                        && Sin(yaw) * (p.x - x) + Cos(yaw) * (p.z - z) > .55f * D(p.x, p.z)
                    )
                    {
                        action = ActionGrappleReturn;
                        promptX = p.x;
                        promptY = p.y + 2.86f;
                        promptZ = p.z;
                    }
                }
            }
        }
    }

    /// <summary>Baut den Greifhaken aus Seilen und Stachel zusammen.</summary>
    void Assemble()
    {
        Advance(StageGrapple);
        Sound("rope", .65f);
        Speak(2);
    }

    /// <summary>Führt die angebotene Aktion aus.</summary>
    void Interact()
    {
        if (action > 0 && action != ActionTalk && action != ActionDeliverFish)
            hand = .54f;
        if (action == ActionTalk || action == ActionDeliverFish)
            dir = Atan2(nx - x, nz - z);
        if (action == ActionNone && D(nx, nz) < 3.6f && dialog != 0)
            return;
        if (action == ActionGrapple || action == ActionGrappleReturn)
        {
            Tether();
            return;
        }
        if (action == ActionStation)
        {
            Feedback("The air is filtered here. I can breathe again.", 2.2f, true, true);
            speaker = 0;
        }
        if (action == ActionRopeA || action == ActionRopeB)
        {
            ropes += action;
            Sound("take", .71f);
            Feedback("This will come in handy.", 2.1f, true);
            Burst(x, y + .4f, z, "ember", 12, .096f);
            if (ropes == 3 && stinger)
                Assemble();
            else if (ropes == 3)
                Advance(StageRopes);
            else
                Save();
        }
        else if (action == ActionCatchBee && CanCatch())
        {
            Burst(beeX, beeY, beeZ, "light", 19, .11f);
            Sound("hit", .65f);
            beeFall = 1.1f;
            beePresent = false;
            beeRespawn = cfg.respawnTime;
            stinger = true;
            if (ropes == 3)
                Assemble();
            else
                Save();
        }
        else if (action == ActionChest)
        {
            coat = true;
            Feedback("A snow suit!", 2.1f, true);
            Sound("take", .72f);
            Advance(StageSuit);
        }
        else if (action == ActionFish)
        {
            FishWithRod();
        }
        else if (action == ActionTakeRod)
        {
            rod = true;
            rodDropped = false;
            Sound("take", .7f);
            Feedback("A fishing rod!", 2, true);
            Advance(StageRod);
        }
        else if (action == ActionTalk)
        {
            dialog = 1;
            // Der Handschuh setzt den Anzug voraus, sonst überspringt man Herbst und Wüste
            if (!coat)
                Feedback(
                    "You will freeze out here! Find a snow suit in the desert first.",
                    3.2f,
                    true,
                    true
                );
            else if (!laser)
            {
                laser = true;
                Advance(StageGlove);
                Feedback(
                    "I need a fish for my soup. Here, take this snowball glove. Maybe it will help.",
                    3.5f,
                    true,
                    true
                );
            }
            else
                Feedback("I still need a fish for my soup.", 2.4f, true, true);
        }
        else if (action == ActionDeliverFish)
        {
            Advance(StageRescue);
            state = StateEnding;
            ceremony = 0;
            dialog = 0;
            Lock(false);
            Speak(6);
            Sound("radio", .58f);
            Burst(nx, H(nx, nz) + 1, nz, "light", 27, .144f);
            Store(0);
            stored = 0;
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
        Feedback("Got one!", 1.8f, true);
        Advance(StageFish);
    }
}

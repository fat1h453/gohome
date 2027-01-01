using System.Collections.Generic;

// Sitzhaltung, Neigen und Sitzhöhe je Fahrzustand auf dem Motorrad und Knöpfe, die eine Pose zum Ansehen festhalten.
// Regler: Seiten "Rider Pose" und "Rider Height", Umsetzung in Story/Fernlicht.Rider.cs.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float friendArm = -72; // Grad, Flossen um den Fahrer
        public float friendElbow = -20;
        public float friendArmWide = .02f;
        public float friendLegWide = .27f; // halber Abstand der Beine (m)
        public float friendThigh = -55; // Grad, -90 = waagerecht nach vorn
        public float friendShin = 10;
        public float holdLean = 40; // Grad der festgehaltenen Schräglage
        public float ridePushDrop = 0; // zusätzliches Absinken der Hüfte beim Schieben (m)
        public float rideHaltDrop = 0; // und beim Halt

        // Neigen
        public float leanPivot = .12f; // Höhe der Kippachse über dem Boden (m): Mitte der Reifenrundung, so rollt der Reifen über seine Flanke
        public float rideLeanMore = .12f; // so viel weiter legen sich die Oberkörper in die Kurve (Anteil der Schräglage)

        // Griff des Inuit am Fahrer, im System von dessen Oberkörper
        public float friendGrip = 1; // 0 = feste Armwinkel
        public float friendGripWide = .25f;
        public float friendGripHigh = .14f;
        public float friendGripFront = -.28f; // die Spitzen reichen 13 cm weiter
        public float friendHunch = 2; // Grad, Oberkörper nach vorn
        public float friendAside = 50; // Grad, er schaut am Rucksack vorbei

        // Halt und Schieben: Motorrad und Hüfte gehen zum Standfuß, weil die Beine kurz sind
        public float idleLean = 14; // Grad
        public float idleSlide = .07f; // m
        public float stanceReach = 1.14f;
        public float idleToes = 46; // Zehenstand (Grad)
        public float idleFootWide = .37f; // m neben der Mitte
        public float idleFootFront = -.1f;
        public float pushRock = 7.5f; // Grad
        public float reverseSeat = .04f; // m, beim Rückwärtsschieben sitzt er höher
        public float reverseLegs = .04f; // m, so viel weiter stehen die Füße neben dem Motorrad
        public float reverseLook = 105; // Grad, Blick über die Schulter, minus = linke Schulter
        public float pushSlide = .06f;
        public float pushToes = 55; // beim Aufsetzen und Abstoßen weiter auf die Zehen (Grad)
        public float rideStateTime = .3f; // Übergang zwischen den Zuständen (s)

        // Sitzhöhe je Zustand über der Grundstellung (m), Figur und Inuit
        public float highRide = 0;
        public float highSit = 0;
        public float highIdle = 0;
        public float highLeft = 0;
        public float highRight = 0;
        public float highPush = -.05f; // die Beine sind kurz, tiefer geht es nur auf Kosten der Bank
        public float highBrake = 0;
        public float highAir = 0;
        public float mateRide = 0;
        public float mateSit = 0;
        public float mateIdle = 0;
        public float mateLeft = 0;
        public float mateRight = 0;
        public float matePush = 0;
        public float mateBrake = 0;
        public float mateAir = 0;
    }

    const int HoldSit = 1,
        HoldLeft = 2,
        HoldRight = 3,
        HoldPush = 4,
        HoldIdle = 5,
        HoldBrake = 6,
        HoldJump = 7;

    float riderHeight, // nachgeführte Sitzhöhe des Zustands (m)
        friendHeight,
        idleNow, // 0 bis 1: ein Fuß steht am Boden
        pushNow, // 0 bis 1: schiebt mit den Füßen
        friendHold; // 0 bis 1: der Inuit wird gerade auf dem Sattel gezeichnet
    int rideHold; // festgehaltene Pose, 0 = frei

    IEnumerable<Tool> RiderTools()
    {
        const string page = "Rider Pose",
            heights = "Rider Height";
        yield return Cfg(page, nameof(Tuning.leanPivot), "Lean pivot above the ground", "m", 0, 1);
        yield return Cfg(page, nameof(Tuning.rideLeanMore), "Bodies lean further than the bike", "x", 0, .6f);
        yield return Cfg(page, nameof(Tuning.holdLean), "Held pose: lean angle", "°", 0, 55);
        yield return Cfg(page, nameof(Tuning.friendGrip), "Inuit holds on to the rider", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.friendGripWide), "Inuit grip: apart", "m", 0, .5f);
        yield return Cfg(page, nameof(Tuning.friendGripHigh), "Inuit grip: height", "m", -.2f, .6f);
        yield return Cfg(page, nameof(Tuning.friendGripFront), "Inuit grip: ahead", "m", -.4f, .4f);
        yield return Cfg(page, nameof(Tuning.friendHunch), "Inuit: leans forward", "°", -15, 30);
        yield return Cfg(page, nameof(Tuning.friendAside), "Inuit: looks past the pack", "°", -70, 70);
        yield return Cfg(page, nameof(Tuning.friendArm), "Inuit: flipper angle", "°", -130, 0);
        yield return Cfg(page, nameof(Tuning.friendElbow), "Inuit: elbow", "°", -90, 0);
        yield return Cfg(page, nameof(Tuning.friendArmWide), "Inuit: flippers apart", "", -.3f, .6f);
        yield return Cfg(page, nameof(Tuning.friendLegWide), "Inuit: legs apart", "m", .1f, .45f);
        yield return Cfg(page, nameof(Tuning.friendThigh), "Inuit: thighs", "°", -90, 0);
        yield return Cfg(page, nameof(Tuning.friendShin), "Inuit: lower legs", "°", -45, 60);
        yield return Cfg(page, nameof(Tuning.idleLean), "Standstill: bike leans to the foot", "°", 0, 25);
        yield return Cfg(page, nameof(Tuning.idleSlide), "Standstill: hip slides to the foot", "m", 0, .2f);
        yield return Cfg(page, nameof(Tuning.stanceReach), "Ground contact reach", "x", 1, 1.25f);
        yield return Cfg(page, nameof(Tuning.idleToes), "Foot on its toes", "°", 0, 50);
        yield return Cfg(page, nameof(Tuning.idleFootWide), "Foot on the ground: sideways", "m", .2f, .7f);
        yield return Cfg(page, nameof(Tuning.idleFootFront), "Foot on the ground: ahead", "m", -.5f, .5f);
        yield return Cfg(page, nameof(Tuning.pushRock), "Push: bike rocks to the foot", "°", 0, 20);
        yield return Cfg(page, nameof(Tuning.reverseSeat), "Reverse: seat height", "m", -.1f, .2f);
        yield return Cfg(page, nameof(Tuning.reverseLegs), "Reverse: legs apart", "m", 0, .3f);
        yield return Cfg(page, nameof(Tuning.reverseLook), "Reverse: look over the shoulder", "°", -130, 130);
        yield return Cfg(page, nameof(Tuning.pushSlide), "Push: hip slides to the foot", "m", 0, .2f);
        yield return Cfg(page, nameof(Tuning.pushToes), "Push: toes at the ends of a step", "°", 0, 80);

        yield return Cfg(heights, nameof(Tuning.rideStateTime), "Change between states takes", "s", .05f, 1.5f);
        (string state, string me, string mate)[] rows =
        {
            ("Free ride", nameof(Tuning.highRide), nameof(Tuning.mateRide)),
            ("Sit", nameof(Tuning.highSit), nameof(Tuning.mateSit)),
            ("Idle", nameof(Tuning.highIdle), nameof(Tuning.mateIdle)),
            ("Lean left", nameof(Tuning.highLeft), nameof(Tuning.mateLeft)),
            ("Lean right", nameof(Tuning.highRight), nameof(Tuning.mateRight)),
            ("Push", nameof(Tuning.highPush), nameof(Tuning.matePush)),
            ("Brake", nameof(Tuning.highBrake), nameof(Tuning.mateBrake)),
            ("Jump", nameof(Tuning.highAir), nameof(Tuning.mateAir)),
        };
        foreach (var (state, me, mate) in rows)
        {
            yield return Cfg(heights, me, state + ": character height", "m", -.3f, .3f);
            yield return Cfg(heights, mate, state + ": Inuit height", "m", -.3f, .3f);
        }
        yield return Cfg(heights, nameof(Tuning.ridePushDrop), "Hip drops while pushing", "m", 0, .45f);
        yield return Cfg(heights, nameof(Tuning.rideHaltDrop), "Hip drops at a standstill", "m", 0, .45f);
    }

    /// <summary>Läuft nach der Fahrphysik und überschreibt, solange eine Pose festgehalten wird.</summary>
    void HoldRidePose(float dt)
    {
        if (rideHold == 0)
        {
            (holdNow, holdNose, holdRise) = (bikeLean, bikeDip, 0);
            return;
        }
        bikeSpeed = bikeLeanSpeed = 0;
        bikePushing = rideHold == HoldPush;
        if (bikePushing)
            pushWay += cfg.pushSpeed * .5f * dt;
        float ease = Ease(8, dt),
            lean = rideHold == HoldLeft ? -cfg.holdLean : rideHold == HoldRight ? cfg.holdLean : 0;
        holdNow = Lerp(holdNow, lean, ease);
        holdNose = Lerp(holdNose, rideHold == HoldBrake ? -7 : 0, ease);
        holdRise = Lerp(holdRise, rideHold == HoldJump ? 1 : 0, ease);
        bikeLean = riderLean = holdNow;
        if (!bikeAir)
            bikeDip = holdNose;
        if (holdRise > .01f)
        {
            // Sprungpose: Bug hoch, eine Handbreit über dem Boden
            bikePitch = 14 * holdRise;
            bikeAt.y = BikeGround(bikeAt.x, bikeAt.z, out _, out _) + .6f * holdRise;
        }
        SitOnBike();
    }

    float holdNow, // Schräglage, Nicken und Höhe der festgehaltenen Pose
        holdNose,
        holdRise;

    void DrawRiderTools()
    {
        ToolNote("Sit on the motorbike, then hold a pose and close the menu to look at it.");
        (string name, int hold)[] poses =
        {
            ("Free", 0),
            ("Sit", HoldSit),
            ("Idle", HoldIdle),
            ("Lean left", HoldLeft),
            ("Lean right", HoldRight),
            ("Push", HoldPush),
            ("Brake", HoldBrake),
            ("Jump", HoldJump),
        };
        for (int i = 0; i < poses.Length; i++)
            if (GridButton(i, poses[i].name, rideHold == poses[i].hold))
                rideHold = poses[i].hold;
        EndGrid(poses.Length);
    }
}

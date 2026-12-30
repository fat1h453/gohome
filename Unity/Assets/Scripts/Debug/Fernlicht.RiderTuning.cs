using System.Collections.Generic;

// Sitzhaltung des Inuit auf dem Motorrad und Knöpfe, die eine Pose zum Ansehen festhalten. Regler: Seite "Yard Bike".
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
        public float holdLean = 30; // Grad der festgehaltenen Schräglage
        public float ridePushDrop = .27f; // so tief rutscht die Hüfte beim Schieben (m)
        public float rideHaltDrop = .17f; // und beim Halt mit einem Fuß am Boden
    }

    float riderDrop; // die kurzen Beine reichen sonst nicht zum Boden
    bool friendRides; // der Inuit wird gerade auf dem Sattel gezeichnet
    int rideHold; // 0 = frei, 1 = sitzen, 2 = Neigung links, 3 = Neigung rechts, 4 = schieben

    IEnumerable<Tool> RiderTools()
    {
        const string page = "Rider Pose";
        yield return Cfg(page, nameof(Tuning.friendArm), "Inuit: flipper angle", "°", -130, 0);
        yield return Cfg(page, nameof(Tuning.friendElbow), "Inuit: elbow", "°", -90, 0);
        yield return Cfg(page, nameof(Tuning.friendArmWide), "Inuit: flippers apart", "", -.3f, .6f);
        yield return Cfg(page, nameof(Tuning.friendLegWide), "Inuit: legs apart", "m", .1f, .45f);
        yield return Cfg(page, nameof(Tuning.friendThigh), "Inuit: thighs", "°", -90, 0);
        yield return Cfg(page, nameof(Tuning.friendShin), "Inuit: lower legs", "°", -45, 60);
        yield return Cfg(page, nameof(Tuning.ridePushDrop), "Hip drops while pushing", "m", 0, .45f);
        yield return Cfg(page, nameof(Tuning.rideHaltDrop), "Hip drops at a standstill", "m", 0, .45f);
        yield return Cfg(page, nameof(Tuning.holdLean), "Held pose: lean angle", "°", 0, 45);
    }

    /// <summary>Läuft nach der Fahrphysik und überschreibt, solange eine Pose festgehalten wird.</summary>
    void HoldRidePose(float dt)
    {
        if (rideHold == 0)
            return;
        bikeSpeed = 0;
        bikePushing = rideHold == 4;
        if (bikePushing)
            pushWay += cfg.pushSpeed * .5f * dt;
        bikeLean = riderLean = rideHold == 2 ? -cfg.holdLean : rideHold == 3 ? cfg.holdLean : 0;
    }

    void DrawRiderTools()
    {
        ToolNote("Sit on the motorbike, then hold a pose and close the menu to look at it.");
        string[] names = { "Free", "Sit", "Lean left", "Lean right", "Push" };
        for (int i = 0; i < names.Length; i++)
            if (GridButton(i, names[i], rideHold == i))
                rideHold = i;
        EndGrid(names.Length);
    }
}

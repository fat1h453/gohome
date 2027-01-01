using System.Collections.Generic;

// Regler zum Figureneditor aus Bildern: Starthebel (Rendering/Fernlicht.LeverModel.cs) und Knöpfe
// (UI/Fernlicht.CharacterEditor.cs, UI/Fernlicht.LookPictures.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float gearLight = .75f;
        public float gearScale = 1.12f;
        public float gearClick = .55f;
        public float zoomArmGap = .14f;
        public float zoomPanelOffset = -.08f;
        public float monitorMin = -55f;
        public float monitorMax = 55f;
        public float monitorPivot = .04f;
        public float monitorGap = .08f;
        public float monitorSpeed = 1f;
        public float dialEdgeY = 0f;
        public float dialThumbBend = 44f;
        public float dialIndexBend = 36f;
        public float dialSpeed = 450f;
        public float combYaw = 28f;
        public float shearYaw = 22f;
        public float foamYaw = 24f;
        public float trimmerYaw = 19f;
        public float razorYaw = 26f;
        public float groomSide = .025f;
        public float groomRoll = 8f;
        public float groomPreview = 0f;
        public float punchAlign = 12f;
        public float punchTwist = 0f;
        public float punchArc = .075f;
        public float callAngle = 4f;
        public float callReach = 1.05f;
        public float callClearance = .22f;
        public float callDepth = 1f;
        public float skyAngle = 7f;
        public float skyFist = 1f;
        public float skyBlend = .42f;
        public float jetBlend = .36f;
        public float jetSpan = .96f;
        public float jetLength = 1.18f;
        public float jetGlow = .88f;
        public float deckDetail = 1f;
        public float deckSharp = 1.15f;
        public float deckSize = 1.05f;
        public float deckInset = .68f;
        public float deckHeight = .04f;
        public float deckSight = 68f;

        public float leverTime = .42f; // Dauer des Zugs (s)
        public float leverHold = .16f; // Pause nach dem Einrasten, dann beginnt der Start (s)
        public float chestRest = 0; // Hebel in Ruhe (Grad), unter 0 streift er den Sockel
        public float chestDown = 130; // nach dem Zug nach vorne (Grad)
        public float leverReach = .35f; // so lange greift die Hand zum Hebel (s)
        public float chestSize = 1;
        public float leverX = .4f; // Sitz auf der Brust: zur Seite (seine rechte)
        public float leverY = 2.35f; // Höhe im ungestreckten Rumpf
        public float leverZ = .673f; // nach vorne
        public float leverLean = -38; // Neigung der Brust (Grad)
        public float chestCloseX = .92f; // Ort in der Nahaufnahme, Anteil der Bildbreite
        public float chestCloseY = .09f; // Anteil der Bildhöhe von unten
        public float chestCloseSize = .28f;
        public float leverTurn = 26.7f; // zur Seite gedreht, folgt der Rundung (Grad)
        public float headOutTime = .9f; // Kopf fährt zum Terminal aus (s)
        public float headBackTime = 1; // und zurück (s)
        public float headFront = 1.9f; // Abstand des Terminals vor dem Hals
        public float panelSize = 1; // Größe des Rahmens gegenüber den Knöpfen
        public float neckArch = 1.1f; // Bogen des Halses
        public float neckThick = 1;
        public float headVolume = .8f;
        public float tabTime = .25f; // X-Klappe (s)
        public float tabHigh = .55f; // Höhe der X-Klappe an der Kante
        public float leverLight = 1; // Glimmen am Knauf
        public float leverVolume = .9f;
        public float lookRowGap = 7; // Abstand der Zeilen (Menüpunkte)
        public float lookPicture = .98f; // Größe der Bilder im Knopf
        public float lookTint = .45f; // so stark färbt die Farbe der Wahl das Licht hinter dem Bild
        public float lookHints = 0; // 1 = Zeile mit der Bedienung unten
        public float cancelIcon = .62f; // Größe des Symbols auf der roten Taste
    }

    IEnumerable<Tool> EditorTools()
    {
        yield return Cfg("Editor Icons", nameof(Tuning.gearLight), "Gear hover brightness", "x", 0f, 2f);
        yield return Cfg("Editor Icons", nameof(Tuning.gearScale), "Gear hover size", "x", 1f, 1.3f);
        yield return Cfg("Editor Icons", nameof(Tuning.gearClick), "Gear click volume", "x", 0f, 2f);
        yield return Cfg("Robot Screen", nameof(Tuning.zoomArmGap), "Zoom arm clearance", "m", .09f, .6f);
        yield return Cfg("Robot Screen", nameof(Tuning.zoomPanelOffset), "Zoom panel offset", "m", -.2f, .05f);
        yield return Cfg("Robot Screen", nameof(Tuning.monitorMin), "Left turn limit", "°", -85f, -5f);
        yield return Cfg("Robot Screen", nameof(Tuning.monitorMax), "Right turn limit", "°", 5f, 85f);
        yield return Cfg("Robot Screen", nameof(Tuning.monitorPivot), "Head pivot depth", "m", -.12f, .12f);
        yield return Cfg("Robot Screen", nameof(Tuning.monitorGap), "Neck clearance", "m", .04f, .22f);
        yield return Cfg("Robot Screen", nameof(Tuning.monitorSpeed), "Screen travel speed", "x", .3f, 2.5f);
        yield return Cfg("Menu Dial", nameof(Tuning.dialEdgeY), "Cup vertical offset", "px", -90f, 90f);
        yield return Cfg("Menu Dial", nameof(Tuning.dialThumbBend), "Thumb joint bend", "°", 12f, 75f);
        yield return Cfg("Menu Dial", nameof(Tuning.dialIndexBend), "Index joint bend", "°", 12f, 75f);
        yield return Cfg("Menu Dial", nameof(Tuning.dialSpeed), "Wheel speed", "°/s", 90f, 1080f);
        yield return Cfg("Robot Barber", nameof(Tuning.combYaw), "Comb angle", "°", 0f, 42f);
        yield return Cfg("Robot Barber", nameof(Tuning.shearYaw), "Scissors angle", "°", 0f, 38f);
        yield return Cfg("Robot Barber", nameof(Tuning.foamYaw), "Foam angle", "°", 0f, 42f);
        yield return Cfg("Robot Barber", nameof(Tuning.trimmerYaw), "Trimmer angle", "°", 0f, 40f);
        yield return Cfg("Robot Barber", nameof(Tuning.razorYaw), "Razor angle", "°", 0f, 40f);
        yield return Cfg("Robot Barber", nameof(Tuning.groomSide), "Tool lateral offset", "m", 0f, .11f);
        yield return Cfg("Robot Barber", nameof(Tuning.groomRoll), "Tool arm roll", "°", -35f, 35f);
        yield return Cfg("Robot Barber", nameof(Tuning.groomPreview), "Preview 0 off 1 hair 2 clip 3 shave", "", 0f, 3f, whole: true);
        yield return Cfg("Robot Die", nameof(Tuning.punchAlign), "Punch alignment", "°", -50f, 50f);
        yield return Cfg("Robot Die", nameof(Tuning.punchTwist), "Fist rotation", "°", -45f, 45f);
        yield return Cfg("Robot Die", nameof(Tuning.punchArc), "Punch arc", "m", 0f, .18f);
        yield return Cfg("Robot Launch", nameof(Tuning.callAngle), "Button arm angle", "°", -12f, 12f);
        yield return Cfg("Robot Launch", nameof(Tuning.callReach), "Button arm reach", "m", .82f, 1.24f);
        yield return Cfg("Robot Launch", nameof(Tuning.callClearance), "Chest clearance", "m", .1f, .45f);
        yield return Cfg("Robot Launch", nameof(Tuning.callDepth), "Button travel", "x", .3f, 1f);
        yield return Cfg("Robot Launch", nameof(Tuning.skyAngle), "Flight arm angle", "°", 3f, 19f);
        yield return Cfg("Robot Launch", nameof(Tuning.skyFist), "Flight fist curl", "x", .85f, 1f);
        yield return Cfg("Robot Launch", nameof(Tuning.skyBlend), "Arm extension time", "s", .1f, 1.3f);
        yield return Cfg("Robot Launch", nameof(Tuning.jetBlend), "Boot conversion time", "s", .1f, 1f);
        yield return Cfg("Robot Launch", nameof(Tuning.jetSpan), "Nozzle spacing", "m", .8f, 1.1f);
        yield return Cfg("Robot Launch", nameof(Tuning.jetLength), "Nozzle length", "x", .75f, 1.75f);
        yield return Cfg("Robot Launch", nameof(Tuning.jetGlow), "Nozzle glow", "x", 0f, 2f);
        yield return Cfg("Robot Launch", nameof(Tuning.deckDetail), "Fine airframe", "", 0f, 1f, whole: true);
        yield return Cfg("Robot Launch", nameof(Tuning.deckSharp), "Surface sharpness", "x", .6f, 1.45f);
        yield return Cfg("Robot Launch", nameof(Tuning.deckSize), "Roof opening width", "x", 1f, 1.24f);
        yield return Cfg("Robot Launch", nameof(Tuning.deckInset), "Recess depth", "m", .45f, .76f);
        yield return Cfg("Robot Launch", nameof(Tuning.deckHeight), "Capsule height", "m", -.06f, .16f);
        yield return Cfg("Robot Launch", nameof(Tuning.deckSight), "Pilot sight angle", "°", 45f, 80f);

        const string lever = "Robot Lever",
            icons = "Editor Icons";
        yield return Cfg(lever, nameof(Tuning.leverTime), "Pull takes", "s", .05f, 2);
        yield return Cfg(lever, nameof(Tuning.leverHold), "Launch starts after the pull", "s", 0, 2);
        yield return Cfg(lever, nameof(Tuning.chestRest), "Resting angle", "°", 0, 45);
        yield return Cfg(lever, nameof(Tuning.chestDown), "Pulled angle", "°", 0, 165);
        yield return Cfg(lever, nameof(Tuning.leverReach), "Hand reaches in", "s", .05f, 1.5f);
        yield return Cfg(lever, nameof(Tuning.chestSize), "Lever size", "x", .5f, 2);
        yield return Cfg(lever, nameof(Tuning.leverX), "Chest position across", "", -.6f, 1.2f);
        yield return Cfg(lever, nameof(Tuning.leverY), "Chest position up", "", 1.4f, 2.8f);
        yield return Cfg(lever, nameof(Tuning.leverZ), "Chest position forward", "", .4f, 1.8f);
        yield return Cfg(lever, nameof(Tuning.leverLean), "Chest tilt", "°", -60, 45);
        yield return Cfg(lever, nameof(Tuning.leverTurn), "Chest turn", "°", -60, 60);
        yield return Cfg(lever, nameof(Tuning.chestCloseX), "Close-up position across", "", .5f, .98f);
        yield return Cfg(lever, nameof(Tuning.chestCloseY), "Close-up position up", "", .05f, .9f);
        yield return Cfg(lever, nameof(Tuning.chestCloseSize), "Close-up size", "x", .1f, 1);
        yield return Cfg(lever, nameof(Tuning.leverLight), "Grip glow", "x", 0, 2);
        yield return Cfg(lever, nameof(Tuning.leverVolume), "Lever volume", "x", 0, 2);
        const string screen = "Robot Screen";
        yield return Cfg(screen, nameof(Tuning.headOutTime), "Head extends in", "s", .05f, 3);
        yield return Cfg(screen, nameof(Tuning.headBackTime), "Head returns in", "s", .05f, 3);
        yield return Cfg(screen, nameof(Tuning.headFront), "Screen in front of the neck", "", 0, 4);
        yield return Cfg(screen, nameof(Tuning.panelSize), "Frame size", "x", .8f, 1.3f);
        yield return Cfg(screen, nameof(Tuning.neckArch), "Neck arch", "", 0, 3);
        yield return Cfg(screen, nameof(Tuning.neckThick), "Neck thickness", "x", .3f, 2.5f);
        yield return Cfg(screen, nameof(Tuning.headVolume), "Hydraulics volume", "x", 0, 2);
        yield return Cfg(screen, nameof(Tuning.tabTime), "Close tab unfolds in", "s", .05f, 1);
        yield return Cfg(screen, nameof(Tuning.tabHigh), "Close tab height", "", -.65f, .65f);
        yield return Cfg(icons, nameof(Tuning.lookRowGap), "Space between rows", "", 0, 20);
        yield return Cfg(icons, nameof(Tuning.lookPicture), "Picture size", "x", .5f, 1.4f);
        yield return Cfg(icons, nameof(Tuning.lookTint), "Colour behind the picture", "x", 0, 1);
        yield return Cfg(icons, nameof(Tuning.lookHints), "Show control hints", "", 0, 1, whole: true);
        yield return Cfg(icons, nameof(Tuning.cancelIcon), "Cancel symbol size", "x", .3f, 1);
    }
}

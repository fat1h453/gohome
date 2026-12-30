using System.Collections.Generic;

// Regler zum Figureneditor aus Bildern: Starthebel (Rendering/Fernlicht.LeverModel.cs) und Knöpfe
// (UI/Fernlicht.CharacterEditor.cs, UI/Fernlicht.LookPictures.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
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

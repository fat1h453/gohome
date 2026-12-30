using System.Collections.Generic;

// Regler zum Figureneditor aus Bildern: Starthebel (Rendering/Fernlicht.LeverModel.cs) und Knöpfe
// (UI/Fernlicht.CharacterEditor.cs, UI/Fernlicht.LookPictures.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float leverTime = .42f; // Dauer des Zugs (s)
        public float leverHold = .16f; // Pause nach dem Einrasten, dann beginnt der Start (s)
        public float leverUp = 52; // Winkel über der Waagerechten in Ruhe (Grad)
        public float leverDown = 48; // darunter nach dem Zug (Grad)
        public float leverTilt = 14; // so weit ist die Konsole nach hinten gekippt (Grad)
        public float leverLight = 1; // Helligkeit des gelben Hebels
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
        yield return Cfg(lever, nameof(Tuning.leverHold), "Launch starts after the click", "s", 0, 2);
        yield return Cfg(lever, nameof(Tuning.leverUp), "Resting angle", "°", 0, 75);
        yield return Cfg(lever, nameof(Tuning.leverDown), "Pulled angle", "°", 0, 75);
        yield return Cfg(lever, nameof(Tuning.leverTilt), "Console tilt", "°", 0, 35);
        yield return Cfg(lever, nameof(Tuning.leverLight), "Lever brightness", "x", .3f, 1.6f);
        yield return Cfg(lever, nameof(Tuning.leverVolume), "Lever volume", "x", 0, 2);
        yield return Cfg(icons, nameof(Tuning.lookRowGap), "Space between rows", "", 0, 20);
        yield return Cfg(icons, nameof(Tuning.lookPicture), "Picture size", "x", .5f, 1.4f);
        yield return Cfg(icons, nameof(Tuning.lookTint), "Colour behind the picture", "x", 0, 1);
        yield return Cfg(icons, nameof(Tuning.lookHints), "Show control hints", "", 0, 1, whole: true);
        yield return Cfg(icons, nameof(Tuning.cancelIcon), "Cancel symbol size", "x", .3f, 1);
    }
}

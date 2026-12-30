using System.Collections.Generic;

// Regler für das Dropdown der Auflösungen (UI/Fernlicht.ResolutionList.cs).
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float dropWidth = 250;
        public float dropHeight = 400; // sichtbare Höhe der Liste, darunter wird gescrollt
        public float dropRow = 44;
        public float dropText = 19;
        public float dropTime = .15f; // Aufklappen (s), 0 = sofort
    }

    IEnumerable<Tool> DropTools()
    {
        Tool Set(string key, string title, string unit, float low, float high) =>
            Cfg(PageMenus, key, "Resolution list: " + title, unit, low, high);
        yield return Set(nameof(Tuning.dropWidth), "width", "px", 180, 420);
        yield return Set(nameof(Tuning.dropHeight), "height", "px", 120, 420);
        yield return Set(nameof(Tuning.dropRow), "row height", "px", 32, 64);
        yield return Set(nameof(Tuning.dropText), "text size", "px", 12, 26);
        yield return Set(nameof(Tuning.dropTime), "unfold time", "s", 0, 1);
    }
}

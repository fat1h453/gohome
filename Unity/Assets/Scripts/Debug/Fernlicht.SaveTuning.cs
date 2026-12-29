using System.Collections.Generic;

// Regler zur Warnung beim Beenden und zum Arm im Optionsmenü.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float quitWarn = 1; // Warnung mit letzter Speicherzeit, 0 = aus
        public float quitWarnSize = 1; // Größe des Fensters

        // Hand im Optionsmenü
        public float menuArmHide = 1; // rechter Arm der Figur im Menü unsichtbar
        public float touchLeave = 8; // so schnell zieht sich die Hand zurück (1/s)
        public float pinchClosed = .035f; // Abstand der Kuppen zusammen, Anteil der Tafelhöhe
        public float pinchOpen = .24f; // Abstand der Kuppen auseinander
        public float pinchBack = .036f; // Abstand der Hand hinter den Kuppen (m)
        public float pinchHandSize = 1;
    }

    IEnumerable<Tool> SaveWarningTools()
    {
        yield return Cfg("Menu Touch", nameof(Tuning.menuArmHide), "Hide the right arm in the menu", "", 0, 1, whole: true);
        yield return Cfg("Menu Touch", nameof(Tuning.touchLeave), "Hand leaves again", "1/s", 2, 30);
        yield return Cfg("Menu Touch", nameof(Tuning.pinchClosed), "Pinch: tips together", "x", 0, .15f);
        yield return Cfg("Menu Touch", nameof(Tuning.pinchOpen), "Pinch: tips apart", "x", .08f, .45f);
        yield return Cfg("Menu Touch", nameof(Tuning.pinchBack), "Pinch: hand behind the tips", "m", .01f, .1f);
        yield return Cfg("Menu Touch", nameof(Tuning.pinchHandSize), "Pinch: finger size", "x", .6f, 1.6f);
        yield return Cfg(PageMenus, nameof(Tuning.quitWarn), "Quit: warn with last save", "", 0, 1, whole: true);
        yield return Cfg(PageMenus, nameof(Tuning.quitWarnSize), "Quit: warning size", "x", .6f, 1.5f);
    }
}

using UnityEngine;

// Laden und Speichern der Oberflächen-Einstellungen. Lautstärken speichert SaveMix.
public sealed partial class Fernlicht
{
    float lookSensitivity = 1; // Kameratempo mit Maus und Touch
    float padSensitivity = 1; // Kameratempo mit dem Controller
    bool invertY; // senkrechte Kamerabewegung umkehren
    Vector2 debugPlace = new Vector2(.5f, .5f); // Lage des Debug-Fensters im Bild, 0 bis 1
    float debugAlpha = 1; // Deckkraft des Debug-Fensters

    /// <summary>Lädt Anzeigen, Bedienung und Barrierearmut. Fehlende Werte behalten ihre Vorgabe.</summary>
    void LoadInterface()
    {
        // Spieltexte sind Englisch, also auch Dezimalpunkte
        System.Globalization.CultureInfo.CurrentCulture = System
            .Globalization
            .CultureInfo
            .InvariantCulture;
        compassScale = Stored("compassScale", 1, .5f, 2);
        tabScale = Stored("tabScale", 1, .5f, 2);
        dialogueScale = Stored("dialogueScale", 1, .5f, 2);
        feedbackScale = Stored("feedbackScale", 1, .5f, 2);
        debugScale = Stored("debugScale", 1, .6f, 1.6f);
        escapeScale = Stored("escapeScale", 1, .6f, 1.6f);
        characterScale = Stored("characterScale", 1, .6f, 1.6f);
        resultScale = Stored("resultScale", 1, .6f, 1.6f);
        textScale = Stored("textScale", 1, .7f, 1.5f);
        screenEffects = Stored("screenEffects", 1, 0, 1);
        flashes = Stored("flashes", 1, 0, 1) > .5f;
        mild = Stored("mild", 0, 0, 1) > .5f;
        lookSensitivity = Stored("lookSensitivity", 1, .2f, 3);
        padSensitivity = Stored("padSensitivity", 1, .2f, 3);
        invertY = Stored("invertY", 0, 0, 1) > .5f;
        invertDrive = Stored("invertDrive", 0, 0, 1) > .5f;
        sprintToggle = Stored("sprintToggle", Application.isMobilePlatform ? 1 : 0, 0, 1) > .5f;
        crouchToggle = Stored("crouchToggle", Application.isMobilePlatform ? 1 : 0, 0, 1) > .5f;
        debugPlace.x = Stored("debug.x", .5f, 0, 1);
        debugPlace.y = Stored("debug.y", .5f, 0, 1);
        debugAlpha = Stored("debug.alpha", 1, 0, 1);
        foreach (HudElement element in HudElements())
        {
            string key = "hud." + element.id + ".";
            element.visible = Stored(key + "visible", 1, 0, 1) > .5f;
            element.x = Stored(key + "x", 0, -1, 1);
            element.y = Stored(key + "y", 0, -1, 1);
            element.alpha = Stored(key + "alpha", 1, .1f, 1);
            if (element.getSize == null)
                element.Size = Stored(key + "size", 1, .5f, 2);
        }
        AdoptHologramOffset();
    }

    /// <summary>Speichert Anzeigen, Bedienung und Barrierearmut.</summary>
    void SaveInterface()
    {
        Store("compassScale", compassScale);
        Store("tabScale", tabScale);
        Store("dialogueScale", dialogueScale);
        Store("feedbackScale", feedbackScale);
        Store("debugScale", debugScale);
        Store("escapeScale", escapeScale);
        Store("characterScale", characterScale);
        Store("resultScale", resultScale);
        Store("textScale", textScale);
        Store("screenEffects", screenEffects);
        Store("flashes", flashes ? 1 : 0);
        Store("mild", mild ? 1 : 0);
        Store("lookSensitivity", lookSensitivity);
        Store("padSensitivity", padSensitivity);
        Store("invertY", invertY ? 1 : 0);
        Store("invertDrive", invertDrive ? 1 : 0);
        Store("sprintToggle", sprintToggle ? 1 : 0);
        Store("crouchToggle", crouchToggle ? 1 : 0);
        Store("debug.x", debugPlace.x);
        Store("debug.y", debugPlace.y);
        Store("debug.alpha", debugAlpha);
        foreach (HudElement element in HudElements())
        {
            string key = "hud." + element.id + ".";
            Store(key + "visible", element.visible ? 1 : 0);
            Store(key + "x", element.x);
            Store(key + "y", element.y);
            Store(key + "alpha", element.alpha);
            if (element.getSize == null)
                Store(key + "size", element.Size);
        }
    }

    static float Stored(string id, float standard, float low, float high) =>
        Mathf.Clamp(PlayerPrefs.GetFloat("fernlicht." + id, standard), low, high);

    static void Store(string id, float value) => PlayerPrefs.SetFloat("fernlicht." + id, value);

    /// <summary>Übernimmt die frühere Verschiebung des Hologramms (Pixel, Debug-Menü) einmalig.</summary>
    void AdoptHologramOffset()
    {
        foreach (string axis in new[] { "X", "Y" })
        {
            string old = "fernlicht.skillTabOffset" + axis;
            if (!PlayerPrefs.HasKey(old))
                continue;
            float pixels = PlayerPrefs.GetFloat(old);
            if (axis == "X")
                hudStats.x = Mathf.Clamp(pixels / ScreenW, -1, 1);
            else
                hudStats.y = Mathf.Clamp(pixels / ScreenH, -1, 1);
            PlayerPrefs.DeleteKey(old);
            Store("hud.stats." + axis.ToLowerInvariant(), axis == "X" ? hudStats.x : hudStats.y);
        }
    }

    /// <summary>Wendet Empfindlichkeit und Umkehrung auf Maus und Touch an. Der Controller folgt in PadLookDelta.</summary>
    void ShapeLook(ref float dx, ref float dy)
    {
        dx *= lookSensitivity;
        dy *= invertY ? -lookSensitivity : lookSensitivity;
    }
}

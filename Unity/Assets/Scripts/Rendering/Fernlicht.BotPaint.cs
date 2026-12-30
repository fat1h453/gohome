using UnityEngine;

// Farbwahl im Figureneditor: Statt des Schlags auf den Knopf holt der Roboter seinen linken Arm zu einer Farbdose,
// sprüht kurz auf den gewählten Teil der Figur (Haut: Körper, Haare: Kopf, Rückenteil: Rücken) und zieht den Arm zurück.
// Regler: Debug-Seite Robot Stage, botPaintTime.
public sealed partial class Fernlicht
{
    const int PaintBody = 0; // Hautfarbe
    const int PaintHair = 1; // Haarfarbe
    const int PaintPack = 2; // Farbe des Rückenteils

    static readonly Vector3 PaintArm = new Vector3(-.62f, 1.05f, 1.05f); // Ziel der linken Hand mit der Dose
    float paintTime = 9; // Sekunden seit dem letzten Farbwechsel
    Color paintTint = Color.white;
    int paintPart;

    /// <summary>Startet die Farbdose für einen Teil der Figur. Im Figureneditor, nicht während des Starts.</summary>
    void PaintBot(int part, Color tint)
    {
        if (!characterEditorOpen || launchTime >= 0)
            return;
        paintPart = part;
        paintTint = tint;
        paintTime = 0;
    }

    /// <summary>Wie weit der Arm zur Dose geholt ist, 0 bis 1 und wieder zurück.</summary>
    float PaintAmount()
    {
        float total = Max(.6f, cfg.botPaintTime);
        if (paintTime < 0 || paintTime >= total)
            return 0;
        return Smooth01(Sat(paintTime / .3f)) * (1 - Smooth01(Sat((paintTime - (total - .3f)) / .3f)));
    }

    /// <summary>Nach dem Holen sprüht die Dose, zwischen den Anfahrten.</summary>
    bool Spraying => paintTime >= .3f && paintTime < Max(.6f, cfg.botPaintTime) - .3f;

    /// <summary>Die Dose am Ende des linken Unterarms und, während sie sprüht, die Farbe auf dem Zielteil.</summary>
    void DrawPaint(Matrix4x4 root, Matrix4x4 left)
    {
        if (PaintAmount() <= 0)
            return;
        Matrix4x4 can = left * Matrix4x4.TRS(new Vector3(1.3f, 0, 0), Quaternion.identity, Vector3.one * (.45f / BotArm));
        BotPiece("sprayCan", can);
        if (!Spraying)
            return;
        Vector3 nozzle = can.MultiplyPoint3x4(new Vector3(0, .374f, .06f)),
            target = paintPart == PaintHair
                ? root.MultiplyPoint3x4(new Vector3(0, 1.6f, .9f))
                : paintPart == PaintPack
                    ? root.MultiplyPoint3x4(new Vector3(0, 1f, -.8f))
                    : root.MultiplyPoint3x4(new Vector3(0, 1f, .9f));
        for (int i = 0; i < 6; i++)
        {
            float k = Mathf.Repeat(clock * 3 + i * .17f, 1);
            Vector3 spot = Vector3.Lerp(nozzle, target, k) + new Vector3(.03f * Sin(i * 2.1f), .03f * Cos(i * 1.7f), 0);
            DrawGlow(spot, .05f, .9f * (1 - k * .4f), paintTint);
        }
    }
}

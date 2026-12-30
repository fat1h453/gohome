using System.Collections.Generic;
using UnityEngine;

// Der Reifenplanet im Zellenflug dreht sich wie ein Sportwagenreifen, seine Chromfelgen blitzen.
// Modelle: Blender/build_errands.py. Regler: Debug-Seite "Tyre Planet".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float tyreSpin = 40; // Grad/s
        public float tyreShine = 1;
        public float tyreGlints = 1.4f; // Blitzer je Sekunde und Felge
        public float tyreFace = 32; // Grad, Drehung zum Betrachter: zeigt Felge und Profil
    }

    void DrawTyrePlanet(Vector3 at, float size)
    {
        Quaternion turn = Quaternion.Euler(0, cfg.tyreFace, 0) * Quaternion.Euler(0, 0, -clock * cfg.tyreSpin);
        ExtraPiece("erTyrePlanet", at, turn, Vector3.one * size);
        if (cfg.tyreShine <= 0 || cfg.tyreGlints <= 0)
            return;
        Vector3 eye = new Vector3(cx, cy, cz);
        for (int i = 0; i < 6; i++)
        {
            float beat = clock * cfg.tyreGlints + Scatter(i + 77);
            int round = Whole(beat);
            // Ohne die Blitzlicht-Option glänzen sie ruhig
            float shine = flashes ? Sat(1 - Abs((beat - round) * 2 - .6f) * 3) : .35f;
            if (shine <= 0)
                continue;
            float angle = Scatter(i * 13 + round) * 6.2831853f;
            Vector3 spot = at + turn * (new Vector3(.77f * Cos(angle), .77f * Sin(angle), i % 2 == 0 ? .37f : -.37f) * size);
            // Nur die zugewandte Felge
            if (Vector3.Dot(turn * (i % 2 == 0 ? Vector3.forward : Vector3.back), eye - spot) <= 0)
                continue;
            ExtraPiece("erGlint", spot, Quaternion.LookRotation(spot - eye), Vector3.one * (size * .09f * shine * cfg.tyreShine));
        }
    }

    IEnumerable<Tool> TyreTools()
    {
        const string page = "Tyre Planet";
        yield return Cfg(page, nameof(Tuning.tyreSpin), "Spin speed", "°/s", 0, 180);
        yield return Cfg(page, nameof(Tuning.tyreShine), "Glint size", "x", 0, 3);
        yield return Cfg(page, nameof(Tuning.tyreGlints), "Glints per second", "", 0, 5);
        yield return Cfg(page, nameof(Tuning.tyreFace), "Turned towards you", "°", -90, 90);
    }
}

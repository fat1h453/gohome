using UnityEngine;

// Kombinieren: Werden zwei Gegenstände zu einem neuen, schweben beide groß vor der Kamera. Sie ziehen sich an, vermischen
// sich und drehen sich immer schneller. Die Fliehkraft macht daraus ein Atom, es wächst, und das Ergebnis springt heraus
// zieht sich fertig zusammen (Endphase) und fliegt an den Rucksack. Regler: Debug-Seite Gear.
//
// Alles hier ist nur Darstellung: Der neue Gegenstand gehört der Figur schon beim Aufruf von StartFusion. Eine weitere
// Kombination braucht einen Aufruf mit den beiden Modellen, eine Zeile in DrawFusionResult und, wie jeder Gegenstand, je
// eine Zeile in StowPlace und DrawStow (Fernlicht.Stow.cs).
public sealed partial class Fernlicht
{
    // Abschnitte als Anteil der Gesamtzeit
    const float FuseSpinFrom = .2f, // die Drehung beginnt
        FuseSpinTo = .84f,
        FuseBurst = .8f; // das Atom platzt, das Ergebnis springt heraus

    string fuseA,
        fuseB, // Modelle der beiden Zutaten
        fuseItem; // Ergebnis, Name wie in StowPlace; null = nichts wird kombiniert
    float fuseTime; // Fortschritt von 0 bis 1
    float fuseEnd; // Endphase von 0 bis 1, beginnt danach
    int fuseKnot; // schon hörbare Stufe des Knotens
    int fuseTurns; // schon hörbare Umdrehungen
    bool fuseOut; // das Ergebnis ist herausgesprungen
    System.Action fuseDone; // läuft, sobald das Ergebnis zu sehen ist
    Vector3 fusePlace; // Ergebnis in der Welt, aus dem letzten Bild
    MaterialPropertyBlock fuseBlock,
        atomBlock;

    /// <summary>Der Gegenstand entsteht gerade oder fliegt noch zum Rucksack.</summary>
    bool Fusing(string item) => fuseItem == item || Stowing(item);

    /// <summary>Zeigt, wie aus zwei Modellen der Gegenstand item wird. done läuft beim Erscheinen des Ergebnisses.</summary>
    void StartFusion(string first, string second, string item, System.Action done)
    {
        if (cfg.fuseTime < .1f)
        {
            done?.Invoke();
            return;
        }
        fuseA = first;
        fuseB = second;
        fuseItem = item;
        fuseTime = fuseEnd = 0;
        fuseTurns = fuseKnot = 0;
        fuseOut = false;
        fuseDone = done;
        fusePlace = new Vector3(x, y + 1.4f, z);
        stowFlights.RemoveAll(flight => flight.item == first || flight.item == second || flight.item == item);
    }

    void CancelFusion()
    {
        fuseItem = null;
        fuseDone = null;
    }

    void TickFusion(float dt)
    {
        if (fuseItem == null)
            return;
        invul = Max(invul, .6f); // die Gegenstände verdecken die Sicht
        fuseTime += dt / Max(.1f, cfg.fuseTime);
        int turns = Whole(FuseTurn(fuseTime) / 6.2831853f);
        if (turns > fuseTurns && fuseTime < FuseBurst)
            Sound("fuseWhirl", cfg.fuseVolume * Lerp(.3f, .75f, Sat(fuseTime / FuseBurst)));
        fuseTurns = turns;
        if (!fuseOut && fuseTime >= FuseBurst)
        {
            fuseOut = true;
            Sound("fusePop", cfg.fuseVolume);
            fuseDone?.Invoke();
        }
        // Wer den neuen Greifhaken sofort benutzt, bricht nur die Vorführung ab
        if (fuseTime < 1 && grapple <= 0)
            return;
        if (grapple <= 0 && cfg.fuseEndTime > .05f)
        {
            fuseEnd += dt / cfg.fuseEndTime;
            int step = Mathf.Min(3, Whole(KnotTied * 3)); // drei Züge, dann sitzt er
            if (step > fuseKnot)
                Sound(step == 3 ? "hookSnap" : "rope", cfg.fuseVolume * (step == 3 ? .6f : .35f));
            fuseKnot = step;
            if (fuseEnd < 1)
                return;
        }
        string item = fuseItem;
        if (!fuseOut)
            fuseDone?.Invoke();
        CancelFusion();
        StartStow(item, fusePlace);
    }

    /// <summary>Fortschritt des Knotens. Im letzten Teil der Endphase steht der fertige Greifhaken im Bild.</summary>
    float KnotTied => cfg.fuseEndTime > .05f ? Sat(fuseEnd / .6f) : 1;

    /// <summary>Drehwinkel zum Fortschritt t. Das Tempo wächst quadratisch, danach läuft die Drehung aus.</summary>
    float FuseTurn(float t)
    {
        float k = Sat((t - FuseSpinFrom) / (FuseSpinTo - FuseSpinFrom)),
            after = Max(0, t - FuseSpinTo);
        return 6.2831853f * cfg.fuseSpins * (mild ? .35f : 1) * k * k * k
            + 2.4f * after * cfg.fuseTime;
    }

    /// <summary>Zeichnet die Vorführung vor der Kamera, nach allem anderen im Bild.</summary>
    void DrawFusion(float aspect)
    {
        if (fuseItem == null || state != StatePlaying)
            return;
        BuildAtom();
        Transform eye = viewCamera.transform;
        // Näher als die Figur, sonst verdeckt sie die Gegenstände. Die Größe im Bild bleibt dabei gleich
        float body = Vector3.Distance(eye.position, new Vector3(x, y + 1.2f, z)),
            far = Mathf.Clamp(body * .55f, .45f, cfg.fuseDistance),
            unit = far * Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * Min(1, aspect), // halbe Bildhöhe
            size = 2 * unit * cfg.fuseSize,
            atom = 2 * unit * cfg.fuseAtom;
        Matrix4x4 stage = Matrix4x4.TRS(
            eye.position + eye.forward * far,
            eye.rotation,
            Vector3.one
        );
        float t = Sat(fuseTime),
            turn = FuseTurn(t),
            appear = Curve(Sat(t / .11f)),
            pull = Curve(Sat((t - .24f) / .34f)),
            melt = 1 - Curve(Sat((t - .5f) / .16f)),
            grow = Curve(Sat((t - .46f) / .16f)),
            swell = Curve(Sat((t - .62f) / (FuseBurst - .62f))),
            burst = Curve(Sat((t - FuseBurst + .015f) / .1f));

        fuseBlock ??= new MaterialPropertyBlock();
        atomBlock ??= new MaterialPropertyBlock();
        // Bei Tag genügt das Licht der Welt, nachts leuchten die Gegenstände selbst
        fuseBlock.SetFloat("_Fill", Lerp(.42f, .12f, daylight));
        atomBlock.SetFloat("_Fill", Lerp(1.1f, .55f, daylight));
        bool shadows = shadowTurn;
        shadowTurn = false; // was vor der Kamera schwebt, wirft keinen Schatten in die Welt

        forcedGlow = fuseBlock;
        float gap = Lerp(.52f * unit, 0, pull) + .1f * unit * Sin(pull * 3.1415927f); // die Fliehkraft hält kurz dagegen
        if (melt > .01f)
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                Vector3 at = new Vector3(
                    Cos(turn) * gap * side,
                    -.7f * unit * (1 - appear) + .03f * unit * Sin(clock * 2.3f + i * 2),
                    Sin(turn) * gap * side * .6f
                );
                Quaternion spin =
                    Quaternion.Euler(0, 0, 25 * side)
                    * Quaternion.AngleAxis(
                        (turn * 1.7f + .8f * fuseTime * cfg.fuseTime) * Mathf.Rad2Deg * side,
                        new Vector3(.25f * side, 1, .1f)
                    );
                FusionPart(i == 0 ? fuseA : fuseB, stage, at, spin, size * appear * melt);
            }

        forcedGlow = atomBlock;
        float whole = atom * (.42f * grow + .58f * swell) * (1 + 1.5f * burst);
        if (whole > .001f && burst < 1)
            DrawAtom(stage, whole, turn, 1 - burst);
        // Funken, die beim Drehen nach außen fliegen
        float throwing = Sat((t - .32f) * 6) * (1 - Sat((t - .9f) * 12));
        for (int i = 0; i < 22 && throwing > 0; i++)
        {
            float age = Loop(clock * (.8f + .05f * (i % 5)) + i * .271f, 1),
                angle = turn * .6f + i * 2.39996f + age * 1.6f,
                reach = unit * (.12f + (.62f + .5f * burst) * age);
            parent =
                stage
                * Matrix4x4.TRS(
                    new Vector3(
                        Cos(angle) * reach,
                        Sin(angle) * reach * .7f,
                        Sin(angle) * reach * .4f
                    ),
                    Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg),
                    Vector3.one * (.02f * unit * throwing * Sin(age * 3.1415927f))
                );
            Put(i % 3 == 0 ? "atomRed" : "atomBlue", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }

        forcedGlow = fuseBlock;
        fusePlace = stage.GetColumn(3);
        if (t >= FuseBurst)
        {
            // Springt auf die Kamera zu und federt nach
            float k = (t - FuseBurst) / (1 - FuseBurst),
                pop = 1 - Mathf.Exp(-9 * k) * Mathf.Cos(16 * k);
            var at = new Vector3(
                0,
                .3f * unit * Sin(Sat(k * 2) * 3.1415927f),
                -.12f * far * Sat(k * 5)
            );
            fusePlace = stage.MultiplyPoint3x4(at);
            DrawFusionResult(
                stage,
                at,
                Quaternion.Euler(12, (1 - Curve(Sat(k * 1.6f))) * 400 + 24 * Sin(k * 5 + fuseEnd * cfg.fuseEndTime * 1.6f), 0),
                1.6f * size * pop * (1 + .07f * Sin(Sat((fuseEnd - .6f) * 5) * 3.1415927f)) // kurzer Ruck, wenn er fertig ist
            );
        }
        forcedGlow = null;
        shadowTurn = shadows;

        // Schein hinter allem, beim Platzen ein Lichtstoß
        float flash =
            t < FuseBurst - .02f
                ? 0
                : Mathf.Exp(-14 * (t - FuseBurst + .02f)) * (flashes ? 1 : .35f);
        Vector3 behind = stage.MultiplyPoint3x4(new Vector3(0, 0, .5f * unit));
        DrawGlow(
            behind,
            unit * (1.5f + 1.3f * swell + 1.4f * flash),
            .16f * appear + .3f * pull * (1 - burst) + .6f * flash,
            Color.Lerp(new Color(1, .72f, .25f), new Color(.35f, .8f, 1), grow * (1 - burst))
        );
    }

    /// <summary>Das Ergebnis. Der Greifhaken knotet sich in der Endphase vor den Augen fertig.</summary>
    void DrawFusionResult(Matrix4x4 stage, Vector3 at, Quaternion spin, float size)
    {
        if (fuseItem != "grapple")
            return;
        if (size > .0005f)
            DrawGrappleDone(stage * Matrix4x4.TRS(at, spin, Vector3.one * (size * .5f / GrappleHalf)), KnotTied);
    }

    /// <summary>Ein Modell um seine eigene Mitte gedreht, size ist seine längste Seite in Metern.</summary>
    void FusionPart(string id, Matrix4x4 stage, Vector3 at, Quaternion spin, float size)
    {
        if (size <= .0005f || !meshes.TryGetValue(id, out Mesh mesh))
            return;
        Vector3 half = mesh.bounds.extents;
        parent =
            stage
            * Matrix4x4.TRS(at, spin, Vector3.one * (size * .5f / Max(half.x, Max(half.y, half.z))))
            * Matrix4x4.Translate(-mesh.bounds.center);
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
    }

    /// <summary>Kern aus Kugeln und drei Bahnen mit je zwei Elektronen. radius ist die äußerste Bahn.</summary>
    void DrawAtom(Matrix4x4 stage, float radius, float turn, float shown)
    {
        const int grains = 9;
        for (int i = 0; i < grains; i++)
        {
            // Gleichmäßig auf einer Kugel verteilt, die Drehung drückt sie flach
            float high = 1 - 2 * (i + .5f) / grains,
                flat = Sqrt(1 - high * high),
                angle = i * 2.39996f + turn * 1.3f;
            parent =
                stage
                * Matrix4x4.TRS(
                    new Vector3(Cos(angle) * flat, high * .85f, Sin(angle) * flat)
                        * (.15f * radius),
                    Quaternion.identity,
                    Vector3.one * (.125f * radius * shown)
                );
            Put(i % 2 == 0 ? "atomRed" : "atomBlue", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
        for (int i = 0; i < 3; i++)
        {
            Matrix4x4 orbit =
                stage
                * Matrix4x4.Rotate(
                    Quaternion.Euler(0, 0, 60 * i + turn * 9)
                        * Quaternion.Euler(-19, 0, 0)
                        * Quaternion.Euler(0, turn * 24, 0)
                );
            parent = orbit * Matrix4x4.Scale(new Vector3(radius, radius * shown, radius));
            Put("atomOrbit", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            for (int k = 0; k < 2; k++)
            {
                float angle = turn * .8f + clock * 3 + i * 2.1f + k * 3.1415927f;
                parent =
                    orbit
                    * Matrix4x4.TRS(
                        new Vector3(Cos(angle), 0, Sin(angle)) * radius,
                        Quaternion.identity,
                        Vector3.one * (.055f * radius * shown)
                    );
                Put("atomSpark", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
            }
        }
    }

    /// <summary>Kugeln und Bahn des Atoms, einmal im Code gebaut: Ihre Form ist zu einfach für eine Modelldatei.</summary>
    void BuildAtom()
    {
        if (meshes.ContainsKey("atomOrbit"))
            return;
        meshes["atomRed"] = AtomBall(new Color(.95f, .36f, .1f));
        meshes["atomBlue"] = AtomBall(new Color(.12f, .42f, .85f));
        meshes["atomSpark"] = AtomBall(new Color(1, .95f, .55f));
        const int round = 48,
            sides = 6;
        const float thin = .014f;
        var points = new Vector3[round * sides];
        var lines = new int[round * sides * 6];
        for (int i = 0; i < round; i++)
        for (int k = 0; k < sides; k++)
        {
            float a = 6.2831853f * i / round,
                b = 6.2831853f * k / sides,
                reach = 1 + thin * Mathf.Cos(b);
            points[i * sides + k] = new Vector3(
                Mathf.Cos(a) * reach,
                thin * Mathf.Sin(b),
                Mathf.Sin(a) * reach
            );
            AtomQuad(
                lines,
                (i * sides + k) * 6,
                i * sides + k,
                i * sides + (k + 1) % sides,
                (i + 1) % round * sides + k,
                (i + 1) % round * sides + (k + 1) % sides
            );
        }
        meshes["atomOrbit"] = AtomMesh("atomOrbit", points, lines, new Color(.1f, .62f, .78f));
    }

    static Mesh AtomBall(Color color)
    {
        const int rows = 8,
            round = 12;
        var points = new Vector3[(rows + 1) * round];
        var faces = new int[rows * round * 6];
        for (int i = 0; i <= rows; i++)
        for (int k = 0; k < round; k++)
        {
            float a = 3.1415927f * i / rows,
                b = 6.2831853f * k / round;
            points[i * round + k] = new Vector3(
                Mathf.Sin(a) * Mathf.Cos(b),
                Mathf.Cos(a),
                Mathf.Sin(a) * Mathf.Sin(b)
            );
            if (i < rows)
                AtomQuad(
                    faces,
                    (i * round + k) * 6,
                    i * round + k,
                    i * round + (k + 1) % round,
                    (i + 1) * round + k,
                    (i + 1) * round + (k + 1) % round
                );
        }
        return AtomMesh("atomBall", points, faces, color);
    }

    static void AtomQuad(int[] into, int at, int a, int b, int c, int d)
    {
        into[at] = a;
        into[at + 1] = b;
        into[at + 2] = c;
        into[at + 3] = c;
        into[at + 4] = b;
        into[at + 5] = d;
    }

    static Mesh AtomMesh(string name, Vector3[] points, int[] faces, Color color)
    {
        var colors = new Color[points.Length];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = color; // Alpha 1, die Werte darunter bedeuten im Shader Haut, Haar oder LED
        Mesh mesh = HoloMesh(name);
        mesh.vertices = points;
        mesh.colors = colors;
        mesh.triangles = faces;
        mesh.RecalculateBounds();
        return mesh;
    }
}

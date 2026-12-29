using UnityEngine;

// Darstellung der Nachttiere aus Fernlicht.NightCreatures.cs. Die Haltung ergibt sich in jedem Bild neu aus dem Zustand
// des Tiers, gespeichert wird hier nichts. Modelle und Drehpunkte: Blender/build_night_creatures.py.
public sealed partial class Fernlicht
{
    int creatureMaterial = 6; // Material der Tiere in Put; 6 dunkelt sie nachts zu Schattenrissen ab
    int nightGlow = -1; // Nummer des selbstleuchtenden Materials in materials
    int nightCoat = -1; // Nummer des Materials für die Körper der Nachttiere

    /// <summary>Material für Bildröhre und Blubberblasen: leuchtet nachts aus eigener Kraft.</summary>
    Material NightGlow()
    {
        if (nightGlow < 0)
            nightGlow = LitMaterial(1.7f);
        return materials[nightGlow];
    }

    /// <summary>Hängt ein Material mit eigenem Licht (fill) an materials an und liefert seine Nummer.</summary>
    int LitMaterial(float fill)
    {
        int index = materials.Length;
        System.Array.Resize(ref materials, index + 1);
        materials[index] = new Material(materials[0]) { enableInstancing = true };
        materials[index].SetFloat("_Fill", fill);
        return index;
    }

    /// <summary>Höhe des Warnzeichens über einem Nachttier.</summary>
    float NightSignHeight(Animal e) =>
        e.kind == KindOwl ? 2.45f + OwlHeight(e)
        : e.kind == KindSnail ? 3.1f
        : e.kind == KindYeti ? 3.35f
        : 3.05f;

    void DrawNightCreature(Animal e, Pose p, float sink)
    {
        // Diese Tiere sieht man nur nachts, deshalb bleiben ihre Farben erkennbar
        if (nightCoat < 0)
            nightCoat = LitMaterial(.16f);
        creatureMaterial = nightCoat;
        switch (e.kind)
        {
            case KindOwl:
                DrawOwl(e, p, sink);
                break;
            case KindSnail:
                DrawSnail(e, p, sink);
                break;
            case KindYeti:
                DrawYeti(e, p, sink);
                break;
            case KindSquid:
                DrawSquid(e, p, sink);
                break;
        }
        creatureMaterial = 6;
    }

    /// <summary>Stellt ein Nachttier auf den Boden: wie Stand, dazu Schräglage in der Kurve.</summary>
    void NightStand(
        Animal e,
        Pose p,
        float lift,
        float halfWidth,
        float lean,
        float sink,
        float size
    )
    {
        float rattle = e.night.shown < 1 ? .05f * Sin(clock * 43) : 0;
        Root(
            e.x,
            e.y + lift + halfWidth * p.fallen * size - sink,
            e.z,
            e.dir,
            e.slope * (1 - p.fallen),
            1.45f * p.fallen + lean + rattle + .09f * p.recoil * Sin(clock * 47),
            size
        );
    }

    /// <summary>Anteil des laufenden Abschnitts, 0 außerhalb davon.</summary>
    float PhasePart(NightState n, int phase) =>
        n.phase == phase ? Sat(n.time / Max(.01f, n.span)) : 0;

    /// <summary>Zeichnet ein Teil, das von from bis to gestreckt wird. Das Modell zeigt nach -y und ist length lang.</summary>
    void Stretch(string id, Vector3 from, Vector3 to, float length, float thick)
    {
        Vector3 way = to - from;
        float span = way.magnitude;
        if (span < .001f)
            return;
        Matrix4x4 before = parent;
        parent =
            parent
            * Matrix4x4.TRS(
                from,
                Quaternion.FromToRotation(Vector3.down, way),
                new Vector3(thick, span / length, thick)
            );
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = before;
    }

    // ------------------------------------------------------------------ Eule

    void DrawOwl(Animal e, Pose p, float sink)
    {
        NightState n = e.night;
        float windup = PhasePart(n, NightWindup);
        float pull = n.phase == NightWindup ? Curve(Sat(windup * 1.5f)) : 0;
        bool kicking = n.phase == NightStrike || n.phase == NightReturn;
        float kick = kicking ? Sat(n.reach / 1.2f) : 0;
        float air = Sat(n.hopSize) * (1 - p.fallen), // 1 = auf Flughöhe
            drift = Sat(n.speed.magnitude / 4) * (1 - pull) * (1 - kick);
        NightStand(e, p, 0, .4f, 0, sink, .95f);
        Matrix4x4 ground = parent;
        float height =
            1.22f
            + OwlHeight(e) / .95f * (1 - p.fallen)
            - .16f * pull
            + .05f * Sin(clock * 2.1f) * (1 - p.fallen)
            - .49f * p.fallen;
        float back = -.28f * pull + .1f * kick;
        // Zum Vorwärtsfliegen kippt sie wie ein Hubschrauber nach vorne
        float tilt = -.42f * pull - .34f * kick + .34f * drift - .25f * p.recoil;
        Matrix4x4 trunk = Matrix4x4.TRS(
            new Vector3(0, height, back),
            Rotation(0, tilt, n.lean + .05f * Sin(clock * 1.7f)),
            Vector3.one
        );
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hip = trunk.MultiplyPoint3x4(new Vector3(.19f * s, -.45f, .03f));
            // Die Gummibeine baumeln im Flug, am Boden stehen sie
            Vector3 hang =
                hip + new Vector3(.04f * s, -.62f, -.34f * drift + .06f * Sin(clock * 2.6f + s));
            var ankle = Vector3.Lerp(new Vector3(.23f * s, .16f, .06f), hang, Sat(air * 4));
            float footTilt = (.5f + .5f * drift) * Sat(air * 4);
            Vector3 bow = Vector3.zero;
            if (s == (int)n.side && pull > 0)
            {
                // Wie eine Schleuder: Das Bein wird nach hinten gespannt und zittert unter dem Zug
                float strain = .03f * Sin(clock * 55) * Sat(windup * 2 - .7f);
                ankle = Vector3.Lerp(ankle, new Vector3(.26f * s + strain, .72f, -1.05f), pull);
                footTilt = .9f * pull;
            }
            else if (s == (int)n.side && kicking)
            {
                float reach = n.reach / .95f;
                ankle = Vector3.Lerp(
                    ankle,
                    new Vector3(.08f * s, 1.02f, Max(.35f, reach - .15f)),
                    kick
                );
                footTilt = -1.5f * kick;
                if (n.phase == NightReturn)
                    bow =
                        new Vector3(.16f * Sin(n.time * 46), -.22f * Cos(n.time * 38), 0)
                        * Min(1, reach * .6f);
            }
            RubberLeg(hip, ankle, bow);
            Put("owlFoot", ankle.x, ankle.y, ankle.z, .16f * s, footTilt, 0, s, 1, 1, true);
        }
        parent = ground * trunk;
        Put("owlBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Matrix4x4 body = parent;
        // Vier Hubpropeller tragen sie. Benachbarte drehen gegeneinander, besiegt laufen sie aus
        Put("owlFrame", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        float whirl = clock * 31 * (1 - .92f * p.fallen);
        for (int s = -1; s <= 1; s += 2)
        for (int end = -1; end <= 1; end += 2)
            Put("owlBlade", .78f * s, .2f, .52f * end, whirl * s * end + s, 0, 0, 1, 1, 1, true);
        parent = body;
        // Eulen drehen ruckartig den Kopf, beim Angriff starrt sie geradeaus
        float glance = Sin(Mathf.Floor(p.time * .8f) * 2.4f) * 1.1f * (1 - p.angry) * p.still;
        Joint(
            "owlHead",
            0,
            .43f,
            .04f,
            glance,
            -tilt * .8f + .1f * p.angry + .5f * p.fallen,
            .28f * Sin(p.time * 1.3f) * p.still * (1 - pull)
                + .12f * Sin(clock * 38) * pull * windup
        );
        Eyes(p, .215f, .41f, .165f);
        parent = body;
    }

    /// <summary>Dehnbares Bein: ein Bogen aus kurzen Stücken, beim Strecken wird es dünner.</summary>
    void RubberLeg(Vector3 hip, Vector3 ankle, Vector3 bow)
    {
        float length = (ankle - hip).magnitude;
        int pieces = Mathf.Clamp(Mathf.CeilToInt(length / .6f), 1, 8);
        float thick = Mathf.Clamp(1.35f - .1f * length, .85f, 1.3f);
        Vector3 from = hip;
        for (int k = 1; k <= pieces; k++)
        {
            float t = k / (float)pieces;
            Vector3 to = Vector3.Lerp(hip, ankle, t) + bow * (4 * t * (1 - t));
            Stretch("owlLeg", from, to, 1, thick);
            from = to;
        }
    }

    // ------------------------------------------------------------------ Riesenschnecke

    void DrawSnail(Animal e, Pose p, float sink)
    {
        NightState n = e.night;
        float windup = n.phase == NightWindup ? Curve(Sat(PhasePart(n, NightWindup) * 1.6f)) : 0;
        float charge = n.phase == NightStrike ? 1 : 0;
        float gear = 1 - 2 * n.back; // im Rückwärtsgang nickt sie andersherum
        float buzz = Sat(Abs(n.spinRate) / 30);
        float hit = Sat(n.jolt * 3);
        NightStand(e, p, 0, .7f, 0, sink, .88f);
        Matrix4x4 ground = parent;
        // Ein Stoß hebt die Schnecke kurz an: Sie rollt über das Hindernis
        float bump = .22f * Sin(Sat(n.jolt * 2.5f) * 3.14159f);
        for (int s = -1; s <= 1; s += 2)
            DrawTrack(
                s,
                s < 0 ? n.tread.x : n.tread.y,
                .4f * bump + .012f * Sin(clock * 61 + s) * buzz
            );
        // Der Aufbau federt: Heck runter beim Gasgeben, Schräglage im Drift
        float nose =
            -.09f * windup * gear - .05f * charge * gear + .14f * hit + .015f * Sin(p.step * .8f) * p.pace;
        parent =
            ground
            * Matrix4x4.TRS(
                new Vector3(
                    0,
                    .5f + bump * .8f + .014f * Sin(clock * 53) * buzz + .012f * Sin(p.time * 2),
                    -.16f * windup * gear
                ),
                Rotation(0, nose, n.lean),
                Vector3.one
            );
        Put("snailBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Matrix4x4 body = parent;
        Put("snailShell", 0, .32f, -.25f, 0, -.06f * charge, -.5f * n.lean, 1, 1, 1, true);
        // Kopf: eingezogen beim Ausholen, vorgestreckt beim Überrollen
        Joint(
            "snailHead",
            0,
            .46f,
            1.22f - .14f * windup + .1f * charge,
            n.steer * .8f
                + .3f * Sin(p.time * .8f) * p.still * (1 - p.angry)
                + 1.15f * Curve(n.back), // Schulterblick
            .2f * windup
                - .08f * charge
                + .4f * hit
                + .1f * Sin(p.time * 1.4f) * p.still
                + .6f * p.fallen,
            -n.lean
        );
        Matrix4x4 head = parent;
        for (int s = -1; s <= 1; s += 2)
        {
            float sway = .14f * Sin(p.time * 2.1f + s) * (1 - charge);
            Joint(
                "snailEye",
                .17f * s,
                .34f,
                .16f,
                .12f * s,
                .5f * windup
                    - .55f * charge * Sat(n.speed.magnitude / 9)
                    + sway
                    + .9f * p.fallen
                    + .5f * hit,
                (-.26f - .1f * p.angry) * s + .5f * sway
            );
            if (p.night * (1 - p.fallen) > .03f)
                AnimalEyes(.66f, .2f, .035f, p.night * (1 - p.fallen));
            parent = head;
        }
        parent = body;
    }

    const float TrackRadius = .4f, // Halbmesser der Kette an den Umlenkrollen, Maße passend zu Blender
        TrackHalf = .86f, // Abstand der Umlenkrollen von der Mitte
        TrackSide = .84f; // Abstand der Ketten von der Mitte
    const int TrackLinks = 26;

    /// <summary>Kettenlaufwerk einer Seite. run ist der gelaufene Weg der Kette in Metern.</summary>
    void DrawTrack(int side, float run, float lift)
    {
        const float line = 2 * TrackHalf,
            bend = 3.1415927f * TrackRadius,
            around = 2 * (line + bend);
        float middle = TrackRadius + .075f + lift;
        Put("snailRig", TrackSide * side, middle, 0, 0, 0, 0, side, 1, 1, true);
        for (int end = -1; end <= 1; end += 2)
            Put(
                "snailGear",
                TrackSide * side,
                middle,
                TrackHalf * end,
                0,
                run / TrackRadius,
                0,
                side,
                1,
                1,
                true
            );
        // Die Glieder laufen unten nach hinten und oben nach vorne, solange die Schnecke vorwärts fährt
        for (int i = 0; i < TrackLinks; i++)
        {
            float at = Mathf.Repeat(run + i * around / TrackLinks, around),
                y,
                z,
                tilt;
            if (at < line) // oben nach vorne
                (y, z, tilt) = (TrackRadius, at - TrackHalf, 0);
            else if (at < line + bend)
            {
                tilt = (at - line) / TrackRadius;
                (y, z) = (TrackRadius * Cos(tilt), TrackHalf + TrackRadius * Sin(tilt));
            }
            else if (at < 2 * line + bend) // unten nach hinten
                (y, z, tilt) = (-TrackRadius, TrackHalf - (at - line - bend), 3.1415927f);
            else
            {
                tilt = 3.1415927f + (at - 2 * line - bend) / TrackRadius;
                (y, z) = (TrackRadius * Cos(tilt), -TrackHalf + TrackRadius * Sin(tilt));
            }
            Put("snailLink", TrackSide * side, middle + y, z, 0, tilt, 0, 1, 1, 1, true);
        }
    }

    /// <summary>Höhe der Eule über ihrem Platz am Boden.</summary>
    float OwlHeight(Animal e) =>
        e.kind == KindOwl ? cfg.owlFly * e.night.hopSize * e.night.shown : 0;

    // ------------------------------------------------------------------ Jeti

    void DrawYeti(Animal e, Pose p, float sink)
    {
        NightState n = e.night;
        float windup = PhasePart(n, NightWindup);
        float raise = n.phase == NightWindup ? Curve(Sat(windup * 1.7f)) : 0;
        float strike = n.phase == NightStrike ? Curve(Sat(n.time * 7)) : 0;
        float back = PhasePart(n, NightReturn);
        if (n.phase == NightReturn)
            strike = 1 - Curve(Sat(back * 1.6f));
        float fight = Max(raise, strike);
        float laugh = Sat(n.laugh * 3) * Sat((1.9f - n.laugh) * 5);
        float giggle = laugh * Abs(Sin(clock * 13));
        float hover = (.42f + .05f * Sin(p.time * 2.3f)) * (1 - p.fallen);
        NightStand(e, p, hover, .5f, n.lean, sink, .85f);
        Matrix4x4 ground = parent;
        // Brett: beim Ausholen steigt die Spitze
        Put("yetiBoard", 0, 0, 0, 0, -.12f * raise + .05f * strike, 0, 1, 1, 1, true);
        // Er steht quer auf dem Brett und dreht sich zum Angriff nach vorne
        float stance = Lerp(1.05f, .2f, fight) * (1 - laugh);
        float crouch = .16f + .1f * p.pace + .1f * raise + .14f * strike + .05f * giggle;
        Quaternion hips = Rotation(stance, 0, 0);
        var pelvis = new Vector3(0, 1.06f - crouch, -.05f);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hip = pelvis + hips * new Vector3(.2f * s, -.06f, 0);
            Vector3 foot = Vector3.Lerp(
                new Vector3(.04f * s, .12f, -.46f * s),
                new Vector3(.17f * s, .12f, -.3f * s),
                fight
            );
            Vector3 knee = hips * new Vector3(.5f * s, 0, 1);
            Reach("yetiThigh", "yetiShin", hip, foot, .46f, .44f, knee, knee, s, false);
        }
        float bend =
            .16f + .1f * p.pace - .3f * raise + .16f * strike - .22f * laugh - .25f * p.recoil;
        parent =
            ground
            * Matrix4x4.TRS(
                pelvis,
                hips * Rotation(0, bend, -.5f * n.lean + .03f * Sin(p.time * 1.4f)),
                Vector3.one
            );
        Matrix4x4 body = parent;
        Put("yetiBody", 0, .03f * giggle, 0, 0, 0, 0, 1, 1, 1, true);
        for (int s = -1; s <= 1; s += 2)
        {
            var shoulder = new Vector3(.55f * s, .98f, 0);
            // Beim Gleiten hält er mit den Armen die Balance
            var rest = new Vector3(
                (1.05f + .1f * Sin(p.time * 1.6f + s)) * s,
                .52f + .16f * Sin(p.time * 1.9f + 2 * s) - .5f * s * n.lean,
                .28f
            );
            var high = new Vector3(.86f * s, 1.92f + .05f * Sin(clock * 31 + s), .28f);
            var front = new Vector3(.46f * s, 1.45f, 1.08f);
            var belly = new Vector3(.3f * s, .3f, .52f);
            Vector3 hand = Vector3.Lerp(rest, high, raise);
            hand = Vector3.Lerp(hand, front, strike);
            hand = Vector3.Lerp(hand, belly, laugh);
            hand = Vector3.Lerp(hand, new Vector3(.9f * s, .3f, .5f), p.fallen);
            Vector3 way = Vector3.ClampMagnitude(hand - shoulder, 1.19f);
            hand = shoulder + way;
            Reach(
                "yetiArm",
                "yetiFore",
                shoulder,
                hand,
                .62f,
                .58f,
                new Vector3(.7f * s, -.8f, -.4f),
                Vector3.forward,
                s,
                false
            );
            // Sägehand: Die Pranke dreht sich um ihre eigene Achse, darüber liegt ein gezackter Lichtring
            float saw = Sat((Abs(n.spinRate) - 3) / 16);
            Vector3 axis = Vector3
                .Lerp(-way.normalized, new Vector3(.75f * s, .55f, .3f), Max(saw, fight))
                .normalized;
            Matrix4x4 blade =
                body
                * Matrix4x4.TRS(
                    hand + way.normalized * .1f,
                    Quaternion.FromToRotation(Vector3.up, axis),
                    Vector3.one * Lerp(1, 1.12f * cfg.yetiSawSize, saw)
                );
            parent = blade * Matrix4x4.Rotate(Rotation(n.spin * s, 0, 0));
            Put("yetiHand", 0, 0, 0, 0, 0, 0, s, 1, 1, true);
            if (saw > .15f)
            {
                parent = blade * Matrix4x4.Rotate(Rotation(-n.spin * .37f * s, 0, 0));
                DrawGlowing("yetiSpin", Mathf.Lerp(.5f, 1.02f, saw));
            }
            parent = body;
        }
        // Blick zur Figur, gegen die Querstellung des Körpers
        Joint(
            "yetiHead",
            0,
            1.16f + .03f * giggle,
            .08f,
            -stance * .92f + .3f * Sin(p.time * .7f) * p.still * (1 - p.angry),
            -bend * .8f - .1f * raise - .4f * laugh + .12f * giggle + .5f * p.fallen,
            .1f * Sin(p.time * 1.1f) * (1 - fight)
        );
        float bite =
            .1f + .1f * p.angry + .5f * raise + .42f * strike + .55f * giggle + .3f * p.fallen;
        Part("yetiJaw", 0, .02f, .15f, bite, 0);
        Eyes(p, .19f, .41f, .125f);
        parent = body;
    }

    /// <summary>Zeichnet ein selbstleuchtendes Teil am Bezugspunkt.</summary>
    void DrawGlowing(string id, float size = 1)
    {
        if (meshes.TryGetValue(id, out Mesh mesh))
            Graphics.DrawMesh(
                mesh,
                parent * Matrix4x4.Scale(Vector3.one * size),
                NightGlow(),
                0,
                viewCamera,
                0,
                null,
                UnityEngine.Rendering.ShadowCastingMode.Off,
                false,
                null,
                UnityEngine.Rendering.LightProbeUsage.Off,
                null
            );
    }

    // ------------------------------------------------------------------ Königstintenfisch

    static readonly string[] SquidFaces =
    {
        "squidFace0",
        "squidFace1",
        "squidFace2",
        "squidFace3",
        "squidFace4",
        "squidFace5",
        "squidFace6",
        "squidFace7",
        "squidFace8",
        "squidFace9",
        "squidFace10",
        "squidFace11",
    };

    /// <summary>Bild der Bildröhre: ruhig, blinzelnd, wütend, zaubernd oder gestört.</summary>
    string SquidFace(Animal e, Pose p)
    {
        if (p.fallen > 0 || e.flash > 0)
            return SquidFaces[11];
        if (e == bananaGiver) // friedlich, mit ruhigem Blinzeln
            return Loop(p.time, 2.6f) < .3f ? SquidFaces[4] : SquidFaces[Whole(p.time * 3) % 4];
        if (e.night.phase == NightStrike || e.night.phase == NightWindup && e.night.time > .35f)
            return SquidFaces[9 + Whole(clock * 9) % 2];
        if (e.angry)
            return SquidFaces[5 + Whole(clock * 8) % 4];
        return Loop(p.time, 3.7f) < .16f
            ? SquidFaces[4]
            : SquidFaces[Whole(Loop(p.time, 100) * 5) % 4];
    }

    const float SquidSize = .9f;

    void DrawSquid(Animal e, Pose p, float sink)
    {
        NightState n = e.night;
        float raise =
            n.phase == NightWindup ? Curve(Sat(n.time * 3))
            : n.phase == NightStrike ? 1
            : n.phase == NightReturn ? 1 - Curve(PhasePart(n, NightReturn))
            : 0;
        float sweep = n.phase == NightStrike ? SquidSweep(n.time) : 0;
        float air = HopAir(n.hop) * n.hopSize;
        float rising = n.hop > .3f && n.hop < .65f ? n.hopSize : 0;
        float squat = n.hop < .3f ? Sin(n.hop / .3f * 3.14159f) * n.hopSize : 0;
        const float size = SquidSize;
        float kneel = KneelOf(e);
        NightStand(e, p, .85f * air, .45f, 0, sink, size);
        Matrix4x4 ground = parent;
        // Gummiweich: gestaucht beim Ducken, gestreckt beim Absprung
        float tall =
            1
            - .2f * squat
            + .12f * rising * air
            + .025f * Sin(p.time * 2.2f) * p.still
            + .06f * raise
            - .06f * kneel;
        float bell = .5f - .2f * squat + .06f * raise - .24f * kneel;
        float bow = .16f * air - .12f * raise - .3f * p.recoil + .3f * kneel;
        for (int k = 0; k < 7; k++)
        {
            // Sieben Arme am Boden, der achte hält das Zepter
            float around = (k + .5f) * .8976f + .45f;
            float curl = .1f * Sin(p.time * 2.4f + k * 1.7f);
            float down = Lerp(.62f - .75f * squat, 1.2f, air) + curl * .5f;
            float fold = Lerp(-.5f + .65f * squat, -.55f * rising + .2f, air) - curl;
            if (kneel > 0)
            {
                if (k == 6)
                    continue; // der vorderste Arm hält mit der Banane, siehe DrawGiftArms
                // Vorne knicken zwei Arme zu Knien ein, die übrigen legen sich flach auf den Boden
                bool knee = k == 0 || k == 5;
                down = Lerp(down, knee ? -.12f : .2f, kneel);
                fold = Lerp(fold, knee ? 2.35f : .06f, kneel);
            }
            Joint(
                "squidArm",
                .36f * Sin(around),
                bell + .02f,
                .36f * Cos(around),
                around + .3f * curl,
                down,
                0,
                1.05f
            );
            Joint("squidTip", 0, 0, .4f, curl * 1.6f, fold, 0);
            parent = ground;
        }
        parent =
            ground
            * Matrix4x4.TRS(
                new Vector3(0, bell, 0),
                Rotation(0, bow, .05f * Sin(p.time * 1.8f)),
                new Vector3(1 / Sqrt(tall), tall, 1 / Sqrt(tall))
            );
        Put("squidBody", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Vector3 neck = parent.MultiplyPoint3x4(new Vector3(0, .92f, 0));

        // Zepter samt Arm. Der Blasring liegt beim Zaubern genau dort, wo die Blasen entstehen (SquidWand)
        parent = ground;
        Vector3 wand = WandAt(sweep) / size;
        Vector3 lean = new Vector3(.3f * sweep, 1, .25f).normalized;
        Vector3 calm = new Vector3(.66f, 1.02f + .3f * air - .15f * squat, .42f);
        Vector3 grip = Vector3.Lerp(calm, wand - lean * .94f, raise);
        Vector3 up = Vector3.Slerp(new Vector3(.16f, 1, .06f).normalized, lean, raise);
        // Beim Knien liegt das Zepter neben ihm auf dem Boden
        Vector3 held = grip;
        grip = Vector3.Lerp(grip, new Vector3(.98f, .1f, .1f), kneel);
        up = Vector3.Slerp(up, new Vector3(.22f, .06f, 1).normalized, kneel);
        parent =
            ground * Matrix4x4.TRS(grip, Quaternion.FromToRotation(Vector3.up, up), Vector3.one);
        Put("squidScepter", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = ground;
        if (kneel > 0)
            DrawGiftArms(
                e,
                ground,
                bell,
                Vector3.Lerp(held, new Vector3(.62f, .3f, .7f), kneel),
                Vector3.Lerp(new Vector3(0, .08f, 1), new Vector3(-.62f, .3f, .7f), kneel)
            );
        else
        {
            var shoulder = new Vector3(.33f, bell + .32f, .16f);
            Vector3 elbow = Vector3.Lerp(shoulder, grip, .5f) + new Vector3(.24f, -.2f, .05f);
            TentaclePart("squidArm", shoulder, elbow, .42f);
            TentaclePart("squidTip", elbow, grip, .4f);
        }

        // Monitor: schaukelt nach, beim Zaubern wackelt er im Takt
        parent = Matrix4x4.TRS(
            neck,
            Rotation(e.dir, e.slope * (1 - p.fallen) + bow * .4f, 1.45f * p.fallen)
                * Rotation(
                    .28f * Sin(p.time * .9f) * p.still * (1 - p.angry) * (1 - raise),
                    -.1f * raise + .16f * squat - .12f * rising + .16f * kneel,
                    .06f * Sin(p.time * 1.8f + .8f)
                        + .12f * sweep
                        + .16f * p.recoil * Sin(clock * 50)
                ),
            Vector3.one * size
        );
        Put("squidMonitor", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        DrawGlowing(SquidFace(e, p));
        parent = ground;
    }

    /// <summary>Fangarmstück, dessen Modell nach +z zeigt, von from bis to gestreckt.</summary>
    void TentaclePart(string id, Vector3 from, Vector3 to, float length)
    {
        Vector3 way = to - from;
        Matrix4x4 before = parent;
        parent =
            parent
            * Matrix4x4.TRS(
                from,
                Quaternion.LookRotation(way),
                new Vector3(1, 1, way.magnitude / length)
            );
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = before;
    }
}

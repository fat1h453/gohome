using System.Collections.Generic;
using UnityEngine;

// Glühwürmchen am schwebenden Terminal des Erfinder-Affen. Jedes Tier behält immer seine eigene Farbe: Die Träger halten
// den Monitor an Fäden, unter jedem Teilebild sitzt ein rotes (Teil fehlt) oder grünes (Teil ist da). Wechselt der
// Stand, fliegt das rote Tier davon und ein grünes nimmt seinen Platz ein. Die übrigen warten neben dem Monitor.
// Modelle: Blender/build_glow_bug.py, ein Körper ist dort 1 lang. Regler: Debug-Seite "Workshop Air".
public sealed partial class Fernlicht
{
    static readonly Color BugRed = new Color(1, .16f, .1f),
        BugGreen = new Color(.3f, 1, .22f);

    /// <summary>Farben der Träger. Rot und Grün bleiben den Marken vorbehalten.</summary>
    static readonly Color[] CarrierColors =
    {
        new Color(1f, .58f, .15f),
        new Color(.28f, .73f, 1f),
        new Color(.96f, .36f, .69f),
        new Color(1f, .9f, .3f),
        new Color(.62f, .42f, 1f),
        new Color(.25f, .95f, .85f),
        new Color(1f, .74f, .55f),
        new Color(.35f, .45f, 1f),
        new Color(.9f, .5f, 1f),
        new Color(.8f, .95f, 1f),
        new Color(1f, .8f, .1f),
        new Color(.55f, .85f, .95f),
    };

    const float BugLength = .125f; // Körperlänge eines Trägers (m)
    static readonly Vector3 BugHinge = new Vector3(.085f, .078f, .085f), // Gelenk des rechten Flügels
        BugLamp = new Vector3(0, -.072f, -.351f), // Mitte der Laterne
        BugBelly = new Vector3(0, -.1f, .15f); // hier hängt der Faden

    readonly float[] redSeat = new float[PartKinds]; // 1 = das rote Tier sitzt unter dem Teilebild
    readonly float[] greenSeat = new float[PartKinds];
    readonly float[] seatPlace = new float[PartKinds];
    bool bugsSettled; // beim ersten Bild sitzen alle schon richtig
    float bugClock;
    MaterialPropertyBlock lampBlock;
    readonly Dictionary<(string, Color), Mesh> tintedCopies = new Dictionary<(string, Color), Mesh>();

    /// <summary>Kopie eines weißen Modells in einer festen Farbe. Das Modell muss in Repainted stehen.</summary>
    Mesh TintedCopy(string id, Color tint)
    {
        if (tintedCopies.TryGetValue((id, tint), out Mesh copy) && copy != null)
            return copy;
        if (!meshes.TryGetValue(id, out Mesh plain))
            return null;
        Color32[] colors = plain.colors32;
        for (int i = 0; i < colors.Length; i++)
        {
            Color c = colors[i];
            colors[i] = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);
        }
        copy = Instantiate(plain);
        copy.name = id + "Tinted";
        copy.colors32 = colors;
        return tintedCopies[(id, tint)] = copy;
    }

    /// <summary>Selbstleuchtendes Teil am Bezugspunkt in eigener Farbe. light ist seine Helligkeit.</summary>
    void DrawTinted(string id, Color tint, float light)
    {
        Mesh mesh = TintedCopy(id, tint);
        if (mesh == null)
            return;
        lampBlock ??= new MaterialPropertyBlock();
        lampBlock.SetFloat("_Fill", light);
        Graphics.DrawMesh(
            mesh,
            parent,
            NightGlow(),
            0,
            viewCamera,
            0,
            lampBlock,
            UnityEngine.Rendering.ShadowCastingMode.Off,
            false,
            null,
            UnityEngine.Rendering.LightProbeUsage.Off,
            null
        );
    }

    /// <summary>
    /// Leuchten eines echten Glühwürmchens: Es glimmt schnell auf und klingt langsam ab. Ohne Blitzlichter bleibt es ruhig.
    /// </summary>
    float BugPulse(float shift)
    {
        if (!flashes)
            return .8f;
        float part = Mathf.Repeat(clock * cfg.flyPulse + shift, 1);
        return .3f + .7f * Curve(Sat(part / .16f)) * (1 - Curve(Sat((part - .3f) / .6f)));
    }

    /// <summary>Zeichnet ein Tier: Körper, schwirrende Flügel und die Laterne in seiner Farbe.</summary>
    void DrawGlowBug(Vector3 at, Quaternion turn, float size, Color tint, float light, float shift)
    {
        Matrix4x4 body = Matrix4x4.TRS(at, turn, Vector3.one * size);
        parent = body;
        Put("glowBug", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        float beat = (clock * cfg.flyBeat + shift) * 6.2831853f,
            flap = -.08f + .75f * Sin(beat); // weiter ausgeholt schnitte er Deckflügel oder Beine
        for (int s = -1; s <= 1; s += 2)
            Put(
                "glowBugWing",
                BugHinge.x * s,
                BugHinge.y,
                BugHinge.z,
                0,
                .25f * Cos(beat),
                s * flap,
                s,
                1,
                1,
                true
            );
        parent = body;
        DrawTinted("glowBugLamp", tint, .35f + 1.7f * light);
        Vector3 lamp = body.MultiplyPoint3x4(BugLamp);
        DrawGlow(lamp, 2.6f * size, .75f * light * cfg.flyGlow, tint);
        DrawGlow(lamp, .95f * size, .8f * light * cfg.flyGlow, Color.Lerp(tint, Color.white, .35f));
    }

    /// <summary>Glühwürmchen halten den Monitor an dünnen Fäden. Beine hat er keine.</summary>
    void DrawCarriers(Matrix4x4 screen)
    {
        int count = Mathf.Max(2, Whole(cfg.flyCount));
        BeginBright();
        for (int i = 0; i < count; i++)
        {
            float part = 2f * i / (count - 1) - 1,
                own = clock * (1.3f + .2f * (i % 3)) + i * 2.1f;
            Vector3 knot = screen.MultiplyPoint3x4(new Vector3(.62f * part, .36f, 0)),
                at =
                    screen.MultiplyPoint3x4(
                        new Vector3(.86f * part, .82f - .2f * part * part, .07f * (i % 2 * 2 - 1))
                    ) + new Vector3(.05f * Sin(own * 1.7f), .05f * Sin(own * 2.3f), .06f * Cos(own));
            // Jeder zieht schräg nach außen oben und schaut dabei in seine Richtung
            Quaternion turn =
                screen.rotation
                * Rotation(1.1f * part + .5f * Sin(own * .6f) + .3f * i, -.5f + .15f * Sin(own), .2f * Sin(own * 1.4f));
            float size = BugLength * cfg.flySize;
            Vector3 belly = at + turn * (BugBelly * size);
            Beam(knot.x, knot.y, knot.z, belly.x, belly.y, belly.z, .003f);
            DrawGlowBug(at, turn, size, CarrierColors[i % CarrierColors.Length], BugPulse(i * .37f), i * .29f);
        }
        EndBright();
    }

    /// <summary>Das Teil ist abgegeben, unter seinem Bild gehört ein grünes Tier hin.</summary>
    bool MarkDone(int i) => craft == CraftDone || HasPart(i) || craft == CraftBeak && i != PartBeak;

    /// <summary>Waagerechter Platz eines Teilebilds auf dem Monitor.</summary>
    static float MarkPlace(int i, int count) => (i - .5f * (count - 1)) * (count > 3 ? .2f : .26f);

    /// <summary>
    /// Rote und grüne Tiere unter den Teilebildern. Getauscht wird erst, wenn die Figur nah genug ist (near), damit sie es sieht.
    /// </summary>
    void DrawMarkBugs(Matrix4x4 screen, int count, bool near)
    {
        float dt = Mathf.Clamp(clock - bugClock, 0, .1f),
            step = bugsSettled ? (near ? dt / Max(.1f, cfg.bugSwap) : 0) : 1;
        bugClock = clock;
        BeginBright();
        for (int i = 0; i < PartKinds; i++)
        {
            bool shown = i < count,
                done = shown && MarkDone(i);
            if (shown)
                seatPlace[i] = bugsSettled
                    ? Mathf.MoveTowards(seatPlace[i], MarkPlace(i, count), dt * .5f)
                    : MarkPlace(i, count);
            // Das neue Tier startet, sobald das alte den Platz halb verlassen hat
            redSeat[i] = Mathf.MoveTowards(
                redSeat[i],
                shown && !done && greenSeat[i] < .5f ? 1 : 0,
                step
            );
            greenSeat[i] = Mathf.MoveTowards(greenSeat[i], done && redSeat[i] < .5f ? 1 : 0, step);
            DrawMarkBug(screen, i, false, redSeat[i]);
            DrawMarkBug(screen, i, true, greenSeat[i]);
        }
        EndBright();
        bugsSettled = true;
    }

    /// <summary>Ein Tier zwischen seinem Warteplatz neben dem Monitor (0) und dem Platz unter dem Teilebild (1).</summary>
    void DrawMarkBug(Matrix4x4 screen, int i, bool green, float seated)
    {
        float side = green ? -1 : 1,
            q = Curve(seated),
            air = Sin(seated * 3.1415927f),
            own = clock * (1.1f + .13f * i) + i * 2.3f + (green ? 1.7f : 0),
            free = 1 - q;
        // Die Wartenden kreisen gemächlich neben dem Monitor, Rot und Grün auf getrennten Seiten
        var wait = new Vector3(
            side * (.74f + .09f * (i % 2)) + .05f * Sin(own),
            -.3f + .17f * i + .04f * Sin(own * 1.7f),
            .08f + .07f * Cos(own)
        );
        var seat = new Vector3(seatPlace[i], -.185f, .055f);
        Vector3 local = Vector3.Lerp(wait, seat, q);
        // Im Bogen nach vorne um den Rahmen herum, dabei taumelt es etwas
        local += new Vector3(.03f * Sin(own * 7), .1f + .03f * Sin(own * 5), .26f) * air;
        local += new Vector3(.004f * Sin(own * 3), .006f * Sin(own * 4.1f), 0) * q;
        // Am Platz hängt es mit dem Kopf nach oben und zeigt der Figur seine Laterne
        Quaternion perched =
                Quaternion.LookRotation(Vector3.up, Vector3.back)
                * Rotation(.12f * Sin(own * .8f), .12f + .04f * Sin(own * 2), 0),
            roaming = Rotation(own * .9f + (green ? 0 : 3.14f), -.3f + .1f * Sin(own * 1.3f), .15f * Sin(own * 2)),
            flying = Rotation(-side * (green ? 1.2f : -1.2f) * 1.1f, -.4f, .2f * Sin(own * 6));
        Quaternion turn = Quaternion.Slerp(Quaternion.Slerp(roaming, flying, air), perched, q * q);
        float light = green
            ? Lerp(.35f * BugPulse(i * .23f), 1.15f, q)
            : Lerp(.35f * BugPulse(i * .23f + .5f), .35f + .85f * BugPulse(i * .13f), q);
        float size = BugLength * .8f * cfg.bugMark * (.8f + .2f * free + .1f * air);
        Vector3 at = screen.MultiplyPoint3x4(local);
        DrawGlowBug(at, screen.rotation * turn, size * screen.lossyScale.x, green ? BugGreen : BugRed, light, i * .31f);
    }
}

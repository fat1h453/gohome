using UnityEngine;

// Apothekerstand im Burghof: Ein Rabe mit Monokel und Kittel mischt hinter dem Tresen. Neben dem Stand steht sein
// besonderer Atmungskanister, gebaut wie ein Kernreaktor. Er trägt Farben und Leuchten der anderen Kanister, wackelt,
// zischt, dampft aus drei Rohren und heilt sehr schnell. Modelle: Blender/build_tale_models.py. Debug-Seite Knights.
public sealed partial class Fernlicht
{
    static readonly Vector3 StallSpot = new Vector3(13, 0, -7.4f); // Mitte des Stands, der Tresen zeigt zum Hof (+z)
    static readonly Vector3 ReactorSpot = new Vector3(10.2f, 0, -5.2f);
    static readonly Vector3[] ReactorPipes =
    {
        new Vector3(.62f, 1.52f, 0),
        new Vector3(-.62f, 1.52f, 0),
        new Vector3(0, 1.3f, -.62f),
        new Vector3(0, 1.66f, 0),
    };

    float reactorHiss; // Zeit bis zum nächsten Zischen (s)
    float reactorPuff; // Dampfstoß, klingt von 1 auf 0 ab
    float reactorBreath; // Zeit bis zum nächsten Atemzug der Figur (s)
    bool reactorHeals; // die Figur steht im Radius
    bool ravenGreeted;

    Vector3 ReactorAt =>
        new Vector3(
            RealmX + ReactorSpot.x,
            H(RealmX + ReactorSpot.x, ReactorSpot.z),
            ReactorSpot.z
        );

    void PlaceApothecary(System.Action<float, float, float, float, float> block)
    {
        block(StallSpot.x, StallSpot.z + .42f, 2.8f, .62f, 1.1f); // Tresen
        block(StallSpot.x, StallSpot.z - .6f, 2.7f, .4f, 2.6f); // Regal
        for (int s = -1; s <= 1; s += 2)
            block(StallSpot.x + 1.34f * s, StallSpot.z - .05f, .14f, 1.4f, 2.4f);
        block(ReactorSpot.x, ReactorSpot.z, 1.3f, 1.2f, 1.8f);
    }

    /// <summary>Stellt die Figur vor den Stand (Debug-Menü).</summary>
    void WarpToStall()
    {
        if (!InKnightLand)
            JumpToRealm();
        if (!InKnightLand)
            return;
        WarpTo(RealmX + StallSpot.x - .8f, StallSpot.z + 3.6f, 0);
        yaw = dir = 3.1415927f;
    }

    void TickApothecary(float dt)
    {
        if (!InKnightLand)
        {
            reactorHeals = false;
            return;
        }
        Vector3 at = ReactorAt;
        float near = D(at.x, at.z);
        reactorPuff = Max(0, reactorPuff - dt * .9f);
        reactorHiss -= dt;
        if (reactorHiss <= 0)
        {
            reactorHiss = Rand(.5f, 1.5f) * Max(.2f, cfg.reactorHissEvery);
            reactorPuff = 1;
            if (near < 26)
                SoundAt("reactorHiss", .7f * cfg.reactorVolume, at.x, at.y + 1.4f, at.z);
        }
        bool was = reactorHeals;
        reactorHeals = near < cfg.reactorRadius && state == StatePlaying && !Carried;
        if (reactorHeals && life < maxLife)
        {
            float healed = Min(maxLife - life, dt * cfg.reactorHealing);
            life += healed;
            if (cfg.reactorSkill > .5f)
                GainHpSkill(healed);
            reactorBreath -= dt;
            if (reactorBreath <= 0)
            {
                Sound("respirator", cfg.breathVolume);
                reactorBreath = .5f * cfg.breathEvery;
                Burst(x, y + 1, z, "kitGlowSpark", 8, .06f);
            }
            if (life >= maxLife - .1f)
            {
                Sound("breath", .64f);
                Feedback(Txt("feedback.healed"), 2.2f, true);
            }
        }
        if (reactorHeals && !was && life < maxLife - 1)
            reactorBreath = 0;
        if (
            ravenGreeted
            || speechTimer > 0
            || story != StoryNone
            || D(RealmX + StallSpot.x, StallSpot.z) > 5
        )
            return;
        ravenGreeted = true;
        SoundAt("ravenCroak", .6f * cfg.realmVolume, RealmX + StallSpot.x, 1.6f, StallSpot.z);
        Remark("feedback.raven", 4);
    }

    void DrawApothecary()
    {
        Put("apoStall", RealmX + StallSpot.x, 0, StallSpot.z, 0, 0, 0, 1, 1, 1, false);
        Vector3 at = ReactorAt;
        if (Dist(at.x - cx, at.z - cz) > StationSight)
            return;
        float size = cfg.reactorSize,
            rage = cfg.reactorShake * (.6f + .9f * reactorPuff),
            tremble = .012f * rage * Sin(clock * 61);
        Matrix4x4 body = Matrix4x4.TRS(
            at
                + new Vector3(
                    tremble,
                    .02f * rage * Abs(Sin(clock * 13)),
                    .012f * rage * Sin(clock * 53 + 1)
                ),
            Rotation(
                .05f * rage * Sin(clock * 7.3f),
                .035f * rage * Sin(clock * 9.1f),
                .05f * rage * Sin(clock * 5.7f)
            ),
            new Vector3(
                size * (1 + .012f * rage * Sin(clock * 17)),
                size * (1 - .016f * rage * Sin(clock * 17)),
                size * (1 + .012f * rage * Sin(clock * 17))
            )
        );
        renderingCanister = drawingStation = true;
        parent = body;
        Put("apoReactor", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        for (int i = 0; i < 2; i++)
            Obj(
                "ring",
                at.x,
                at.y + (.35f + 1.1f * Mathf.Repeat(clock * .45f + .5f * i, 1)) * size,
                at.z,
                clock * (i == 0 ? 1.6f : -1.6f),
                (1.05f + .1f * Sin(clock * 5 + i)) * size
            );
        renderingCanister = drawingStation = false;
        var core = new Color(1, .85f, .3f);
        DrawGlow(
            body.MultiplyPoint3x4(new Vector3(0, 1.62f, 0)),
            1.5f * size,
            .8f + .25f * Sin(clock * 11),
            core
        );
        DrawGlow(at + Vector3.up * (.75f * size), 2.6f * size, .35f + .3f * reactorPuff, core);
        // Dampf: ein steter Faden aus jedem Rohr, beim Zischen ein kräftiger Stoß
        for (int p = 0; p < ReactorPipes.Length; p++)
        for (int i = 0; i < 7; i++)
        {
            float t = Mathf.Repeat(clock * (.55f + .5f * reactorPuff) + i / 7f + p * .37f, 1),
                strong = cfg.reactorSteam * (.45f + .8f * reactorPuff);
            Vector3 puff =
                body.MultiplyPoint3x4(ReactorPipes[p])
                + new Vector3(
                    .22f * t * Sin(i * 2.1f + clock * .8f + p),
                    (.1f + 1.7f * t) * size,
                    .22f * t * Cos(i * 1.7f + clock * .7f + p)
                );
            DrawGlow(
                puff,
                (.22f + .85f * t) * size,
                .3f * strong * Sin(t * 3.1415927f),
                new Color(.93f, .96f, 1)
            );
        }
        if (!reactorHeals || life >= maxLife - .1f)
            return;
        // Der Atemstrom läuft sichtbar zur Figur
        Vector3 from = body.MultiplyPoint3x4(new Vector3(0, 1.5f, 0)),
            chest = new Vector3(x, y + 1.25f, z);
        for (int i = 0; i < 14; i++)
        {
            float t = Mathf.Repeat(clock * 1.7f + i / 14f, 1);
            DrawGlow(
                Vector3.Lerp(from, chest, t)
                    + Vector3.up * (.5f * Sin(t * 3.1415927f))
                    + new Vector3(Sin(i * 2 + clock * 6), 0, Cos(i * 2 + clock * 6)) * .1f,
                .4f,
                .9f,
                i % 2 == 0 ? core : new Color(.4f, 1, .9f)
            );
        }
    }

    // ---------------------------------------------------------------- Rabe und Elster

    /// <summary>Hände von Elster und Rabe im Raum des Beckens.</summary>
    void BirdHands(Folk f, int s, float swing, out Vector3 hand)
    {
        float t = clock + f.phase;
        if (f.kind == FolkMagpie)
        {
            // Die Elster verbirgt die Hände in den Ärmeln und reibt sie langsam
            hand = new Vector3(
                .085f * s,
                .24f + .015f * Sin(t * 1.6f + s),
                .33f + .02f * Sin(t * 2.1f + 2 * s)
            );
            return;
        }
        // Der Rabe rührt rechts im Mörser und hält links das Gefäß
        hand =
            s > 0
                ? new Vector3(.22f + .05f * Cos(t * 5), .3f, .36f + .05f * Sin(t * 5))
                : new Vector3(-.2f, .27f + .02f * Sin(t * 1.3f), .37f + .04f * swing);
    }

    /// <summary>Gewand, Schwanz und Dolche. thighs sind die Oberschenkel aus FolkLimb.</summary>
    void DrawBirdExtras(Folk f, Matrix4x4 pelvis, float lean, float t, float cycle, float moving)
    {
        bool magpie = f.kind == FolkMagpie;
        parent =
            pelvis
            * Matrix4x4.TRS(
                new Vector3(0, -.02f, -.13f),
                Rotation(.12f * Sin(t * 1.3f), (magpie ? .75f : .95f) + .07f * Sin(t * 2.1f), 0),
                Vector3.one
            );
        Put(magpie ? "magTail" : "ravTail", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (!magpie)
            return;
        parent =
            pelvis
            * Matrix4x4.TRS(
                Vector3.zero,
                Rotation(0, -lean + .02f * Sin(cycle * 12.6f) * moving, .012f * Sin(t * 1.1f)),
                Vector3.one
            );
        Put("magRobe", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        for (int i = 0; i < 2; i++)
        {
            parent = folkThighs[i] * Matrix4x4.Rotate(Quaternion.Euler(0, -62, 0));
            Put("magDagger", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        }
    }
}

using UnityEngine;

// Schneeball-Handschuh: weiß-blauer Handschuh der rechten Hand, die Handfläche zeigt nach oben. Direkt darüber schwebt
// und dreht sich der Schneeball. Dazu die Schneeeffekte und Klänge bei Abschuss und Treffer.
// Der Wurf selbst (Tempo, Schaden, Treffer) steht unverändert in Fernlicht.Combat.cs.
public sealed partial class Fernlicht
{
    const float SnowballRadius = .115f;

    int questMaterial; // Nummer des Materials mit Aufhelllicht für kitGlow-Modelle
    float snowTrail = 0; // Zeit bis zur nächsten Flocke hinter dem Ball

    /// <summary>Handschuh am rechten Arm ist in Gebrauch.</summary>
    bool GloveReady() =>
        GloveWorn
        && conversation < .18f
        && state == StatePlaying
        && grapple <= 0
        && !Visiting
        && !Flinging;

    /// <summary>Legt das Material für Modelle an, die auch im Schatten und nachts hell bleiben.</summary>
    void AddQuestMaterial()
    {
        questMaterial = materials.Length;
        System.Array.Resize(ref materials, questMaterial + 1);
        materials[questMaterial] = new Material(materials[0]);
        materials[questMaterial].SetFloat("_Fill", .42f);
        metalMaterial = materials.Length;
        System.Array.Resize(ref materials, metalMaterial + 1);
        materials[metalMaterial] = new Material(materials[0]);
    }

    int metalMaterial; // spiegelnder Panzer des Schildkrötenschilds
    bool renderingMetal;

    /// <summary>Metall in der Farbe des Modells. Regler: Debug-Seite "Turtle Shield".</summary>
    Material ShieldMetal()
    {
        Material metal = materials[metalMaterial];
        metal.SetFloat("_Metal", Sat(cfg.shieldMetal));
        metal.SetFloat("_MetalShine", cfg.shieldShine);
        metal.SetColor(
            "_MetalTint",
            Color.Lerp(
                Color.white,
                Color.HSVToRGB(Mathf.Repeat(cfg.shieldMetalHue / 360, 1), Sat(cfg.shieldMetalColor), 1),
                Sat(cfg.shieldMetalColor * 2)
            )
        );
        return metal;
    }

    /// <summary>Material der Modelle aus QuestModels.bytes: kitGlow leuchtet, alle anderen kit-Modelle nicht.</summary>
    Material QuestMaterial(string id) =>
        materials[id.StartsWith("kitGlow", System.StringComparison.Ordinal) ? questMaterial : 0];

    /// <summary>
    /// Bereitschaft: Der Unterarm liegt waagerecht vor der Hüfte, damit die Handfläche nach oben zeigt, egal wie weit
    /// sich der Oberkörper neigt.
    /// </summary>
    void PoseGlove()
    {
        if (!GloveReady())
            return;
        Arm arm = arms[1];
        float bounce = .06f * striding * Cos(2 * stepPhase);
        arm.swing.Aim(-.5f + pitch * .12f - torsoLean.goal * .6f + bounce, 1);
        arm.elbow.Aim(-1.5f - arm.swing.goal - torsoLean.goal, 1);
        arm.spread.Aim(.13f, 1);
    }

    /// <summary>
    /// Wer den Handschuh besitzt, aber nicht trägt, hat ihn rechts seitlich an der Hose hängen, die Finger nach unten.
    /// Beim Umziehen verschwindet er dort, sobald ihn die Hand hat. Bezugspunkt ist der Oberkörper.
    /// </summary>
    void DrawHangingGlove(float swing)
    {
        if (!laser || GloveWorn && gesture != GestureGlove || cfg.gloveHangSize <= .01f)
            return;
        float shown = 1;
        if (gesture == GestureGlove || gesture == GestureUnglove)
            shown = 1 - Curve(Sat(5 * GlovePulled(gestureClock / gestureSeconds[gesture])));
        shown *= cfg.gloveHangSize;
        if (shown < .05f)
            return;
        // Die Hose hängt gerade, auch wenn sich der Oberkörper neigt
        Matrix4x4 torso = parent;
        parent =
            torso
            * Matrix4x4.TRS(
                new Vector3(cfg.gloveHangSide, cfg.gloveHangHeight, -.02f),
                Rotation(1.35f, -torsoLean.at * .8f, 0),
                Vector3.one
            )
            * Matrix4x4.Rotate(Rotation(0, .1f * swing, .06f + .05f * swing));
        Put("kitGlove", 0, .02f, 0, 0, 0, 0, shown, shown, shown, true);
        parent = torso;
    }

    /// <summary>Zeichnet den Handschuh am Unterarm und den Ball darüber. hand ist die Handmitte aus DrawArm.</summary>
    void DrawGlove(Vector3 hand)
    {
        bool putting = gesture == GestureGlove || gesture == GestureUnglove;
        float pulled = putting ? GlovePulled(gestureClock / gestureSeconds[gesture]) : 1;
        if (!laser || !GloveReady() && !putting || pulled < .1f || TouchBlend > 0)
            return; // am Hologramm tippt die bloße Hand
        if (RubPart(0) > 0)
        {
            RescuePiece("kitGlove", parent * rubFore); // die Hand reibt den Kopf, ohne Schneeball
            return;
        }
        Arm arm = arms[1];
        float swing = arm.swing.at + arm.elbow.at,
            spread = arm.spread.at;
        Vector3 elbow = hand - Bone(ForeArm, swing, spread);
        // Beim Anziehen rutscht er von den Fingerspitzen über die Hand
        Vector3 slide = Bone(.2f * (1 - pulled), swing, spread);
        float grow = .8f + .2f * pulled;
        Put(
            "kitGlove",
            elbow.x + slide.x,
            elbow.y + slide.y,
            elbow.z + slide.z,
            0,
            swing,
            spread,
            grow,
            1,
            grow,
            true
        );
        // Nach einem Wurf wächst der nächste Ball nach
        float ready =
                Curve(Sat((throwClock - .22f) * 3.5f))
                * Curve(Sat(pulled * 3 - 2))
                * (rideActive ? 1 - RidePart(0, .2f) : 1),
            size = SnowballRadius * ready;
        if (size < .01f || rodHold > .3f || WakeScene)
            return;
        Quaternion turn = Rotation(0, swing, spread);
        Vector3 palm = parent.MultiplyPoint3x4(elbow + turn * new Vector3(0, -.345f, .115f));
        float bob = .012f * Sin(clock * 3.1f);
        Put(
            "kitGlowBall",
            palm.x,
            palm.y + .05f + SnowballRadius + bob,
            palm.z,
            clock * 2.3f,
            .45f + .25f * Sin(clock * .9f),
            0,
            size,
            size,
            size,
            false
        );
    }

    /// <summary>Zeichnet den fliegenden Schneeball. Er dreht sich in Flugrichtung.</summary>
    void DrawSnowball()
    {
        if (!laser || !snowballFlying)
            return;
        Put(
            "kitGlowBall",
            snowballPosition.x,
            snowballPosition.y,
            snowballPosition.z,
            Atan2(snowballVelocity.x, snowballVelocity.z),
            clock * 13,
            0,
            SnowballRadius * 1.15f,
            SnowballRadius * 1.15f,
            SnowballRadius * 1.15f,
            false
        );
    }

    /// <summary>Abschuss: Schneewolke an der Hand und Flocken in Wurfrichtung.</summary>
    void SnowThrown()
    {
        Sound("snowThrow", .6f);
        snowTrail = 0;
        Vector3 along = snowballVelocity.normalized,
            at = snowballPosition + along * .2f;
        for (int i = 0; i < 14; i++)
            Flurry(at, along * Random.Range(1.5f, 6) + Random.insideUnitSphere * 1.6f, .05f, .55f);
        for (int i = 0; i < 3; i++)
            SpawnBreath(at.x, at.y, at.z, Atan2(along.x, along.z), .3f);
    }

    /// <summary>Bewegt den Schneeball, zieht eine Schneespur hinter ihm her und lässt ihn beim Treffer zerplatzen.</summary>
    void FlySnowball(float dt)
    {
        if (!snowballFlying)
            return;
        Vector3 before = snowballPosition;
        TickSnowball(dt);
        if (snowballFlying)
        {
            snowTrail -= dt;
            if (snowTrail > 0)
                return;
            snowTrail = .022f;
            Flurry(before, Random.insideUnitSphere * .7f, .042f, .5f);
            return;
        }
        // Am Ende der Reichweite verschwindet er still, sonst hat er etwas getroffen
        if ((before - new Vector3(x, y, z)).magnitude > cfg.beamRange - 1.5f)
            return;
        SnowSplash(before, snowballVelocity.normalized);
    }

    /// <summary>Der Ball zerplatzt: Klang, Brocken zurück zum Werfer und eine Schneewolke.</summary>
    void SnowSplash(Vector3 at, Vector3 along)
    {
        SoundAt("snowBurst", .85f, at.x, at.y, at.z);
        for (int i = 0; i < 20; i++)
            Flurry(
                at,
                -along * Random.Range(.5f, 2.6f)
                    + Random.insideUnitSphere * 3.2f
                    + Vector3.up * 1.4f,
                .075f,
                .9f
            );
        for (int i = 0; i < 4; i++)
            SpawnBreath(
                at.x + Random.Range(-.2f, .2f),
                at.y + Random.Range(-.1f, .2f),
                at.z + Random.Range(-.2f, .2f),
                Random.Range(0, 6.28f),
                .55f
            );
    }

    /// <summary>Eine einzelne Schneeflocke.</summary>
    void Flurry(Vector3 at, Vector3 speed, float size, float seconds)
    {
        Particle f = motes[slot];
        slot = (slot + 1) % motes.Count;
        f.id = Random.value < .6f ? "kitGlowFlake" : "flake";
        f.x = at.x;
        f.y = at.y;
        f.z = at.z;
        f.u = speed.x;
        f.v = speed.y;
        f.w = speed.z;
        f.ttl = seconds * Random.Range(.6f, 1.1f);
        f.size = size * Random.Range(.55f, 1.2f);
    }
}

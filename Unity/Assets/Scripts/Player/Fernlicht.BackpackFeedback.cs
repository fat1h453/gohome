using UnityEngine;

// Rückengerät und Körperhaltung der Spielfigur. Alles hier ist reine Darstellung und verändert keine Spielwerte.
public sealed partial class Fernlicht
{
    // Rückmeldungen des Geräts, klingen von 1 auf 0 ab
    float gearHurt = 0; // Treffer
    float gearHeal = 0; // Heilung, bleibt während der Heilung oben
    float gearLevel = 0; // neue Fertigkeitsstufe
    float gearSpark = 0; // Zeit bis zum nächsten Partikel
    float valveTurn = 0; // Drehung des Handrads
    float mastSwing = 0; // Auslenkung der Antenne
    float mastSpeed = 0; // Geschwindigkeit der Antenne
    float liquidTilt = 0; // Neigung der Flüssigkeit in der HP-Kugel

    // Werte des letzten Bildes, um Änderungen zu erkennen
    float bodyClock = -1;
    float frameTime = 0; // Dauer des letzten Bildes, 0 nach einem Zeitsprung
    float bodyLife = 0;
    float bodyOuch = 0;
    float bodyToast = 0;
    float bodyYaw = 0;

    // Haltung, weich überblendet von 0 bis 1
    float poseHeat = 0; // Hitze
    float poseCold = 0; // Kälte
    float poseEase = 0; // entspannt
    float poseWet = 0; // Regen
    float poseAlert = 0; // kampfbereit, klingt nach Angriff oder Treffer ab
    float poseWipe = 0; // Hand an der Stirn
    float poseBreath = 0; // Atemphase im Bogenmaß
    float dropTimer = 0; // Zeit bis zum nächsten Schweiß- oder Wassertropfen

    /// <summary>
    /// Aktualisiert Haltung, Bewegung und Geräterückmeldung einmal pro Bild. Richtet sich nach der Spieluhr und
    /// steht deshalb in der Pause still. Nach Zeitsprüngen (neue Welt, neues Spiel) gelten sofort die Zielwerte.
    /// </summary>
    void UpdateBody(float a, float h, float c, float face)
    {
        float dt = clock - bodyClock;
        bool jumped = dt < 0 || dt > .25f || joints == null || Dist(a - bodyX, c - bodyZ) > 2.5f;
        if (dt == 0 && !jumped && !characterEditorOpen)
            return;
        if (jumped || characterEditorOpen)
        {
            jumped = true;
            dt = 0;
        }
        UpdatePose(dt, jumped);
        UpdateMotion(a, h, c, face, dt, jumped);
        UpdateGesture(dt, jumped);
        PoseBody(h, dt, jumped);
        StepJoints(dt, jumped);
        UpdateFeet(h, dt, jumped);
        lastBody = new Vector3(a, h, c);
        frameTime = dt;
        UpdateGear(dt, jumped);
        bodyClock = clock;
        bodyLife = life;
        bodyOuch = ouch;
        bodyToast = skillLevelUpToast;
        bodyYaw = dir;
    }

    /// <summary>Haltung aus Biom, Hitze und Kampf ableiten.</summary>
    void UpdatePose(float dt, bool jumped)
    {
        bool active = state == StatePlaying && !characterEditorOpen;
        bool fighting = ouch > 0 || kick > 0 || attack > .05f || delay > 0;
        poseAlert =
            !active ? 0
            : fighting ? 1
            : jumped ? 0
            : Max(0, poseAlert - dt / 2.4f);
        float calm = active ? 1 - Sat(poseAlert * 1.6f) : 0;
        float heatGoal = active ? (biome == BiomeDesert ? .3f : 0) + .7f * Sat(heat * .0125f) : 0;
        float coldGoal = active && biome == BiomeSnow ? (coat ? .2f : 1) : 0;
        float easeGoal = biome == BiomeAutumn ? calm * (1 - Sat(injury * 1.5f)) : 0;
        float wetGoal = active && biome == BiomeWater ? 1 : 0;
        float standing = grounded && grapple <= 0 ? 1 - Sat(walkRate * 1.4f) : 0;
        // Alle zwölf Sekunden wischt sich die Figur im Stand gut drei Sekunden lang den Schweiß ab
        float wipeGoal =
            standing * calm * Sat((poseHeat - .25f) * 4) * Sat((Sin(clock * .52f) - .42f) * 5);

        float blend = jumped ? 1 : Sat(dt * 1.6f);
        poseHeat = Lerp(poseHeat, heatGoal, blend);
        poseCold = Lerp(poseCold, coldGoal, blend);
        poseEase = Lerp(poseEase, easeGoal, blend);
        poseWet = Lerp(poseWet, wetGoal, blend);
        poseWipe = Lerp(poseWipe, wipeGoal, jumped ? 1 : Sat(dt * 5));
        poseBreath +=
            dt * (2.68f + injury * 2.7f + poseHeat * 2.1f + poseCold * 1.2f - poseEase * .6f);

        dropTimer -= dt;
        if (dropTimer <= 0 && active)
        {
            if (heat > 40)
            {
                Droplet(x + Sin(dir) * .2f, y + 1.72f, z + Cos(dir) * .2f, .17f, .3f);
                dropTimer = Lerp(1.5f, .45f, Sat((heat - 40) / 60));
            }
            else if (poseWet > .5f)
            {
                Droplet(x, y + 1.15f, z, .34f, .05f);
                dropTimer = .34f;
            }
            else
                dropTimer = .3f;
        }
    }

    /// <summary>Lichtstoß, Ventil und Antenne an Schaden, Heilung und Stufenaufstieg anpassen.</summary>
    void UpdateGear(float dt, bool jumped)
    {
        gearHurt = Max(0, gearHurt - dt / .7f);
        gearLevel = Max(0, gearLevel - dt / 1.5f);
        gearSpark -= dt;
        bool playing = (state == StatePlaying || Breathing) && !characterEditorOpen;
        float gained = life - bodyLife;
        bool healing = false;
        if (!jumped && playing)
        {
            if (ouch > bodyOuch)
            {
                gearHurt = 1;
                mastSpeed += 9;
                Sound("gaugeHit", .4f);
                for (int i = 0; i < 3; i++)
                    GearParticle("ember", .034f, 1.5f, .5f);
                GearParticle("breath", .2f, .35f, 1);
            }
            if (skillLevelUpToast > bodyToast + .1f)
            {
                gearLevel = 1;
                mastSpeed -= 7;
                Sound("gaugeLevel", .5f);
                for (int i = 0; i < 8; i++)
                    GearParticle("light", .026f, 1.2f, .8f);
            }
            // An einer Heilstation steigt das Leben stetig, nach Questschritten auf einen Schlag
            healing = gained > 3 || dt > 0 && gained / dt > 1.5f;
            // Am Atmungskanister und bei der Beatmung ist schon der Beatmungsklang zu hören
            if (healing && gearHeal < .1f && !wasAtFire && !Breathing)
                Sound("gaugeHeal", .4f);
            if (healing && gearSpark <= 0)
            {
                GearParticle("airBubble", .03f, .25f, 1.1f);
                gearSpark = .16f;
            }
        }
        gearHeal = healing
            ? Min(1, gearHeal + dt * 5 + (gained > 3 ? 1 : 0))
            : Max(0, gearHeal - dt / .8f);
        valveTurn += dt * (gearHeal * 5.5f + gearLevel * 12 - gearHurt * 9);

        // Die Antenne federt nach, getrieben von Schritten, Drehung und Treffern
        float turn = jumped || dt <= 0 ? 0 : Mathf.Clamp(Delta(dir - bodyYaw) / dt, -6, 6);
        float push = Sin(gait * 2) * Sat(walkRate * .4f) * 9 - v * 1.2f * airBlend;
        mastSpeed += (push - mastSwing * 170 - mastSpeed * 7) * dt;
        mastSwing = Mathf.Clamp(mastSwing + mastSpeed * dt, -.6f, .6f);
        float slosh = Mathf.Clamp(turn * .1f, -.4f, .4f) + Sin(gait) * .16f * Sat(walkRate * .5f);
        liquidTilt = Lerp(liquidTilt, slosh, Sat(dt * 6));
        if (jumped)
            mastSwing = mastSpeed = liquidTilt = 0;
        SwingPackRope(dt, turn, jumped);

        float ratio = FreshLook ? 1 : life / Max(1, maxLife);
        var gauge = new Vector4(
            Curve(gearHurt),
            Max(gearHeal, gearLevel * .8f),
            1
                - Mathf.SmoothStep(
                    0,
                    1,
                    (ratio - hpRedThreshold * .8f) / Max(.05f, hpRedThreshold * .7f)
                ),
            liquidTilt
        );
        foreach (int index in new[] { 4, 9, 11 })
        {
            materials[index].SetVector("_Gauge", gauge);
            materials[index].SetVector("_GaugeYellow", new Vector4(cfg.orbYellow, cfg.chestYellow));
        }
    }

    /// <summary>
    /// Das Rückengerät hat keine Träger. Es schwebt dicht am Rücken, wippt langsam und gibt bei Schritten und Landungen
    /// etwas nach. Im Spalt leuchten zwei Schweberinge.
    /// </summary>
    void DrawPack(int suit, float swing)
    {
        float t = clock * cfg.packHoverSpeed,
            sway = cfg.packHover,
            gap = cfg.packGap * (1 + .16f * sway * Sin(t * 1.9f + 1));
        Matrix4x4 torso = parent;
        ApplyPackColor();
        Vector3 at = new Vector3(
            sway * (.006f * Sin(t * .83f) - .010f * swing),
            sway * (.011f * Sin(t * 1.37f) - .22f * Mathf.Clamp(landing.at, -.12f, .06f)),
            -gap
        );
        Quaternion turn = Rotation(
            sway * .030f * Sin(t * .71f + 2),
            sway * (.024f * Sin(t * 1.13f) - .05f * striding),
            sway * (.026f * Sin(t * .97f + 1) + .03f * swing)
        );
        // Um die Mitte des Geräts drehen, nicht um die Hüfte
        Vector3 middle = new Vector3(0, .39f, -.3f);
        at.y += PackLift(suit);
        parent = torso * Matrix4x4.TRS(at + middle - turn * middle, turn, Vector3.one);
        if (characterEditorOpen)
            editorPack = parent;
        else
            landPackMatrix = parent;
        Part(HarnessModels[suit], 0, 0, 0, 0, 0);
        DrawGear(suit, swing);
        DrawPackRope(suit);
        if (!characterEditorOpen) DrawBananaOnPack(swing + 6 * landing.at);
        if (gap > .012f)
            for (int i = 0; i < 2; i++)
            {
                // Die Ringe wandern abwechselnd vom Gerät zum Rücken
                float wave = Mathf.Repeat(t * .55f + i * .5f, 1),
                    size = (1.25f - .55f * wave) * Curve(Sat(Min(wave, 1 - wave) * 5));
                float front = suit == 1 ? -.186f : -.151f;
                Put(
                    "newGearHover",
                    0,
                    (i == 0 ? .265f : .485f) + PackLift(suit),
                    front + gap * wave * .8f,
                    0,
                    0,
                    0,
                    size,
                    size,
                    1,
                    true
                );
            }
        parent = torso;
    }

    /// <summary>
    /// Zeichnet die beweglichen Teile des Rückengeräts. Der Bezugspunkt ist der Oberkörper, siehe Person.
    /// Die Modelle baut Blender/build_player_gear.py.
    /// </summary>
    void DrawGear(int suit, float swing)
    {
        float width = suit == 1 ? 1.07f : 1;
        DrawMast(width, swing);
        Put("newGearValve", -.106f * width, .335f, -.446f, 0, 0, valveTurn, .72f, .72f, .72f, true);
        // Der Auspuffdeckel öffnet sich bei Treffern und klappert beim schweren Atmen leicht
        float open = Max(Curve(gearHurt) * 1.1f, gearLevel * .8f);
        open = Max(open, poseHeat * .22f * Max(0, Sin(poseBreath)));
        Part("newGearFlap", -.092f * width, .643f, -.331f, open, 0);

        string left = gearHurt > .05f ? "newGearLampRed" : "newGearLampOff";
        string right =
            gearLevel > .05f ? "newGearLampAmb"
            : gearHeal > .05f ? "newGearLampGrn"
            : "newGearLampOff";
        float grow = 1 + .9f * Curve(gearHurt);
        Put(left, -.094f * width, .288f, -.449f, 0, 0, 0, grow, grow, grow, true);
        grow = 1 + .7f * Max(gearHeal * (.7f + .3f * Sin(clock * 6)), gearLevel);
        Put(right, .094f * width, .288f, -.449f, 0, 0, 0, grow, grow, grow, true);
    }

    /// <summary>Partikel aus dem Kopf des Rückengeräts.</summary>
    void GearParticle(string id, float size, float spread, float lift)
    {
        Particle f = motes[slot];
        slot = (slot + 1) % motes.Count;
        f.id = id;
        f.x = orbWorld.x + Rand(-.07f, .07f);
        f.y = orbWorld.y + Rand(.1f, .22f);
        f.z = orbWorld.z + Rand(-.07f, .07f);
        f.ttl = Rand(.45f, .8f);
        f.u = Rand(-spread, spread) - Sin(dir) * .3f;
        f.v = lift * Rand(.8f, 1.5f);
        f.w = Rand(-spread, spread) - Cos(dir) * .3f;
        f.size = size * Rand(.8f, 1.2f);
    }

    /// <summary>Schweiß- oder Wassertropfen, der vom Körper fällt.</summary>
    void Droplet(float a, float b, float c, float spread, float speed)
    {
        Particle f = motes[slot];
        slot = (slot + 1) % motes.Count;
        f.id = "flake";
        f.x = a + Rand(-spread, spread);
        f.y = b + Rand(-.06f, .06f);
        f.z = c + Rand(-spread, spread);
        f.ttl = Rand(.35f, .5f);
        f.u = Rand(-speed, speed);
        f.v = speed;
        f.w = Rand(-speed, speed);
        f.size = Rand(.013f, .021f);
    }
}

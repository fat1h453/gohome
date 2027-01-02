using UnityEngine;

// Selbstopferung des Roboters im Vorspann: Nach dem kritischen Treffer salutiert er der Spielfigur in seinem Bauch,
// überlädt den rechten Arm und feuert einen Kanonenstrahl auf das Mutterschiff, bevor dessen zweiter Schuss fällt. Das
// Schiff wird abgewehrt, die Überladung zerstört sein System: Arm verbrannt und qualmend, Augen durchgestrichen. So
// bleibt er bis zur Bruchlandung. Alles ist eine stetige Funktion von launchTime. Regler: Seiten Intro Battle und
// Intro Sound.
public sealed partial class Fernlicht
{
    // Zeitmarken nach dem entscheidenden Treffer FlightDoom
    float FlightSalute => FlightDoom + Max(.2f, cfg.introHurt);
    float FlightCharge => FlightSalute + Max(.8f, cfg.introSalute);
    float FlightBeam => FlightCharge + Max(.8f, cfg.introCharge);
    float FlightBlown => FlightBeam + Max(.8f, cfg.introBeam); // Strahl aus, der Roboter fällt aus
    float BeamHits => FlightBeam + .25f; // der Strahl erreicht das Mutterschiff
    const float BeamRest = .35f; // so lange erlischt er

    /// <summary>So weit richtet sich der Roboter auf dem Dach auf, 0 = er liegt.</summary>
    float BotReared(float t) =>
        Smooth01(Sat((t - FlightSalute + .4f) / .8f)) * (1 - Smooth01(Sat((t - FlightBlown) / Max(.3f, cfg.introFail))));

    /// <summary>Lage des Roboters im Flug: liegend, zum Gruß und Schuss aufgerichtet.</summary>
    Matrix4x4 FlightRoot(Matrix4x4 ship, float t)
    {
        Matrix4x4 root = BotOnShip(ship);
        float rear = BotReared(t);
        if (rear <= 0)
            return root;
        var hip = new Vector3(0, -.2f, 1.1f); // Bauchkante, sie bleibt auf dem Dach
        return root
            * Matrix4x4.Translate(hip)
            * Matrix4x4.Rotate(Quaternion.Euler(-cfg.introRear * rear, 0, 0))
            * Matrix4x4.Translate(-hip);
    }

    /// <summary>Maul des Mutterschiffs in der Welt. ship: Ort des Flugzeugs.</summary>
    Vector3 MotherMouth(Vector3 ship, float t)
    {
        float b = t - FlightFight;
        Vector3 off = MotherAt(b);
        return ship + off + MotherTurn(off, b) * new Vector3(0, .8f, 21) * cfg.introMother;
    }

    /// <summary>Handgelenk, Richtung und Mündung des Kanonenarms.</summary>
    (Vector3 wrist, Vector3 way, Vector3 muzzle) BeamArm(Matrix4x4 root, Vector3 ship, float t)
    {
        var shoulder = new Vector3(BotShoulder.x, BotShoulder.y * BotStretch, 0);
        Vector3 way = (root.inverse.MultiplyPoint3x4(MotherMouth(ship, t)) - shoulder).normalized,
            wrist = shoulder + way * 1.65f;
        return (wrist, way, root.MultiplyPoint3x4(wrist + way * (.72f * BotArm))); // Mündung von botCannon
    }

    /// <summary>Haltung vom Treffer bis zur Bewusstlosigkeit.</summary>
    void SacrificePose(ref BotPose p, Matrix4x4 root, Vector3 ship, float t)
    {
        // Der Treffer schüttelt ihn durch
        float hurt = Sin(Sat((t - FlightDoom) / Max(.2f, cfg.introHurt)) * 3.141593f);
        if (!mild)
        {
            p.left += .18f * hurt * new Vector3(Sin(t * 31), Cos(t * 27), 0);
            p.headTurn += .25f * hurt * Sin(t * 19);
        }
        if (t < FlightSalute)
            return;
        // Gruß: Die linke Hand liegt auf dem Bauch, in dem die Figur sitzt, der Blick geht dorthin, rechts salutiert er
        float salute = Smooth01(Sat((t - FlightSalute) / .4f)) * (1 - Smooth01(Sat((t - FlightCharge + .1f) / .4f))),
            chest = Smooth01(Sat((t - FlightSalute) / .4f)) * (1 - Smooth01(Sat((t - FlightCharge) / .5f)));
        p.left = Vector3.Lerp(p.left, new Vector3(-.55f, 1.35f + BotRise, 1.42f), chest);
        p.headTilt = Lerp(p.headTilt, .12f, chest);
        p.headTurn = Lerp(p.headTurn, 0, chest);
        if (salute > 0)
        {
            p.right = Vector3.Lerp(p.right, new Vector3(1.9f, 3.05f + BotRise, 1), salute) + Vector3.forward * (.35f * Sin(salute * 3.141593f));
            p.rightTurn = AlongX(new Vector3(-.78f, .60f, -.12f), new Vector3(.45f, .55f, .70f));
            p.rightAim = salute;
            p.rightCurl = Lerp(p.rightCurl, -.24f, salute);
        }
        // Überladen und feuern: Der rechte Arm zielt, zittert und schlägt zurück
        float aim = Smooth01(Sat((t - FlightCharge) / .6f)),
            charge = Sat((t - FlightCharge) / (FlightBeam - FlightCharge));
        if (aim > 0)
        {
            var (wrist, way, _) = BeamArm(root, ship, t);
            if (!mild)
                wrist += .07f * charge * (1 - Sat((t - FlightBlown) * 3)) * new Vector3(Sin(t * 71), Sin(t * 83 + 1), Sin(t * 67 + 2));
            float recoil = t > FlightBeam && t < FlightBlown ? .22f * (mild ? .3f : 1) : 0;
            p.right = Vector3.Lerp(p.right, wrist - way * recoil, aim);
            p.rightTurn = AlongX(way, Vector3.up);
            p.rightAim = aim;
            p.rightCurl = Lerp(p.rightCurl, -.24f, aim);
            p.cannon = charge > .45f;
            p.cracks = Sat(charge * 1.4f - .25f);
            p.headTilt = Lerp(p.headTilt, -.3f, aim);
            // Die linke Hand stützt den Oberarm
            p.left = Vector3.Lerp(p.left, new Vector3(-.72f, 1.25f + BotRise, 1.42f), aim);
            float drain = Sat((t - FlightBeam) / (FlightBlown - FlightBeam));
            p.fear = charge > .62f;
            p.blink = Max(p.blink, drain * drain);
            p.burnt = drain > .58f;
        }
        // Ausfall: Alles sackt zusammen
        float fail = Smooth01(Sat((t - FlightBlown) / Max(.3f, cfg.introFail)));
        if (t >= FlightBlown)
        {
            p.out_ = true;
            p.burnt = true;
            p.cannon = false;
        }
        if (fail > 0)
            BotFallsLimp(ref p, fail);
    }

    /// <summary>Bewusstlos: Arm verbrannt, Augen durchgestrichen, keine Regung mehr.</summary>
    void BotFallsLimp(ref BotPose p, float k)
    {
        p.burnt = true;
        p.cannon = false;
        p.rightAim *= 1 - k;
        p.rightCurl = Lerp(p.rightCurl, .6f, k);
        p.left = Vector3.Lerp(p.left, new Vector3(-1.85f, 1.35f + BotRise, .95f), k);
        p.right = Vector3.Lerp(p.right, new Vector3(1.95f, 1.15f + BotRise, 1), k);
        p.headTilt = Lerp(p.headTilt, .42f, k);
        p.headTurn = Lerp(p.headTurn, .45f, k);
        p.leg *= 1 - k;
        p.fear = false;
        p.out_ = true;
        p.blink = 0;
    }

    int shineCoat = -1;

    /// <summary>Selbstleuchtend auch in Orange, anders als BeginBright.</summary>
    void BeginShine()
    {
        if (shineCoat < 0)
            shineCoat = LitMaterial(.85f);
        creatureRendering = true;
        creatureMaterial = shineCoat;
    }

    // Glutstellen am verbrannten Arm, Maße der Modelle armForeBurnt und botUpperBurnt
    static readonly Vector3[] ForeEmbers = { new Vector3(.7f, -.22f, .18f), new Vector3(.27f, -.23f, -.19f), new Vector3(.9f, .23f, -.11f) },
        UpperEmbers = { new Vector3(-.46f, .17f, .21f), new Vector3(-.95f, -.23f, -.26f) };

    void DrawArmEmbers(Matrix4x4 above, Matrix4x4 below, float heat = 1)
    {
        float strength = cfg.introOverload * heat;
        if (strength <= 0)
            return;
        for (int i = 0; i < ForeEmbers.Length + UpperEmbers.Length; i++)
        {
            Vector3 at = i < ForeEmbers.Length ? below.MultiplyPoint3x4(ForeEmbers[i]) : above.MultiplyPoint3x4(UpperEmbers[i - ForeEmbers.Length]);
            float glim = mild || !flashes ? .8f : .65f + .35f * Sin(botClock * (5 + i) + 2 * i);
            DrawGlow(at, .4f * strength, .6f * glim, new Color(1, .42f, .08f));
        }
    }

    /// <summary>Qualm aus dem verbrannten Arm. smoke: Stärke 0 bis 1.</summary>
    void DrawArmSmoke(Matrix4x4 root, BotPose p, float time, float smoke)
    {
        if (smoke <= 0 || cfg.introOverload <= 0)
            return;
        var shoulder = new Vector3(BotShoulder.x, BotShoulder.y * BotStretch, 0);
        for (int i = 0; i < 10; i++)
        {
            float age = Mathf.Repeat(time * .9f + i * .1f, 1);
            Vector3 at = root.MultiplyPoint3x4(Vector3.Lerp(shoulder, p.right, .35f + .65f * Scatter(i + 2)))
                + new Vector3(.3f * Jitter(i + 7), 1.6f * age, .3f * Jitter(i + 17) + 1.2f * age);
            FlightPiece(i % 2 == 0 ? "burnSmokeB" : "burnSmokeC", at, Quaternion.Euler(50 * i, 60 * age, 20 * i), (.12f + .32f * age) * smoke * cfg.introOverload * Sat((1 - age) * 3));
        }
    }

    /// <summary>Glühen, Funken, Risse und der Kanonenstrahl.</summary>
    void DrawSacrifice(Vector3 ship, Matrix4x4 root, float t)
    {
        if (t < FlightDoom || t > FlightBlown + BeamRest)
            return;
        var (wrist, way, muzzle) = BeamArm(root, ship, t);
        var shoulder = new Vector3(BotShoulder.x, BotShoulder.y * BotStretch, 0);
        float charge = Sat((t - FlightCharge) / (FlightBeam - FlightCharge)),
            over = cfg.introOverload,
            flick = mild || !flashes ? 1 : 1 + .25f * Sin(t * 47);
        // Die gruenen Ladungen wandern vom Einschlag um die Kapsel.
        // Eigene blaue Reserven laufen aus beiden Seiten zum selben Kern.
        float capture = Smooth01(Sat((t - FlightDoom) / (FlightSalute - FlightDoom)));
        float release = Smooth01(Sat((charge - .28f) / .72f));
        float power = cfg.corePower * (1 - Sat((t - FlightBeam) / .45f));
        if (power > 0)
        {
            Vector3 core = root.MultiplyPoint3x4(new Vector3(0, BotMiddle * BotStretch, 1.48f));
            Color alien = new Color(.7f, 1, .2f), own = new Color(.22f, .8f, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float u = Sat(capture * 1.4f - i * .08f);
                    Vector3 arc = Vector3.Lerp(ShieldPoint(root), core, u)
                        + root.MultiplyVector(Vector3.right * (side * 1.65f * Sin(u * Mathf.PI)));
                    if (u < 1) DrawGlow(arc, 1.1f, .68f * power, alien);
                    float v = Sat(charge * 2 - i * .14f);
                    Vector3 cell = root.MultiplyPoint3x4(new Vector3(side * 1.36f, .22f, .85f));
                    if (v > 0 && v < 1) DrawGlow(Vector3.Lerp(cell, core, v), .85f, power, own);
                    float w = Sat(release * 1.5f - i * .1f);
                    if (w > 0 && w < 1)
                        DrawGlow(Vector3.Lerp(core, muzzle, w), 1.1f, power, side < 0 ? alien : own);
                }
            }
            DrawGlow(core, 2.8f * (1 + charge), capture * (1 - release) * power, Color.Lerp(alien, own, charge));
        }
        if (t < FlightCharge) return;
        if (t < FlightBlown)
        {
            // Der Arm glüht und sprüht Funken
            DrawGlow(muzzle, (.8f + 3 * charge * charge) * over * flick, .35f + .45f * charge, new Color(.55f, .9f, 1));
            DrawGlow(root.MultiplyPoint3x4(Vector3.Lerp(shoulder, wrist, .6f)), 2.2f * charge * over, .6f * charge, new Color(1, .55f, .15f));
            int sparks = Whole(18 * charge * over);
            BeginShine();
            for (int i = 0; i < sparks; i++)
            {
                float age = Mathf.Repeat(t * (2.2f + Scatter(i)) + Scatter(i + 11), 1);
                var out_ = new Vector3(Jitter(i + 3), Jitter(i + 33), Jitter(i + 63)).normalized;
                Vector3 from = root.MultiplyPoint3x4(Vector3.Lerp(shoulder, wrist, Scatter(i + 5)));
                FlightPiece("botSpark", from + out_ * (1.4f * age), Quaternion.LookRotation(out_), .45f * (1 - age));
            }
            EndBright();
        }
        float on = Sat((t - FlightBeam) / .12f) * (1 - Sat((t - FlightBlown) / BeamRest));
        if (on <= 0)
            return;
        Vector3 target = MotherMouth(ship, t),
            head = Vector3.Lerp(muzzle, target, Sat((t - FlightBeam) / (BeamHits - FlightBeam))),
            line = head - muzzle;
        if (line.sqrMagnitude < .01f)
            return;
        float wide = cfg.introBeamWidth * on * flick;
        Quaternion turn = Quaternion.LookRotation(line);
        BeginShine();
        FlightPiece("botBeam", Matrix4x4.TRS(muzzle, turn * Quaternion.Euler(0, 0, 400 * t), new Vector3(wide, wide, line.magnitude)));
        if (t >= BeamHits)
            FlightPiece("botBeamHead", target, turn * Quaternion.Euler(0, 0, -260 * t), wide * 7);
        EndBright();
        float glow = cfg.introBeamGlow * on;
        DrawGlow(muzzle, 5 * wide * glow * 1.8f, .9f, new Color(.6f, .95f, 1));
        for (int i = 1; i < 10; i++)
            DrawGlow(Vector3.Lerp(muzzle, head, i / 10f), 4 * wide * glow, .45f, new Color(.35f, .8f, 1));
        DrawGlow(head, 18 * wide * glow, .8f, new Color(.7f, .95f, 1));
    }

    /// <summary>Weißer Blitz beim Abschuss und beim Einschlag, ohne Blitze nur schwach.</summary>
    void DrawBeamFlash()
    {
        if (!Launching)
            return;
        float a = BeamFlashAt(FlightBeam) + .8f * BeamFlashAt(BeamHits + .05f);
        if (a > .004f)
            Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(.86f, .97f, 1, Sat(a * cfg.introBeamFlash * (flashes ? .7f : .12f))));
    }

    float BeamFlashAt(float mark)
    {
        float since = launchTime - mark;
        return since < 0 || since > .4f ? 0 : Sq(1 - since / .4f);
    }
}

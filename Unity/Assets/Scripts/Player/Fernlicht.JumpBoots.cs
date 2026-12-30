using UnityEngine;

// Sprungstiefel und Dämpfungssprung.
//
// Der normale Sprung bleibt, wie er ist. Wer in der Luft noch einmal springt, federt beim Aufkommen ab: Die Gasfedern
// werden kurz gestaucht und stoßen die Figur hoch in die Luft, sie dreht sich dabei um die eigene Achse. Auch kurz nach
// dem Aufkommen zählt die Eingabe noch. Jeder Dämpfungssprung ist Training: Mit der Stufe steigt die Höhe, ab
// boostAttackLevel kann die Figur dabei angreifen, ab boostAirLevel stößt sie sich noch einmal in der Luft ab.
public sealed partial class Fernlicht
{
    bool boots = false; // Sprungstiefel gefunden
    int boostSkillLevel = 1; // Stufe des Dämpfungssprungs
    int boostSkillMaxLevel = 10; // höchste Stufe
    float boostSkillProgress = 0; // Dämpfungssprünge seit der letzten Stufe
    float boostSkillBaseJumps = 5; // Sprünge bis Stufe 2
    float boostSkillRequirementMultiplier = 1.3f; // Faktor je weiterer Stufe
    float boostHeightMultiplier = 1.06f; // Faktor auf die Höhe je Stufe

    bool boosting = false; // die Figur ist in einem Dämpfungssprung
    bool hopping = false; // die Figur ist durch einen Sprung in der Luft, nicht durch einen Fall
    bool boostWish = false; // beim nächsten Aufkommen abstoßen
    int airBoosts = 0; // Abstöße in der Luft während dieses Sprungs
    float boostWindow = 0; // so lange zählt eine Eingabe nach dem Aufkommen noch (s)
    float boostSquash = 0; // Restzeit des Stauchens vor dem Abstoß (s)

    float spinStart = -9; // Beginn der Drehung (Spieluhr)
    float spinSeconds = 1; // Dauer der Drehung, bis kurz vor dem Aufkommen
    float spinFrom = 0; // Umdrehungen zu Beginn und am Ende. Am Ende steht immer eine ganze Zahl.
    float spinGoal = 0;
    Matrix4x4 figureTurn = Matrix4x4.identity; // Drehung und Anheben der ganzen Figur, siehe Root
    bool figureMoved = false; // figureTurn gilt gerade
    readonly Spring bootSpring = new Spring(42, .32f); // Stauchung der Gasfedern, 0 = entspannt, 1 = ganz

    /// <summary>Während des Dämpfungssprungs sind Angriffe erst ab einer einstellbaren Stufe möglich.</summary>
    bool BoostBlocksAttack =>
        (boosting || boostSquash > 0) && boostSkillLevel < cfg.boostAttackLevel;

    /// <summary>Sprunghöhe des Dämpfungssprungs auf der aktuellen Stufe in Metern.</summary>
    float BoostHeight() => cfg.boostHeight * Mathf.Pow(boostHeightMultiplier, boostSkillLevel - 1);

    /// <summary>Nötige Dämpfungssprünge bis zur nächsten Stufe.</summary>
    float BoostSkillRequirement() =>
        Mathf.Round(
            boostSkillBaseJumps * Mathf.Pow(boostSkillRequirementMultiplier, boostSkillLevel - 1)
        );

    /// <summary>Bricht einen Dämpfungssprung ab, etwa am Greifhaken oder nach einem Ortswechsel.</summary>
    void ResetBoost()
    {
        boosting = hopping = boostWish = false;
        boostWindow = boostSquash = 0;
        airBoosts = 0;
        spinStart = waveStart = -9;
        spinFrom = spinGoal = 0;
    }

    /// <summary>
    /// Verarbeitet die Sprungeingabe für die Stiefel, bevor Travel den normalen Sprung prüft. Liefert true, wenn die
    /// Eingabe verbraucht ist.
    /// </summary>
    bool BootJump(float dt)
    {
        if (!boots)
            return false;
        boostWindow = Max(0, boostWindow - dt);
        if (boostSquash > 0)
        {
            boostSquash -= dt;
            if (boostSquash <= 0)
            {
                boostSquash = 0;
                PushOff(false);
            }
            return true;
        }
        if (!grounded)
        {
            if (!jump || !hopping || BootsLocked)
                return false;
            if (
                boosting
                && boostSkillLevel >= cfg.boostAirLevel
                && airBoosts < Mathf.RoundToInt(cfg.boostAirJumps)
            )
            {
                airBoosts++;
                PushOff(true);
            }
            else
                boostWish = true;
            return true;
        }
        if (hopping)
        {
            // Gerade aufgekommen
            if (boosting)
                DampedLanding();
            hopping = boosting = false;
            boostWindow = cfg.boostWindow;
        }
        if (BootsLocked)
        {
            if (jump && boostWindow > 0 || boostWish)
                CastleHint("feedback.bootsLocked");
            boostWish = false;
            return false;
        }
        if (sneak)
            boostWish = false;
        if (!boostWish && !(jump && boostWindow > 0) || sneak)
            return false;
        boostWish = false;
        boostWindow = 0;
        boostSquash = Max(.01f, cfg.boostSquash);
        Sound("bootPress", .5f);
        return true;
    }

    /// <summary>Abstoß vom Boden oder in der Luft.</summary>
    void PushOff(bool inAir)
    {
        v = Sqrt(2 * cfg.gravity * BoostHeight());
        if (!inAir)
            airBoosts = 0;
        grounded = false;
        ascent = true; ascentTop = y;
        boosting = hopping = true;
        // In der Luft geht es aus der laufenden Drehung weiter
        spinFrom = Loop(spinAngle / 6.2831853f, 1);
        if (spinFrom > .995f)
            spinFrom = 0;
        spinGoal = Mathf.Round(cfg.boostSpins) + (spinFrom > .02f ? 1 : 0);
        spinStart = clock;
        spinSeconds = Max(.3f, 2 * v / Max(1, cfg.gravity) * .94f);
        landing.speed += 1.2f;
        shake = Max(shake, .07f);
        Sound(inAir ? "bootAir" : "bootSpring", .75f);
        DampingBlast(new Vector3(x, y + .05f, z), inAir ? 14 : 22, 1);
        GainBoostSkill();
    }

    /// <summary>Aufkommen nach einem Dämpfungssprung: Die Federn fangen den Aufprall ab.</summary>
    void DampedLanding()
    {
        // Auf einem höheren Platz endet der Sprung früher, der Rest der Drehung läuft dann schnell aus
        if (SpinPart() < 1)
        {
            spinFrom = Min(TurnsNow(), spinGoal - .02f);
            spinStart = clock;
            spinShare = 0;
            spinSeconds = .16f;
        }
        bootSpring.speed += 26;
        Sound("bootLand", .5f);
        DampingBlast(new Vector3(x, y + .05f, z), 12, .7f);
    }

    /// <summary>Lila Dämpfungseffekt: Funken, die flach über den Boden nach außen schießen, und eine Stoßwelle.</summary>
    void DampingBlast(Vector3 at, int sparks, float strength)
    {
        for (int i = 0; i < sparks; i++)
        {
            float turn = 6.2831853f * (i + Random.value * .7f) / sparks,
                speed = strength * Random.Range(2.2f, 4.4f);
            Particle f = motes[slot];
            slot = (slot + 1) % motes.Count;
            f.id = "kitGlowSpark";
            f.x = at.x + .2f * Sin(turn);
            f.y = at.y;
            f.z = at.z + .2f * Cos(turn);
            f.u = Sin(turn) * speed;
            f.v = Random.Range(.3f, 2.6f) * strength;
            f.w = Cos(turn) * speed;
            f.ttl = Random.Range(.35f, .8f);
            f.size = .06f * strength * Random.Range(.6f, 1.3f);
        }
        StartShockwave(at, 1.5f * strength);
    }

    /// <summary>Verbucht einen Dämpfungssprung und vergibt Stufen.</summary>
    void GainBoostSkill()
    {
        if (boostSkillLevel >= boostSkillMaxLevel)
            return;
        boostSkillProgress += 1;
        bool leveled = false;
        while (
            boostSkillLevel < boostSkillMaxLevel && boostSkillProgress >= BoostSkillRequirement()
        )
        {
            boostSkillProgress -= BoostSkillRequirement();
            boostSkillLevel++;
            leveled = true;
        }
        if (boostSkillLevel >= boostSkillMaxLevel)
            boostSkillProgress = 0;
        if (!leveled)
            return;
        skillLevelUpToast = cfg.notice;
        orbLevelUpType = 3;
        Sound("reward", .72f);
    }

    /// <summary>Teil des Spielstands, nur von SaveSession am Terminal aufgerufen.</summary>
    void SaveBoots()
    {
        PlayerPrefs.SetInt("fernlicht.jumpBoots", boots ? 1 : 0);
        PlayerPrefs.SetInt("fernlicht.boostSkillLevel", boostSkillLevel);
        PlayerPrefs.SetFloat("fernlicht.boostSkillProgress", boostSkillProgress);
    }

    /// <summary>Liest Stiefel und Fertigkeit aus dem Spielstand oder beginnt ohne beides.</summary>
    void LoadBoots(bool resume)
    {
        boots = resume && PlayerPrefs.GetInt("fernlicht.jumpBoots", 0) == 1;
        boostSkillLevel = resume
            ? Mathf.Clamp(PlayerPrefs.GetInt("fernlicht.boostSkillLevel", 1), 1, 30)
            : 1;
        boostSkillProgress = resume
            ? Max(0, PlayerPrefs.GetFloat("fernlicht.boostSkillProgress", 0))
            : 0;
    }

    // ---------------------------------------------------------------- Darstellung

    const float SpringHeight = .11f, // entspannte Höhe der Gasfeder unter der Sohle (m)
        SoleHeight = .074f; // Dicke von Sohle und Bodenplatte zusammen (m)
    float springClock = 0; // Zeitpunkt der letzten Federberechnung
    Vector3 waveAt; // Mitte der lila Stoßwelle
    float waveStart = -9;
    float waveSize = 1;

    void StartShockwave(Vector3 at, float size)
    {
        waveAt = at;
        waveStart = clock;
        waveSize = size;
    }

    /// <summary>Zwei Ringe, die über den Boden auseinanderlaufen.</summary>
    void DrawShockwave()
    {
        float t = (clock - waveStart) / .5f;
        if (t < 0 || t >= 1)
            return;
        for (int i = 0; i < 2; i++)
        {
            float k = Sat(t * 1.25f - .25f * i);
            if (k <= 0 || k >= 1)
                continue;
            float size = waveSize * (.25f + 1.1f * (1 - Sq(1 - k)));
            Put(
                "kitGlowRing",
                waveAt.x,
                waveAt.y + .06f + .22f * k + .1f * i,
                waveAt.z,
                clock,
                0,
                0,
                size,
                2.2f * (1 - k),
                size,
                false
            );
        }
    }

    /// <summary>Höhe der Federn im Moment.</summary>
    float SpringNow => SpringHeight * (1 - .8f * Mathf.Clamp(bootSpring.at, -.35f, 1));

    /// <summary>Anteil der Drehung von 0 bis 1. Sie beginnt schnell und läuft bis zum Aufkommen aus.</summary>
    float SpinPart()
    {
        float t = Sat((clock - spinStart) / spinSeconds);
        return 1 - (1 - t) * (1 - t) * (1 + .4f * t);
    }

    /// <summary>Geplante Umdrehungen der Figur im Moment, ohne Lenken.</summary>
    float TurnsNow() => Lerp(spinFrom, spinGoal, SpinPart());

    float spinAngle, // Drehung der gezeichneten Figur gegenüber der Laufrichtung (rad)
        spinShare, // SpinPart im letzten Bild
        spinFace, // Laufrichtung im letzten Bild
        spinSeen = -1; // Zeitpunkt der letzten Berechnung

    /// <summary>
    /// Dreht die Figur im Dämpfungssprung gleichmäßig weiter, auch wenn der Spieler dabei lenkt: Eine neue
    /// Laufrichtung hält die sichtbare Drehung weder an noch dreht sie zurück. Der Rest des Wegs wird neu verteilt,
    /// sodass die Figur beim Aufkommen trotzdem in Laufrichtung schaut.
    /// </summary>
    void TickSpin()
    {
        if (spinSeen == clock)
            return;
        float share = SpinPart(),
            passed = clock - spinSeen,
            steered = Delta(bodyFace - spinFace);
        bool fresh = passed < 0 || passed > .25f;
        spinSeen = clock;
        spinFace = bodyFace;
        if (share >= 1 || spinGoal <= spinFrom)
        {
            spinAngle = 0;
            spinShare = 1;
            return;
        }
        if (fresh || cfg.boostSpinSteady < .5f)
        {
            spinAngle = 6.2831853f * TurnsNow();
            spinShare = share;
            return;
        }
        // Beim Abstoß beginnt die Kurve neu
        float before = share < spinShare ? 0 : spinShare,
            planned = 6.2831853f * (spinGoal - spinFrom) * (1 - before),
            left = spinSeconds - (clock - spinStart);
        spinAngle -= steered;
        // Kurz vor dem Aufkommen reicht der kürzere Weg, sonst käme noch eine ganze Umdrehung dazu
        float least = left < .25f ? -1.2f : .5f * planned,
            rest = least + Loop(-spinAngle - least, 6.2831853f);
        while (rest < planned - 3.1415927f)
            rest += 6.2831853f;
        spinAngle += rest * Sat((share - before) / Max(.0001f, 1 - before));
        spinShare = share;
    }

    /// <summary>
    /// Stellt die ganze Figur auf ihre Federn und dreht sie im Dämpfungssprung um die eigene Achse. Gilt bis
    /// ReleaseFigure für alles, was mit Root gezeichnet wird.
    /// </summary>
    void TurnFigure(float a, float h, float c)
    {
        bootSpring.goal =
            boostSquash > 0 ? 1
            : !grounded ? -.3f
            : .12f;
        float passed = clock - springClock;
        springClock = clock;
        if (passed < 0 || passed > .25f)
            bootSpring.Snap();
        else
            for (; passed > 0; passed -= .004f)
                bootSpring.Step(Min(passed, .004f), 1);
        // Auf dem Motorrad legt sich die Figur mit ihm in die Kurve
        if (InYard && OnBikeSeat && Abs(bikeLean) + Abs(bikePitch + bikeDip) > .5f)
        {
            figureMoved = true;
            var seat = new Vector3(a, h, c);
            figureTurn =
                Matrix4x4.Translate(seat)
                * Matrix4x4.Rotate(Quaternion.Euler(0, bikeTurn, 0) * Quaternion.Euler(-bikePitch - bikeDip, 0, -bikeLean) * Quaternion.Euler(0, -bikeTurn, 0))
                * Matrix4x4.Translate(-seat);
            return;
        }
        figureMoved = WearingBoots && !Fallen;
        var foot = new Vector3(a, h, c);
        TickSpin();
        if (figureMoved)
            figureTurn =
                Matrix4x4.Translate(foot + Vector3.up * (SpringNow + SoleHeight))
                * Matrix4x4.Rotate(Quaternion.Euler(0, spinAngle * Mathf.Rad2Deg, 0))
                * Matrix4x4.Translate(-foot);
        if (characterEditorOpen || !TurnIntoSeat(a, h, c))
            TurnForStory(a, h, c);
        if (OnShell || InCapsule)
        {
            figureMoved = true;
            Vector3 pivot = foot + Vector3.up*(InCapsule ? .95f : 0);
            Quaternion q = InCapsule ? RiderTurn(0) : boardRotation * Quaternion.Inverse(Rotation(bodyFace,0,0));
            figureTurn = Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(q)*Matrix4x4.Translate(-pivot);
        }
        LayFigure(a, h, c);
        if (characterEditorOpen)
        {
            // Der Schlag auf den Knopf erschüttert Roboter und Figur gemeinsam
            figureTurn = BotJolt(new Vector3(a, h, c));
            figureMoved = true;
        }
    }

    bool figureTilted; // die Figur wurde im letzten Aufruf gedreht gezeichnet

    void ReleaseFigure()
    {
        figureTilted = figureMoved;
        figureMoved = false;
    }

    /// <summary>
    /// Haltung im Dämpfungssprung: beim Steigen Arme eng an der Brust und Beine zusammen wie bei einer Pirouette, zum
    /// Aufkommen öffnen sich die Arme.
    /// </summary>
    void PoseBoost(float blend)
    {
        float open = Curve(Sat((SpinPart() - .8f) * 5)),
            tight = (1 - open) * blend;
        torsoLean.Aim(-.04f, tight);
        torsoTwist.Aim(-.3f, tight);
        headTurn.Aim(.45f, tight);
        headNod.Aim(-.12f, tight);
        for (int s = -1; s <= 1; s += 2)
        {
            Arm arm = arms[(s + 1) / 2];
            arm.swing.Aim(s == 1 ? -.75f : -.95f, tight);
            arm.elbow.Aim(-2.05f, tight);
            arm.spread.Aim(-.42f, tight);
            arm.spread.Aim(1.15f, open * blend);
            arm.elbow.Aim(-.3f, open * blend);
        }
    }

    /// <summary>In die Knie, solange die Federn gestaucht werden.</summary>
    void PoseSquash()
    {
        if (boostSquash <= 0)
            return;
        hipHeight.goal -= .26f;
        torsoLean.goal += .3f;
        foreach (Arm arm in arms)
        {
            arm.swing.Aim(.75f, .9f);
            arm.elbow.Aim(-.35f, .9f);
        }
    }

    /// <summary>Beine im Dämpfungssprung: gestreckt und zusammen, Zehen nach unten, zum Aufkommen wieder gerade.</summary>
    bool BoostFoot(Foot foot, out float front, out float up, out float pitch)
    {
        front = up = pitch = 0;
        if (!boosting)
            return false;
        float open = Curve(Sat((SpinPart() - .8f) * 5));
        bool rear = foot.side != airLead;
        front = Lerp(rear ? -.05f : .06f, rear ? -.08f : .1f, open);
        up = Lerp(rear ? .2f : .05f, .03f, open);
        pitch = Lerp(rear ? .85f : .55f, -.1f, open);
        return true;
    }

    /// <summary>Die Stiefel sitzen am Fuß. Bis sie dort angekommen sind, bleiben die alten Schuhe an.</summary>
    bool WearingBoots => boots && !characterEditorOpen && !Stowing("boots");

    /// <summary>
    /// Zeichnet den Sprungstiefel anstelle des Schuhs. Er richtet sich nach den Maßen des Fußmodells und passt deshalb zu
    /// Raumanzug, Winterkleidung und jeder späteren Figur. Der Schuh dreht sich mit dem Fuß (turn), der Schaft mit dem
    /// Schienbein (shin), so sitzt der Stiefel auch beim Laufen und Ducken am Bein. Alles gilt relativ zum Bezugspunkt.
    /// </summary>
    void DrawBoot(string footModel, Vector3 ankle, Quaternion turn, Quaternion shin)
    {
        if (!meshes.TryGetValue(footModel, out Mesh mesh))
            return;
        Matrix4x4 before = parent;
        FitBoot(mesh.bounds, out Vector3 at, out Vector3 size);
        parent = before * Matrix4x4.TRS(ankle, shin, Vector3.one);
        Put("kitBootTop", 0, at.y, .004f, 0, 0, 0, size.x, size.y, size.x, true);
        parent = before * Matrix4x4.TRS(ankle, turn, Vector3.one);
        BootParts(at, size, SpringNow);
        parent = before;
    }

    /// <summary>Lage und Größe des Stiefels für einen Fuß. Das Modell passt zu den Maßen REF im Bauskript.</summary>
    static void FitBoot(Bounds foot, out Vector3 at, out Vector3 size)
    {
        const float half = .115f,
            low = -.08f,
            back = -.135f,
            front = .235f;
        size = new Vector3(foot.extents.x / half, 1, foot.size.z / (front - back));
        // Die Höhe folgt der Breite, der Schaft soll sich nicht in die Länge ziehen
        size.y = size.x;
        at = new Vector3(foot.center.x, foot.min.y - low * size.y, foot.min.z - back * size.z);
    }

    /// <summary>Stiefel, Gasfeder und Bodenplatte. at ist der Knöchel, spring die Höhe der Feder.</summary>
    void BootParts(Vector3 at, Vector3 size, float spring)
    {
        const float sole = -.118f; // Unterseite des Stiefelmodells
        float under = at.y + sole * size.y;
        Put("kitBootLow", at.x, at.y, at.z, 0, 0, 0, size.x, size.y, size.z, true);
        // Auf dem Wasserplaneten drehen sich die Federn als Antrieb
        float turn = SpringDrive ? springTurn : 0;
        spring *= 1 + .8f * springRate;
        Put("kitSpring", at.x, under, at.z, turn, 0, 0, size.x, spring, size.z, true);
        Put("kitPlate", at.x, under - spring, at.z, turn, 0, 0, size.x, size.y, size.z, true);
        if (!SpringDrive || cfg.rotorSize <= 0)
            return;
        // Bootsrotoren: zwei Schrauben je Feder, die gegenläufig drehen
        float wide = .72f * cfg.rotorSize * (.55f + .45f * springRate);
        Put(
            "boatRotor",
            at.x,
            under - spring * .45f,
            at.z,
            -turn,
            0,
            0,
            .8f * wide,
            wide,
            .8f * wide,
            true
        );
        Put("boatRotor", at.x, under - spring - .05f, at.z, turn, 0, 0, wide, wide, wide, true);
    }

    /// <summary>Ein einzelner Stiefel, der in der Welt liegt.</summary>
    void DrawLooseBoot(Vector3 at, float heading)
    {
        Root(at.x, at.y + .154f + SpringHeight, at.z, heading, 0, 0, 1);
        Part("kitBootTop", 0, 0, 0, 0, 0);
        BootParts(Vector3.zero, Vector3.one, SpringHeight);
    }
}

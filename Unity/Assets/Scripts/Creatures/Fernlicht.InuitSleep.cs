using UnityEngine;

// Der Inuit schläft nachts in seinem Iglu: Abends geht er hinein und die Tür fährt zu, morgens kommt er wieder heraus.
// Solange er weg ist, lässt er sich nicht ansprechen und bewacht das Lager nicht. Draußen hört man nur sein
// Schnarchen, über dem Eingang steht dazu "zZzZzZz" (Texte: inuit.sleep). Werte: Debug-Menü, Seite Inuit.
//
// Die Heilstation im Eingang bleibt nutzbar, sie wirkt durch die Tür.
public sealed partial class Fernlicht
{
    const string IglooDoorId = "iglooDoor"; // Kennung von Modell und Hindernis der Tür
    const float SnorePause = 3.9f; // Abstand der Schnarchlaute (s), der Klang dauert gut 3 s

    bool inuitBedtime = false; // geht schlafen oder schläft
    float inuitDoor = 0; // 0 = Tür offen (im Boden versenkt), 1 = geschlossen
    float snoreTimer = 0; // Zeit bis zum nächsten Schnarchen
    float snoreAge = 99; // Zeit seit dem letzten Schnarchen

    /// <summary>Steht an seinem Platz und ist ansprechbar.</summary>
    bool InuitHome => !inuitJailed && !inuitBedtime && !HostAway;

    /// <summary>Mitte der Tür am Boden.</summary>
    Vector3 IglooDoor => new Vector3(nx - 3, H(nx - 3, nz - 1.65f), nz - 1.65f);

    /// <summary>
    /// Legt die Tür als Hindernis an. Läuft nach PlaceNewSpecies, damit bekannte Seeds gleich bleiben. Ob sie im Weg
    /// steht, entscheidet Exists.
    /// </summary>
    void PlaceIglooDoor()
    {
        Vector3 at = IglooDoor;
        Box(IglooDoorId, at.x, at.y, at.z, 1.86f, 2.06f, .22f, 0);
    }

    /// <summary>Schlafenszeit, Weg ins Iglu, Tür und Schnarchen.</summary>
    void TickInuitSleep(float dt, float nightLevel)
    {
        bool night =
            cfg.inuitSleeps > .5f
            && nightLevel >= Max(.02f, cfg.inuitSleepFrom - (inuitBedtime ? .2f : 0));
        // Er lässt niemanden mitten im Gespräch stehen. Eine Einladung zur Suppe gilt nachts nicht, wenn die Tür
        // verriegelt ist, dann wartet er am Morgen wieder.
        if (
            night
            && !inuitBedtime
            && (
                dialog != 0
                || feedbackTimer > 0 && speaker == 1
                || Visiting
                || ending == EndingInvited && cfg.inuitLocked < .5f
            )
        )
            night = false;
        if (inuitJailed) // sein Iglu steht leer und offen
            night = false;
        inuitBedtime = night;
        // Wer gerade erst ankommt, sieht den fertigen Zustand
        bool far = fade > .9f || D(nx, nz) > 60;
        // Den Weg an seinen Tisch und zurück geht er wie beim Besuch, siehe TickHost. Die Tür schließt niemanden ein, aber
        // einmal zu, bleibt sie bis zum Morgen verriegelt: Auch wer davorsteht, öffnet sie nicht.
        bool locked = cfg.inuitLocked > .5f && inuitDoor >= 1 && !InIglooRoom();
        float shut = inuitBedtime && hostSeat >= 1 && (locked || !InsideIgloo()) ? 1 : 0;
        if (inuitDoor != shut)
        {
            if (!far && (inuitDoor == 0 || inuitDoor == 1))
                SoundAt("iglooDoor", .6f, nx - 3, H(nx, nz) + 1, nz - 1.65f);
            inuitDoor = far ? shut : Mathf.MoveTowards(inuitDoor, shut, dt / 1.3f);
        }
        snoreAge += dt;
        if (inuitDoor < 1)
        {
            snoreTimer = 1.2f;
            snoreAge = 99;
            return;
        }
        snoreTimer -= dt;
        if (snoreTimer > 0)
            return;
        snoreTimer = SnorePause;
        snoreAge = 0;
        if (cfg.inuitSnore > 0)
            SoundAt("snore", cfg.inuitSnore, nx - 3, H(nx, nz) + 1.2f, nz - 1.5f);
    }

    /// <summary>Steht die Figur im Raum hinter der Tür?</summary>
    bool InIglooRoom() => Dist(x - nx + 3, z - nz + 7) < 3.9f;

    /// <summary>Steht die Figur im Iglu oder in der Türöffnung?</summary>
    bool InsideIgloo() => InIglooRoom() || Abs(x - nx + 3) < 1.25f && z < nz - 1 && z > nz - 7;

    /// <summary>Zeichnet den Inuit, wo er gerade ist, und die Tür des Iglus.</summary>
    void DrawInuitCamp()
    {
        DrawIglooPot();
        if (inuitDoor < .95f && !inuitJailed)
        {
            Vector3 host = HostAt();
            Person(host.x, host.y, host.z, guardYaw, 2, true);
        }
        if (inuitDoor <= 0)
            return;
        Vector3 door = IglooDoor;
        Put(
            IglooDoorId,
            door.x,
            door.y - 2.35f * (1 - Curve(inuitDoor)),
            door.z,
            0,
            0,
            0,
            1,
            1,
            1,
            false
        );
    }

    /// <summary>"zZzZzZz" über dem Eingang, schwillt mit jedem Schnarchen an.</summary>
    void DrawSnore()
    {
        if (inuitDoor < 1 || state != StatePlaying || !HudShown(hudSpeech))
            return;
        float range = cfg.inuitSnoreText;
        var at = new Vector3(nx - 3, H(nx, nz) + 2.95f, nz - 1.2f);
        float shown =
            Sat((range - D(at.x, at.z)) * .5f) * Sat(snoreAge * 3) * Sat((3.3f - snoreAge) * 2.2f);
        if (shown <= .01f)
            return;
        // Steigt im Rhythmus des Atems auf und schaukelt dabei
        at.y += .12f * Sin(snoreAge * 1.9f);
        at.x += .05f * Sin(snoreAge * 4);
        Vector3 spot = viewCamera.WorldToViewportPoint(at);
        if (spot.z < .2f || spot.x < -.1f || spot.x > 1.1f || spot.y < -.1f || spot.y > 1.1f)
            return;
        string text = Txt("inuit.sleep");
        Vector2 design = SpeechSize(text);
        Vector2 size = design * Unit * (.8f + .22f * Sin(Sat(snoreAge / 3.3f) * 3.14159f));
        DrawSpeech(
            new Rect(
                spot.x * ScreenW - size.x * .5f,
                (1 - spot.y) * ScreenH - size.y,
                size.x,
                size.y
            ),
            design.x,
            text,
            1,
            shown
        );
        uiAlpha = 1;
    }
}

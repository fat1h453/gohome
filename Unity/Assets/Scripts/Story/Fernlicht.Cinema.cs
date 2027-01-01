using UnityEngine;

// Filmische Inszenierung vom Zauber des Königs über den Zellenflug bis zur Bergung und des Drachenflugs: Schnittfolge,
// Kinobalken, kurze Zeitlupen, Mienen, Laute und Klangakzente. Alles hängt nur von den Uhren der Szenen ab.
// Regler: Debug-Seite "Cinema". Laute und Musik: Tools/generate_sounds.py (CINE_SOUNDS).
public sealed partial class Fernlicht
{
    const int MoodTerror = 0, // aufgerissener Mund, Schreckaugen
        MoodStrain = 1, // Zähne zusammen, die Fliehkraft drückt
        MoodAwe = 2, // kleines rundes Oh
        MoodDaze = 3, // benommen, Kopf pendelt
        MoodRelief = 4; // ausatmen, breiter weicher Mund

    float cineBar, // Kinobalken, 0 bis 1
        cineBarClock,
        voiceHold; // Sekunden, in denen im Drachenflug der Mund offen steht

    bool Filming =>
        courtScene >= MagicScene && courtScene <= RescueScene || InRealm && (story == StoryToss || story == StoryFlight);

    /// <summary>Im Drachenflug stören die Anzeigen das Bild.</summary>
    bool CineHidesHud => cfg.cineHud < .5f && !hudEditing && InRealm && (story == StoryToss || story == StoryFlight);

    void DrawCineBars()
    {
        float step = Mathf.Clamp(clock - cineBarClock, 0, .1f);
        cineBarClock = clock;
        cineBar = Mathf.MoveTowards(cineBar, Filming && state == StatePlaying ? 1 : 0, step / Max(.05f, cfg.cineBarTime));
        float high = ScreenH * cfg.cineBars * .01f * Smooth01(cineBar);
        if (high < .5f)
            return;
        Fill(new Rect(0, 0, ScreenW, high), Color.black);
        Fill(new Rect(0, ScreenH - high, ScreenW, high), Color.black);
    }

    // ---------------------------------------------------------------- Zeitlupe

    /// <summary>0 bis 1 kurz nach einem Ereignis, since in Sekunden der Szene.</summary>
    float SlowWindow(float since) => since < 0 ? 0 : Sat(since * 12) * (1 - Smooth01((since - .7f * cfg.cineSlowTime) / Max(.01f, .3f * cfg.cineSlowTime)));

    /// <summary>Tempo der Zellensequenz: verlangsamt beim Aufreißen der Tür, beim Fall und vor dem Überschallflug.</summary>
    float CourtTempo()
    {
        float slow = 0;
        if (courtScene == SpaceScene)
            for (int k = 1; k <= HitCount; k += 3) // die großen Schläge, siehe GreatHit
                slow = Max(slow, SlowWindow(courtClock - HitMoment(k)));
        else if (courtScene == RescueScene)
            slow = Max(SlowWindow(courtClock - beats[BeatRip]), SlowWindow(courtClock - beats[BeatLoose] - SlideTime));
        return Lerp(1, cfg.cineSlow, slow);
    }

    float FlightSeconds(float part) => (DuelPart - part) * PathLength / Max(1, dragonPace);

    float FlightTempo() => Lerp(1, cfg.cineSlow, SlowWindow(FlightSeconds(StrikePart)));

    // ---------------------------------------------------------------- Mienen

    /// <summary>Miene eines Insassen, 0 = Figur, 1 = Inuit.</summary>
    int MoodOf(int i)
    {
        float t = courtClock;
        if (story == StoryToss)
            return MoodTerror;
        if (story == StoryFlight)
            return storyTime < 3.4f || DuelPart > SlipPart ? MoodTerror
                : duelTime <= 0 ? MoodAwe
                : MoodStrain;
        if (courtScene <= MagicScene)
            return i == 0 ? MoodAwe : MoodTerror;
        if (courtScene <= LaunchScene)
            return MoodStrain;
        if (courtScene == SpaceScene)
            return t < HitMoment(1) ? MoodAwe
                : Hyper > .3f && i == 0 ? MoodStrain
                : MoodTerror;
        if (courtScene == DescentScene)
            return MoodTerror;
        if (courtScene == SkidScene)
            return MoodStrain;
        if (courtScene != RescueScene || t > beats[BeatLand + i])
            return MoodDaze;
        return t < beats[BeatLift] ? MoodDaze
            : t < beats[BeatShot] ? MoodAwe
            : t < beats[BeatRip] ? MoodTerror
            : t < beats[BeatFlip] ? MoodRelief
            : t < beats[BeatLoose + i] ? MoodStrain
            : MoodTerror;
    }

    /// <summary>Form des Gesichts: Schreckaugen, Mundbreite und Mundhöhe als Faktoren.</summary>
    (float eyes, float wide, float tall) FaceShape(int i)
    {
        (float eyes, float wide, float tall) shape = MoodOf(i) switch
        {
            MoodStrain => (.8f, 1.35f, .42f),
            MoodAwe => (1.08f, .62f, .95f),
            MoodDaze => (.55f, .7f, .5f),
            MoodRelief => (.7f, 1.2f, .5f),
            _ => (1, 1, 1),
        };
        float k = cfg.cineFaces;
        return (Mathf.LerpUnclamped(1, shape.eyes, k), Mathf.LerpUnclamped(1, shape.wide, k), Mathf.LerpUnclamped(1, shape.tall, k));
    }

    /// <summary>Zusätzliche Kopfhaltung: benommen pendelnd, angespannt zitternd.</summary>
    float MoodTilt(int i) =>
        cfg.cineFaces
        * (
            MoodOf(i) == MoodDaze ? .16f * Sin(clock * 1.7f + 2 * i)
            : MoodOf(i) == MoodStrain && !mild ? .02f * Sin(clock * 5 + i)
            : 0
        );

    // ---------------------------------------------------------------- Laute und Klangakzente

    /// <summary>Ruf passend zur Miene. Leer heißt: Es bleibt beim Schrei.</summary>
    string MoodCall(int i)
    {
        string who = i == 0 ? "hero" : "friend";
        return MoodOf(i) switch
        {
            MoodStrain => who + "Strain",
            MoodAwe => who + "Awe",
            MoodDaze => who + "Groan",
            MoodRelief => who + "Sigh",
            _ => "",
        };
    }

    void Accent(string id, float power = 1) => Sound(id, power * cfg.cineAccent * QuietGain);

    void CineVoice(int i, string kind)
    {
        string call = (i == 0 ? "hero" : "friend") + kind;
        if (!clips.ContainsKey(call) || cfg.cineVoice <= 0)
            return;
        float loud = .7f * cfg.cineVoice;
        AudioClip voice = Voiced(call, clips[call], ref loud);
        foley.PlayOneShot(voice, loud);
        float open = .7f * CallLength(call);
        if (story == StoryFlight)
            voiceHold = open;
        else if (i == 0)
            heroScream = open;
        else
            friendScream = open;
    }

    void CourtAccents(float before, float t)
    {
        bool Now(float beat) => before < beat && t >= beat;
        if (courtScene == LaunchScene && Now(.02f))
            Accent("cineBraam");
        else if (courtScene == SpaceScene)
        {
            if (Now(.3f))
                Accent("cineSwell", .8f);
            if (Now((cfg.hyperPart + .02f) * cfg.podJourney))
                Accent("cineBraam");
        }
        else if (courtScene == DescentScene && Now(.02f))
            Accent("cineRise");
        else if (courtScene == RescueScene)
        {
            if (Now(.7f))
                CineVoice(0, "Groan");
            if (Now(1.5f))
                CineVoice(1, "Groan");
            if (Now(beats[BeatLift] + .3f))
                CineVoice(1, "Awe");
            if (Now(beats[BeatShot] + .05f))
                CineVoice(0, "Gasp");
            if (Now(beats[BeatHooked] + .1f))
                CineVoice(1, "Gasp");
            if (Now(beats[BeatRip] - 1.6f))
                Accent("cineRise", .8f);
            if (Now(beats[BeatRip] + .02f))
                Accent("cineBraam", .8f);
            if (Now(beats[BeatRip] + .35f))
                CineVoice(0, "Sigh");
            if (Now(beats[BeatFlip] + .3f))
                CineVoice(0, "Gasp");
            if (Now(beats[BeatFlip] + 1.1f))
                CineVoice(1, "Strain");
            for (int i = 0; i < 2; i++)
                if (Now(beats[BeatLand + i] + cfg.headStand + cfg.toppleTime + .15f))
                    CineVoice(i, "Groan");
        }
    }

    float RevealPart => Min(.29f, DuelStarts - .07f);

    void FlightAccents(float before, float part, float dt)
    {
        voiceHold -= dt;
        heroMouth = Mathf.MoveTowards(heroMouth, voiceHold > 0 ? 1 : 0, dt * 7);
        bool Now(float at) => before < at && part >= at;
        if (storyTime >= .5f && storyTime - dt < .5f)
            CineVoice(0, "Gasp");
        if (Now(.1f))
            CineVoice(0, "Awe");
        if (Now(RevealPart))
        {
            Accent("cineSwell");
            CineVoice(0, "Awe");
        }
        if (Now(DuelStarts))
        {
            Accent("cineBraam");
            CineVoice(0, "Gasp");
        }
        if (Now(StrikePart))
        {
            Accent("cineBraam", .7f);
            CineVoice(0, "Strain");
        }
        if (Now(SlipPart))
            CineVoice(0, "Strain");
        if (Now(DuelFalls))
            Accent("cineRise");
        if (Now(Lerp(DuelFalls, 1, .3f)))
            Cue(ExtraSound.HeroYell, "ahhCryD", HeroPoint);
    }

    // ---------------------------------------------------------------- Kamera

    /// <summary>Freie Einstellung. Anders als ChapterView kennt sie nur Brennweite, Gewicht, Wackeln und Schräglage.</summary>
    void CineView(Vector3 focus, Vector3 offset, float lens, float weight = 1, float jolt = 0, float bank = 0)
    {
        if (weight <= 0)
            return;
        float blend = Smooth01(weight),
            shaky = mild ? 0 : cfg.cineShake,
            oldYaw = ang,
            oldPitch = pan;
        // Leichtes Atmen der Handkamera, dazu das harte Zittern bei Schlägen
        Vector3 hand = new Vector3(Sin(clock * .9f), Sin(clock * 1.3f + 1), Sin(clock * .7f + 2)) * (.012f * offset.magnitude),
            noise = new Vector3(Sin(clock * 47), Cos(clock * 39), Sin(clock * 31)) * jolt;
        Vector3 eye = Vector3.Lerp(new Vector3(cx, cy, cz), focus + offset + shaky * (hand + noise), blend);
        (cx, cy, cz) = (eye.x, eye.y, eye.z);
        LookAt(focus.x, focus.y, focus.z);
        ang = oldYaw + Delta(ang - oldYaw) * blend;
        pan = Lerp(oldPitch, pan, blend);
        roll = Lerp(roll, mild ? 0 : bank, blend);
        fov = Lerp(fov, Mathf.Clamp(lens / Max(.3f, cfg.cineZoom), 12, 100), blend);
    }

    /// <summary>Kopf eines Insassen in der Welt.</summary>
    Vector3 RiderHead(int i) =>
        podCentre + occupant[i] + (AfterCrash ? rescueTurn[i] : RiderTurn(i)) * new Vector3(0, .62f, .05f);

    bool CineCuts => cfg.cineCuts > .5f && !mild;

    /// <summary>Nummer und Alter der Einstellung im All. Geschnitten wird auf den Schlag, aber nie hektisch.</summary>
    (int shot, float age, float lasts) SpaceShot(float t)
    {
        int shot = 0;
        float since = 0;
        for (int k = 1; k <= HitCount; k++)
        {
            float at = HitMoment(k);
            if (k > 1 && at - since < cfg.cineHold)
                continue;
            if (at > t)
                return (shot, t - since, at - since);
            since = at;
            shot++;
        }
        return (shot, t - since, Max(.1f, cfg.podJourney - since));
    }

    void SpaceCamera()
    {
        var (shot, age, lasts) = SpaceShot(courtClock);
        float q = Sat(age / Max(.1f, lasts)),
            jolt = .16f * impactStrength + .025f * Hyper;
        if (shot == 0)
        {
            // Weite Totale, langsam heran: Die Zelle ist winzig im Universum
            CineView(podCentre, Vector3.Lerp(new Vector3(17, 9, -25), new Vector3(4, 1.6f, -9), Smooth01(q)), 50, 1, 0, .1f * (1 - q));
            return;
        }
        switch ((shot - 1) % 5)
        {
            case 0: // Gesicht der Figur
                Close(0);
                break;
            case 1: // seitliche Verfolgung, die Hindernisse schießen vorbei
                CineView(podCentre + Vector3.forward * 2, new Vector3(-11 + 2 * q, 1.2f, Lerp(3, -3, q)), 52, 1, jolt, -.12f);
                break;
            case 2: // Gesicht des Inuit
                Close(1);
                break;
            case 3: // von hinten, weit
                CineView(podCentre, new Vector3(3.5f, 2.8f, -Lerp(cfg.zoomFar, .7f * cfg.zoomFar, q)), 58 + 14 * Hyper, 1, jolt, .16f * Sin(courtClock * 1.4f));
                break;
            default: // von vorne unten, die Zelle rast auf das Bild zu
                CineView(podCentre, new Vector3(4.5f, -3.2f, Lerp(17, 8, Smooth01(q))), 46, 1, jolt, .18f);
                break;
        }

        void Close(int i) =>
            CineView(
                Vector3.Lerp(RiderHead(i), podCentre, .25f),
                RiderSpin * new Vector3(i == 0 ? .9f : -.9f, .25f, -Max(PodScale + 1.3f, cfg.zoomNear * PodScale)),
                Lerp(38, 30, q),
                1,
                .07f * impactStrength, // ruhig, damit man die Gesichter sieht
                // Die Kamera kreist mit den Insassen, das Universum wirbelt um sie herum
                riderTurnAt * Mathf.Deg2Rad + (i == 0 ? .1f : -.1f)
            );
    }

    /// <summary>Zwischenschnitte der Bergung über den ruhigen Einstellungen aus RescueShotAt.</summary>
    void RescueCuts(float t)
    {
        float jolt = .12f * impactStrength;
        if (t > .35f && t < cfg.rescueWait + .5f)
        {
            // Benommene Gesichter hinter dem Eis
            CineView(.5f * (RiderHead(0) + RiderHead(1)), new Vector3(Lerp(-.9f, .6f, t / 2), .35f, -2.6f * PodScale), 34);
            return;
        }
        if (t > beats[BeatHooked] && t < beats[BeatRip] - .32f)
        {
            // Beide sehen den Haken in der Tür. Die Tür zeigt nach -x zum Abschleppauto
            CineView(.5f * (RiderHead(0) + RiderHead(1)), new Vector3(-2.5f * PodScale, .3f, -1.2f), 34, 1, .05f * DoorTension(t));
            return;
        }
        if (t > beats[BeatRip] + cfg.doorFly - .1f && t < beats[BeatFlip] + .55f)
        {
            // Erleichterung in der offenen Tür, gleich dreht der Kran
            CineView(.5f * (RiderHead(0) + RiderHead(1)), new Vector3(-Lerp(2.5f, 2.1f, Between(t, beats[BeatRip], beats[BeatFlip])) * PodScale, .1f, 1.1f), 32);
            return;
        }
        if (t > beats[BeatLoose] - .15f && t < beats[BeatLand] - .08f)
        {
            // Froschperspektive: Sie fallen dem Bild entgegen
            Vector3 ground = HeadSpot(0) + new Vector3(-3.4f, .5f, -3.6f),
                focus = Vector3.Lerp(podCentre + Vector3.down, podCentre + occupant[0], .65f);
            CineView(focus, ground - focus, 58, 1, jolt, .14f);
        }
    }

    /// <summary>
    /// Gewicht einer Einstellung zwischen zwei Anteilen der Flugbahn, mit weichem Ein- und Ausstieg. Wechselt die Blickseite,
    /// wird hart geschnitten, sonst schwenkte die Kamera durch den leeren Himmel.
    /// </summary>
    float FlightWeight(float from, float to, bool cut = false)
    {
        if (DuelPart < from || DuelPart >= to)
            return 0;
        return cut ? 1 : Sat(Min(FlightSeconds(from), -FlightSeconds(to)) / Max(.05f, cfg.cineBlend));
    }

    void FlightCamera()
    {
        Quaternion turn = Rotation(dragonDir, 0, 0);
        Vector3 face = HeroPoint + Vector3.up * 1.55f;
        float reveal = RevealPart,
            duel = DuelStarts;
        // Direkt nach dem Griff: das Gesicht unter den Krallen, dann öffnet sich das Bild auf den ganzen Drachen
        if (storyTime < 5.6f)
        {
            float back = Smooth01((storyTime - 1.7f) / 2.4f);
            CineView(
                Vector3.Lerp(face, dragonAt, .8f * back),
                turn * Vector3.Lerp(new Vector3(.9f, .1f, 2.7f), new Vector3(9, 2.5f, 14), back),
                Lerp(36, 54, back),
                1,
                .02f,
                .08f * (1 - back)
            );
        }
        // Begleitflug an der Seite durch die Wolken
        float ride = FlightWeight(.17f, .225f);
        if (ride > 0)
        {
            float q = Sat((DuelPart - .17f) / .055f);
            CineView(dragonAt, turn * new Vector3(-13, Lerp(-3, 3, q), Lerp(8, -4, q)), 50, ride, .015f, .1f - .2f * q);
        }
        // Der Blick weitet sich: von hoch hinten über den Rücken auf das Wolkenmeer
        CineView(
            dragonAt + turn * new Vector3(0, -3, 24),
            turn * new Vector3(-6, 9, -44),
            62,
            FlightWeight(reveal, duel) > 0 ? Sat(FlightSeconds(reveal) / Max(.05f, cfg.cineBlend)) : 0
        );
        // Der Eisdrache stößt dazu: beide von vorne
        Vector3 pair = Vector3.Lerp(dragonAt, IceDragonAt(), .4f);
        CineView(pair, turn * new Vector3(5, 1.5f, 24), 54, FlightWeight(duel, Min(DuelClose, StrikePart - .05f), true), .03f, -.12f);
        // Der Inuit greift nach der Hand: von links, damit der Hals des Eisdrachen die Gesichter nicht verdeckt
        CineView(face + turn * new Vector3(.25f, 0, 0), turn * new Vector3(-2.1f, .15f, 2.7f), 48, FlightWeight(ReachPart, DuelFalls, true), .02f, .08f);
        // Sturz: dicht am Gesicht vorbei auf das Meer
        float fall = FlightWeight(DuelFalls + .015f, 1.2f);
        CineView(Vector3.Lerp(face, dragonAt, .3f), turn * new Vector3(3.4f, 3.5f, -9), 66, fall, .09f, .3f * Sin(duelTime * 1.7f));
    }
}

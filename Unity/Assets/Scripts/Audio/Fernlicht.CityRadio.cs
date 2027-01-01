using System.Collections.Generic;
using UnityEngine;

// Autoradio: Aus einigen Wagen und von der Benzinbar klingt derselbe Sender. Alle paar Sekunden dreht jemand am Regler:
// Rasten, Pfeifen und Rauschen, dann der nächste Sprecher. Zu hören ist immer nur das nächste Gerät. Sprecher bleiben
// leiser als die Stadtmusik. Die Texte stehen als Untertitel im Bild (radio.0 bis radio.5).
// Modelle: Blender/build_city_life.py, Klänge: Tools/generate_sounds.py. Regler: Debug-Seite "City Radio".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float radioSets = 5; // Wagen mit Radio auf dem Dach
        public float radioSize = 1.7f;
        public float radioVolume = .4f;
        public float radioStatic = .1f;
        public float radioUnder = .8f; // Sprecher höchstens so laut wie dieser Anteil der Stadtmusik
        public float radioReach = 26; // m
        public float radioEvery = 16; // s je Sender
        public float radioTurnTime = 1.3f; // s
        public float radioSignalEvery = 9; // s
        public float radioCaption = 14; // Untertitel bis zu dieser Entfernung (m), 0 = aus
        public float radioDialEvery = 4; // s zwischen zwei Senderwechseln an einem Wagen
        public float radioDialVolume = .55f;
    }

    IEnumerable<Tool> RadioTools()
    {
        const string page = "City Radio";
        yield return Cfg(page, nameof(Tuning.radioSets), "Cars with a radio", "", 0, StreetCars, whole: true);
        yield return Cfg(page, nameof(Tuning.radioSize), "Radio size", "x", .5f, 4);
        yield return Cfg(page, nameof(Tuning.radioVolume), "Radio volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.radioStatic), "Static volume", "x", 0, 1);
        yield return Cfg(page, nameof(Tuning.radioUnder), "Speaker at most, share of the city music", "x", .1f, 2);
        yield return Cfg(page, nameof(Tuning.radioReach), "Radio heard within", "m", 5, 80);
        yield return Cfg(page, nameof(Tuning.radioEvery), "Station changes every", "s", 6, 90);
        yield return Cfg(page, nameof(Tuning.radioTurnTime), "Turning the dial takes", "s", .3f, 4);
        yield return Cfg(page, nameof(Tuning.radioSignalEvery), "Radio signals every", "s", 2, 60);
        yield return Cfg(page, nameof(Tuning.radioDialEvery), "A car flips channels every", "s", 1, 30);
        yield return Cfg(page, nameof(Tuning.radioDialVolume), "Channel flipping volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.radioCaption), "Subtitles within", "m", 0, 40);
    }

    static readonly float[] StationSpots = { -.82f, .35f, -.3f, .88f, .05f, -.58f }; // Frequenz auf der Skala, -1 bis 1
    static readonly Vector3 KnobAt = new Vector3(.15f, .062f, .08f),
        NeedleAt = new Vector3(.075f, .128f, .0795f);

    int radioStation;
    float radioFrom = -.82f, // Zeigerstellung vor dem Drehen
        radioTurned = -99, // clock beim letzten Drehen
        radioNext, // clock des nächsten Wechsels
        radioSaid = -99, // clock, seit der Untertitel steht
        radioSignal; // clock des nächsten Funksignals
    bool radioSpeaks; // dieser Sender hat schon gesprochen
    AudioSource radioClicks; // Regler und Funksignale

    /// <summary>Zeiger auf der Skala, -1 bis 1. Folgt der Uhr und ist deshalb in jedem Bild weich.</summary>
    float RadioNeedle => Lerp(radioFrom, StationSpots[radioStation], Smooth01(Sat((clock - radioTurned) / Max(.1f, cfg.radioTurnTime))));

    bool RadioTurning => clock - radioTurned < cfg.radioTurnTime;

    /// <summary>Hat dieser Wagen ein Radio auf dem Dach? Verteilt auf Parade und Rundfahrt.</summary>
    bool HasRadio(int car) => (car * 5 + 2) % StreetCars < Whole(cfg.radioSets);

    static Vector3 RoofOf(string model) =>
        ShapeOf(model) switch
        {
            "luxLimo" => new Vector3(0, 1.47f, -.6f),
            "ladyBelle" => new Vector3(0, 1.33f, -.25f),
            "ladyMini" => new Vector3(0, 1.53f, -.1f),
            _ => new Vector3(0, 1.185f, -.12f),
        };

    /// <summary>Nächstes Radio, relativ zu CarFloor.</summary>
    Vector3 NearestRadio(out float away)
    {
        Vector3 best = CitySpot(-16.05f, 148, 1.6f);
        away = Vector3.Distance(best, bikeAt);
        for (int i = 0; i < StreetCars; i++)
        {
            float gap = HasRadio(i) ? StreetGap(i) : float.PositiveInfinity;
            if (gap >= away)
                continue;
            StreetCar(i, out best, out _, out _, out _);
            best += Vector3.up * 1.3f;
            away = gap;
        }
        return best;
    }

    /// <summary>Am Regler drehen: nächster Sender.</summary>
    void TurnRadio()
    {
        radioFrom = RadioNeedle;
        radioStation = (radioStation + 1 + Whole(Scatter(++cityDraws * 13) * (StationSpots.Length - 2))) % StationSpots.Length;
        radioTurned = clock;
        radioNext = clock + Max(4, cfg.radioEvery) * (.8f + .4f * Scatter(cityDraws * 13 + 5));
        radioSignal = clock + cfg.radioTurnTime + Max(1, cfg.radioSignalEvery) * (.6f + .5f * Scatter(cityDraws + 21));
        radioSpeaks = false;
        radioSaid = -99;
        RadioClick("tunerTurn", 1.3f / Max(.3f, cfg.radioTurnTime));
    }

    void RadioClick(string id, float pitch)
    {
        NearestRadio(out float away);
        if (!InRichTown || away > cfg.radioReach || !clips.TryGetValue(id, out AudioClip clip))
            return;
        if (!radioClicks)
            radioClicks = CitySource("City radio", true);
        radioClicks.clip = clip;
        radioClicks.pitch = Mathf.Clamp(pitch, .3f, 3);
        radioClicks.Play();
    }

    float radioDial; // clock des nächsten Senderwechsels an irgendeinem Wagen

    /// <summary>Ein Wagen mit Radio in Hörweite dreht am Sender: Rasten, Pfeifen, manchmal ein Funksignal.</summary>
    void FlipChannels()
    {
        if (clock < radioDial && radioDial - clock < 60)
            return;
        radioDial = clock + Max(.5f, cfg.radioDialEvery) * (.6f + .8f * Scatter(++cityDraws * 11));
        int from = Whole(Scatter(cityDraws * 17) * StreetCars);
        for (int n = 0; n < StreetCars; n++)
        {
            int car = (from + n) % StreetCars;
            if (!HasRadio(car) || StreetGap(car) > cfg.cityReach)
                continue;
            CitySound(Scatter(cityDraws * 19) < .25f ? "tunerBeep" : "tunerTurn", cfg.radioDialVolume, .8f + .5f * Scatter(cityDraws * 23), car);
            return;
        }
    }

    void TickRadio()
    {
        FlipChannels();
        // Nach dem Laden eines Spielstands kann die Uhr zurückspringen
        if (clock >= radioNext || radioNext - clock > 3 * cfg.radioEvery + 20)
        {
            TurnRadio();
            return;
        }
        if (RadioTurning)
            return;
        if (!radioSpeaks)
        {
            radioSpeaks = true;
            radioSaid = clock;
            AudioSource speaker = cityHums[HumSpeaker];
            if (speaker)
            {
                speaker.Stop();
                speaker.volume = 0;
            }
        }
        if (clock < radioSignal)
            return;
        radioSignal = clock + Max(1, cfg.radioSignalEvery) * (.7f + .6f * Scatter(++cityDraws));
        if (!RadioTalks)
            RadioClick("tunerBeep", 1);
    }

    const float SpeakerTime = 4.4f, // Länge der Sprecherklänge (s)
        SpeakerLevel = .44f; // die Stimmen sind bei gleicher Lautstärke gut doppelt so laut wie musicRich

    bool RadioTalks => radioSpeaks && !RadioTurning && clock - radioSaid < SpeakerTime && clock >= radioSaid;

    /// <summary>Einmal je Bild: Rauschen, Sprecher und Regler am nächsten Gerät.</summary>
    void MixRadio(float dt)
    {
        Vector3 at = CarFloor + NearestRadio(out _);
        float loud = cfg.radioVolume * effects,
            hiss = cfg.radioStatic * effects * (RadioTurning ? 2.5f : RadioTalks ? .35f : 1);
        CityHum(HumStatic, "tunerNoise", at, hiss, 1, cfg.radioReach, dt, .8f);
        float speech = RadioTalks ? loud : 0;
        // Die Stadtmusik bleibt vorn, solange sie spielt
        if (music > 0 && cfg.cityMusic > 0)
            speech = Min(speech, cfg.radioUnder * SpeakerLevel * tunes[TuneRich].volume);
        string voice = "tunerVoice" + radioStation % 3;
        CityHum(HumSpeaker, voice, at, speech, 1, cfg.radioReach, dt, 2);
        AudioSource speaker = cityHums[HumSpeaker];
        if (speaker && RadioTalks && !speaker.isPlaying && clock - radioSaid < .5f && speaker.clip && speaker.clip.name == voice)
            speaker.Play();
        if (!radioClicks)
            return;
        radioClicks.transform.position = at;
        radioClicks.maxDistance = Max(6, cfg.radioReach);
        radioClicks.volume = Sat(.7f * loud * cityHear);
    }

    /// <summary>Radio mit drehendem Regler und wanderndem Zeiger. at: Unterseite, Front +z.</summary>
    void DrawRadio(Matrix4x4 at)
    {
        float needle = RadioNeedle;
        Piece("radioBody", at);
        Piece("radioKnob", at * Matrix4x4.TRS(KnobAt, Quaternion.Euler(0, 0, -150 * needle), Vector3.one));
        Piece("radioNeedle", at * Matrix4x4.Translate(NeedleAt + Vector3.right * (.085f * needle)));
        DrawGlow(at.MultiplyPoint3x4(NeedleAt + Vector3.forward * .03f), .3f * cfg.radioSize, RadioTalks ? .3f : .18f, new Color(1, .75f, .4f));
    }

    void DrawRoofRadio(int car, Matrix4x4 body, string model)
    {
        if (HasRadio(car))
            // Die Front zeigt nach hinten, so sieht sie, wer dem Wagen folgt
            DrawRadio(body * Matrix4x4.TRS(RoofOf(model), Quaternion.Euler(0, 180, 0), Vector3.one * cfg.radioSize));
    }

    /// <summary>Was der Sprecher gerade sagt, klein über dem unteren Rand.</summary>
    void DrawRadioCaption()
    {
        if (!InRichTown || !RadioTalks || cfg.radioCaption <= 0)
            return;
        NearestRadio(out float away);
        string line = Txt("radio." + radioStation);
        if (away > cfg.radioCaption || Blank(line))
            return;
        float age = clock - radioSaid;
        Color soft = Cream;
        soft.a = Sat(age * 4) * Sat((SpeakerTime - age) * 3) * Sat((cfg.radioCaption - away) * .5f);
        Write(Place(1000, 40, 1, new Vector2(.5f, .9f)), line, 20, soft, TextAnchor.MiddleCenter);
    }
}

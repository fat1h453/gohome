using UnityEngine;

// Klangwelt der Reise: eigene Musik für Burg, Drachenflug und Piratenschiff, Rufe und Atem der Drachen, mysteriöse
// Laute bei der Abholung und der dumpfe Klang unter Wasser. Die Musik gehört zum Regler "music" und wird nachts nicht
// leiser, denn an diesen Orten gilt die Tageszeit von zu Hause nicht. Regler: Debug-Seiten der jeweiligen Orte.
public sealed partial class Fernlicht
{
    const int TuneNone = -1,
        TuneRoyal = 0,
        TuneEpic = 1,
        TunePirate = 2,
        TuneWar = 3, // der Fuchskönig zaubert die Figur in die Zelle
        TuneWestern = 5, // traurige Gitarre auf dem Schrottplatz
        TuneSoar = 6, // ruhiger Teil des Drachenflugs
        TuneRescue = 7, // Kran und Abschleppauto bergen die Zelle
        TuneTrumpets = 4, // die Zelle fliegt durch das Universum
        TuneRich = 8, // Stadt der reichen Fahrzeuge
        TunePeace = 9, // Vorspann: ruhiger Flug über der Erde
        TuneBattle = 10, // Vorspann: Angriff der Außerirdischen
        TuneTragic = 11; // Vorspann: Niederlage bis zum Aufprall
    static readonly string[] TuneClips = { "musicRoyal", "musicEpic", "musicPirate", "musicWar", "musicTrumpets", "musicWestern", "musicSoar", "musicRescue", "musicRich", "musicPeace", "musicBattle", "musicTragic" };

    readonly AudioSource[] tunes = new AudioSource[TuneClips.Length];
    readonly float[] tuneLevel = new float[TuneClips.Length];
    AudioLowPassFilter seaFilter; // sitzt am Hörer und dämpft deshalb alles
    float seaDeepness; // 0 = Luft, 1 = unter Wasser
    float dragonBreathNext; // Zeit bis zum nächsten Atemzug des Drachen (s)
    float mysteryNext;
    float roarNext;
    int roarVoice;

    void StartTunes()
    {
        clips["musicRich"] = RichTune();
        for (int i = 0; i < tunes.Length; i++)
        {
            tunes[i] = gameObject.AddComponent<AudioSource>();
            tunes[i].clip = clips[TuneClips[i]];
            tunes[i].volume = 0;
            tunes[i].loop = true;
        }
        seaFilter = viewCamera.gameObject.AddComponent<AudioLowPassFilter>();
        seaFilter.enabled = false;
    }

    /// <summary>Musik des Ortes: königlich ab der Ankunft, episch im Wurf und Flug, danach die der Piraten.</summary>
    int TuneNow =>
        IntroTune != TuneNone ? IntroTune
        : !InRealm ? TuneNone
        : YardGloom ? TuneWestern
        : InYard && barrierBroken ? TuneRich
        : courtScene >= MagicScene ? CellTune
        : story == StoryFlight && DuelPart > .05f && DuelPart < DuelStarts ? TuneSoar
        : story == StoryToss || story == StoryFlight ? TuneEpic
        : StoryPlace == PlaceCastle ? TuneRoyal
        : StoryPlace == PlaceShip && story >= StoryWake && story <= StoryWarp ? TunePirate
        : TuneNone;

    /// <summary>
    /// Während der Reise schweigt die Musik der Biome, sonst spielte die des Dschungels mit.
    /// </summary>
    bool TunesRule => InRealm || IntroRules;

    float TuneVolume(int tune) =>
        tune == TuneRoyal ? cfg.royalMusic
        : tune == TuneEpic ? 1.35f * cfg.epicMusic
        : tune == TuneWar ? cfg.warMusic
        : tune == TuneTrumpets ? cfg.trumpetMusic
        : tune == TuneWestern ? cfg.westernMusic
        : tune == TuneSoar ? cfg.soarMusic
        : tune == TuneRich ? cfg.cityMusic * Lerp(1, cfg.raceMusic, showHear) * (1 - .9f * partyHear) // die Party übertönt die Straße
        : tune == TuneRescue ? cfg.rescueMusic
        : tune == TunePeace ? cfg.introPeace
        : tune == TuneBattle ? cfg.introWar
        : tune == TuneTragic ? cfg.introTragic
        : cfg.pirateMusic;

    /// <summary>Blendet die Musik über und taucht den Klang unter Wasser. Einmal pro Bild, auch in der Pause.</summary>
    void MixTunes(float dt)
    {
        MixChapter(dt);
        MixClub();
        int now = TuneNow;
        for (int i = 0; i < tunes.Length; i++)
        {
            float goal =
                now == i ? TuneVolume(i) * music * (state == StatePaused ? .19f : .386f) : 0;
            // Die epische Musik setzt mit dem Wurf ein, die anderen blenden weich über
            if (InYard && barrierBroken && (i == TuneWestern || i == TuneRich))
            {
                float level = TuneVolume(i) * music * (state == StatePaused ? .19f : .386f);
                tuneLevel[i] = (1-ClubMix) * level * (i == TuneWestern ? yardSoak : cityGlow);
            }
            else tuneLevel[i] = Lerp(tuneLevel[i], goal, Sat(dt * TunePace(i, goal > 0)));
            if (tuneLevel[i] > .002f && !tunes[i].isPlaying)
                tunes[i].Play();
            else if (tuneLevel[i] <= .002f && tunes[i].isPlaying)
                tunes[i].Stop(); // beginnt beim nächsten Mal wieder von vorne
            tunes[i].volume = Min(1, tuneLevel[i] * Lerp(.62f, 1, duck));
        }
        bool under = InRealm && (Swimming || story == StoryFaint) && cfg.seaMuffle < 21000;
        seaDeepness = Mathf.MoveTowards(seaDeepness, under ? 1 : 0, dt * (under ? 7 : 1.2f));
        seaFilter.enabled = seaDeepness > 0;
        if (seaDeepness <= 0)
            return;
        // In Oktaven überblenden. Unter Wasser schwankt die Dämpfung leicht mit der Strömung
        float deep = Mathf.Clamp(cfg.seaMuffle * (1 + .14f * Sin(clock * 1.1f)), 60, 22000);
        seaFilter.cutoffFrequency = 22000 * Mathf.Pow(deep / 22000, seaDeepness);
        seaFilter.lowpassResonanceQ = 1 + .5f * seaDeepness;
    }

    // ---------------------------------------------------------------- Stimmen der Drachen

    /// <summary>Gewaltiger Ruf an einem Ort. Drei Stimmen wechseln sich ab.</summary>
    void Colossus(Vector3 at, float volume)
    {
        SoundAt("drakeColossus" + roarVoice, volume * cfg.drakeRoars, at.x, at.y, at.z);
        roarVoice = (roarVoice + 1) % 3;
    }

    /// <summary>Die Abholung beginnt: Der Himmel klingt fremd, noch bevor der Drache zu sehen ist.</summary>
    void BeginMystery()
    {
        Sound("mysteryCall", cfg.callVolume);
        mysteryNext = 6.5f;
        dragonBreathNext = 1.2f;
        roarNext = 1.6f;
    }

    /// <summary>Atem und Rufe des Burgdrachen, solange er unterwegs ist oder in der Nähe ruht.</summary>
    void TickDragonVoice(float dt)
    {
        bool fetches = !InRealm && (dragonAct == DragonComes || Carried);
        mysteryNext -= dt;
        if (fetches && mysteryNext <= 0)
        {
            mysteryNext = 6.5f;
            Sound("mysteryCall", .85f * cfg.callVolume);
        }
        float near = Vector3.Distance(dragonAt, new Vector3(x, y, z));
        dragonBreathNext -= dt;
        if (dragonBreathNext <= 0 && near < 70)
        {
            bool rests = dragonAct == DragonRests;
            dragonBreathNext = rests ? 4.6f : 3.3f;
            SoundAt(
                "dragonBreathe",
                (rests ? .55f : 1.3f) * cfg.dragonBreath * cfg.dragonVolume,
                dragonAt.x,
                dragonAt.y,
                dragonAt.z
            );
        }
        roarNext -= dt;
        if (roarNext > 0 || dragonAct == DragonRests || story != StoryNone)
            return;
        roarNext = Rand(5, 8);
        Colossus(dragonAt, .9f * cfg.dragonVolume);
        shake = Max(shake, .1f);
    }

    /// <summary>Im Flug rufen alle Drachen, auch die fremden in der Ferne.</summary>
    void TickSkyRoars(float dt)
    {
        roarNext -= dt;
        if (roarNext > 0)
            return;
        roarNext = Rand(1.7f, 3.2f);
        int who = roarVoice + Whole(clock * 3);
        Vector3 at = dragonAt;
        if (duelTime > 0)
            at = who % 2 == 0 ? dragonAt : IceDragonAt();
        else if (who % 3 != 0)
        {
            float best = 150;
            foreach (SkyDrake s in skyDrakes)
            {
                float far = Vector3.Distance(s.drake.at, dragonAt);
                if (far >= best)
                    continue;
                best = far;
                at = s.drake.at;
                s.drake.growl = 1;
            }
        }
        Colossus(at, 1.2f * cfg.dragonVolume);
        shake = Max(shake, .14f);
    }

    // ---------------------------------------------------------------- Kamera im Flug

    /// <summary>
    /// Wurf und Drachenflug wirken wie aus der Hand gefilmt: Die Kamera schwankt, kippt in die Kurven und zittert.
    /// Verändert nur das fertige Bild, Steuerung und Blickrichtung bleiben unberührt.
    /// </summary>
    void SwayCamera()
    {
        if (!InRealm || state != StatePlaying || story != StoryToss && story != StoryFlight)
            return;
        float calm = mild ? .15f : 1,
            fight = story == StoryFlight ? Sat(duelTime * .5f) : .4f,
            swing = cfg.duelSwing * calm * Sat(storyTime * .8f),
            tremble = cfg.duelShake * calm * (.006f + .009f * fight);
        float t = clock;
        ang += swing * (.11f * Sin(t * .83f) + .05f * Sin(t * 1.9f + 1));
        pan += swing * (.055f * Sin(t * 1.13f + 2) + .02f * Sin(t * 2.7f));
        roll += swing * (.13f * Sin(t * .71f + .6f) - .35f * dragonBank);
        fov += swing * (4 * Sin(t * .57f) + 5 * Sat((dragonPace - 20) / 30));
        ang += tremble * (Sin(t * 37) + Sin(t * 53 + 1));
        pan += tremble * (Sin(t * 41 + 2) + Sin(t * 61));
        roll += tremble * Sin(t * 47 + 4);
        cx += swing * .5f * Sin(t * .93f);
        cy += swing * .4f * Sin(t * 1.27f + 1);
    }
}

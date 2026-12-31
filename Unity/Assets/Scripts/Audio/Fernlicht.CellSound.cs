// KI-PLAN 1 und 2: Musik und Geräusche von der Königsmagie bis zum Krater. Kriegsmusik, solange der Fuchskönig die Figur in
// die Zelle zaubert, Trompeten im Universum, eine Explosion je Aufprall und Brandgeräusche, solange die Zelle Feuer zieht.
// Regler: Debug-Seite "Cell Sound".
public sealed partial class Fernlicht
{
    int cellBooms; // Explosionen seit dem Start der Zelle

    /// <summary>Musik ab dem Zauber. Die Bergung hat eigene Spannungsmusik, ab der Kopflandung spielt eine einsame Westerngitarre.</summary>
    int CellTune =>
        courtScene <= LaunchScene ? TuneWar
        : courtScene <= DescentScene ? TuneTrumpets
        : courtScene <= SkidScene ? TuneNone
        : InRescue && courtClock < beats[BeatLand] ? TuneRescue
        : TuneWestern;

    /// <summary>Tempo der Überblendung. Dramatische Musik setzt schnell ein, der Einschlag schneidet die Trompeten ab.</summary>
    float TunePace(int tune, bool rises) =>
        tune >= TunePeace ? 1.6f / Max(.05f, rises ? cfg.introFadeIn : cfg.introFadeOut)
        : tune == TuneRich ? 1.6f / Max(.05f, rises ? cfg.richFadeIn : cfg.richFadeOut)
        : tune == TuneEpic && rises ? 6
        : tune == TuneWar && rises ? 1.6f / Max(.05f, cfg.warMusicFade)
        : tune == TuneTrumpets && rises ? 1.6f / Max(.05f, cfg.trumpetMusicFade)
        : tune == TuneTrumpets && courtScene >= SkidScene ? 7
        : tune == TuneWestern && rises ? 1.6f / Max(.05f, cfg.westernFade)
        : (tune == TuneSoar || tune == TuneRescue) && rises ? 1.6f / Max(.05f, cfg.cineMusicFade)
        : tune != TuneWar && courtScene >= MagicScene ? 4
        : 1.7f;

    /// <summary>Explosion beim Aufprall. Drei Aufnahmen wechseln sich ab, sie dürfen sich überlagern.</summary>
    void CellBoom(float power)
    {
        Sound("cellBoom" + cellBooms % 3, power * cfg.cellBoomGain);
        cellBooms++;
    }

    /// <summary>Die Zelle zieht eine Feuerspur, vom Überschallflug bis zum Stillstand im Krater.</summary>
    bool CellBurns =>
        cfg.fireTrail > 0
        && (
            courtScene == SpaceScene && Hyper * cfg.fireTrail > .01f
            || courtScene == DescentScene
            || courtScene == SkidScene
        );

    void TickCellFire()
    {
        if (CellBurns)
            Cue(ExtraSound.CellFire, "cellBurn", HeroPoint, true);
    }

    /// <summary>Beim Rutschen durch den Krater schlägt die Zelle noch ein paar Mal auf. before und now gehen von 0 bis 1.</summary>
    void SkidBooms(float before, float now)
    {
        for (int hop = 1; hop <= 2; hop++)
        {
            float lands = hop * 3.1415927f / SkidHops;
            if (before < lands && now >= lands)
            {
                CellBoom(.62f - .2f * hop);
                impactStrength = Max(impactStrength, .5f * cfg.podImpact);
            }
        }
    }

    const float SkidHops = 9.4f; // Bogenmaß der Hüpfer über die ganze Rutschstrecke
}

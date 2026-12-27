using UnityEngine;

// Die große Reise hinter der Holzburg: Wer König oder Königin angreift, erlebt sie Abschnitt für Abschnitt. Diese Datei
// hält nur den Ablauf und die Orte zusammen, jeder Abschnitt hat seine eigene Datei in diesem Ordner:
//   CastleFight   Regeln und Gegenangriffe in der Burg
//   RoyalWrath    Fesseln aus Pfauenfedern und der Wurf des Königs
//   SkyDuel       Flug durch bunte Wolken, Kampf gegen den Eisdrachen, Absturz
//   WaterPlanet   Schwimmen auf dem Wasserplaneten
//
// Alle Orte liegen bei RealmX nebeneinander entlang z. So gilt InRealm überall, und Klima, Tiere und Wetter zu Hause
// stehen still, ohne dass jede Stelle im Code die neuen Orte kennen muss.
public sealed partial class Fernlicht
{
    const int StoryNone = 0,
        StoryBind = 1, // die Königin fesselt, der König hebt den Stab
        StoryToss = 2, // durch Magie in die Luft
        StoryFlight = 3, // in den Krallen des Burgdrachen, unterwegs greift der Eisdrache an
        StorySink = 4, // beide Drachen gehen unter
        StorySwim = 5; // die Figur schwimmt
    const int PlaceCastle = 0,
        PlaceSea = 1;
    const float SeaZ = 1700; // Mitte des Startbeckens auf dem Wasserplaneten

    int story;
    float storyTime; // Sekunden seit Beginn des Abschnitts
    float storyBlack; // schwarzes Bild, 0 bis 1
    Color storyVeil = Color.clear; // farbiger Schleier vor dem Bild, zum Beispiel in einer Wolke

    static int PlaceAt(float c) => c < 850 ? PlaceCastle : PlaceSea;

    /// <summary>Ort der Reise, an dem die Figur ist. Nur innerhalb von InRealm von Bedeutung.</summary>
    int StoryPlace => PlaceAt(z);

    bool InKnightLand => InRealm && StoryPlace == PlaceCastle;

    /// <summary>Die Handlung führt die Figur, sie nimmt keine Eingaben an.</summary>
    bool StoryHolds =>
        story == StoryBind && storyTime > FeathersFly + FeatherSeconds
        || story >= StoryToss && story <= StorySink;

    /// <summary>Die Figur wird vom Drachen oder von der Handlung getragen.</summary>
    bool Carried => DragonHolds || StoryHolds;

    void StartStory(int next)
    {
        story = next;
        storyTime = 0;
    }

    void ResetStory()
    {
        StartStory(StoryNone);
        storyBlack = 0;
        storyVeil = Color.clear;
        ResetSkyDuel();
    }

    /// <summary>Ein Simulationsschritt vor der Bewegung der Figur.</summary>
    void TickStory(float dt)
    {
        storyVeil.a = Mathf.MoveTowards(storyVeil.a, 0, dt * 1.6f);
        if (story == StoryNone)
            return;
        if (!InRealm)
        {
            // Gerettet, geladen oder über das Debug-Menü nach Hause
            ResetStory();
            return;
        }
        storyTime += dt;
        switch (story)
        {
            case StoryBind:
                TickBinding();
                break;
            case StoryToss:
                TickToss(dt);
                break;
            case StoryFlight:
                TickSkyDuel(dt);
                break;
            case StorySink:
            case StorySwim:
                TickWaterPlanet(dt);
                break;
        }
    }

    /// <summary>Hält die Figur still, solange die Handlung sie führt. Ersetzt Travel.</summary>
    void HoldByStory()
    {
        invul = Max(invul, 1);
        u = w = 0;
        walkRate = 0;
        jump = tap = false;
        attack = Min(attack, 0);
        delay = 0;
        keyFling = false;
    }

    /// <summary>Boden der Orte hinter der Burg.</summary>
    float StoryGround(float a, float c) => SeaGround(a - RealmX, c - SeaZ);

    float StoryEdge(float a, float c) => SeaEdge(a - RealmX, c - SeaZ);

    /// <summary>Licht des Ortes: Unter Wasser ist es dämmrig, egal wie spät es zu Hause ist.</summary>
    float ShownDaylight =>
        InRealm && StoryPlace == PlaceSea && story != StoryFlight ? cfg.seaLight : daylight;

    /// <summary>Nebeldichte hinter der Burg. Im Anflug auf den Planeten bleibt die Sicht frei.</summary>
    float StoryFog => story == StoryFlight ? cfg.fog * cfg.dragonFog : cfg.seaFog;

    /// <summary>Stimmung des Ortes. leaf, dust, snow und tide färben Licht, Nebel und Himmel.</summary>
    void StoryMood(out float gold, out float wet)
    {
        gold = StoryPlace == PlaceCastle || story == StoryFlight ? cfg.realmGold : 0;
        wet = StoryPlace == PlaceSea && story != StoryFlight ? 1 : 0;
    }

    /// <summary>Zeichnet den Ort hinter der Burg und alles, was zur Handlung gehört.</summary>
    void DrawStory()
    {
        if (!InRealm)
            return;
        if (StoryPlace == PlaceSea)
            DrawWaterPlanet();
        DrawSkyDuel();
    }

    /// <summary>Haltung der Figur in den Abschnitten der Reise, Schicht in PoseBody.</summary>
    void PoseStory()
    {
        if (story == StoryNone && !Swimming)
            return;
        PoseBound();
        PoseSwim();
    }

    /// <summary>Kippt oder dreht die ganze Figur, zum Beispiel im Flug oder beim Schwimmen.</summary>
    void TurnForStory(float a, float h, float c)
    {
        if (characterEditorOpen || !StoryTilt(out Quaternion turn, out float pivot))
            return;
        var centre = new Vector3(a, h + pivot, c);
        Matrix4x4 lay =
            Matrix4x4.Translate(centre) * Matrix4x4.Rotate(turn) * Matrix4x4.Translate(-centre);
        figureTurn = figureMoved ? lay * figureTurn : lay;
        figureMoved = true;
    }

    /// <summary>Drehung der Figur um einen Punkt in der Höhe pivot über den Füßen.</summary>
    bool StoryTilt(out Quaternion turn, out float pivot)
    {
        pivot = 1;
        turn = Quaternion.identity;
        if (story == StoryToss)
        {
            turn = TossTumble();
            return true;
        }
        if (!Swimming)
            return false;
        turn = SwimTilt();
        return true;
    }

    /// <summary>Faustschlag am Ort der Reise.</summary>
    void PunchStory()
    {
        if (StoryPlace == PlaceCastle)
            PunchFolk();
    }

    bool SnowballHitsStory(Vector3 delta) => StoryPlace == PlaceCastle && SnowballHitsFolk(delta);

    // ---------------------------------------------------------------- Debug-Menü

    /// <summary>Lässt den nächsten Bewohner dieser Art so reagieren, als hätte die Figur ihn geschlagen.</summary>
    void TestCounter(int kind)
    {
        if (!InKnightLand)
            JumpToRealm();
        Folk best = null;
        foreach (Folk f in knightFolk)
            if (f.kind == kind && (best == null || D(f.at.x, f.at.z) < D(best.at.x, best.at.z)))
                best = f;
        if (best == null)
            return;
        if (D(best.at.x, best.at.z) > 6)
        {
            WarpTo(best.at.x + Sin(best.dir) * 1.8f, best.at.z + Cos(best.dir) * 1.8f, 0);
            yaw = dir = best.dir + 3.1415927f;
        }
        StrikeFolk(best, best.at + Vector3.up);
    }

    void DrawStoryTools()
    {
        ToolNote("The journey behind the castle. Each button starts at that part.");
        DrawGrid(
            ("Flight with the dragon", story == StoryFlight, () => JumpToStory(StoryFlight)),
            ("Water planet", Swimming, () => JumpToStory(StorySink)),
            ("Back to the castle", InKnightLand, JumpToRealm)
        );
    }

    /// <summary>Beginnt die Reise an einem bestimmten Abschnitt.</summary>
    void JumpToStory(int part)
    {
        if (state != StatePlaying && state != StatePaused || Visiting || Flinging)
            return;
        ResetStory();
        if (!InRealm)
            EnterRealm();
        realmVisited = true;
        if (part == StoryFlight)
        {
            WarpTo(RealmX, 30, 0);
            y = 50;
            dragonAt = AboveFigure();
            StartAct(DragonDuels);
            StartSkyFlight();
        }
        else if (part == StorySink)
            EnterSea();
    }

    /// <summary>Schleier und Schwarzbild vor der Welt, hinter den Anzeigen.</summary>
    void DrawStoryVeil()
    {
        var all = new Rect(0, 0, ScreenW, ScreenH);
        if (storyVeil.a > .004f)
            Fill(all, storyVeil);
        if (storyBlack > .004f)
            Fill(all, new Color(0, 0, 0, Curve(storyBlack)));
    }
}

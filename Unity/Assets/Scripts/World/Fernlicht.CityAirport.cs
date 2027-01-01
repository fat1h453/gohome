using System.Collections.Generic;
using UnityEngine;

// Flughafen hinter der Stadt: rundum Zaun, der einzige Weg hinein führt durch die Schranke an der Flughafenstraße. Sie
// öffnet für jedes Fahrzeug davor und wartet, bis es durch ist. Maße: mds/STADTPLAN.md, Modelle: Blender/build_hub.py.
// Flugzeuge, Bahnen und Landeplätze: World/Fernlicht.Planet.cs und CarErrands.cs. Regler: Debug-Seite "City Airport".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float airGateNear = 14; // m
        public float airGateHold = 2.5f; // s offen, nachdem niemand mehr davor steht
        public float airGateTime = .9f; // s je Bewegung
        public float airGateVolume = .7f;
        public float airGateLamp = .8f;
    }

    IEnumerable<Tool> AirportTools()
    {
        const string page = "City Airport";
        yield return Cfg(page, nameof(Tuning.airGateNear), "Barrier: opens within", "m", 4, 25);
        yield return Cfg(page, nameof(Tuning.airGateHold), "Barrier: stays open", "s", .5f, 15);
        yield return Cfg(page, nameof(Tuning.airGateTime), "Barrier: moving takes", "s", .2f, 5);
        yield return Cfg(page, nameof(Tuning.airGateVolume), "Barrier: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.airGateLamp), "Barrier: signal lamps", "x", 0, 2);
    }

    const float AirFront = 244,
        AirBack = 348,
        AirGateA = -SideRoad, // Mitte der Schranke
        Thick = .6f; // halbe Stärke: dünner zöge es das Motorrad beim Aufsetzen nach einem Sprung hindurch
    static readonly Vector2 BoothSpot = new Vector2(-28.5f, 241.6f);

    float airOpen, // 0 = zu, 1 = offen
        airHold; // s, die sie noch offen bleibt
    bool airRising;

    /// <summary>Halb offen kommt das Motorrad noch nicht durch.</summary>
    bool AirGateShut => airOpen < .7f;

    void CalmAirport() => (airOpen, airHold, airRising) = (0, 0, false);

    void AirportSolids(ref float a, ref float c, float round)
    {
        float edge = 44 + RowShift,
            left = .5f * (edge + AirGateA - 4.6f), // Zaun links der Durchfahrt, samt Pfeiler
            right = .5f * (edge - AirGateA - 4.6f);
        CityBox(ref a, ref c, -edge + left - .5f, AirFront, left + .5f, Thick, round);
        CityBox(ref a, ref c, edge - right + .5f, AirFront, right + .5f, Thick, round);
        CityBox(ref a, ref c, 0, AirBack, edge + 2, Thick, round);
        for (int s = -1; s <= 1; s += 2)
            CityBox(ref a, ref c, AirGateA + 5 * s, AirFront, .4f, .4f, round);
        if (AirGateShut)
            CityBox(ref a, ref c, AirGateA, AirFront, 5, Thick, round);
        CityBox(ref a, ref c, BoothSpot.x, BoothSpot.y, 1, 1, round);
    }

    bool AtAirGate(float a, float c, float near) => Abs(a - AirGateA) < 5.5f && Abs(c - AirFront) * CityScale < near;

    void TickAirport(Vector2 me, float dt)
    {
        bool wanted = !onDeck && AtAirGate(me.x, me.y, cfg.airGateNear);
        for (int i = 0; i < ErrandCount && !wanted; i++)
            wanted = errands[i].goal == GoalAir && errands[i].phase % 2 == 1 && AtAirGate(errands[i].at.x, errands[i].at.z, cfg.airGateNear);
        airHold = wanted ? cfg.airGateHold : Max(0, airHold - dt);
        bool up = airHold > 0;
        float before = airOpen;
        airOpen = Mathf.MoveTowards(airOpen, up ? 1 : 0, dt / Max(.1f, cfg.airGateTime));
        if (before != airOpen && (up != airRising || before == 0 || before == 1))
        {
            Vector3 at = CarFloor + CitySpot(AirGateA, AirFront, 1);
            SoundAt("botServo", cfg.airGateVolume, at.x, at.y, at.z, up ? 1 : .85f);
        }
        if (airOpen == 0 && before > 0)
        {
            Vector3 at = CarFloor + CitySpot(AirGateA, AirFront, 1);
            SoundAt("knock", cfg.airGateVolume * .6f, at.x, at.y, at.z);
        }
        airRising = up;
    }

    /// <summary>Muss dieser Wagen noch vor den Schrankenbäumen warten?</summary>
    bool AirGateStops(Errand e, Vector3 way) =>
        e.goal == GoalAir && airOpen < .95f && Abs(e.at.x - AirGateA) < 5 && Abs(way.z) > .5f
        && (AirFront - e.at.z) * Mathf.Sign(way.z) is > 0 and < 4.2f;

    void DrawFence(Vector3 floor, float a0, float c0, float a1, float c1)
    {
        float length = Dist(a1 - a0, c1 - c0),
            turn = -Atan2(c1 - c0, a1 - a0) * Mathf.Rad2Deg;
        bool run = length > 20;
        int count = Mathf.Max(1, Mathf.RoundToInt(length / (run ? 24 : 4)));
        for (int i = 0; i < count; i++)
        {
            float t = (i + .5f) / count;
            ExtraPiece(run ? "airFenceRun" : "airFence", floor + CitySpot(Lerp(a0, a1, t), Lerp(c0, c1, t)), Quaternion.Euler(0, turn, 0),
                new Vector3(length / count / (run ? 24 : 4), 1, 1) * CityScale);
        }
    }

    void DrawAirportGate(Vector3 floor)
    {
        float edge = 44 + RowShift;
        DrawFence(floor, -edge, AirFront, AirGateA - 5.3f, AirFront);
        DrawFence(floor, AirGateA + 5.3f, AirFront, edge, AirFront);
        DrawFence(floor, edge, AirFront, edge, AirBack);
        DrawFence(floor, edge, AirBack, -edge, AirBack);
        DrawFence(floor, -edge, AirBack, -edge, AirFront);
        CityPiece("airBooth", floor, BoothSpot.x, BoothSpot.y, 0, 0);
        CityPiece("airGate", floor, AirGateA, AirFront, 0, 0);
        float lift = 82 * Smooth01(airOpen);
        bool go = airOpen > .95f;
        for (int s = -1; s <= 1; s += 2)
        {
            ExtraPiece("airBoom", floor + CitySpot(AirGateA + 4.64f * s, AirFront, 1.05f), Quaternion.Euler(0, s > 0 ? 180 : 0, 0) * Quaternion.Euler(0, 0, lift), Vector3.one * CityScale);
            float beat = go || !flashes || airOpen <= 0 ? .8f : .35f + .55f * Sat(Sin(clock * 9) * 3);
            if (cfg.airGateLamp > 0)
                DrawGlow(floor + CitySpot(AirGateA + 5 * s, AirFront - .28f, 2.7f), 1.5f, cfg.airGateLamp * beat, go ? new Color(.3f, 1, .45f) : new Color(1, .25f, .15f));
        }
    }
}

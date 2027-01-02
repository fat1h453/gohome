using System;
using System.Collections.Generic;
using UnityEngine;

// Siegerstatus: Nach dem Rennsieg geraten die Stadtfahrzeuge in der Nähe in Ekstase, und das Motorrad verliert mit
// jedem Story-Schritt Rost. Reine Darstellung: Kollision und Wege bleiben, nichts staut sich.
// Der Rost nutzt die Flecken von bikeDirt in Rostfarbe, er folgt allein dem gespeicherten Stand. Regler: "Victory".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float joyRadius = 16, joyTurn = 240, joyTime = 3, joyStrength = 1, joyRest = 7, joyVolume2 = .5f;
        public float rustStart = 1, rustRoad = .75f, rustCity = .55f, rustWashed = .3f, rustParty = .15f, rustChampion;
        public float rustTest = -1; // -1: dem Story-Stand folgen, 0 bis 5: Stufe ansehen
    }

    readonly Dictionary<int, float> joySince = new Dictionary<int, float>();
    float joyHornAt;

    int StoryRustStage =>
        champion ? 5 : bikeJumps && girlMet ? 4 : bikeWashed ? 3 : barrierBroken ? 2 : bike >= Bike.Jump ? 1 : 0;

    float RustAmount
    {
        get
        {
            int stage = cfg.rustTest >= 0 ? Whole(cfg.rustTest) : StoryRustStage;
            return Sat(stage switch { 0 => cfg.rustStart, 1 => cfg.rustRoad, 2 => cfg.rustCity, 3 => cfg.rustWashed, 4 => cfg.rustParty, _ => cfg.rustChampion });
        }
    }

    /// <summary>Rostflecken: dieselbe Geometrie wie der Schmutz, aber rostrot, von hinten her gefüllt und minimal größer.</summary>
    void Rust(string id, Matrix4x4 at)
    {
        int part = Mathf.RoundToInt(RustAmount * 10);
        if (part <= 0 || !meshes.TryGetValue(id, out Mesh whole))
            return;
        string key = id + "#rust" + part;
        if (!meshes.ContainsKey(key))
        {
            var some = Instantiate(whole);
            int[] all = whole.GetTriangles(0);
            var back = new int[all.Length * part / 10 / 24 * 24];
            Array.Copy(all, all.Length - back.Length, back, 0, back.Length);
            some.SetTriangles(back, 0);
            Color32[] colors = some.colors32;
            for (int i = 0; i < colors.Length; i++)
            {
                byte tone = (byte)(i * 37 % 50);
                colors[i] = new Color32((byte)(120 + tone), (byte)(52 + tone / 2), 22, colors[i].a);
            }
            some.colors32 = colors;
            meshes[key] = some;
        }
        bool wet = wetActor; // die Regen-Tönung der Reisenden färbte den Rost blaugrau
        wetActor = false;
        Piece(key, at * Matrix4x4.Scale(Vector3.one * 1.008f));
        wetActor = wet;
    }

    /// <summary>
    /// Ekstase eines Stadtfahrzeugs: zum Motorrad drehen, hüpfen, hupen, Scheinwerfer und Herzen. Danach ruht es die
    /// Abklingzeit lang und fährt normal weiter.
    /// </summary>
    void Cheer(string model, Vector3 at, ref float turn, ref Vector3 look, ref float hop, int seed)
    {
        // Während des Rückflugs drehen sich die Wagen spöttisch weg
        if (Broadcasting && Dist(at.x - HeroPoint.x, at.z - HeroPoint.z) < cfg.haulMock)
        {
            turn += mild ? 15 : 45 + 8 * Sin(clock * 5 + seed);
            look = at + Quaternion.Euler(0, turn, 0) * Vector3.forward * 5;
            return;
        }
        if (!champion || bike != Bike.City || leftBehind || raceCeremony >= 0 || departure >= 0)
            return;
        Vector3 to = CarFloor + bikeAt - at;
        to.y = 0;
        if (to.sqrMagnitude > Sq(cfg.joyRadius)) return;
        // Auch zwischen den Jubelrufen verfolgen die Augen den Sieger.
        look = CarFloor + bikeAt + Vector3.up;
        bool lady = Lady(model), child = Child(model);
        bool known = joySince.TryGetValue(seed, out float since);
        float age = known ? clock - since : float.MaxValue;
        if (age >= cfg.joyTime)
        {
            if (age < cfg.joyTime + cfg.joyRest)
            {
                if (lady || child) ChampionGesture(at, seed, age, child, .65f);
                return;
            }
            joySince[seed] = clock;
            age = 0;
            if (clock >= joyHornAt) // nicht alle gleichzeitig
            {
                joyHornAt = clock + .25f;
                SoundAt(child || lady ? "carGiggle" : "carHorn", cfg.joyVolume2, at.x, at.y + 1, at.z);
            }
        }
        float swell = Smooth01(Sat(age * 4)) * Smooth01(Sat((cfg.joyTime - age) * 2)) * cfg.joyStrength;
        // Hin und am Ende wieder zurück, beides mit dem eingestellten Tempo
        float way = Mathf.DeltaAngle(turn, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg),
            most = cfg.joyTurn * Max(0, Min(age, cfg.joyTime - age));
        turn += Mathf.Clamp(way, -most, most);
        look = CarFloor + bikeAt + Vector3.up;
        hop += Abs(Sin(age * 9 + seed)) * .3f * swell * (mild ? .2f : 1);
        if (swell <= .05f)
            return;
        Vector3 ahead = Quaternion.Euler(0, turn, 0) * Vector3.forward;
        Vector3 side = new Vector3(ahead.z, 0, -ahead.x);
        for (int s = -1; s <= 1; s += 2)
            DrawGlow(at + ahead * 2.1f * cfg.vehicleScale + side * (.6f * s) + Vector3.up * .8f, .9f, .8f * Sat(swell), new Color(1, .96f, .8f));
        if (lady || child) ChampionGesture(at, seed, age, child, Sat(swell));
    }

    void ChampionGesture(Vector3 at, int seed, float age, bool child, float strength)
    {
        float rise = Mathf.Repeat(age * cfg.heartRate + Scatter(seed), 1);
        ExtraPiece(child ? "vipCrown" : "vipHeart", at + Vector3.up * ((child ? 1.5f : 2) + rise * 1.6f), Quaternion.Euler(0, Mathf.Atan2(cx - at.x, cz - at.z) * Mathf.Rad2Deg, 0),
            Vector3.one * (strength * cfg.heartSize * Mathf.Sin(rise * Mathf.PI)));
    }

    IEnumerable<Tool> VictoryTools()
    {
        const string page = "Victory";
        yield return Cfg(page, nameof(Tuning.joyRadius), "Cheering radius", "m", 3, 40);
        yield return Cfg(page, nameof(Tuning.joyTurn), "Turn speed", "°/s", 30, 720);
        yield return Cfg(page, nameof(Tuning.joyTime), "Ecstasy lasts", "s", 1, 8);
        yield return Cfg(page, nameof(Tuning.joyStrength), "Ecstasy strength", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.joyRest), "Cool down", "s", 1, 30);
        yield return Cfg(page, nameof(Tuning.joyVolume2), "Horn volume", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.rustStart), "Rust: on the scrapyard", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.rustRoad), "Rust: on the road", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.rustCity), "Rust: in the city", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.rustWashed), "Rust: washed", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.rustParty), "Rust: after the party", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.rustChampion), "Rust: champion", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.rustTest), "Preview stage (-1 = story)", "", -1, 5, whole: true);
    }
}

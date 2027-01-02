using System.Collections.Generic;
using UnityEngine;

// Sichtweiten in Car City: je Objektgruppe eine eigene Grenze, davor eine Einblendzone, in der der Gegenstand gerastert
// erscheint statt aufzuploppen. Gemessen wird bis zur nächsten Stelle der Hüllbox, sonst verschwänden lange Häuserzeilen.
// Große Sammelmodelle (Häuserzeilen, Gehweg-Ausstattung) enthalten Bäume und Banner fest und folgen ihrer Gruppe.
// Reine Darstellung: Kollision und Ablauf bleiben unabhängig davon. Regler: Debug-Seite "City Sight".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float sightFactor = 1;
        public float sightFade = 30; // m
        public float sightArena = 700, sightNpc = 220, sightVehicle = 280, sightBoard = 400, sightBanner = 700;
        public float sightBuilding = 900, sightLantern = 450, sightTree = 400, sightDeco = 260, sightLight = 300, sightEffect = 160;
        public float shellSimple = 220; // Anfahrt: weiter weg genügt die einfache Häuserfassung (m)
    }

    enum Sight { None, Arena, Npc, Vehicle, Board, Banner, Building, Lantern, Tree, Deco, Light, Effect }

    Sight sightGroup; // None: außerhalb der Stadt, nichts wird begrenzt
    MaterialPropertyBlock sightBlock;
    readonly Dictionary<string, Sight> sightKinds = new Dictionary<string, Sight>();

    float SightRange(Sight group) =>
        cfg.sightFactor
        * group switch
        {
            Sight.Arena => cfg.sightArena,
            Sight.Npc => cfg.sightNpc,
            Sight.Vehicle => cfg.sightVehicle,
            Sight.Board => cfg.sightBoard,
            Sight.Banner => cfg.sightBanner,
            Sight.Building => cfg.sightBuilding,
            Sight.Lantern => cfg.sightLantern,
            Sight.Tree => cfg.sightTree,
            Sight.Deco => cfg.sightDeco,
            Sight.Light => cfg.sightLight,
            Sight.Effect => cfg.sightEffect,
            _ => float.MaxValue,
        };

    /// <summary>So weit zeichnet die Kamera. In der Stadt samt Arena enden erst die Sichtweiten der Gruppen das Bild.</summary>
    float FarPlane => Mathf.Max(
        Max(cfg.cameraFar, InYard && bike == Bike.City ? Min(1500, SightFarthest()) : 0),
        StationSight + 60,
        cfg.seeSky + 60,
        cfg.seeLand + 60
    );

    /// <summary>Weiteste Grenze aller Gruppen: davor wird die Stadt gar nicht erst durchlaufen.</summary>
    float SightFarthest()
    {
        float far = 0;
        for (Sight group = Sight.Arena; group <= Sight.Effect; group++)
            far = Max(far, SightRange(group));
        return far;
    }

    /// <summary>Feste Modelle behalten ihre Gruppe, alles Übrige erbt die des zeichnenden Abschnitts.</summary>
    static Sight KindOf(string id)
    {
        bool Starts(string head) => id.StartsWith(head, System.StringComparison.Ordinal);
        if (Starts("cityRow") && id != "cityRoad" || Starts("cityCore") || Starts("cityPalace") || Starts("cityTrain")
            || Starts("cityVerge") || id is "cityRoad" or "erCityLand" or "hubPlaza" or "arenaRoad" or "liftCourt")
            return Sight.Building;
        if (Starts("cityDetail"))
            return Sight.Tree;
        if (id is "cityLamp" or "hwLamp" or "alarmLamp")
            return Sight.Lantern;
        if (Starts("sign") || Starts("Sign") || id is "hubSign" or "liftSign" or "hubGantry" or "cityGantry" or "parkPlate" or "ballBoard")
            return Sight.Board;
        if (Starts("photoShot") || Starts("zepAd"))
            return Sight.Banner;
        if (Starts("race") || Starts("arena") || Starts("fan_") || Starts("vipLamp") || Starts("vipCrown") || Starts("vipHeart"))
            return Sight.Arena;
        if (Starts("confetti") || Starts("foam") || Starts("exhaust") || Starts("fuelDrop") || Starts("fuelSpurt")
            || Starts("fuelSplash") || Starts("cafeSteam") || Starts("tyreSmoke") || Starts("rubberCrumb"))
            return Sight.Effect;
        return Sight.None;
    }

    /// <summary>0 = voll sichtbar, 1 = außer Sicht. Dazwischen liegt die Einblendzone.</summary>
    float SightVanish(string id, Mesh model, in Matrix4x4 matrix)
    {
        if (!sightKinds.TryGetValue(id, out Sight kind))
            sightKinds[id] = kind = KindOf(id);
        return Faded(BoundsAway(model, matrix), SightRange(kind == Sight.None ? sightGroup : kind));
    }

    /// <summary>Abstand der Kamera zur nächsten Stelle der Hüllbox.</summary>
    float BoundsAway(Mesh model, in Matrix4x4 matrix)
    {
        Matrix4x4 back = default;
        if (!Matrix4x4.Inverse3DAffine(matrix, ref back))
            return 0;
        Vector3 eye = viewCamera.transform.position,
            near = matrix.MultiplyPoint3x4(model.bounds.ClosestPoint(back.MultiplyPoint3x4(eye)));
        return (near - eye).magnitude;
    }

    float Faded(float distance, float limit) => Sat(1 - (limit - distance) / Max(1, cfg.sightFade));

    IEnumerable<Tool> SightTools()
    {
        const string page = "City Sight";
        yield return Cfg(page, nameof(Tuning.sightFactor), "All city view distances", "x", .25f, 2);
        yield return Cfg(page, nameof(Tuning.sightFade), "Fade-in zone width", "m", 1, 120);
        yield return Cfg(page, nameof(Tuning.sightArena), "Stadium and arena", "m", 40, 1200);
        yield return Cfg(page, nameof(Tuning.sightNpc), "Characters", "m", 20, 800);
        yield return Cfg(page, nameof(Tuning.sightVehicle), "Vehicles", "m", 20, 800);
        yield return Cfg(page, nameof(Tuning.sightBoard), "Boards and signs", "m", 20, 900);
        yield return Cfg(page, nameof(Tuning.sightBanner), "Advertising banners", "m", 20, 1200);
        yield return Cfg(page, nameof(Tuning.sightBuilding), "Buildings", "m", 100, 1500);
        yield return Cfg(page, nameof(Tuning.sightLantern), "Lamp posts", "m", 20, 900);
        yield return Cfg(page, nameof(Tuning.sightTree), "Trees and street planting", "m", 20, 900);
        yield return Cfg(page, nameof(Tuning.sightDeco), "Decoration", "m", 20, 800);
        yield return Cfg(page, nameof(Tuning.sightLight), "Light glows", "m", 0, 900);
        yield return Cfg(page, nameof(Tuning.sightEffect), "Effects", "m", 10, 500);
        yield return Cfg(page, nameof(Tuning.shellSimple), "Simple building shells beyond", "m", 40, 600);
    }
}

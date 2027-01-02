using System.Collections.Generic;
using UnityEngine;

// Orte des Stadtlebens: Espressobar, Hut-Boutique, Fotostand, Aussichtsplattform und der Benzinbrunnen. Dazu die festen
// Teile und Böden aller neuen Orte. Lage: mds/STADTPLAN.md, Modelle: Blender/build_city_fun.py (Bauten stehen dort schon
// richtig herum). Wege: World/Fernlicht.CarErrands.cs. Regler: Debug-Seite "City Places". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float goCoffee = 1;
        public float stayCoffee = 9; // s
        public float goHats = 1;
        public float stayHats = 10;
        public float goPhoto = 1;
        public float stayPhoto = 7;
        public float goView = 1;
        public float stayView = 12;
        public float hatSize = 1;
        public float photoFlash = 1;
        public float placeVolume = .45f;
        public float placeDetail = 45; // m

        public float wellHigh = 1.5f; // Strahlhöhe
        public float wellRich = 1; // Menge
        public float wellThick = 1; // Zähigkeit
        public float wellRed = 1;
        public float wellGreen = 1;
        public float wellBlue = 1;
        public float wellShine = .5f;
        public float wellVolume = .4f;
        public float wellReach = 24; // m
    }

    IEnumerable<Tool> PlaceTools()
    {
        const string page = "City Places";
        yield return Cfg(page, nameof(Tuning.goCoffee), "How often: espresso bar", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.stayCoffee), "Espresso bar: time spent there", "s", 3, 60);
        yield return Cfg(page, nameof(Tuning.goHats), "How often: hat boutique", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.stayHats), "Hat boutique: time spent there", "s", 3, 60);
        yield return Cfg(page, nameof(Tuning.hatSize), "Hats: size", "x", .4f, 2);
        yield return Cfg(page, nameof(Tuning.goPhoto), "How often: photo stand", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.stayPhoto), "Photo stand: time spent there", "s", 3, 60);
        yield return Cfg(page, nameof(Tuning.photoFlash), "Photo stand: flash", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.goView), "How often: viewpoint", "", 0, 3);
        yield return Cfg(page, nameof(Tuning.stayView), "Viewpoint: time spent there", "s", 3, 60);
        yield return Cfg(page, nameof(Tuning.placeVolume), "Coffee, camera and shop: volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.placeDetail), "Full models up to", "m", 15, 120);
        yield return Cfg(page, nameof(Tuning.wellHigh), "Petrol fountain: jet height", "x", 1, 2.6f);
        yield return Cfg(page, nameof(Tuning.wellRich), "Petrol fountain: amount", "x", .2f, 2);
        yield return Cfg(page, nameof(Tuning.wellThick), "Petrol fountain: viscosity", "x", .3f, 3);
        yield return Cfg(page, nameof(Tuning.wellRed), "Petrol: red", "x", 0, 1.3f);
        yield return Cfg(page, nameof(Tuning.wellGreen), "Petrol: green", "x", 0, 1.3f);
        yield return Cfg(page, nameof(Tuning.wellBlue), "Petrol: blue", "x", 0, 1.3f);
        yield return Cfg(page, nameof(Tuning.wellShine), "Petrol: shine", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.wellVolume), "Petrol fountain: gurgling", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.wellReach), "Petrol fountain: heard within", "m", 5, 80);
    }

    static readonly Vector2 CoffeeSpot = new Vector2(-38, 19.5f),
        HatSpot = new Vector2(-38, 36),
        PhotoSpot = new Vector2(35.5f, 80.5f),
        ViewSpot = new Vector2(34, 162.5f);

    /// <summary>Feste Bauten der neuen Orte: Mitte und halbe Maße.</summary>
    static readonly Vector4[] PlaceBlocks =
    {
        new Vector4(-38.7f, 19.5f, 4.4f, 4.3f),
        new Vector4(-38.5f, 36, 4.6f, 4.7f),
        new Vector4(35.5f, 75.3f, 4.3f, .6f),
        new Vector4(35.5f, 86, 3.3f, .6f),
        new Vector4(34, 171.8f, 3.1f, 9.4f), // Aussicht samt Rampe
        new Vector4(37.9f, 135, 4.9f, 4.9f), // Karussell
        new Vector4(-36.6f, 221, 5.9f, 14.9f), // Fußballplatz
        new Vector4(-42.6f, 221, .4f, 1.3f), // Anzeigetafel
    };

    void PlaceSolids(ref float a, ref float c, float round)
    {
        foreach (Vector4 box in PlaceBlocks)
            CityBox(ref a, ref c, box.x, box.y, box.z, box.w, round);
        CityBox(ref a,ref c,MillX+2.7f*MillScale,MillZ+1.8f*MillScale,5.1f*MillScale,15*MillScale,round);
        StationSolids(ref a, ref c, round);
    }

    /// <summary>Gebäude mit Fernmodell. a, c: Ursprung, der Bau steht im Modell schon richtig herum.</summary>
    void PoiPiece(string id, Vector3 floor, float a, float c, float high, float turn = 0)
    {
        Vector3 at = floor + CitySpot(a, c, high);
        if (!InView(at.x, at.z, 20))
            return;
        string far = CarNames(id).far;
        ExtraPiece(Dist(at.x - cx, at.z - cz) > cfg.placeDetail && meshes.ContainsKey(far) ? far : id, at, Quaternion.Euler(0, turn, 0), Vector3.one * CityScale);
    }

    Errand GuestAt(int goal)
    {
        for (int i = 0; i < ErrandCount; i++)
            if (errands[i].goal == goal && errands[i].phase == 2)
                return errands[i];
        return null;
    }

    /// <summary>Ein Gast am Ort: Hut aufsetzen, Kamera, Tasse. Läuft einmal je Simulationsschritt und Gast.</summary>
    void TickVisit(Errand e, float dt)
    {
        bool Passes(float t) => e.stayed - dt < t && e.stayed >= t;
        float whole = e.stayed + Max(0, e.stay);
        switch (e.goal)
        {
            case GoalHats:
                if (Passes(.62f * whole))
                {
                    e.hat = 1 + errandVisits[GoalHats] % 2;
                    ErrandSound("pumpBell", cfg.placeVolume, e.at, 1.5f);
                }
                break;
            case GoalCoffee:
                if (Passes(1))
                    ErrandSound("hiss", cfg.placeVolume, e.at, 1);
                for (int k = 0; k < 3; k++)
                    if (Passes((.5f + .15f * k) * whole))
                        ErrandSound("carSip", cfg.placeVolume, e.at, 1.1f);
                break;
            case GoalPhoto:
                if (PhotoShot(e.stayed - dt) != PhotoShot(e.stayed))
                    ErrandSound("cameraClick", cfg.placeVolume, e.at, 1);
                break;
            case GoalWash:
                e.dirt = 0;
                e.hat = 0;
                break;
        }
    }

    /// <summary>Nummer des Fotos nach so vielen Sekunden.</summary>
    static int PhotoShot(float t) => Whole((t + .2f) / 1.7f);

    void PlaceClips() =>
        clips["cameraClick"] = MakeClip("cameraClick", .16f, t => .4f * (Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1) * (Mathf.Exp(-160 * t) + (t > .07f ? .8f * Mathf.Exp(-120 * (t - .07f)) : 0)));

    void DrawPlaces(Vector3 floor)
    {
        DrawCoffee(floor);
        DrawHatShop(floor);
        DrawPhotoStand(floor);
        PoiPiece("viewDeck", floor, ViewSpot.x, ViewSpot.y, 0);
        Near("viewScope", floor, ViewSpot.x + 2.3f, ViewSpot.y + 17.3f, 1.5f, GuestAt(GoalView) != null ? 25 * Sin(clock * .5f) - 15 : 0);
        DrawRide(floor);
        DrawFootball(floor);
        DrawStation(floor);
    }

    /// <summary>Kleinteil, das nur aus der Nähe gezeichnet wird.</summary>
    bool Near(string id, Vector3 floor, float a, float c, float high, float turn, float reach = 60)
    {
        Vector3 at = floor + CitySpot(a, c, high);
        if (Dist(at.x - cx, at.z - cz) > Max(reach, SightRange(Sight.Deco)) || !InView(at.x, at.z, 3))
            return false;
        CityPiece(id, floor, a, c, high, turn);
        return true;
    }

    void DrawCoffee(Vector3 floor)
    {
        PoiPiece("espBar", floor, CoffeeSpot.x, CoffeeSpot.y, 0);
        Vector3 mid = floor + CitySpot(CoffeeSpot.x, CoffeeSpot.y);
        if (Dist(mid.x - cx, mid.z - cz) > SightRange(Sight.Building) || !InView(mid.x, mid.z, 8))
            return;
        SignText(Txt("sign.coffee"), CityPose(floor, CoffeeSpot.x + 3.72f, CoffeeSpot.y, 4.6f, 90), 3.3f, .6f, cfg.signTextSize);
        Errand guest = GuestAt(GoalCoffee);
        float whole = guest == null ? 1 : guest.stayed + Max(0, guest.stay),
            out_ = guest == null ? 0 : Smooth01(Between(guest.stayed, 0, 1.4f)) * Smooth01(Sat(guest.stay / 1.2f)),
            full = guest == null ? 1 : 1 - Between(guest.stayed, .45f * whole, .85f * whole);
        float a = CoffeeSpot.x + 3.6f - 1.95f * (1 - out_);
        if (out_ > .01f)
        {
            CityPiece("espTray", floor, a, CoffeeSpot.y, 1.15f, 0);
            CityPiece("erFuelCup", floor, a + 1.65f, CoffeeSpot.y, 1.28f, 0);
            ExtraPiece("erFuelFill", floor + CitySpot(a + 1.65f, CoffeeSpot.y, 1.28f), Quaternion.identity, new Vector3(1, Max(.02f, .4f * full) / .4f, 1) * CityScale);
        }
        for (int i = 0; i < 3; i++) // Dampf aus der großen Maschine, bei einem Gast mehr
        {
            float t = Mathf.Repeat(clock * .35f + i / 3f, 1);
            CityPiece("cafeSteam", floor, CoffeeSpot.x + 3.2f + .3f * Sin(t * 5 + i), CoffeeSpot.y + 1.6f * (i - 1), 5 + 1.8f * t, i * 70, (guest == null ? .35f : .7f) * Sin(t * Mathf.PI));
        }
    }

    string HatOf(int hat) => hat == 1 ? "hatSun" : "hatBow";

    void DrawHatShop(Vector3 floor)
    {
        PoiPiece("hatShop", floor, HatSpot.x, HatSpot.y, 0);
        Vector3 mid = floor + CitySpot(HatSpot.x, HatSpot.y);
        if (Dist(mid.x - cx, mid.z - cz) > SightRange(Sight.Building) || !InView(mid.x, mid.z, 8))
            return;
        SignText(Txt("sign.hats"), CityPose(floor, HatSpot.x + 3.92f, HatSpot.y, 4.3f, 90), 3.3f, .6f, cfg.signTextSize);
        Errand guest = GuestAt(GoalHats);
        if (guest == null)
            return;
        // Der Hut schwebt aus dem Schaufenster aufs Dach, dabei glitzert es
        float whole = guest.stayed + Max(0, guest.stay),
            fly = Between(guest.stayed, .3f * whole, .62f * whole);
        if (fly <= 0 || fly >= 1)
            return;
        Vector3 from = floor + CitySpot(HatSpot.x + 4.2f, HatSpot.y, 2),
            to = ErrandWorld(guest.at) + Quaternion.Euler(0, guest.turn, 0) * RoofOf(guest.model),
            at = Vector3.Lerp(from, to, Smooth01(fly)) + Vector3.up * (1.6f * Sin(fly * Mathf.PI));
        ExtraPiece(HatOf(1 + errandVisits[GoalHats] % 2), at, Quaternion.Euler(0, guest.turn + 360 * (1 - fly), 0), Vector3.one * (cfg.hatSize * cfg.vehicleScale));
        for (int k = 0; k < 4; k++)
            DrawGlow(at + new Vector3(.6f * Sin(clock * 4 + k * 1.57f), .2f, .6f * Cos(clock * 4 + k * 1.57f)), .3f, .6f, new Color(1, .85f, .5f));
    }

    /// <summary>Der Hut aus der Boutique auf dem Dach. Mit Hut bleibt das Radio weg.</summary>
    void DrawHat(Errand e, Matrix4x4 body)
    {
        if (e.hat > 0)
            Piece(HatOf(e.hat), body * Matrix4x4.TRS(RoofOf(e.model), Quaternion.Euler(0, 15, 6), Vector3.one * cfg.hatSize));
    }

    void DrawPhotoStand(Vector3 floor)
    {
        PoiPiece("photoStand", floor, PhotoSpot.x, PhotoSpot.y, 0);
        Vector3 mid = floor + CitySpot(PhotoSpot.x, PhotoSpot.y);
        if (Dist(mid.x - cx, mid.z - cz) > SightRange(Sight.Building) || !InView(mid.x, mid.z, 8))
            return;
        SignText(Txt("sign.photo"), CityPose(floor, PhotoSpot.x, PhotoSpot.y - 4.88f, 3.7f, 0), 2.8f, .42f, cfg.signTextSize);
        Errand guest = GuestAt(GoalPhoto);
        float slide = guest == null ? 0 : 1.6f * Sin(PhotoShot(guest.stayed) * 2.1f);
        CityPiece("photoCam", floor, PhotoSpot.x + slide, PhotoSpot.y + 5.5f, .08f, guest == null ? 15 * Sin(clock * .5f) : -7 * slide);
        if (guest == null || cfg.photoFlash <= 0)
            return;
        float since = Mathf.Repeat(guest.stayed + .2f, 1.7f), // s seit dem letzten Auslösen
            burn = flashes ? Sat(1 - since * 5) : .35f * Sat(1 - since * 1.2f);
        if (burn <= 0 || guest.stayed < 1.5f)
            return;
        DrawGlow(floor + CitySpot(PhotoSpot.x + slide, PhotoSpot.y + 5.1f, 1.75f), 2.6f, cfg.photoFlash * burn, new Color(1, .97f, .9f));
        for (int s = -1; s <= 1; s += 2)
            DrawGlow(floor + CitySpot(PhotoSpot.x + 3 * s, PhotoSpot.y + 4.4f, 2.3f), 2.2f, .8f * cfg.photoFlash * burn, new Color(1, .97f, .9f));
    }

    // ---------------------------------------------------------------- Benzinbrunnen

    float wellWait;
    int wellDraws;

    /// <summary>Name des Modells in der eingestellten Benzinfarbe, gestuft, damit nur wenige Fassungen entstehen.</summary>
    string PetrolPiece(string id)
    {
        int r = Mathf.RoundToInt(Mathf.Clamp(cfg.wellRed, 0, 1.3f) * 10),
            g = Mathf.RoundToInt(Mathf.Clamp(cfg.wellGreen, 0, 1.3f) * 10),
            b = Mathf.RoundToInt(Mathf.Clamp(cfg.wellBlue, 0, 1.3f) * 10);
        if (r == 10 && g == 10 && b == 10)
            return id;
        return Repaint(id, r * 400 + g * 20 + b, c => new Color(Mathf.Clamp01(c.r * r * .1f), Mathf.Clamp01(c.g * g * .1f), Mathf.Clamp01(c.b * b * .1f)));
    }

    void TickWell(Vector2 me, float dt)
    {
        wellWait -= dt;
        if (wellWait > 0 || cfg.wellVolume <= 0)
            return;
        // Zäh gluckert es langsamer und tiefer
        float thick = Mathf.Clamp(cfg.wellThick, .3f, 3);
        wellWait = .55f * Sqrt(thick) * (.7f + .6f * Scatter(++wellDraws * 3));
        Vector2 spot = CityStations[CityFuel];
        float gap = (spot - me).magnitude * CityScale;
        if (onDeck || gap > cfg.wellReach)
            return;
        Vector3 at = CarFloor + CitySpot(spot.x, spot.y, 1);
        SoundAt("fuelGlug", cfg.wellVolume * (1 - gap / cfg.wellReach), at.x, at.y, at.z, (.75f + .4f * Scatter(wellDraws * 7)) / Sqrt(thick));
    }

    static readonly float[] WellCans = { 62, 118, 242, 298 }; // Grad ab +x Richtung +z

    /// <summary>Zapfsäulen-Brunnen: Aus Kanistern läuft und aus Zapfpistolen sprudelt zähes Benzin, zwei Wagen baden darin.</summary>
    void DrawCityFuel(Vector3 floor)
    {
        Vector2 spot = CityStations[CityFuel];
        PoiPiece("fuelWell", floor, spot.x, spot.y, 0);
        CityPiece(PetrolPiece("fuelPool"), floor, spot.x, spot.y, 0, 0);
        Vector3 mid = floor + CitySpot(spot.x, spot.y);
        float away = Dist(mid.x - cx, mid.z - cz);
        for (int s = -1; s <= 1; s += 2)
            CityCar(MixedCar(40 + s), floor, spot.x + 3.2f * s, spot.y, .05f + .04f * Sin(clock * 1.4f + s), s > 0 ? 0 : 180, 211 + s);
        if (away > SightRange(Sight.Building) || !InView(mid.x, mid.z, 9))
            return;
        float thick = Mathf.Clamp(cfg.wellThick, .3f, 3),
            beat = clock * 2.2f / Sqrt(thick), // zäh schwingt langsam
            wide = Mathf.Clamp(cfg.wellRich, .2f, 2) * (.85f + .15f * thick),
            k = .75f + .25f * cityOpen[CityFuel];
        string arc = PetrolPiece("fuelArc"), spurt = PetrolPiece("fuelSpurt"), drop = PetrolPiece("fuelDrop"), ring = PetrolPiece("fuelRing");
        for (int i = 0; i < 4; i++)
        {
            float a = WellCans[i] * Mathf.Deg2Rad,
                pulse = wide * (1 + .14f * Sin(beat * 2 + i * 1.7f)),
                reach = .94f + .06f * Sin(beat + i * 2);
            var out_ = new Vector3(Cos(a), 0, Sin(a));
            Quaternion turn = Quaternion.Euler(0, 90 - WellCans[i], 0);
            ExtraPiece(arc, mid + (out_ * 2.05f + Vector3.up * 2) * CityScale, turn, new Vector3(pulse, 1, reach) * CityScale);
            // Dicke Blasen rutschen den Strahl hinab
            for (int n = 0; n < 2; n++)
            {
                float t = Mathf.Repeat(beat * .35f + n * .5f + i * .23f, 1);
                ExtraPiece(drop, mid + (out_ * (2.05f + 1.0f * reach * t) + Vector3.up * (2 - 1.72f * t * t)) * CityScale, turn, Vector3.one * (wide * (2.2f + 1.2f * t) * CityScale));
            }
            Ripple(3.05f, a, i * .31f);
        }
        float high = Mathf.Clamp(cfg.wellHigh, 1, 2.6f) * k;
        for (int s = -1; s <= 1; s += 2)
        {
            float jump = Max(1, high * (1 + .12f * Sin(beat * 1.6f + s)));
            ExtraPiece(spurt, mid + new Vector3(0, 2.3f, 1.7f * s) * CityScale, Quaternion.Euler(0, s > 0 ? 0 : 180, 0), new Vector3(wide * (1 + .1f * Sin(beat * 2.3f + s)), jump, 1) * CityScale);
            int drops = Whole(3 * Mathf.Clamp(cfg.wellRich, .2f, 2) / thick + 1);
            for (int n = 0; n < drops; n++) // Spritzer neben dem Strahl
            {
                float t = Mathf.Repeat(beat * .3f + n / (float)drops + .4f * s, 1),
                    y = 2.3f + jump * 2 * t - (jump * 2 + 2.04f) * t * t;
                if (y > .28f)
                    ExtraPiece(drop, mid + new Vector3(.5f * (Scatter(n * 5 + 2) - .5f) * (1 + t), y, s * (1.7f + 1.5f * t)) * CityScale, Quaternion.identity, Vector3.one * (wide * 1.5f * CityScale));
            }
            Ripple(3.2f, s * Mathf.PI / 2, s * .4f);
        }
        void Ripple(float far, float angle, float shift)
        {
            float t = Mathf.Repeat(beat * .3f + shift, 1);
            ExtraPiece(ring, mid + new Vector3(far * Cos(angle), .272f, far * Sin(angle)) * CityScale, Quaternion.identity, new Vector3(.15f + .65f * t, 1 - t, .15f + .65f * t) * CityScale);
        }
        string puddle = PetrolPiece("fuelPuddle");
        CityPiece(puddle, floor, spot.x - 5.9f, spot.y - 2.6f, .012f, 20);
        CityPiece(puddle, floor, spot.x + 5.8f, spot.y + 3.1f, .012f, 200, .8f);
        if (cfg.wellShine <= 0)
            return;
        var amber = new Color(1 * Min(1, cfg.wellRed), .62f * Min(1, cfg.wellGreen), .16f * Min(1, cfg.wellBlue));
        DrawFloorGlow(mid + Vector3.up * (.3f * CityScale), 8.5f * CityScale, cfg.wellShine * .45f, amber);
        for (int i = 0; i < 4; i++)
            DrawGlow(mid + new Vector3(2.6f * Cos(WellCans[i] * Mathf.Deg2Rad), 1.3f, 2.6f * Sin(WellCans[i] * Mathf.Deg2Rad)) * CityScale, .9f, cfg.wellShine * (.5f + (mild ? 0 : .2f * Sin(beat + i))), amber);
        DrawGlow(mid + Vector3.up * (4.6f * CityScale), 1.8f, cfg.wellShine, new Color(1, .85f, .55f));
    }

    void DrawPlaceTools()
    {
        ToolNote("The fuel shops, the carousel and the match have their own pages. Jet height starts at the nozzles.");
        DrawGrid(
            ("Send a car for espresso", false, () => ForceGoal(GoalCoffee)),
            ("Send a car for a hat", false, () => ForceGoal(GoalHats)),
            ("Send a car to the camera", false, () => ForceGoal(GoalPhoto)),
            ("Send a car to the viewpoint", false, () => ForceGoal(GoalView)),
            ("Test gurgling", false, () => TestCitySound("fuelGlug", cfg.wellVolume, 1 / Sqrt(Mathf.Clamp(cfg.wellThick, .3f, 3))))
        );
    }
}

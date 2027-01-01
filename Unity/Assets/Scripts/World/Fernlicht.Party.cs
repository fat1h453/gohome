using System.Collections.Generic;
using UnityEngine;

// Party auf dem Aussichtsdeck über dem Aufzug: Bar, Tanzfläche, DJ, Gäste im Smoking und der Kellner. Gäste werden nur oben
// und im Aufzug gezeichnet, von unten sieht man Deck, Discokugel und Licht. Das Rich Girl samt Szene steht in
// Story/Fernlicht.RichGirl.cs. Lageplan und Maße: mds/PARTY.md, Modelle: Blender/build_party.py.
// Regler: Debug-Seite "Party". Reine Kulisse ohne Rand-Aufrufe.
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float partyGuests = 2; // an der Bar
        public float partyTux = 2;
        public float partyDancers = 2;
        public float partyMusic = .9f;
        public float partyBeat = 120; // Schläge je Minute
        public float partyLight = .8f;
        public float partyHue = 0; // verschiebt alle Lichtfarben
        public float partyLightPace = 1;
        public float partyStare = 5; // s, so lange starren alle nach dem Betreten
        public float partySayEvery = 12; // s
        public float partyLaugh = .6f;
        public float partyFull = 30; // m, dahinter Fernmodelle
    }

    IEnumerable<Tool> PartyTools()
    {
        const string page = "Party";
        yield return Cfg(page, nameof(Tuning.partyGuests), "Guests at the bar", "", 0, 2, whole: true);
        yield return Cfg(page, nameof(Tuning.partyTux), "Guests in black tie", "", 0, 2, whole: true);
        yield return Cfg(page, nameof(Tuning.partyDancers), "Dancing ladies", "", 0, 2, whole: true);
        yield return Cfg(page, nameof(Tuning.partyMusic), "Party music volume", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.partyBeat), "Beat", "1/min", 70, 170);
        yield return Cfg(page, nameof(Tuning.partyLight), "Party lights", "x", 0, 2);
        yield return Cfg(page, nameof(Tuning.partyHue), "Light colours shifted by", "", 0, 1);
        yield return Cfg(page, nameof(Tuning.partyLightPace), "Lights move", "x", 0, 3);
        yield return Cfg(page, nameof(Tuning.partyStare), "Everybody stares when you arrive for", "s", 0, 20);
        yield return Cfg(page, nameof(Tuning.partySayEvery), "Guests comment on you every", "s", 4, 60);
        yield return Cfg(page, nameof(Tuning.partyLaugh), "Laughing volume", "x", 0, 1.5f);
        yield return Cfg(page, nameof(Tuning.partyFull), "Full models up to", "m", 10, 80);
    }

    const float DeckMid = 206; // Mitte des Decks in Stadtmaßen, x wie der Aufzug
    static readonly Vector2 WaiterHome = new Vector2(-6.2f, 4.4f),
        WaiterServes = new Vector2(-1.7f, 2.9f),
        BarSpot = new Vector2(-8.15f, -1),
        DeskSpot = new Vector2(-2.2f, 7.1f),
        DanceSpot = new Vector2(6.2f, 6.2f);
    static readonly Vector2[] DancerSpots = { new Vector2(5, 7.6f), new Vector2(7.5f, 4.3f) };
    static readonly Vector3[] TuxSpots = { new Vector3(6.4f, -7, -35), new Vector3(6.6f, -2.5f, -60) }; // x, z, Drehung
    static readonly string[] BarGuests = { "ladyBelle#1", "sportCar" };

    float partyClock, // s seit der Ankunft oben
        partySay,
        partyHear, // 0 = unten, 1 = mitten auf der Party
        waiterWay; // 0 = an der Bar, 1 = beim Motorrad
    int partyLine;
    AudioSource partySong;
    MaterialPropertyBlock tileBlockA,
        tileBlockB;

    bool PartyNear => onDeck || liftClock >= 0;

    /// <summary>Stelle auf dem Deck, relativ zu CarFloor. x und z ab Deckmitte.</summary>
    Vector3 DeckSpot(float x0, float z0, float high = 0) => CitySpot(ShaftSpot.x + x0, DeckMid + z0, DeckHigh + high);

    void CalmParty()
    {
        partyClock = partySay = waiterWay = 0;
        CalmGirl();
    }

    (Vector2 at, float turn) WaiterNow()
    {
        float k = Smooth01(waiterWay);
        return (Vector2.Lerp(WaiterHome, WaiterServes, k), Lerp(90, 125, k));
    }

    /// <summary>Feste Teile auf dem Deck. a und c in Stadtmaßen. Was am Geländer steht, reicht rechnerisch darüber hinaus.</summary>
    void PartySolids(ref float a, ref float c, float round)
    {
        void Box(ref float a0, ref float c0, float left, float right, float front, float back) =>
            PushOut(ref a0, ref c0, ShaftSpot.x + .5f * (left + right), DeckMid + .5f * (front + back), .5f * (right - left) + round, .5f * (back - front) + round);

        Box(ref a, ref c, -12, -6.65f, -5, 3);
        Box(ref a, ref c, -4.15f, -.25f, 6.7f, 12);
        for (int i = 0; i < Whole(cfg.partyGuests); i++)
            Box(ref a, ref c, -6.3f, -1.75f, -4.65f + 2.7f * i, -2.55f + 2.7f * i);
        if (cfg.partyTux >= .5f)
            Box(ref a, ref c, 4.2f, 12, -12, -4.5f);
        if (cfg.partyTux >= 1.5f)
            Box(ref a, ref c, 4.05f, 12, -4.6f, -.4f);
        for (int i = 0; i < Whole(cfg.partyDancers); i++)
            Box(ref a, ref c, DancerSpots[i].x - 2.05f, 12, DancerSpots[i].y - 2.05f, DancerSpots[i].y + 2.05f);
        Box(ref a, ref c, GirlSpot.x - 1.8f, GirlSpot.x + 1.76f, GirlSpot.y - .98f, GirlSpot.y + .98f);
        Vector2 host = WaiterNow().at;
        Box(ref a, ref c, host.x - .85f, host.x + .85f, host.y - .85f, host.y + .85f);
    }

    void TickParty(Vector2 me, float dt)
    {
        if (!onDeck)
        {
            partyClock = 0;
            return;
        }
        float before = partyClock;
        partyClock += dt;
        partySay -= dt;
        // Alle drehen den Blick her und lachen
        if (before < .6f && partyClock >= .6f)
        {
            PartyComment();
            PartySound("carGiggle", cfg.partyLaugh, DeckSpot(-4, -2, 1));
        }
        if (before < 1.3f && partyClock >= 1.3f)
            PartySound("carScoff", cfg.partyLaugh, DeckSpot(6, -4, 1));
        TickGirl(new Vector2(me.x - ShaftSpot.x, me.y - DeckMid), dt);
        if (partySay <= 0 && girlClock < 0 && feedbackTimer <= 0)
        {
            PartyComment();
            if (partyLine % 2 == 0)
                PartySound("carGiggle", cfg.partyLaugh, DeckSpot(-4, -2, 1));
        }
    }

    void PartyComment()
    {
        partySay = Max(3, cfg.partySayEvery);
        string line = Txt("party.guest" + partyLine++ % 4);
        if (!Blank(line))
            Feedback(line, 2.8f, true);
    }

    /// <summary>Klang auf dem Deck. at relativ zu CarFloor.</summary>
    void PartySound(string id, float volume, Vector3 at, float pitch = 1)
    {
        if (volume <= 0)
            return;
        at += CarFloor;
        SoundAt(id, volume, at.x, at.y, at.z, pitch);
    }

    void PartyClips()
    {
        const float Turn = 6.2831853f;
        float Noise(float t) => Mathf.Repeat(Mathf.Sin(t * 43758.5f) * 1731.3f, 2) - 1;
        // Vier Takte zu 120 Schlägen: Bassdrum, gezupfter Bass, offene Becken, kurzer Akkord
        int[] bass = { 0, 0, 7, 10, 5, 5, 3, 10 };
        clips["partyBeat"] = MakeClip("partyBeat", 8, t =>
        {
            float beat = t * 2,
                part = Mathf.Repeat(beat, 1),
                half = Mathf.Repeat(beat * 2, 1),
                kick = Mathf.Sin(Turn * (48 * part * .5f + 5.5f * (1 - Mathf.Exp(-18 * part)))) * Mathf.Exp(-7 * part),
                hz = 55 * Mathf.Pow(2, bass[(int)beat / 2 % 8] / 12f),
                pluck = (Mathf.Sin(Turn * hz * t) + .5f * Mathf.Sin(Turn * 2 * hz * t)) * Mathf.Exp(-5 * half) * Mathf.Clamp01(half * 40),
                hat = Noise(t) * Mathf.Exp(-22 * Mathf.Repeat(part + .5f, 1)),
                clap = (int)beat % 2 == 1 ? Noise(t + 3) * Mathf.Exp(-16 * part) : 0,
                stab = (Mathf.Sin(Turn * hz * 8 * t) + Mathf.Sin(Turn * hz * 9.514f * t) + Mathf.Sin(Turn * hz * 12 * t)) * Mathf.Exp(-9 * Mathf.Repeat(part + .25f, 1));
            return .42f * kick + .2f * pluck + .07f * hat + .09f * clap + .045f * stab;
        });
        clips["champPop"] = MakeClip("champPop", .5f, t => .54f * Mathf.Exp(-26 * t) * (Noise(t) * .6f + Mathf.Sin(Turn * (190 * t - 130 * t * t))) + .1f * Noise(t) * Mathf.Exp(-7 * t));
        clips["champFizz"] = MakeClip("champFizz", 1.9f, t => .2f * Noise(t) * Mathf.Clamp01(t * 20) * Mathf.Exp(-1.9f * t) * (.75f + .25f * Mathf.Sin(Turn * 23 * t)));
        clips["wiperRub"] = MakeClip("wiperRub", .55f, t => .16f * Mathf.Sin(Mathf.PI * t / .55f) * (Mathf.Sin(Turn * (620 * t + 210 * t * t) + 2 * Mathf.Sin(Turn * 31 * t)) + .25f * Noise(t)));
    }

    /// <summary>Partymusik: oben voll, im Aufzug anschwellend. Kurz nach der Ankunft und in der Szene gedämpft. Einmal je Bild.</summary>
    void MixParty(float dt)
    {
        float goal = !InYard || bike != Bike.City ? 0 : onDeck && liftClock < 0 ? 1 : liftClock >= 0 ? .8f * Sat(CabinHigh / DeckHigh) : 0;
        partyHear = Mathf.MoveTowards(partyHear, goal, dt * .8f);
        if (!partySong)
        {
            if (partyHear <= 0)
                return;
            partySong = CitySource("Party music", false);
            partySong.clip = clips["partyBeat"];
            partySong.loop = true;
        }
        float hush = girlClock >= 0 ? .55f : partyClock > .5f && partyClock < 2.5f ? .5f : 1;
        float volume_ = Sat(partyHear * cfg.partyMusic * music * (state == StatePaused ? .19f : .45f) * hush);
        partySong.volume = Mathf.MoveTowards(partySong.volume, volume_, dt * 1.5f);
        partySong.pitch = Mathf.Clamp(cfg.partyBeat / 120, .5f, 1.5f);
        if (partySong.volume > 0 && !partySong.isPlaying)
            partySong.Play();
        else if (partySong.volume <= 0 && partyHear <= 0 && partySong.isPlaying)
            partySong.Stop();
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Zählt die Schläge der Musik, damit Tanz und Licht zusammenpassen.</summary>
    float PartyBeats => partySong && partySong.isPlaying ? partySong.time * 2 : clock * cfg.partyBeat / 60;

    Color PartyColor(float shift) => Color.HSVToRGB(Mathf.Repeat(cfg.partyHue + shift, 1), .72f, 1);

    /// <summary>Die Felder der Tanzfläche wechseln im Takt die Farbe, ohne Blitzlicht nur langsam fließend.</summary>
    MaterialPropertyBlock TileBlock(bool odd)
    {
        MaterialPropertyBlock block = odd ? tileBlockB ??= new MaterialPropertyBlock() : tileBlockA ??= new MaterialPropertyBlock();
        float beat = PartyBeats * cfg.partyLightPace;
        bool calm = mild || !flashes;
        float hue = calm ? clock * .03f * cfg.partyLightPace + (odd ? .5f : 0) : .17f * Whole(beat) + (odd ? .45f : 0),
            light = calm ? .75f : (Whole(beat) % 2 == 0) == odd ? .4f : 1;
        block.SetColor("_CharacterTint", Color.Lerp(new Color(.3f, .28f, .36f), PartyColor(hue), Sat(cfg.partyLight)) * light);
        return block;
    }

    void PartyPiece(string id, Vector3 floor, float x0, float z0, float high = 0, float turn = 0)
    {
        Vector3 at = floor + DeckSpot(x0, z0, high);
        if ((!PartyNear || Vector3.Distance(at, new Vector3(cx, cy, cz)) > cfg.partyFull) && meshes.ContainsKey(id + "~"))
            id += "~";
        ExtraPiece(id, at, Quaternion.Euler(0, turn, 0), Vector3.one * CityScale);
    }

    void DrawParty(Vector3 floor)
    {
        PartyPiece("partyDeck", floor, 0, 0);
        PartyPiece("partyFloor", floor, DanceSpot.x, DanceSpot.y);
        float spin = clock * 30 * cfg.partyLightPace;
        PartyPiece("partyBall", floor, DanceSpot.x, DanceSpot.y, 3.3f, spin);
        Vector3 ball = floor + DeckSpot(DanceSpot.x, DanceSpot.y, 3.3f);
        float beat = PartyBeats,
            thump = mild || !flashes ? .6f : .45f + .55f * Mathf.Exp(-4 * Mathf.Repeat(beat, 1));
        if (cfg.partyLight > 0)
            DrawGlow(ball, 2.6f, .5f * cfg.partyLight * thump, PartyColor(clock * .05f));
        if (!PartyNear)
        {
            // Von unten nur ein wandernder Schein über dem Geländer
            for (int i = 0; i < 3 && cfg.partyLight > 0; i++)
                DrawGlow(floor + DeckSpot(-6 + 6 * i, -9.6f, 1.8f), 3.4f, .35f * cfg.partyLight * thump, PartyColor(.33f * i + clock * .05f));
            return;
        }
        PartyPiece("partyTilesA", floor, DanceSpot.x, DanceSpot.y);
        PartyPiece("partyTilesB", floor, DanceSpot.x, DanceSpot.y);
        PartyPiece("partyBar", floor, BarSpot.x, BarSpot.y);
        PartyPiece("partyDesk", floor, DeskSpot.x, DeskSpot.y);
        if (cfg.partyLight > 0)
        {
            // Lichtflecken der Kugel wandern über das Deck
            for (int i = 0; i < 8; i++)
            {
                float a = (spin + 45 * i) * Mathf.Deg2Rad,
                    far = 2.2f + 3.4f * Scatter(i + 3);
                float x0 = DanceSpot.x + far * Sin(a),
                    z0 = DanceSpot.y + far * Cos(a);
                if (Abs(x0) < 9.3f && Abs(z0) < 9.3f)
                    DrawFloorGlow(floor + DeckSpot(x0, z0, .05f), 1.3f, .4f * cfg.partyLight * thump, PartyColor(.13f * i));
            }
            DrawGlow(floor + DeckSpot(DeskSpot.x, DeskSpot.y - .5f, 1), 2, .35f * cfg.partyLight * thump, PartyColor(.6f));
        }
        Vector3 bikeEyes = floor + bikeAt + Vector3.up;
        bool stares = partyClock < cfg.partyStare || girlClock >= 0;

        // An der Bar und im Smoking: Wer nicht starrt, tut beschäftigt
        for (int i = 0; i < Whole(cfg.partyGuests); i++)
        {
            Vector3 at = floor + DeckSpot(-4, -3.6f + 2.7f * i);
            Vector3 look = stares || Sin(clock * .5f + 2 * i) > .2f ? bikeEyes : floor + DeckSpot(-8, -3 + 3 * i, 1);
            DrawLiveCar(BarGuests[i], at, -90, 1, 640 + i, look);
            PartyPiece(i == 0 ? "canFlute" : "canGlass", floor, -6.87f, -3.4f + 2.7f * i, 1, 90);
        }
        for (int i = 0; i < Whole(cfg.partyTux); i++)
        {
            Vector3 spot = TuxSpots[i];
            Vector3 look = stares || Sin(clock * .4f + i) > 0 ? bikeEyes : floor + DeckSpot(TuxSpots[1 - i].x, TuxSpots[1 - i].y, 1);
            Matrix4x4 body = DrawLiveCar(i == 0 ? "luxCar" : "superCar", floor + DeckSpot(spot.x, spot.y), spot.z, 1, 644 + i, look);
            Piece("tuxBow", body * Matrix4x4.Translate(new Vector3(0, .25f, 2.35f)));
            Piece("tuxHat", body * Matrix4x4.Translate(new Vector3(0, 1.19f, -.5f)));
        }
        // Tänzerinnen: drehen sich und hüpfen auf jeden Schlag
        for (int i = 0; i < Whole(cfg.partyDancers); i++)
        {
            float turn = (i == 0 ? 1 : -1) * 36 * clock + 25 * Sin(beat * Mathf.PI * .5f),
                hop = mild ? 0 : .11f * Abs(Sin(beat * Mathf.PI + i));
            Vector3 at = floor + DeckSpot(DancerSpots[i].x, DancerSpots[i].y);
            Vector3 look = stares ? bikeEyes : at + Quaternion.Euler(0, turn, 0) * new Vector3(Sin(beat), 1.4f, 6);
            DrawLiveCar(i == 0 ? "ladyMini#2" : "ladyBelle#3", at, turn, 1, 648 + i, look, hop);
        }
        DrawPartyStaff(floor, beat, stares ? bikeEyes : floor + DeckSpot(0, -2, 1));
        DrawGirl(floor);
    }

    /// <summary>DJ, Barkeeper und Kellner, alle aus dem Tankwart gebaut.</summary>
    void DrawPartyStaff(Vector3 floor, float beat, Vector3 look)
    {
        float nod = mild ? 0 : 2.5f * Sin(beat * Mathf.PI * 2);
        Matrix4x4 dj = DrawLiveCar("hostCar", floor + DeckSpot(DeskSpot.x, 8.7f), 180, .8f, 652, look, 0, 0, 0, 0, 1, false, nod);
        Piece("djPhones", dj);
        for (int s = -1; s <= 1; s += 2)
            HostArm(dj, s, floor + DeckSpot(DeskSpot.x - .5f * s + .12f * Sin(beat * Mathf.PI + s), 7.35f, 1.22f + .06f * Max(0, Sin(beat * Mathf.PI * 2 + s))));

        // Der Barkeeper poliert einen Krug
        Matrix4x4 keeper = DrawLiveCar("hostCar", floor + DeckSpot(BarSpot.x, BarSpot.y), 90, .8f, 653, look);
        Vector3 mug = keeper.MultiplyPoint3x4(new Vector3(.12f, 1.12f, .98f)),
            hand = HostArm(keeper, 1, mug);
        Piece("canGlass", Matrix4x4.TRS(hand + Vector3.down * .04f, Quaternion.Euler(0, 30 * Sin(clock * 2), 0), Vector3.one * cfg.vehicleScale));
        hand = HostArm(keeper, -1, mug + new Vector3(0, .1f + .05f * Sin(clock * 9), .05f * Cos(clock * 9)));
        Piece("hostCloth", Matrix4x4.TRS(hand, Quaternion.Euler(20 * Sin(clock * 9), 90, 0), Vector3.one * .7f));

        // Kühler auf der Theke, bis der Kellner den Kanister holt
        bool carries = waiterWay > 0;
        PartyPiece("champBucket", floor, BarSpot.x + 1.15f, BarSpot.y + 2.9f, 1);
        if (!carries && !girlMet)
        {
            Matrix4x4 cool = Matrix4x4.TRS(floor + DeckSpot(BarSpot.x + 1.15f, BarSpot.y + 2.9f, 1.1f), Quaternion.identity, Vector3.one * CityScale);
            Piece("champCan", cool);
            Piece("champCork", cool * Matrix4x4.Translate(new Vector3(0, .81f, 0)));
        }
        var (at, turn) = WaiterNow();
        Matrix4x4 waiter = DrawLiveCar("hostCar", floor + DeckSpot(at.x, at.y), turn, .8f, 654, girlClock >= 0 ? floor + bikeAt + Vector3.up : look);
        if (carries)
        {
            DrawChampagne(waiter);
            return;
        }
        Vector3 tray = waiter.MultiplyPoint3x4(new Vector3(0, .84f, 1.32f));
        Piece(Vector3.Distance(tray, new Vector3(cx, cy, cz)) > 12 ? "canTray~" : "canTray", Matrix4x4.TRS(tray, Quaternion.Euler(0, turn, 0), Vector3.one * cfg.vehicleScale));
        for (int s = -1; s <= 1; s += 2)
            HostArm(waiter, s, waiter.MultiplyPoint3x4(new Vector3(.25f * s, .8f, 1.3f)));
    }

    void DrawPartyTools()
    {
        ToolNote($"Above the elevator. {(onDeck ? "You are at the party." : "You are not at the party.")} Guest lines are on the page Texts, search for party.");
        DrawGrid(
            ("Go to the party", false, GoParty),
            ("Test music", false, () => TestCitySound("partyBeat", cfg.partyMusic * .4f, cfg.partyBeat / 120)),
            ("Test laughing", false, () => TestCitySound("carGiggle", cfg.partyLaugh, 1))
        );
    }

    /// <summary>Stellt das Motorrad vor die Lücke im Geländer. Geht nur in der Stadt.</summary>
    void GoParty()
    {
        if (!InYard || bike != Bike.City || girlClock >= 0)
            return;
        onDeck = true;
        bikeAir = false;
        liftClock = -1;
        liftArmed = false;
        bikeSpeed = 0;
        bikeTurn = 0;
        bikeAt = DeckSpot(0, -8);
    }
}

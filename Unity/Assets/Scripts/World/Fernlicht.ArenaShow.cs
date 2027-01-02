using System.Collections.Generic;
using UnityEngine;

// Inszenierung der Arena: Jubel, Snack-Wagen, Kameradrohnen, Moderator, Konfetti und Feuerwerk. Der Ablauf liest nur mit,
// was das Rennen tut, und greift nie ein. Großbildschirm: World/Fernlicht.ShowScreen.cs, Ton: unten in dieser Datei.
//
// Ablauf: TickShow() sucht in jedem festen Schritt nach Ereignissen (Überholen, Sprung, Dreher, Runde, Ziel) und meldet sie
// an Thrill(). Daraus entsteht Jubel an dieser Stelle der Strecke, der zu beiden Seiten und mit der Zeit abklingt.
// Zufall nur über Scatter, der Seed der Welt bleibt unberührt. Fehlt ein Modell, bleibt seine Stelle leer.
// Regler: Debug-Seite "Arena Show".
public sealed partial class Fernlicht
{
    partial class Tuning
    {
        public float showCheer = 1;
        public float showCalm = 5; // s, bis der Jubel auf ein Drittel abgeklungen ist
        public float showWave = .8f; // La Ola
        public float showGear = .6f; // Anteil der Besucher mit Fahne, Schild oder Schaumhänden
        public float showGearFar = 90; // m
        public float showLamps = .5f;
        public float showFlashes = .6f; // Fotoblitze im Publikum
        public float showVendors = 6;
        public float showVendorPace = 2.2f; // m/s
        public float showVendorStop = 12; // s zwischen zwei Verkäufen
        public float showDrones = 4;
        public float showDroneHigh = 8.5f; // m
        public float showTalk = 9; // Kommentare je Minute
        public float showSubtitles = 0;
        public float showConfetti = 1;
        public float showFire = 1;
        public float showBedVolume = .63f;
        public float showRoarVolume = .9f;
        public float showChantVolume = .72f;
        public float showHornVolume = .45f;
        public float showBellVolume = .45f;
        public float showDroneVolume = .2f;
        public float showTalkVolume = .55f;
        public float showPopVolume = .6f;
        public float showBangVolume = .6f;
    }

    const string ShowPage = "Arena Show";

    IEnumerable<Tool> ShowTools()
    {
        yield return Cfg(ShowPage, nameof(Tuning.showCheer), "Cheering strength", "x", 0, 2);
        yield return Cfg(ShowPage, nameof(Tuning.showCalm), "Cheering fades within", "s", 1, 20);
        yield return Cfg(ShowPage, nameof(Tuning.showWave), "Stadium wave", "x", 0, 2);
        yield return Cfg(ShowPage, nameof(Tuning.showGear), "Fans with flags, signs, foam hands", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showGearFar), "Flags and signs visible within", "m", 20, 200);
        yield return Cfg(ShowPage, nameof(Tuning.showLamps), "Floodlights react to cheering", "x", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showFlashes), "Camera flashes in the crowd", "x", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showVendors), "Snack vehicles", "", 0, 12, whole: true);
        yield return Cfg(ShowPage, nameof(Tuning.showVendorPace), "Snack vehicle speed", "m/s", .5f, 6);
        yield return Cfg(ShowPage, nameof(Tuning.showVendorStop), "Snack sale every", "s", 4, 60);
        yield return Cfg(ShowPage, nameof(Tuning.showDrones), "Camera drones", "", 0, 8, whole: true);
        yield return Cfg(ShowPage, nameof(Tuning.showDroneHigh), "Camera drone height", "m", 7, 14);
        foreach (Tool tool in ScreenTools())
            yield return tool;
        yield return Cfg(ShowPage, nameof(Tuning.showTalk), "Host comments (0 = silent)", "/min", 0, 20);
        yield return Cfg(ShowPage, nameof(Tuning.showSubtitles), "Host subtitles (on/off)", "", 0, 1, whole: true);
        yield return Cfg(ShowPage, nameof(Tuning.showConfetti), "Confetti", "x", 0, 2);
        yield return Cfg(ShowPage, nameof(Tuning.showFire), "Fireworks", "x", 0, 2);
        yield return Cfg(ShowPage, nameof(Tuning.showBedVolume), "Volume: murmur", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showRoarVolume), "Volume: cheering", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showChantVolume), "Volume: chants", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showHornVolume), "Volume: horns", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showBellVolume), "Volume: snack jingle", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showDroneVolume), "Volume: drones", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showTalkVolume), "Volume: host", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showPopVolume), "Volume: confetti", "", 0, 1);
        yield return Cfg(ShowPage, nameof(Tuning.showBangVolume), "Volume: fireworks", "", 0, 1);
    }

    /// <summary>Knöpfe der Debug-Seite: Ereignisse sofort auslösen.</summary>
    void DrawShowTools()
    {
        ToolNote(ShowAlive ? $"Cheering {showJoy:0.0}, drones {showDrones.Count}, snack vehicles {snackCarts.Count}." : "Ride into the arena first.");
        string[] names = { "Overtake", "Jump", "Spin", "Win", "Confetti", "Fireworks", "Host line", "Next shot" };
        for (int i = 0; i < names.Length; i++)
            if (GridButton(i, names[i], false) && ShowAlive)
                switch (i)
                {
                    case 0: Thrill(Thrills.Lead, 1, bikeWay, 160); break;
                    case 1: Thrill(Thrills.Jump, 1, bikeWay, 160); break;
                    case 2: Thrill(Thrills.Spin, 1, bikeWay, 160); break;
                    case 3: Thrill(Thrills.Win, 1.6f, bikeWay, 2000); break;
                    case 4: ThrowConfetti(6); break;
                    case 5: rocketsLeft = 8; break;
                    case 6: casterNext = 0; Announce(Thrills.Idle); break;
                    case 7: shotClock = 0; break;
                }
        EndGrid(names.Length);
    }

    enum Thrills { Start, Pass, Lead, Up, Down, Jump, Spin, Lap, Last, Home, Win, Lost, Idle, Count }

    /// <summary>Läuft die Vorstellung? Auf der Arenastraße beginnt sie kurz vor der Barriere.</summary>
    bool ShowAlive => bike == Bike.City && !onDeck && departure < 0 && !leftBehind && BikeInCity.x - GateA < 90;

    float showTime, // Uhr der Vorstellung (s)
        showJoy, // Stärke des letzten Ereignisses, klingt ab
        showJoyWay, // Ort auf der Strecke (m)
        showJoyReach, // Reichweite entlang der Strecke (m)
        showPeak, // Höhe des laufenden Sprungs (m)
        showLeadWay, // Weg des Führenden
        showDuelWay,
        olaLeft, // Rest der La Ola (s)
        hornsNext;
    readonly int[] thrillCount = new int[(int)Thrills.Count]; // gemeldete Ereignisse, für Debug-Menü und Prüfung
    readonly sbyte[,] showOrder = new sbyte[MostRivals + 1, MostRivals + 1]; // 1 = Zeile liegt vor Spalte
    readonly bool[] showHome = new bool[MostRivals],
        showSpun = new bool[MostRivals];
    readonly float[] showTotals = new float[MostRivals + 1];
    int showRace = -1, // Rennen, zu dem showOrder gehört
        showLap,
        showLeader, // Nummer in racers, racers.Count = Motorrad
        showDuel;
    bool showAir, // das Motorrad war eben in der Luft
        showReady;
    Heat showHeat;

    void ResetShow()
    {
        showReady = false;
        showJoy = showPeak = olaLeft = casterLeft = confettiLeft = 0;
        showAir = false;
        showRace = -1;
        rocketsLeft = 0;
        showHeat = raceState;
        showRockets.Clear();
        showDrones.Clear();
        snackCarts.Clear();
    }

    /// <summary>Ein fester Schritt der Vorstellung, nach dem Rennen.</summary>
    void TickShow(float dt)
    {
        if (!ShowAlive)
        {
            if (showReady)
                ResetShow();
            return;
        }
        if (!showReady)
        {
            ResetShow();
            showReady = true;
            hornsNext = showTime + 4;
        }
        showTime += dt;
        showJoy *= Mathf.Exp(-dt / Max(.2f, cfg.showCalm));
        if (raceCeremony >= 0)
            showJoy = Max(showJoy, 1);
        WatchRace();
        TickCheer(dt);
        TickVendors(dt);
        TickDrones(dt);
        TickCaster(dt);
        TickShots(dt);
        TickFire(dt);
    }

    // ---------------------------------------------------------------- Ereignisse

    /// <summary>Vergleicht das Rennen mit dem letzten Schritt und meldet, was die Besucher bewegt.</summary>
    void WatchRace()
    {
        if (showRace != raceNumber)
        {
            showRace = raceNumber;
            showLap = 0;
            System.Array.Clear(showOrder, 0, showOrder.Length);
            System.Array.Clear(showHome, 0, showHome.Length);
            System.Array.Clear(showSpun, 0, showSpun.Length);
        }
        if (showHeat != raceState)
        {
            Heat was = showHeat;
            showHeat = raceState;
            if (was == Heat.Locked && raceState == Heat.Grid)
                Thrill(Thrills.Jump, .8f, bikeWay, 200);
            else if (raceState == Heat.Racing)
                Thrill(Thrills.Start, 1, BoxPlace.x, 350);
            else if (raceState == Heat.Won)
            {
                Thrill(Thrills.Win, 1.6f, 0, 4000);
                ThrowConfetti(12);
                rocketsLeft += 16;
            }
            else if (raceState == Heat.Lost)
            {
                Thrill(Thrills.Lost, .9f, 0, 400);
                ThrowConfetti(4);
                rocketsLeft += 4;
            }
        }
        bool riding = raceState == Heat.Racing;
        int n = racers.Count;
        for (int i = 0; i < n; i++)
            showTotals[i] = racers[i].total;
        showTotals[n] = bikeRaceWay;
        int field = riding ? n + 1 : n;
        if (fieldRacing && !Staged)
            CompareOrder(n, field);
        // Wohin Drohnen und Bildschirm schauen
        showLeader = field - 1;
        showDuel = -1;
        float closest = 12;
        for (int i = 0; i < field && fieldRacing; i++)
        {
            if (showTotals[i] > showTotals[showLeader])
                showLeader = i;
            for (int k = 0; k < i; k++)
                if (Abs(showTotals[i] - showTotals[k]) < closest)
                    (closest, showDuel) = (Abs(showTotals[i] - showTotals[k]), i);
        }
        if (!fieldRacing)
            showLeader = n;
        showLeadWay = WayOf(showLeader);
        showDuelWay = showDuel >= 0 ? WayOf(showDuel) : showLeadWay;
        // Sprünge des Motorrads, je höher desto lauter
        if (bikeAir && !showAir)
            showPeak = 0;
        if (bikeAir)
            showPeak = Max(showPeak, bikeAt.y);
        else if (showAir && OnCourse && showPeak > .45f && raceCeremony < 0)
            Thrill(Thrills.Jump, Min(1.3f, .5f + .2f * showPeak), bikeWay, 130);
        showAir = bikeAir;
        int lap = riding ? Mathf.FloorToInt(bikeRaceWay / Circuit.length) : 0;
        if (lap > showLap && lap < raceLaps)
            Thrill(lap == raceLaps - 1 ? Thrills.Last : Thrills.Lap, .8f, 0, 300);
        showLap = Mathf.Max(showLap, lap);
    }

    /// <summary>Weg eines Teilnehmers auf der Runde, racers.Count = Motorrad.</summary>
    float WayOf(int who) => who >= 0 && who < racers.Count ? racers[who].way : bikeWay;

    void CompareOrder(int n, int field)
    {
        for (int i = 0; i < n; i++)
        {
            Racer r = racers[i];
            if (r.done && !showHome[i] && r.total > 0)
                Thrill(Thrills.Home, .7f, 0, 300);
            showHome[i] = r.done;
            if (r.spin > 0 && !showSpun[i])
                Thrill(Thrills.Spin, .7f, r.way, 110);
            showSpun[i] = r.spin > 0;
        }
        for (int i = 0; i < field; i++)
            for (int k = 0; k < i; k++)
            {
                float gap = showTotals[i] - showTotals[k];
                // Erst eine halbe Wagenlänge zählt, sonst jubeln sie beim Nebeneinanderfahren ständig
                if (Abs(gap) < 1.5f || i < n && racers[i].done || racers[k].done)
                    continue;
                sbyte now = (sbyte)(gap > 0 ? 1 : -1),
                    was = showOrder[i, k];
                showOrder[i, k] = now;
                if (was == 0 || was == now)
                    continue;
                int who = gap > 0 ? i : k,
                    other = gap > 0 ? k : i;
                bool first = true;
                for (int j = 0; j < field; j++)
                    first &= j == who || showTotals[j] < showTotals[who];
                Thrill(who == n ? Thrills.Up : other == n ? Thrills.Down : first ? Thrills.Lead : Thrills.Pass,
                    (who == n ? .95f : .6f) + (first ? .25f : 0), WayOf(who), 130);
            }
    }

    /// <summary>Etwas ist passiert: Jubel an dieser Stelle, Stimme, Hupen und die Kamera dorthin.</summary>
    void Thrill(Thrills what, float strong, float way, float reach)
    {
        thrillCount[(int)what]++;
        if (strong >= showJoy)
            (showJoyWay, showJoyReach) = (way, reach);
        showJoy = Max(showJoy, strong);
        Vector3 at = StandAt(way, -1);
        ShowSound(ShowRoar, "crowdRoar", cfg.showRoarVolume * Sat(.35f + .5f * strong), at, 300, what == Thrills.Spin ? .85f : 1);
        if (strong > .7f)
            ShowSound(ShowHorns, "crowdHonk", cfg.showHornVolume * Sat(strong), at, 220, 1);
        Announce(what);
        CutTo(what, way);
    }

    // ---------------------------------------------------------------- Jubel

    void TickCheer(float dt)
    {
        // Alle 40 s eine La Ola mit Sprechchor, solange nichts Lauteres passiert
        if (Mathf.Repeat(showTime, 40) < dt)
            olaLeft = 16;
        olaLeft = Max(0, olaLeft - dt);
        if (showTime < hornsNext)
            return;
        hornsNext = showTime + 7 + 9 * Scatter(Whole(showTime));
        ShowSound(ShowHorns, "crowdHonk", .55f * cfg.showHornVolume, StandAt(bikeWay + 60 * Scatter(Whole(showTime) + 5), -1), 160, .9f + .25f * Scatter(Whole(showTime) + 9));
    }

    /// <summary>Jubel der Besucher an einer Stelle der Strecke (m), 0 = ruhig. Um 1 springen sie.</summary>
    float JoyAt(float way)
    {
        float joy = .1f + showJoy * Sat(1.25f - Abs(Circuit.Ahead(way, showJoyWay)) / Max(1, showJoyReach));
        if (fieldRacing && !Staged)
            joy += .35f * Sat(1 - Abs(Circuit.Ahead(way, showLeadWay)) / 70); // das Feld fährt vorbei
        return cfg.showCheer * Min(2, joy);
    }

    /// <summary>So hoch hüpft ein Besucher gerade (m). Reduzierte Bewegung: niemand hüpft.</summary>
    float GuestHop(float way, float joy, int i)
    {
        if (mild)
            return 0;
        float hop = .34f * joy * Max(0, Sin(clock * 4.6f + i * 1.72f));
        if (olaLeft > 0)
            hop += .55f * cfg.showWave * Sq(Sat(1 - Abs(Circuit.Ahead(way, showTime * 42)) / 14));
        return Min(hop, 1.1f);
    }

    /// <summary>Lichtmasten folgen dem Jubel. Ohne Blitzlicht oder bei reduzierter Bewegung nur sanft heller.</summary>
    float LampPulse(int i)
    {
        float joy = Min(1, cfg.showCheer * showJoy);
        return 1 + cfg.showLamps * joy * (flashes && !mild ? .5f + .5f * Sin(clock * 5 - i * .9f) : .4f);
    }

    static readonly string[] JoyCars = { "fanJoy0", "fanJoy1", "fanJoy2", "fanJoy3" },
        FanFlags = { "fanFlag0", "fanFlag1", "fanFlag2" },
        FanSigns = { "fanSign0", "fanSign1", "fanSign2", "fanSign3" };

    /// <summary>Merkt ein Modell zum gesammelten Zeichnen vor. Fehlt es, passiert nichts.</summary>
    bool StackUp(string id, in Matrix4x4 at)
    {
        Batch batch = BatchOf(id);
        if (!batch.mesh)
            return false;
        batch.visibleAt[batch.visible++] = at;
        if (batch.visible == BatchSize)
            FlushVisible(batch);
        return true;
    }

    /// <summary>Fahne, Schild oder Schaumhände auf dem Dach eines Besuchers.</summary>
    void DrawFanGear(int i, string model, Vector3 at, float yaw, float joy)
    {
        int kind = i % 10;
        if (kind is 2 or 5 or 7 || Scatter(i + 31) >= cfg.showGear)
            return;
        float eager = Min(1, joy),
            beat = mild ? 0 : Sin(clock * 5 + i * 1.3f);
        string id = kind is 1 or 3 or 6 or 9 ? FanFlags[i / 10 % 3] : kind is 4 or 8 ? FanSigns[i / 10 % 4] : "fanHands";
        float lift = id == "fanHands" ? 0 : (.1f + .2f * eager) * Abs(beat),
            sway = id == "fanHands" ? (3 + 10 * eager) * beat : (4 + 20 * eager) * beat;
        Vector3 roof = at + Quaternion.Euler(0, yaw, 0) * RoofOf(model) * cfg.vehicleScale;
        StackUp(id, Matrix4x4.TRS(roof + Vector3.up * lift, Quaternion.Euler(0, yaw, sway), Vector3.one * cfg.vehicleScale));
    }

    /// <summary>Kurze Fotoblitze im Publikum, nur mit erlaubtem Blitzlicht.</summary>
    void DrawFanFlashes(Vector3 floor)
    {
        if (!flashes || cfg.showFlashes <= 0 || showJoy < .25f || arenaGuests.Count == 0)
            return;
        float turn = clock * 7;
        if (Mathf.Repeat(turn, 1) > .4f)
            return;
        Vector3 eye = viewCamera.transform.position;
        int shown = 0;
        for (int i = 0; i < 90 && shown < 7; i++)
        {
            ArenaGuest guest = arenaGuests[Mathf.Clamp(Whole(Scatter(Whole(turn) * 97 + i * 13) * arenaGuests.Count), 0, arenaGuests.Count - 1)];
            Vector3 at = floor + guest.at + Vector3.up * 1.5f;
            if ((at - eye).sqrMagnitude > 22500 || !InView(at.x, at.z, 1) || Scatter(i + Whole(turn)) > JoyAt(guest.way))
                continue;
            shown++;
            DrawGlow(at, 1.5f, cfg.showFlashes, Color.white);
        }
    }

    // ---------------------------------------------------------------- Snack-Wagen

    /// <summary>
    /// Ein Verkäufer. Er hängt wie eine Bahn an der Vorderkante einer Besucherreihe und fährt daran entlang, also zwischen zwei
    /// Reihen und nie über der Fahrbahn.
    /// </summary>
    sealed class SnackCart
    {
        public float way, // Planmaß
            from,
            to,
            side,
            pace,
            next, // bis zum nächsten Verkauf (s)
            serving; // Rest des Verkaufs (s)
        public int row,
            turn, // Fahrtrichtung
            sold;
    }

    readonly List<SnackCart> snackCarts = new List<SnackCart>();
    const float ServeTime = 3.2f;

    void PlaceVendors(int count)
    {
        snackCarts.Clear();
        // Benachbarte Tribünen gleicher Höhe bilden eine durchgehende Reihe
        var rows = new List<(float from, float to, float side, int rows)>();
        foreach (ArenaPlan.Stand s in Plan.stands)
            if (rows.Count > 0 && rows[rows.Count - 1] is var last && Abs(last.to - s.from) < .1f && last.side == s.side && last.rows == s.rows)
                rows[rows.Count - 1] = (last.from, s.to, last.side, last.rows);
            else
                rows.Add((s.from, s.to, s.side, s.rows));
        for (int i = 0; i < count; i++)
        {
            // Jeder zweite fährt an der Zielgeraden, dort hält sich der Spieler am längsten auf
            var run = rows[i % 2 == 0 ? 0 : i % 4 == 1 ? rows.Count - 1 : i / 4 % rows.Count];
            snackCarts.Add(new SnackCart
            {
                from = run.from + 3,
                to = run.to - 3,
                side = run.side,
                row = i / 2 % Mathf.Min(run.rows, 3),
                way = Lerp(run.from + 3, run.to - 3, i < 2 ? .35f + .3f * i : Scatter(i * 7 + 3)),
                turn = i % 2 == 0 ? 1 : -1,
                next = 2 + cfg.showVendorStop * Scatter(i * 5),
            });
        }
    }

    void TickVendors(float dt)
    {
        int count = Whole(cfg.showVendors);
        if (snackCarts.Count != count)
            PlaceVendors(count);
        for (int i = 0; i < count; i++)
        {
            SnackCart cart = snackCarts[i];
            cart.serving = Max(0, cart.serving - dt);
            cart.next -= dt;
            bool stop = cart.serving > 0;
            if (cart.next <= 0 && !stop)
            {
                cart.serving = ServeTime;
                cart.next = ServeTime + cfg.showVendorStop * (.7f + .6f * Scatter(i * 11 + cart.sold * 7));
                cart.sold++;
                Vector3 at = CarFloor + CartAt(cart, out _);
                SoundAt("snackBell", cfg.showBellVolume, at.x, at.y, at.z);
            }
            cart.pace = Mathf.MoveTowards(cart.pace, stop ? 0 : cart.turn * cfg.showVendorPace, 2.5f * dt);
            cart.way += cart.pace * dt / (ArenaSize * CityScale);
            if (cart.way > cart.to && cart.turn > 0 || cart.way < cart.from && cart.turn < 0)
                cart.turn = -cart.turn;
            cart.way = Mathf.Clamp(cart.way, cart.from, cart.to);
        }
    }

    /// <summary>Ort eines Snack-Wagens relativ zu CarFloor: Vorderkante seiner Reihe auf Höhe der Stellfläche.</summary>
    Vector3 CartAt(SnackCart cart, out float yaw)
    {
        ArenaPlan plan = Plan;
        Vector2 spot = ArenaCity(plan.Spot(cart.way, cart.side * (plan.front + cart.row * plan.deep), out Vector2 dir));
        yaw = Mathf.Atan2(-cart.side * dir.y, cart.side * dir.x) * Mathf.Rad2Deg; // Gesicht zur Strecke
        return CitySpot(spot.x, spot.y, (plan.first + cart.row * plan.rise) * cfg.standRise * ArenaSize);
    }

    void DrawVendors(Vector3 floor)
    {
        for (int i = 0; i < snackCarts.Count; i++)
        {
            SnackCart cart = snackCarts[i];
            if (cart.row >= Whole(cfg.standRows))
                continue;
            Vector3 at = floor + CartAt(cart, out float yaw);
            if (!InView(at.x, at.z, 4) || (at - viewCamera.transform.position).magnitude > SightRange(Sight.Npc))
                continue;
            string model = SnackModels[i % 3];
            Quaternion turn = Quaternion.Euler(0, yaw, 0);
            bool selling = cart.serving > 0;
            Vector3 buyer = at + turn * new Vector3((Scatter(i * 3 + cart.sold) - .5f) * 3, 1.1f, -2.8f);
            if (meshes.ContainsKey(model))
                DrawLiveCar(model, at, yaw, 1, 8900 + i, selling ? buyer : floor + bikeAt + Vector3.up, 0, 0, 0, mild ? 0 : -3 * cart.pace / Max(.5f, cfg.showVendorPace));
            if (!selling)
                continue;
            // Der Snack fliegt im Bogen zum Besucher
            float t = Sat((ServeTime - cart.serving - .8f) / 1.1f);
            if (t > 0 && t < 1)
                ExtraPiece(SnackItems[(i + cart.sold) % 3], Vector3.Lerp(at + turn * new Vector3(0, .9f, .5f), buyer, t) + Vector3.up * (1.4f * Sin(t * Mathf.PI)),
                    Quaternion.Euler(0, mild ? 0 : 300 * t, 0), Vector3.one);
        }
    }

    static readonly string[] SnackModels = { "snackCart0", "snackCart1", "snackCart2" },
        SnackItems = { "snackItem0", "snackItem1", "snackItem2" };

    // ---------------------------------------------------------------- Kameradrohnen

    /// <summary>Eine Kameradrohne. Sie fliegt über dem Streifen zwischen Bande und Tribüne mit, nie über der Fahrbahn.</summary>
    sealed class ShowDrone
    {
        public float way,
            pace, // m/s entlang der Strecke
            tilt;
        public int side; // -1 links, 1 rechts der Strecke
    }

    readonly List<ShowDrone> showDrones = new List<ShowDrone>();

    void TickDrones(float dt)
    {
        int count = Whole(cfg.showDrones);
        while (showDrones.Count > count)
            showDrones.RemoveAt(showDrones.Count - 1);
        while (showDrones.Count < count)
        {
            int i = showDrones.Count;
            showDrones.Add(new ShowDrone { way = Mathf.Repeat(DroneGoal(i), Circuit.length), side = i % 2 == 0 ? 1 : -1 });
        }
        for (int i = 0; i < count; i++)
        {
            ShowDrone d = showDrones[i];
            float gap = Circuit.Ahead(d.way, DroneGoal(i)),
                want = Mathf.Clamp(gap * 1.5f + DroneSubjectPace(i), -55, 55),
                before = d.pace;
            d.pace = Mathf.MoveTowards(d.pace, Abs(gap) < .5f && Abs(want) < 1 ? 0 : want, 24 * dt);
            d.way = Mathf.Repeat(d.way + d.pace * dt, Circuit.length);
            d.tilt = Lerp(d.tilt, mild ? 0 : Mathf.Clamp(d.pace * .5f + (d.pace - before) / dt * .5f, -18, 18), Ease(4, dt));
        }
    }

    /// <summary>Wem eine Drohne folgt: Spitze, Motorrad, engster Zweikampf, Motorrad von hinten.</summary>
    int DroneSubject(int i) => (i % 4) switch { 0 => showLeader, 2 => showDuel >= 0 ? showDuel : showLeader, _ => racers.Count };

    float DroneGoal(int i) => WayOf(DroneSubject(i)) + (i % 4) switch { 0 => 9, 1 => 5, 2 => -4, _ => -12 } + i / 4 * 7;

    float DroneSubjectPace(int i)
    {
        int who = DroneSubject(i);
        if (who >= racers.Count)
            return OnCourse && !bikeAir ? bikeSpeed * Cos((bikeTurn * Mathf.Deg2Rad) - Circuit.Heading(bikeWay)) : 0;
        Racer r = racers[who];
        return Vector2.Dot(r.vel, Heading2(Circuit.Heading(r.way)));
    }

    /// <summary>Querablage der Drohnen (m): Mitte zwischen Bande und Tribüne.</summary>
    float DroneLane => Mathf.Clamp(CourseHalf + 3.4f, 11.5f, 14.2f) * ArenaSize * CityScale;

    /// <summary>Ort einer Drohne relativ zu CarFloor.</summary>
    Vector3 DroneAt(int i)
    {
        ShowDrone d = showDrones[i];
        Vector2 spot = Circuit.Spot(d.way, d.side * DroneLane) / CityScale;
        return CitySpot(spot.x, spot.y) + Vector3.up * (cfg.showDroneHigh + .8f * (i % 3) + (mild ? 0 : .22f * Sin(clock * 1.7f + i * 2)));
    }

    void DrawDrones(Vector3 floor)
    {
        for (int i = 0; i < showDrones.Count; i++)
        {
            Vector3 at = floor + DroneAt(i),
                aim = floor + SubjectAt(DroneSubject(i)) + Vector3.up;
            Vector3 look = aim - at;
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg,
                along = Mathf.DeltaAngle(yaw, Circuit.Heading(showDrones[i].way) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            Quaternion body = Quaternion.Euler(showDrones[i].tilt * Cos(along), yaw, -showDrones[i].tilt * Sin(along));
            bool own = meshes.ContainsKey("camDrone");
            ExtraPiece(own ? "camDrone" : "goldDrone", at, body, Vector3.one);
            if (own)
            {
                ExtraPiece("camEye", at + body * new Vector3(0, -.22f, .1f), Quaternion.LookRotation(look), Vector3.one);
                for (int k = 0; k < 4; k++)
                    ExtraPiece("camRotor", at + body * new Vector3(k % 2 == 0 ? -.52f : .52f, .16f, k < 2 ? -.52f : .52f),
                        body * Quaternion.Euler(0, clock * (k % 3 == 0 ? 1500 : -1500), 0), Vector3.one);
            }
            // Aufnahmelicht, blinkt nur mit erlaubtem Blitzlicht
            if (!flashes || Mathf.Repeat(clock + i * .3f, 1) < .6f)
                DrawGlow(at + body * new Vector3(0, .05f, .45f), .7f, .6f, new Color(1, .25f, .2f));
        }
    }

    /// <summary>Ort eines Teilnehmers relativ zu CarFloor, racers.Count = Motorrad.</summary>
    Vector3 SubjectAt(int who) =>
        who >= 0 && who < racers.Count ? CitySpot(racers[who].at.x / CityScale, racers[who].at.y / CityScale, RoadRise) : bikeAt;

    // ---------------------------------------------------------------- Moderator

    float casterLeft, // spricht noch (s)
        casterNext, // showTime, ab der er wieder sprechen darf
        casterTurn; // Blickrichtung neben dem Blick zur Strecke (Grad)
    string casterLine = "";
    int casterCount;
    Thrills casterTopic;

    static readonly string[] ThrillKeys = { "start", "pass", "lead", "up", "down", "jump", "spin", "lap", "last", "home", "win", "lost", "idle" };

    /// <summary>Lässt den Moderator etwas sagen. Wichtiges darf ihn unterbrechen, der Rest wartet auf die nächste Lücke.</summary>
    void Announce(Thrills what)
    {
        if (cfg.showTalk <= 0)
            return;
        bool urgent = what is Thrills.Start or Thrills.Up or Thrills.Last or Thrills.Win or Thrills.Lost;
        float wait = 60 / cfg.showTalk;
        if (showTime < casterNext - (urgent ? wait - 2.5f : 0))
            return;
        casterNext = showTime + Max(3, wait);
        casterTopic = what;
        casterLine = "show." + ThrillKeys[(int)what] + casterCount++ % (what == Thrills.Idle ? 4 : 2);
        int voice = what == Thrills.Idle || what == Thrills.Lap ? 2 : what is Thrills.Jump or Thrills.Spin or Thrills.Down ? 1 : 0;
        casterLeft = voice == 2 ? 2.8f : voice == 1 ? 1.8f : 2.3f;
        ShowSound(ShowHost, "hostTalk" + voice, cfg.showTalkVolume, CasterAt, 900, .97f + .06f * Scatter(casterCount));
    }

    void TickCaster(float dt)
    {
        casterLeft = Max(0, casterLeft - dt);
        if (raceState != Heat.Locked && raceCeremony < 0 && showTime > casterNext + .5f * 60 / Max(1, cfg.showTalk))
            Announce(Thrills.Idle);
        // Er schaut dem Geschehen nach
        Vector3 look = SubjectAt(showLeader) - CasterAt;
        float goal = Mathf.Clamp(Mathf.DeltaAngle(CasterFacing, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg), -65, 65);
        if (shot == Shot.Host)
            goal = 18; // in die Fernsehkamera
        casterTurn = Mathf.MoveTowards(casterTurn, goal, 90 * dt);
    }

    const float CasterWay = 27, // hinter der Startbrücke, von der Startbox aus gut zu sehen (Planmaß)
        CasterFloor = 3.1f; // Höhe der Kanzel über dem Boden (m)

    Vector2 CasterSpot(out float facing)
    {
        Vector2 spot = ArenaCity(Plan.Spot(CasterWay, Mathf.Clamp(CourseHalf + 3.6f, 13, 14.2f), out Vector2 dir));
        facing = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg; // steht rechts der Strecke und schaut hinüber
        return spot;
    }

    float CasterFacing
    {
        get
        {
            CasterSpot(out float facing);
            return facing;
        }
    }

    /// <summary>Standort des Moderators relativ zu CarFloor, auf dem Boden der Kanzel.</summary>
    Vector3 CasterAt
    {
        get
        {
            Vector2 spot = CasterSpot(out _);
            return CitySpot(spot.x, spot.y) + Vector3.up * CasterFloor;
        }
    }

    void DrawCaster(Vector3 floor)
    {
        Vector3 at = floor + CasterAt;
        float facing = CasterFacing;
        bool talks = casterLeft > 0;
        ExtraPiece((at - viewCamera.transform.position).sqrMagnitude > Sq(cfg.arenaDetail) && meshes.ContainsKey("hostPulpit~") ? "hostPulpit~" : "hostPulpit",
            at - Vector3.up * CasterFloor, Quaternion.Euler(0, facing, 0), Vector3.one);
        float nod = talks ? (mild ? 1.5f : 5) * Sin(clock * 11) : 0,
            hop = talks && !mild ? .16f * Min(1.2f, showJoy + .2f) * Abs(Sin(clock * 6)) : 0;
        DrawLiveCar(meshes.ContainsKey("raceHost") ? "raceHost" : "hostCar", at, facing + casterTurn, 1, 8990, floor + SubjectAt(showLeader) + Vector3.up, hop, nod);
        DrawGlow(at + Vector3.up * 2.6f, 4, .25f, new Color(1, .86f, .6f));
        if (!talks)
            return;
        // Bildzeichen statt Schrift: Krone, Blitz, Herz oder Stern über der Kanzel, dazu schwingen die Lautsprecher
        int sign = casterTopic is Thrills.Win or Thrills.Lead or Thrills.Home or Thrills.Lost ? 2 : casterTopic is Thrills.Jump or Thrills.Spin ? 3 : casterTopic is Thrills.Up ? 1 : 0;
        float grow = Sat((casterLeft > .3f ? 1 : casterLeft / .3f));
        ExtraPiece(FanSigns[sign], at + Vector3.up * 3.3f, Quaternion.Euler(0, facing + casterTurn * .5f, mild ? 0 : 6 * Sin(clock * 5)), Vector3.one * (1.5f * grow));
        for (int s = -1; s <= 1; s += 2)
            DrawGlow(at + Quaternion.Euler(0, facing, 0) * new Vector3(1.9f * s, 1.9f, .8f), 1.2f + (mild ? 0 : .5f * Abs(Sin(clock * 12))), .35f, new Color(.5f, 1, .9f));
    }

    /// <summary>Untertitel des Moderators. Ab Werk aus, weil im Spiel Bilder statt Schrift gelten.</summary>
    void DrawCasterCaption()
    {
        if (cfg.showSubtitles < .5f || casterLeft <= 0 || !ShowAlive || state != StatePlaying)
            return;
        string line = Txt(casterLine);
        if (Blank(line))
            return;
        Color soft = Cream;
        soft.a = Sat(casterLeft * 4);
        WriteLabel(Place(1000, 40, 1, new Vector2(.5f, .9f)), line, 22, soft, TextAnchor.MiddleCenter);
    }

    // ---------------------------------------------------------------- Konfetti und Feuerwerk

    struct ShowRocket
    {
        public Vector3 at; // relativ zu CarFloor, am Scheitel
        public float age;
        public int seed;
        public bool open;
    }

    readonly List<ShowRocket> showRockets = new List<ShowRocket>();
    float confettiLeft,
        confettiAge,
        rocketWait;
    int rocketsLeft,
        rocketCount;
    const float RocketRise = 1.1f,
        RocketGlow = 1.9f;

    void ThrowConfetti(float seconds)
    {
        if (confettiLeft <= 0)
            confettiAge = 0;
        confettiLeft = Max(confettiLeft, seconds);
        if (cfg.showConfetti > 0)
            ShowSound(ShowPop, "confettiPop", cfg.showPopVolume, StandAt(GantryWay * ArenaSize * CityScale, 0), 300, 1);
    }

    void TickFire(float dt)
    {
        confettiLeft = Max(0, confettiLeft - dt);
        confettiAge += dt;
        if (raceCeremony >= 0)
            (confettiLeft, rocketsLeft) = (Max(confettiLeft, 2), Mathf.Max(rocketsLeft, 1));
        for (int i = showRockets.Count - 1; i >= 0; i--)
        {
            ShowRocket r = showRockets[i];
            r.age += dt;
            if (!r.open && r.age >= RocketRise)
            {
                r.open = true;
                ShowSound(ShowBang, "showBurst", cfg.showBangVolume, r.at, 420, .9f + .3f * Scatter(r.seed));
            }
            showRockets[i] = r;
            if (r.age > RocketRise + RocketGlow)
                showRockets.RemoveAt(i);
        }
        rocketWait -= dt;
        if (rocketsLeft <= 0 || rocketWait > 0)
            return;
        if (cfg.showFire <= 0)
        {
            rocketsLeft = 0;
            return;
        }
        rocketsLeft--;
        rocketWait = (raceCeremony >= 0 ? .9f : .45f) / cfg.showFire;
        int seed = ++rocketCount * 7;
        // Immer voraus am Himmel, hinter den Tribünen links und rechts der Strecke
        Vector2 spot = Circuit.Spot(bikeWay + 95 + 90 * Scatter(seed), (rocketCount % 2 * 2 - 1) * (48 + 22 * Scatter(seed + 1)) * ArenaSize * CityScale) / CityScale;
        showRockets.Add(new ShowRocket { at = CitySpot(spot.x, spot.y) + Vector3.up * (40 + 22 * Scatter(seed + 2)), seed = seed });
        if (rocketCount % 2 == 0)
            ShowSound(ShowLift, "showLift", .5f * cfg.showBangVolume, showRockets[showRockets.Count - 1].at, 350, 1);
    }

    static readonly Color[] RocketColors = { new Color(1, .8f, .35f), new Color(1, .4f, .6f), new Color(.45f, 1, .85f), new Color(.7f, .6f, 1) };

    void DrawFire(Vector3 floor)
    {
        foreach (ShowRocket r in showRockets)
        {
            Vector3 top = floor + r.at;
            Color tint = RocketColors[Mathf.Clamp(Whole(4 * Scatter(r.seed + 5)), 0, 3)];
            if (!r.open)
            {
                float k = r.age / RocketRise;
                for (int j = 0; j < 4; j++)
                    DrawGlow(new Vector3(top.x, Lerp(floor.y + 4, top.y, Sqrt(Max(0, k - j * .05f))), top.z), 1.6f - .3f * j, .7f - .15f * j, tint);
                continue;
            }
            float t = r.age - RocketRise,
                fade = 1 - t / RocketGlow,
                wide = 20 * (1 - Mathf.Exp(-2.4f * t));
            // Der helle Schlag nur mit erlaubtem Blitzlicht
            if (flashes && t < .18f)
                DrawGlow(top, 26, .8f * (1 - t / .18f), Color.Lerp(tint, Color.white, .6f));
            int sparks = mild ? 14 : 28;
            for (int i = 0; i < sparks; i++)
            {
                float y0 = 1 - 2 * (i + .5f) / sparks,
                    round = Sqrt(1 - y0 * y0),
                    a = i * 2.39996f + r.seed;
                DrawGlow(top + new Vector3(round * Cos(a), y0, round * Sin(a)) * wide + Vector3.down * (2.2f * t * t), 1.4f + 2.2f * fade, .95f * fade, i % 4 == 0 ? Color.white : tint);
            }
        }
    }

    static readonly string[] ConfettiBits = { "showBit0", "showBit1", "showBit2", "showBit3" };

    /// <summary>Konfetti über der Zielgeraden, von der Startbrücke bis hinter das Podest.</summary>
    void DrawConfetti(Vector3 floor)
    {
        if (confettiLeft <= 0 || cfg.showConfetti <= 0)
            return;
        int count = Whole(420 * cfg.showConfetti * (mild ? .35f : 1) * Sat(confettiLeft / 2) * Sat(confettiAge * 2));
        float speed = mild ? .05f : .11f,
            half = CourseHalf + 5;
        Vector3 eye = viewCamera.transform.position;
        for (int i = 0; i < count; i++)
        {
            float fall = Mathf.Repeat(clock * speed * (.7f + .6f * Scatter(i + 7)) + Scatter(i), 1);
            Vector2 spot = ArenaCity(Plan.Spot(-12 + 84 * Scatter(i * 3 + 11), half * (2 * Scatter(i * 3 + 12) - 1) + (mild ? 0 : .6f * Sin(clock * 1.6f + i)), out _));
            Vector3 at = floor + CitySpot(spot.x, spot.y) + Vector3.up * (17 * (1 - fall));
            if ((at - eye).sqrMagnitude > 14400 || !InView(at.x, at.z, 1))
                continue;
            Matrix4x4 place = Matrix4x4.TRS(at, mild ? Quaternion.Euler(20, i * 57, 0) : Quaternion.Euler(clock * 150 + i * 31, i * 57, clock * 90), Vector3.one);
            if (!StackUp(ConfettiBits[i % 4], place))
                StackUp("confetti", place);
        }
    }

    /// <summary>Alles außer Besuchern und Lichtmasten, aufgerufen am Ende von DrawArena.</summary>
    void DrawShow(Vector3 floor)
    {
        if (!ShowAlive)
            return;
        DrawVendors(floor);
        showFilm = showTaking; // Moderator und Feld sind auf dem Großbildschirm zu sehen
        DrawCaster(floor);
        showFilm = false;
        DrawDrones(floor);
        DrawFanFlashes(floor);
        DrawFire(floor);
        DrawConfetti(floor);
        DrawScreens(floor);
        FlushBatches();
    }

    // ---------------------------------------------------------------- Ton

    const int ShowRoar = 0,
        ShowHorns = 1,
        ShowHost = 2,
        ShowPop = 3,
        ShowBang = 4,
        ShowLift = 5;

    readonly CityVoice[] showVoices = new CityVoice[6];
    float showHear; // 0 = vor der Arena, 1 = mittendrin

    /// <summary>Ort auf Höhe der Tribüne, relativ zu CarFloor. side 0 = über der Strecke.</summary>
    Vector3 StandAt(float way, int side)
    {
        Vector2 spot = Circuit.Spot(way, side * 24 * ArenaSize * CityScale) / CityScale;
        return CitySpot(spot.x, spot.y) + Vector3.up * 6;
    }

    /// <summary>Einmaliges Stadiongeräusch mit großer Reichweite. Jede Art hat eine Stimme, ein leiseres unterbricht kein lauteres.</summary>
    void ShowSound(int slot, string id, float volume, Vector3 at, float reach, float pitch)
    {
        if (volume <= 0 || !clips.TryGetValue(id, out AudioClip clip))
            return;
        CityVoice voice = showVoices[slot] ??= new CityVoice { source = CitySource("Arena voice " + slot, true) };
        if (slot is ShowRoar or ShowHorns)
            volume *= cfg.raceCrowd;
        if (voice.source.isPlaying && voice.source.time < 1.4f && volume < voice.volume)
            return;
        voice.volume = volume;
        voice.source.clip = clip;
        voice.source.pitch = pitch;
        voice.source.transform.position = CarFloor + at;
        voice.source.maxDistance = reach;
        voice.source.minDistance = .2f * reach;
        voice.source.volume = Sat(volume * effects * cityHear * showHear);
        voice.source.Play();
    }

    /// <summary>Einmal je Bild: Raunen, Sprechchor und Drohnen, dazu die Lautstärke der laufenden Geräusche.</summary>
    void MixShow(float dt)
    {
        bool inside = InYard && ShowAlive;
        showHear = Mathf.MoveTowards(showHear, inside ? Sat((90 - BikeInCity.x + GateA) / 75) : 0, dt);
        foreach (CityVoice voice in showVoices)
            if (voice != null && voice.source.isPlaying)
                voice.source.volume = Sat(voice.volume * effects * cityHear * showHear);
        float loud = effects * showHear,
            joy = Min(1, showJoy);
        for (int i = 0; i < MostRivals; i++)
        {
            Racer rival = inside && i < racers.Count && fieldRacing ? racers[i] : null;
            float speed = rival == null ? 0 : rival.vel.magnitude;
            float rpm = Sat(speed / Max(1, RivalPace(i) * RaceTempo));
            Vector3 exhaust = rival == null ? bikeAt : CitySpot(rival.at.x / CityScale, rival.at.y / CityScale, RoadRise) + Vector3.up;
            float rev = Staged ? .5f + .3f * Sin(clock * 5 + i) : Mathf.Repeat(rpm * 4.99f, 1);
            CityHum(HumRivals + i, "cityEngine", CarFloor + exhaust,
                rival == null ? 0 : loud * cfg.raceExhaust * (.32f + .45f * rpm + .23f * rev),
                .72f + .42f * rev + .38f * rpm + .035f * i, 65, dt, 3);
        }
        CityHum(HumArena, "crowdBed", CarFloor + bikeAt, inside ? cfg.showBedVolume * cfg.raceCrowd * loud * (.7f + .6f * joy) : 0, 1, 50, dt, .6f);
        CityHum(HumChant, "crowdChant", CarFloor + (inside ? StandAt(bikeWay + 30, -1) : bikeAt), inside && (olaLeft > 1 || raceState == Heat.Racing || raceCeremony >= 0) ? cfg.showChantVolume * cfg.raceCrowd * loud * (1 - .5f * joy) : 0, 1, 260, dt, .3f);
        float nearest = float.MaxValue;
        Vector3 at = bikeAt;
        for (int i = 0; inside && i < showDrones.Count; i++)
            if ((DroneAt(i) - bikeAt).sqrMagnitude < nearest)
                (nearest, at) = ((DroneAt(i) - bikeAt).sqrMagnitude, DroneAt(i));
        CityHum(HumDrone, "camHum", CarFloor + at, inside && showDrones.Count > 0 ? cfg.showDroneVolume * loud : 0, 1, 34, dt);
    }
}

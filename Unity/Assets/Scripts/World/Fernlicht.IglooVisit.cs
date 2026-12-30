using UnityEngine;

// Besuch im Iglu: Mit dem Fisch in der Hand lädt der Inuit die Spielfigur ein. Er räumt seine Heilstation aus dem
// Eingang, geht voraus und setzt sich. Setzt sich die Figur ihm gegenüber, unterhalten sich beide Zeile für Zeile.
// Die Zeilen stehen als visit.1 und folgende in textTable, eine leere Zeile entfällt.
//
// Alle Orte im Iglu gelten von seiner Mitte aus, der Eingang liegt bei +z. Werte: Debug-Menü, Seite Jungle.
public sealed partial class Fernlicht
{
    const float ChairSide = 1.2f, // Stühle links und rechts des Tischs
        ChairFront = .2f,
        ChairSpot = .72f, // Stehplatz vor dem Stuhl
        VisitPace = 1.5f; // Tempo auf dem Weg zum Stuhl (m/s)

    // Ablauf des Besuchs (visitStep)
    const int VisitNone = 0;
    const int VisitWalk = 1; // zum Stuhl gehen
    const int VisitSit = 2; // hinsetzen
    const int VisitTalk = 3; // Dialog
    const int VisitRise = 4; // aufstehen
    const int VisitLeave = 5; // vom Stuhl wegtreten

    float IglooX => nx - 3;
    float IglooZ => nz - 7;
    float iglooFloor = 0; // Höhe des Bodens im Iglu
    bool iglooLevel = false; // der Boden dort ist eingeebnet, siehe H
    bool iglooSettled = false; // Dekoration und Gras sind angepasst

    int visitStep = VisitNone;
    float visitClock = 0; // Sekunden im laufenden Schritt, beim Dialog in der laufenden Zeile
    float visitSeat = 0; // 0 = steht, 1 = sitzt
    float visitView = 0; // Anteil der Kamera am Tisch
    int visitLine = 0;
    bool visitCorner = false; // Zwischenpunkt um den Tisch herum ist erreicht
    float indoors = 0; // Kamera ist im Iglu, dort schneit es nicht

    /// <summary>Die Figur ist auf dem Weg zum Stuhl, sitzt oder steht gerade auf. Die Steuerung ruht so lange.</summary>
    bool Visiting => visitStep != VisitNone;

    // Der Inuit
    static readonly Vector2[] hostPath =
    {
        // vom Platz vor dem Iglu (nx, nz) durch den Eingang zu seinem Stuhl
        new Vector2(0, 0),
        new Vector2(-1.6f, .3f),
        new Vector2(-3, -1.2f),
        new Vector2(-3, -4.9f),
        new Vector2(-2.22f, -5.95f),
        new Vector2(-3 + ChairSpot, -7 + ChairFront),
    };
    float hostWay = 0; // zurückgelegter Weg auf hostPath (m)
    float hostSeat = 0; // 0 = steht, 1 = sitzt
    float hostPace = 0; // Lauftempo 0 bis 1
    float hostStride = 0; // Schrittphase
    float hostWait = 0; // so lange spricht er noch, bevor er losgeht (s)
    bool hostStays = false; // er bleibt sitzen, bis die Figur das Iglu verlassen hat
    Thing hostHull; // sein Hindernis

    /// <summary>Der Inuit ist nicht auf seinem Platz vor dem Iglu.</summary>
    bool HostAway => hostWay > .01f || hostSeat > 0;

    float HostLength
    {
        get
        {
            float length = 0;
            for (int i = 1; i < hostPath.Length; i++)
                length += (hostPath[i] - hostPath[i - 1]).magnitude;
            return length;
        }
    }

    /// <summary>Punkt am Boden unter dem Inuit.</summary>
    Vector3 HostAt()
    {
        Vector2 at = hostPath[0];
        float left = hostWay;
        for (int i = 1; i < hostPath.Length; i++)
        {
            float length = (hostPath[i] - hostPath[i - 1]).magnitude;
            at = Vector2.Lerp(hostPath[i - 1], hostPath[i], left / length);
            left -= length;
            if (left <= 0)
                break;
        }
        at.x += (ChairSide - ChairSpot) * Curve(hostSeat);
        return new Vector3(nx + at.x, H(nx + at.x, nz + at.y), nz + at.y);
    }

    /// <summary>Höhe seines Kopfes über dem Boden.</summary>
    float HostHead => Lerp(1.6f, 1.24f, hostSeat);

    // ---------------------------------------------------------------- Raum

    /// <summary>Der Boden im Iglu und im Eingang ist eben, sonst stünden Möbel und Figuren schief im Schnee.</summary>
    float LevelIgloo(float wx, float wz, float h)
    {
        float a = wx - IglooX,
            c = wz - IglooZ;
        if (!iglooLevel || Abs(a) > 6 || c < -6 || c > 7.4f)
            return h;
        float round = 1 - Curve(Sat((Dist(a, c) - 4.75f) / 1.15f)),
            way =
                c < 0
                    ? 0
                    : (1 - Curve(Sat((Abs(a) - 1.2f) / .7f))) * (1 - Curve(Sat((c - 5.9f) / 1.4f)));
        return Lerp(h, iglooFloor, Max(round, way));
    }

    /// <summary>Hindernisse der Einrichtung. Läuft in Layout nach allem, was zu den bekannten Welten zählt.</summary>
    void PlaceIglooRoom()
    {
        iglooFloor = H(IglooX, IglooZ);
        iglooLevel = true;
        iglooSettled = false;
        void Piece(float a, float c, float width, float height, float depth, float turn = 0) =>
            Box("room", IglooX + a, iglooFloor, IglooZ + c, width, height, depth, turn);
        for (int side = -1; side <= 1; side += 2)
            Piece(ChairSide * side, ChairFront, .46f, 1.1f, .46f);
        Piece(0, .15f, .6f, .9f, .6f);
        Piece(0, -3.1f, 2.3f, .75f, .9f); // Bett
        Piece(2.75f, -1.75f, .8f, 1.3f, .7f, 2.14f); // Schrank
        Piece(-2.72f, -1.6f, .8f, 1.3f, .8f, .5f); // Ofen
        hostHull = null;
        foreach (Thing solid in solids)
            if (solid.id == "resident")
                hostHull = solid;
    }

    /// <summary>Entfernt Gras aus dem Iglu und stellt Objekte auf den eingeebneten Boden.</summary>
    void SettleIgloo()
    {
        if (!iglooLevel || iglooSettled)
            return;
        iglooSettled = true;
        float Shift(float a, float c, float height)
        {
            if (Abs(a - IglooX) > 6 || Abs(c - IglooZ) > 7.4f)
                return 0;
            iglooLevel = false;
            float before = H(a, c);
            iglooLevel = true;
            return Abs(height - before) < .7f ? H(a, c) - before : 0;
        }
        foreach (Thing p in props)
        {
            p.y += Shift(p.x, p.z, p.y);
            if (p.id[0] == 'g' && InIgloo(p.x, p.z, .9f))
                p.id = HiddenTree;
        }
        foreach (DecorItem item in decor)
            item.y += Shift(item.x, item.z, item.y);
        decor.RemoveAll(item => InIgloo(item.x, item.z, .9f) || Dist(item.x - IglooX - AsideX, item.z - IglooZ - AsideZ) < 1);
    }

    /// <summary>Punkt liegt im Iglu oder in seinem Eingang.</summary>
    bool InIgloo(float a, float c, float margin = 0)
    {
        a -= IglooX;
        c -= IglooZ;
        return Dist(a, c) < 3.5f + margin || Abs(a) < 1 + margin && c > 0 && c < 5.7f + margin;
    }

    /// <summary>Punkt liegt mit etwas Abstand innerhalb der Schneewände. Vor dem Eingang ist wieder alles frei.</summary>
    bool InsideShell(float a, float b, float c)
    {
        a -= IglooX;
        b -= iglooFloor;
        c -= IglooZ;
        return b > .15f && Sq(Dist(a, c) / 3.3f) + Sq(b / 3.5f) < 1
            || c > 2.4f && c < 6.1f && Abs(a) < .74f && b < 1.92f
            || c >= 6.1f;
    }

    /// <summary>Anteil des Wegs vom Kopf zur Kamera, der im Iglu frei von Schnee ist.</summary>
    float RoomLimit(float head, float ax, float ay, float az)
    {
        if (!InIgloo(x, z))
            return 1;
        for (int i = 1; i <= 24; i++)
            if (!InsideShell(x + ax * i / 24, head + ay * i / 24, z + az * i / 24))
                return Max(.1f, (i - 1.3f) / 24);
        return 1;
    }

    // ---------------------------------------------------------------- Heilstation im Eingang

    // Der Atmungskanister steht seit jeher im Eingang. Mit der Einladung schwebt er auf seinen Düsen daneben.
    const float AsideX = -3.3f,
        AsideZ = 5.6f;

    float canisterShift = 0; // 0 = im Eingang, 1 = daneben
    Vector3 canisterHome; // sein Platz im Eingang, wie ihn Layout ausgewürfelt hat

    void ShiftCanister(float part)
    {
        if (part <= 0 && canisterShift <= 0)
            return; // steht unberührt an seinem Platz
        canisterShift = part;
        int index = stations.FindIndex(s =>
            Dist(s.x - IglooX, s.z - IglooZ - 4.55f) < .1f
            || Dist(s.x - IglooX - AsideX, s.z - IglooZ - AsideZ) < .1f
            || s == doorCanister
        );
        if (index < 0)
            return;
        if (doorCanister != stations[index])
        {
            doorCanister = stations[index];
            if (Dist(doorCanister.x - IglooX, doorCanister.z - IglooZ - 4.55f) < .1f)
                canisterHome = new Vector3(doorCanister.x, doorCanister.y, doorCanister.z);
        }
        Thing hull = stationHulls[index];
        Thing lamp = seedFixtures.Find(f =>
            f.id == "wood" && Dist(f.x - doorCanister.x, f.z - doorCanister.z) < .01f
        );
        float along = Curve(part);
        doorCanister.x = IglooX + AsideX * along;
        doorCanister.z = IglooZ + Lerp(4.55f, AsideZ, along) + 1.6f * Sin(3.1415927f * along);
        doorCanister.y = H(doorCanister.x, doorCanister.z) + 1.5f * Sin(3.1415927f * along);
        if (part <= 0)
        {
            doorCanister.x = canisterHome.x;
            doorCanister.y = canisterHome.y;
            doorCanister.z = canisterHome.z;
        }
        float size = doorCanister.s;
        MoveSolid(hull, doorCanister.x, doorCanister.z);
        hull.y = doorCanister.y - .36f * size;
        hull.top = hull.y + 1.8f * size;
        if (lamp != null)
        {
            lamp.x = doorCanister.x;
            lamp.z = doorCanister.z;
            lamp.y = bHeight("wood", doorCanister.y, size);
        }
        if (worldRoot && (part <= 0 || part >= 1))
            BuildStationBodies();
    }

    Thing doorCanister;

    // ---------------------------------------------------------------- Ablauf

    /// <summary>Der Inuit nimmt den Fisch und lädt ein.</summary>
    void DeliverFish()
    {
        Advance(StageRescue);
        CookFish();
        ending = EndingInvited;
        dialog = 1;
        hostWait = cfg.hostWait;
        Speak(SayThankYou);
        Vector3 host = HostAt();
        Burst(host.x, host.y + 1, host.z, "light", 27, .144f);
    }

    /// <summary>Stellt Inuit, Kanister und Kamera sofort so, wie es zum Fortschritt passt.</summary>
    void ResetVisit()
    {
        visitStep = VisitNone;
        visitClock = visitSeat = visitView = 0;
        hostWait = hostPace = 0;
        hostStays = false;
        bool inside = ending == EndingInvited;
        hostWay = inside ? HostLength : 0;
        hostSeat = inside ? 1 : 0;
        PlaceHost();
        doorCanister = null;
        if (stations.Count > 0)
            ShiftCanister(ending >= EndingInvited ? 1 : 0);
    }

    void PlaceHost()
    {
        if (hostHull == null)
            return;
        Vector3 at = HostAt();
        MoveSolid(hostHull, at.x, at.z);
        hostHull.y = at.y;
        hostHull.top = at.y + 2;
    }

    /// <summary>Bewegt den Inuit zwischen seinem Platz vor dem Iglu und seinem Stuhl.</summary>
    void TickHost(float dt)
    {
        if (ending == EndingNone && !inuitBedtime && !HostAway)
            return;
        if (canisterShift < 1) // macht den Eingang frei, auch wenn er nur schlafen geht
        {
            if (canisterShift == 0)
                SoundAt("lift", .4f, IglooX, iglooFloor + 1, IglooZ + 4.55f);
            ShiftCanister(Min(1, canisterShift + dt / 2.4f));
        }
        if (hostStays && Dist(x - IglooX, z - IglooZ) > 7.5f)
            hostStays = false;
        bool inside = ending == EndingInvited || Visiting || hostStays || inuitBedtime;
        float length = HostLength;
        hostWait = Max(0, hostWait - dt);
        if (D(nx, nz) > 40) // niemand sieht zu
        {
            hostWay = inside ? length : 0;
            hostSeat = inside ? 1 : 0;
        }
        Vector3 before = HostAt();
        float moved = 0,
            goal = guardYaw;
        if (inside && hostWait <= 0)
        {
            if (hostWay < length)
                moved = Min(length - hostWay, cfg.hostSpeed * dt);
            else if (Abs(Delta(-1.5707963f - guardYaw)) < .35f || hostSeat > 0)
                hostSeat = Min(1, hostSeat + dt / .85f);
        }
        else if (!inside)
        {
            if (hostSeat > 0)
                hostSeat = Max(0, hostSeat - dt / .85f);
            else if (hostWay > 0 && inuitDoor < .05f) // erst fährt die Tür auf
                moved = -Min(hostWay, cfg.hostSpeed * dt);
        }
        hostWay += moved;
        hostPace = Lerp(hostPace, moved != 0 ? Sat(cfg.hostSpeed / 3.2f) : 0, dt * 9);
        hostStride += Min(Abs(moved) * PenguinPhase(hostPace), cfg.waddleFastest * dt);
        if (!HostAway)
            return;
        Vector3 at = HostAt();
        if (moved != 0)
            goal = Atan2(at.x - before.x, at.z - before.z);
        else if (inside)
            goal = -1.5707963f;
        guardYaw += Delta(goal - guardYaw) * Sat(dt * 7);
        PlaceHost();
    }

    /// <summary>Bietet den freien Stuhl an, sobald der Inuit sitzt.</summary>
    void OfferChair()
    {
        if (ending == EndingInvited && hostSeat >= 1 && Abs(y - iglooFloor) < .6f)
            Offer(ActionSit, IglooX - ChairSide, iglooFloor + 1.35f, IglooZ + ChairFront);
    }

    void StartVisit()
    {
        visitStep = VisitWalk;
        visitClock = 0;
        visitLine = 0;
        visitCorner = x - IglooX < -.35f; // sonst zuerst um den Tisch herum
        dialog = 0;
        feedbackTimer = speechTimer = 0;
        jump = shoot = tap = aim = sneak = false;
    }

    /// <summary>Bricht den Besuch ab, zum Beispiel beim Versetzen im Debug-Menü.</summary>
    void EndVisit()
    {
        if (!Visiting)
            return;
        visitStep = VisitNone;
        visitSeat = 0;
        speechTimer = 0;
        hostStays = true;
    }

    /// <summary>Führt die Figur zum Stuhl, durch den Dialog und wieder auf die Beine. Ersetzt solange Travel.</summary>
    void TickVisit(float dt)
    {
        visitClock += dt;
        invul = Max(invul, 1.6f); // Tiere warten so lange
        jump = tap = shoot = aim = fast = sneak = false;
        moveX = moveZ = 0;
        v = 0;
        grounded = true;
        y = Lerp(y, H(x, z), dt * 12);
        crouch = Lerp(crouch, 0, dt * 11);
        float spotX = IglooX - ChairSpot,
            chairX = IglooX - ChairSide,
            chairZ = IglooZ + ChairFront;
        if (visitStep == VisitWalk)
        {
            if (!visitCorner)
                visitCorner = WalkTo(IglooX - .5f, IglooZ + 1.15f, dt);
            else if (WalkTo(spotX, chairZ, dt))
                NextVisitStep();
        }
        else if (visitStep == VisitSit)
        {
            Halt(dt);
            float turn = Delta(1.5707963f - dir);
            dir += turn * Sat(dt * 9);
            if (Abs(turn) < .5f || visitSeat > 0)
                visitSeat = Min(1, visitSeat + dt / .9f);
            x = Lerp(spotX, chairX, Curve(visitSeat));
            z = Lerp(z, chairZ, dt * 9);
            if (visitSeat >= 1)
            {
                NextVisitStep();
                ShowVisitLine(0);
            }
        }
        else if (visitStep == VisitTalk)
        {
            Halt(dt);
            // Die Zeile bleibt stehen, bis jemand weiterblättert
            speechTimer = Max(speechTimer, .24f + dt);
            if (cfg.visitAuto > 0 && visitClock > speechLength + cfg.visitAuto)
                NextVisitLine();
        }
        else if (visitStep == VisitRise)
        {
            Halt(dt);
            visitSeat = Max(0, visitSeat - dt / .8f);
            x = Lerp(spotX, chairX, Curve(visitSeat));
            if (visitSeat <= 0)
                NextVisitStep();
        }
        else if (WalkTo(IglooX - .95f, IglooZ + 1.05f, dt))
        {
            visitStep = VisitNone;
            safeX = x;
            safeZ = z;
        }
        // Danach schaut die Kamera zum Ausgang
        if (visitStep >= VisitRise)
        {
            yaw += Delta(.35f - yaw) * Sat(dt * 6);
            pitch = Lerp(pitch, .2f, dt * 6);
        }
    }

    void NextVisitStep()
    {
        visitStep++;
        visitClock = 0;
    }

    /// <summary>Geht zu einem Punkt. Liefert true, sobald er erreicht ist.</summary>
    bool WalkTo(float a, float c, float dt)
    {
        float dx = a - x,
            dz = c - z,
            gap = Dist(dx, dz);
        if (gap <= VisitPace * dt)
        {
            x = a;
            z = c;
            return true;
        }
        u = Lerp(u, dx / gap * VisitPace, dt * 14);
        w = Lerp(w, dz / gap * VisitPace, dt * 14);
        x += dx / gap * VisitPace * dt;
        z += dz / gap * VisitPace * dt;
        dir += Delta(Atan2(dx, dz) - dir) * Sat(dt * 9);
        walkRate = Lerp(walkRate, VisitPace, dt * 19);
        gait += dt * GaitRate(VisitPace);
        foot -= dt;
        if (foot <= 0)
        {
            StepSound();
            foot = 3.14159f / Max(4.3f, GaitRate(VisitPace));
        }
        return false;
    }

    void Halt(float dt)
    {
        u = w = 0;
        walkRate = Lerp(walkRate, 0, dt * 14);
    }

    // ---------------------------------------------------------------- Dialog

    /// <summary>Zeigt die nächste Zeile ab number, die nicht leer ist. Nach der letzten stehen beide auf.</summary>
    void ShowVisitLine(int number)
    {
        while (number < VisitLines && Blank(Txt(spokenLines[VisitFirst + number].key)))
            number++;
        visitLine = number;
        visitClock = 0;
        if (number >= VisitLines)
        {
            FinishVisit();
            return;
        }
        Speak(VisitFirst + number);
        speechTimer = speechLength = spokenLines[VisitFirst + number].seconds * cfg.visitTalk;
    }

    void NextVisitLine()
    {
        if (visitStep != VisitTalk || visitClock < .25f)
            return;
        Sound("uiMove", .35f);
        ShowVisitLine(visitLine + 1);
    }

    /// <summary>Der Dialog ist zu Ende: Ab jetzt ist im Dschungel etwas geschehen.</summary>
    void FinishVisit()
    {
        visitStep = VisitRise;
        visitClock = 0;
        speechTimer = 0;
        hostStays = true;
        if (ending != EndingInvited)
            return;
        ending = EndingTold;
        ResetJungle();
        Advance(stage);
    }

    /// <summary>Wie lange jemand noch spricht. Eine im Dialog stehende Zeile zählt nicht mehr als Sprechen.</summary>
    float Talking(int who)
    {
        float left = Max(speechTimer, feedbackTimer);
        return speaker != who || left <= 0 ? 0 : left - (visitStep == VisitTalk ? .25f : 0);
    }

    /// <summary>Was der Inuit nach dem Fisch sagt, wenn man ihn anspricht.</summary>
    string HostReminder() =>
        ending == EndingInvited ? Txt("inuit.invite")
        : ending == EndingTold ? Txt("inuit.reminder")
        : Txt("inuit.friend");
}

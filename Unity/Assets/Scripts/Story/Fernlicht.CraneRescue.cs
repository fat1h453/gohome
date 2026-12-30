using UnityEngine;

// KI-PLAN3: Bergung nach der Bruchlandung. Der Autokran greift die verbogene Zelle mit seiner Gabel, zieht sie aus dem Krater
// und schwenkt sie neben sich. Ein beschädigtes Abschleppauto schießt seinen Haken in den Ring der Zellentür und reißt sie
// auf. Danach dreht der Kran die Zelle kopfüber, beide Insassen rutschen heraus und landen auf dem Kopf.
// Alle Posen hängen nur von der Zeit ab. So passen Darstellung, Kamera und Prüfung immer zusammen, auch nach dem Laden.
// Regler: Debug-Seiten "Crane Rescue", "Tow Hook" und "Head Landing".
public sealed partial class Fernlicht
{
    // Zeitpunkte der Bergung in Sekunden, siehe BuildBeats
    const int BeatReach = 0, // Ausleger schwenkt über den Krater
        BeatGrip = 1, // Gabel schließt sich
        BeatLift = 2,
        BeatCarry = 3,
        BeatAim = 4, // Zelle hängt still, das Abschleppauto zielt
        BeatShot = 5,
        BeatHooked = 6,
        BeatRip = 7, // Tür reißt ab
        BeatFlip = 8,
        BeatOver = 9, // Zelle steht kopfüber
        BeatTip = 10, // Kran kippt weiter, bis die Öffnung nach unten zeigt
        BeatLoose = 11, // bis 12: Figur und Inuit verlieren den Halt
        BeatLand = 13, // bis 14: Kopflandung
        BeatEnd = 15,
        BeatCount = 16;

    const float CraneBoomLong = 11, // Länge des Modells craneBoom
        SlideTime = .42f, // Rutschen vom Boden der Zelle bis in die Öffnung
        GripTime = .5f,
        LimpHip = .87f, // Hüfte über den Füßen bei hängenden Beinen
        HeadHero = .96f, // Körpermitte über dem Boden, wenn der Kopf ihn berührt
        HeadFriend = 1.05f; // samt Kapuze

    // Maße aus Blender/build_vehicles.py, im Maß der Zelle
    static readonly Vector3 DoorMiddle = new Vector3(0, 0, -.92f),
        DoorRing = new Vector3(0, -.03f, -1.18f),
        DoorHinge = new Vector3(-.763f, .053f, -.764f);

    readonly float[] beats = new float[BeatCount];
    readonly Quaternion[] rescueTurn = { Quaternion.identity, Quaternion.identity };
    readonly Vector3[] riderFrom = new Vector3[2]; // Lage der Insassen beim Stillstand im Krater
    float rescueSide = 1; // 1 = Figur auf der +x-Seite der Zelle

    bool InRescue => courtScene == RescueScene;
    bool AfterCrash => courtScene >= RescueScene || InYard;

    /// <summary>Uhr der Bergung. Im Schlussbild ist sie abgelaufen, alles bleibt am Ende stehen.</summary>
    float RescueClock => InRescue ? courtClock : courtScene > RescueScene || InYard ? beats[BeatEnd] : 0;

    /// <summary>So schief liegt die Zelle im Krater. Die Achse der Krangabel bleibt dabei waagerecht.</summary>
    static readonly Quaternion CrashTurn = Quaternion.Euler(-13, 0, 0);

    void BuildBeats()
    {
        float t = cfg.rescueWait;
        beats[BeatReach] = t;
        beats[BeatGrip] = t += cfg.craneReach;
        beats[BeatLift] = t += GripTime;
        beats[BeatCarry] = t += cfg.craneLift;
        beats[BeatAim] = t += cfg.craneCarry;
        beats[BeatShot] = t += cfg.hookAim;
        beats[BeatHooked] = t += cfg.hookFly;
        beats[BeatRip] = t += cfg.doorPull;
        beats[BeatFlip] = t += cfg.doorFly + .25f;
        beats[BeatOver] = t += cfg.cellFlip;
        beats[BeatTip] = t += .5f;
        for (int i = 0; i < 2; i++)
        {
            beats[BeatLoose + i] = beats[BeatTip] + .7f * cfg.cellTip + i * cfg.fallGap;
            beats[BeatLand + i] = beats[BeatLoose + i] + SlideTime + FallSeconds(i);
        }
        beats[BeatEnd] = beats[BeatLand + 1] + cfg.headStand + cfg.toppleTime + cfg.landingHold;
    }

    /// <summary>0 bis 1 zwischen zwei Zeitpunkten.</summary>
    float Between(float t, float from, float to) => Sat((t - from) / Max(.001f, to - from));

    // ---------------------------------------------------------------- Zelle am Kran

    Vector3 HangSpot => CarFloor + new Vector3(cfg.rescueX, Max(cfg.craneHigh, 1.32f * PodScale + 1.4f), cfg.rescueZ);
    /// <summary>Rückt die Grenze heran, weicht der Kran dem Weg der Rostlaube aus.</summary>
    float CraneX => Min(cfg.craneX, BorderX - 16.8f - 2.4f * cfg.vehicleScale);
    Vector3 CranePlace => CarFloor + new Vector3(CraneX, 0, cfg.craneZ);
    Vector3 CranePivot => CranePlace + new Vector3(0, 1.52f, .6f); // der Wagen schaut nach -z

    /// <summary>Drehung der Zelle um die Hochachse. Am Ende schaut die Tür zum Abschleppauto.</summary>
    Quaternion CellYaw(float t) => Quaternion.Euler(0, 90 * Smooth01(Between(t, beats[BeatCarry], beats[BeatAim])), 0);

    /// <summary>Grad, um die der Kran die Zelle um die Achse seiner Gabel gedreht hat.</summary>
    float FlipAngle(float t)
    {
        float over = 180 * Smooth01(Between(t, beats[BeatFlip], beats[BeatOver])),
            back = beats[BeatLoose + 1] + SlideTime + .5f,
            tip = Smooth01(Between(t, beats[BeatTip], beats[BeatTip] + cfg.cellTip)) - Smooth01(Between(t, back, back + 1.2f)),
            hold = Between(t, beats[BeatOver], beats[BeatTip]);
        // Kurz vor dem Kippen schüttelt der Kran die Zelle
        float shake = hold > 0 && hold < 1 && !mild ? 5 * Sin(hold * 18.85f) * Sin(hold * Mathf.PI) : 0;
        return over + cfg.flipTip * tip + shake;
    }

    Quaternion CellTurn(float t)
    {
        Quaternion yaw = CellYaw(t);
        Quaternion lean = Quaternion.Slerp(CrashTurn, Quaternion.identity, Smooth01(Between(t, beats[BeatLift], beats[BeatCarry])));
        // Der Haken zerrt die Zelle zum Abschleppauto, danach pendelt sie aus
        float drag = 9 * DoorTension(t) + Rebound(t, beats[BeatRip], 9, 1.7f, 5.2f),
            sway = Swing(t, beats[BeatCarry], 0, .5f, 2) + (mild ? .4f : 1) * 2.2f * Sin(clock * 1.3f) * Between(t, beats[BeatLift], beats[BeatCarry]);
        return Quaternion.AngleAxis(FlipAngle(t) - drag + sway, yaw * Vector3.right) * yaw * lean;
    }

    /// <summary>Gedämpfte Schwingung nach einem Ereignis.</summary>
    static float Swing(float t, float since, float size, float fade, float pace) =>
        t <= since ? 0 : size * Mathf.Exp(-fade * (t - since)) * Sin(pace * (t - since));

    /// <summary>Ausschwingen aus einer gehaltenen Auslenkung, ohne Sprung beim Loslassen.</summary>
    static float Rebound(float t, float since, float size, float fade, float pace) =>
        t < since ? 0 : size * Mathf.Exp(-fade * (t - since)) * Cos(pace * (t - since));

    /// <summary>0 = Seil liegt lose, 1 = kurz vor dem Abreißen.</summary>
    float DoorTension(float t) => t >= beats[BeatRip] ? 0 : Sq(Between(t, beats[BeatHooked], beats[BeatRip]));

    Vector3 HungSpot(float t)
    {
        Vector3 crater = LandingSpot,
            up = new Vector3(crater.x, HangSpot.y, crater.z);
        if (t < beats[BeatCarry])
            return Vector3.Lerp(crater, up, Smooth01(Between(t, beats[BeatLift], beats[BeatCarry])));
        Vector3 at = AroundCrane(up, HangSpot, Smooth01(Between(t, beats[BeatCarry], beats[BeatAim])));
        at.x -= .5f * DoorTension(t) + Rebound(t, beats[BeatRip], .5f, 1.7f, 4.6f);
        return at;
    }

    /// <summary>Weg auf einem Bogen um den Drehkranz, so wie ein Ausleger schwenkt.</summary>
    Vector3 AroundCrane(Vector3 from, Vector3 to, float q)
    {
        Vector3 hub = CranePivot,
            a = from - hub,
            b = to - hub;
        float turn = Atan2(a.x, a.z) * Mathf.Rad2Deg,
            angle = Mathf.LerpAngle(turn, Atan2(b.x, b.z) * Mathf.Rad2Deg, q) * Mathf.Deg2Rad,
            far = Lerp(Dist(a.x, a.z), Dist(b.x, b.z), q);
        return hub + new Vector3(far * Sin(angle), Lerp(a.y, b.y, q), far * Cos(angle));
    }

    /// <summary>Mitte der Krangabel. Nach dem Zugreifen ist es die Mitte der Zelle.</summary>
    Vector3 ForkSpot(float t)
    {
        if (t >= beats[BeatGrip])
            return HungSpot(t);
        Vector3 parkedAt = CranePlace + new Vector3(4.6f, 6.4f + .25f * Sin(clock * cfg.cranePace), -6.2f + .5f * Sin(clock * cfg.cranePace * .6f)),
            above = LandingSpot + Vector3.up * (2.1f * PodScale);
        float reach = Between(t, beats[BeatReach], beats[BeatGrip]);
        return reach < .55f
            ? AroundCrane(parkedAt, above, Smooth01(reach / .55f))
            : Vector3.Lerp(above, LandingSpot, Smooth01((reach - .55f) / .45f));
    }

    /// <summary>Öffnung der Gabelarme in Grad.</summary>
    float ForkOpen(float t) => 24 * (1 - Smooth01(Between(t, beats[BeatGrip], beats[BeatLift])));

    // ---------------------------------------------------------------- Abschleppauto, Haken und Tür

    /// <summary>Das Auto wartet abseits, fährt vor, zerrt rückwärts am Seil und bekommt beim Abreißen einen Stoß.</summary>
    Vector3 TowSpot(float t)
    {
        float drive = Smooth01(Between(t, beats[BeatCarry] + .3f, beats[BeatAim] + .35f * cfg.hookAim)),
            kick = Swing(t, beats[BeatShot], cfg.towRecoil, 5, 9),
            haul = .9f * Smooth01(Between(t, beats[BeatHooked], beats[BeatRip])) + .5f * Smooth01(Between(t, beats[BeatRip], beats[BeatRip] + .3f));
        return CarFloor + new Vector3(cfg.rescueX - cfg.towFar - 6.5f * (1 - drive) - kick - haul, .02f, cfg.rescueZ);
    }

    float TowNose(float t) => 40 * Swing(t, beats[BeatShot], cfg.towRecoil, 5, 11) - 4 * DoorTension(t) - Rebound(t, beats[BeatRip], 4, 4, 12);

    Matrix4x4 CellMatrix(float t) => Matrix4x4.TRS(HungSpot(t), CellTurn(t), Vector3.one * PodScale);

    /// <summary>Lage der Tür: im Rahmen, unter Zug verbogen, im Flug zum Auto und zuletzt flach am Boden.</summary>
    Matrix4x4 DoorMatrix(float t)
    {
        if (t < beats[BeatRip])
            return DoorInFrame(CellMatrix(t), 30 * DoorTension(t) * (1 + .12f * Sin(t * 47)));
        Matrix4x4 start = DoorInFrame(CellMatrix(beats[BeatRip] - .001f), 30);
        float q = Between(t, beats[BeatRip], beats[BeatRip] + cfg.doorFly);
        Vector3 from = start.GetColumn(3),
            rest = CarFloor + new Vector3(cfg.rescueX - cfg.towFar + 3.6f, .16f, cfg.rescueZ),
            at = Vector3.Lerp(from, rest, q);
        at.y = Lerp(from.y, rest.y, q * q) + .8f * Sin(q * Mathf.PI) + .22f * Abs(Swing(t, beats[BeatRip] + cfg.doorFly, 1, 7, 13));
        // Die Außenseite zeigt am Ende nach oben, unterwegs überschlägt sich die Tür einmal
        Quaternion flat = Quaternion.AngleAxis(450, Vector3.back) * Quaternion.Euler(0, 90, 0);
        Quaternion turn =
            q < .5f
                ? Quaternion.Slerp(start.rotation, Quaternion.AngleAxis(170, Vector3.back) * Quaternion.Euler(0, 90, 0), 2 * q)
                : Quaternion.AngleAxis(Lerp(170, 450, 2 * q - 1), Vector3.back) * Quaternion.Euler(0, 90, 0);
        return Matrix4x4.TRS(at, q >= 1 ? flat : turn, Vector3.one * PodScale);
    }

    static Matrix4x4 DoorInFrame(Matrix4x4 cell, float open) =>
        cell
        * Matrix4x4.TRS(DoorHinge, Quaternion.Euler(0, open, 0), Vector3.one)
        * Matrix4x4.Translate(DoorMiddle - DoorHinge);

    Vector3 RingSpot(float t) => DoorMatrix(t).MultiplyPoint3x4(DoorRing - DoorMiddle);

    // ---------------------------------------------------------------- Insassen

    /// <summary>Die Kapuze des Schneeanzugs steht über den Kopf hinaus.</summary>
    float HeadHigh(int i) => i == 1 ? HeadFriend : coat ? HeadHero + .11f + cfg.hoodHigh : HeadHero;

    /// <summary>Achse der Krangabel in der Welt, sobald die Zelle neben dem Kran hängt.</summary>
    static readonly Vector3 ForkAxis = Vector3.back;

    /// <summary>Richtung aus der Türöffnung heraus, wenn die Zelle ganz gekippt ist.</summary>
    Vector3 ExitWay => Quaternion.AngleAxis(180 + cfg.flipTip, ForkAxis) * Vector3.left;

    Vector3 InsideSpot(int i, float t)
    {
        float side = (i == 0 ? 1 : -1) * rescueSide * .46f;
        return new Vector3(0, -.27f * PodScale, 0) + CellYaw(t) * Vector3.right * side;
    }

    (Vector3 from, Vector3 speed) ExitPoint(int i)
    {
        Vector3 way = ExitWay;
        float side = (i == 0 ? 1 : -1) * rescueSide;
        return (
            HangSpot + way * (.98f * PodScale) + ForkAxis * (.3f * side),
            way * (cfg.fallPush * (i == 0 ? 1.25f : .85f)) + ForkAxis * (.75f * side)
        );
    }

    float FallSeconds(int i)
    {
        var (from, speed) = ExitPoint(i);
        float high = Max(.05f, from.y - CarFloor.y - HeadHigh(i));
        return (speed.y + Mathf.Sqrt(Max(0, speed.y * speed.y + 19.62f * high))) / 9.81f;
    }

    /// <summary>Punkt am Boden, auf dem der Kopf landet.</summary>
    Vector3 HeadSpot(int i)
    {
        var (from, speed) = ExitPoint(i);
        Vector3 at = from + speed * FallSeconds(i);
        at.y = CarFloor.y;
        return at;
    }

    Vector3 RiderGround(int i) => HeadSpot(i) + Vector3.up * .5f;

    /// <summary>Drehung des Körpers in Grad: 0 aufrecht, 180 Kopf nach unten, 90 auf dem Rücken.</summary>
    float RiderAngle(int i, float t)
    {
        float loose = beats[BeatLoose + i],
            land = beats[BeatLand + i],
            head = 180 - cfg.flipTip;
        if (t < loose)
            return Mathf.Clamp(FlipAngle(t), 0, head);
        if (t < land)
            return Lerp(head, 180, Smooth01(Between(t, loose + .5f * SlideTime, land)));
        float after = t - land,
            wobble = cfg.headWobble * Mathf.Exp(-1.1f * after) * Sin(after * 8.5f) * (i == 0 ? 1 : -1),
            q = Between(after, cfg.headStand, cfg.headStand + cfg.toppleTime);
        // Erst langsam, dann mit Schwung auf den Rücken, mit einem kleinen Nachfedern
        float down = 90 * Mathf.Pow(q, 2.4f) - 5 * Abs(Swing(after, cfg.headStand + cfg.toppleTime, 1, 6, 11));
        return 180 - down + wobble * (1 - q);
    }

    (Vector3 at, Quaternion turn) RiderPose(int i, float t)
    {
        float loose = beats[BeatLoose + i],
            land = beats[BeatLand + i];
        Quaternion turn = Quaternion.AngleAxis(RiderAngle(i, t), CellYaw(t) * Vector3.right) * CellYaw(t) * Quaternion.Euler(0, 180, 0);
        if (t < loose)
        {
            // Benommen in der Zelle: Beide schwanken, erst sacht, beim Drehen stärker
            float shaken = (mild ? .4f : 1) * (3 + 9 * Between(t, beats[BeatFlip], beats[BeatOver]) + 7 * Swing(t, beats[BeatRip], 1, 2, 9));
            turn *= Quaternion.Euler(shaken * Sin(clock * 3.1f + 2 * i), 0, shaken * Sin(clock * 2.3f + i));
            Vector3 inside = HungSpot(t) + InsideSpot(i, t);
            return (Vector3.Lerp(riderFrom[i], inside, Smooth01(t / .9f)), turn);
        }
        var (exit, speed) = ExitPoint(i);
        if (t < loose + SlideTime)
        {
            float q = Between(t, loose, loose + SlideTime);
            return (Vector3.Lerp(HungSpot(loose) + InsideSpot(i, loose), exit, q * q), turn);
        }
        if (t < land)
        {
            float s = t - loose - SlideTime;
            return (exit + speed * s + Vector3.down * (4.905f * s * s), turn);
        }
        // Der Kopf bleibt an seinem Platz, der Körper steht darüber und kippt dann um ihn herum
        float lies = Between(t, land + cfg.headStand, land + cfg.headStand + cfg.toppleTime);
        Vector3 up = turn * Vector3.up;
        return (HeadSpot(i) - up * HeadHigh(i) + Vector3.up * (cfg.lieHigh * lies * lies), turn);
    }

    /// <summary>Panik der Arme: in der Zelle gedämpft, im Fall voll, im Kopfstand rudernd, am Boden fast still.</summary>
    float RescueFear(bool npc)
    {
        if (!AfterCrash)
            return 1;
        int i = npc ? 1 : 0;
        float t = RescueClock,
            land = beats[BeatLand + i];
        return t < beats[BeatLoose + i] ? cfg.rescueFear
            : t < land + cfg.headStand ? 1
            : Lerp(1, .06f, Between(t, land + cfg.headStand, land + cfg.headStand + cfg.toppleTime)) * (1 - Sat(3 * WakePart(i)));
    }

    /// <summary>
    /// Ohne Boden unter den Füßen hängen die Beine locker. Die Hüfte sitzt dann fest, sonst schwankt die Lage des Kopfes
    /// mit jeder Stufe, die die Fußlöser unter der Figur finden.
    /// </summary>
    float LimpLegs(float h, float hip)
    {
        // Beim Gehen gilt die Schrittrechnung der Füße, sonst bliebe das Bein starr in der Hinkepose
        float part = (courtScene == SealScene ? Smooth01(courtClock / .6f) : 1) * (1 - Sat(Max(striding * 4, walkRate * 3))); // schon beim langsamsten Schritt
        hip = Lerp(hip, h + LimpHip, part);
        foreach (Foot leg in feet)
        {
            leg.hip.y = Lerp(leg.hip.y, hip - HipDrop, part);
            leg.thigh = Lerp(leg.thigh, -.07f - .05f * leg.side, part);
            leg.shin = Lerp(leg.shin, .12f + .06f * leg.side, part);
            leg.spread = Lerp(leg.spread, .09f * leg.side, part);
            leg.pitch = Lerp(leg.pitch, .15f, part);
            leg.slope = Lerp(leg.slope, 0, part);
            leg.yaw += Delta(bodyFace + hipTurn.at - leg.yaw) * part;
        }
        return hip;
    }

    /// <summary>Strampelnde Beine im Fall und im Kopfstand.</summary>
    void KickLegs(bool npc, int side, ref float thigh, ref float shin, ref float spread)
    {
        if (!AfterCrash)
        {
            FloatLegs(npc ? 1 : 0, side, ref thigh, ref shin, ref spread);
            return;
        }
        if (WakeLegs(npc ? 1 : 0, side, ref thigh, ref shin, ref spread))
            return;
        int i = npc ? 1 : 0;
        float t = RescueClock,
            loose = beats[BeatLoose + i],
            stand = beats[BeatLand + i] + cfg.headStand,
            power = cfg.legKick * Between(t, loose, loose + .2f) * (1 - Between(t, stand, stand + cfg.toppleTime)),
            phase = clock * 9 + side * 1.57f + 2 * i;
        if (power <= 0)
            return;
        thigh = Mathf.LerpUnclamped(thigh, -.35f + .75f * Sin(phase), power);
        shin = Mathf.LerpUnclamped(shin, .1f + .75f * Sin(phase) + .55f * (1 + Cos(phase)), power);
        spread = Mathf.LerpUnclamped(spread, side * (.2f + .12f * Cos(phase * .7f)), power);
    }

    // ---------------------------------------------------------------- Ablauf

    void CraneStart()
    {
        returnStage = CarWorld;
        impactStrength = 0;
        rescueSide = occupant[0].x >= occupant[1].x ? 1 : -1;
        for (int i = 0; i < 2; i++)
        {
            riderFrom[i] = podCentre + occupant[i];
            inertia[i] = Vector3.zero;
        }
        BuildBeats();
        PoseRescue();
    }

    /// <summary>Übernimmt alle Posen für den Augenblick. Auch im Schlussbild, damit Regler sofort wirken.</summary>
    void PoseRescue()
    {
        BuildBeats();
        float t = RescueClock;
        podCentre = HungSpot(t);
        podTurn = CellTurn(t);
        for (int i = 0; i < 2; i++)
        {
            var (at, turn) = WakeScene ? WakePose(i) : RiderPose(i, t);
            occupant[i] = at - podCentre;
            rescueTurn[i] = turn;
        }
    }

    void TickCrane(float dt)
    {
        float t = courtClock,
            before = t - dt;
        bool Now(float beat) => before < beat && t >= beat;
        TickCarWorld(dt);
        impactStrength = Max(0, impactStrength - 3 * dt);
        PoseRescue();
        bool crane = t > beats[BeatReach] && t < beats[BeatAim] || t > beats[BeatFlip] && t < beats[BeatOver] || t > beats[BeatTip] && t < beats[BeatLoose + 1];
        if (crane)
            Cue(ExtraSound.CraneMotor, "craneMotor", CranePlace, true);
        if (Now(beats[BeatLift]))
            Sound("magnetClang", .5f * cfg.craneGain);
        if (Now(beats[BeatShot]))
        {
            Cue(ExtraSound.HookShot, "hookShot", TowSpot(t));
            Dust(TowSpot(t) + new Vector3(1.4f, 1.2f, 0), 8, .2f);
        }
        if (Now(beats[BeatRip] - .74f)) // im Klang reißt die Tür nach 0,74 s ab
            Cue(ExtraSound.DoorRip, "doorRip", podCentre);
        if (Now(beats[BeatRip]))
        {
            Vector3 at = RingSpot(t);
            Burst(at.x, at.y, at.z, "kitGlowFlake", 26, .15f);
            impactStrength = .5f * cfg.podImpact;
        }
        if (Now(beats[BeatRip] + cfg.doorFly))
        {
            Sound("magnetClang", .7f * cfg.ripGain);
            Dust(DoorMatrix(t).GetColumn(3), 12, .3f);
        }
        for (int i = 0; i < 2; i++)
        {
            if (Now(beats[BeatLoose + i]))
            {
                string call = (i == 0 ? HeroCries : FriendCries)[i + 1];
                Cue(i == 0 ? ExtraSound.HeroYell : ExtraSound.InuitYell, call, HeroPoint);
                float lasts = Min(CallLength(call), beats[BeatLand + i] - beats[BeatLoose + i]);
                if (i == 0)
                    heroScream = lasts + .2f;
                else
                    friendScream = lasts + .2f;
            }
            if (Now(beats[BeatLand + i]))
            {
                Sound("headBonk", cfg.bonkGain * (i == 0 ? 1 : .85f));
                Dust(HeadSpot(i), 16, .3f);
                impactStrength = .6f * cfg.podImpact;
            }
            if (Now(beats[BeatLand + i] + cfg.headStand + cfg.toppleTime))
            {
                Sound("thump", .6f * cfg.bonkGain);
                Dust(HeadSpot(i) + Vector3.left, 8, .25f);
            }
        }
        heroScream -= dt;
        friendScream -= dt;
        heroMouth = Mathf.MoveTowards(heroMouth, heroScream > .2f ? 1 : 0, dt * 7);
        friendMouth = Mathf.MoveTowards(friendMouth, friendScream > .2f ? 1 : 0, dt * 7);
        if (t >= beats[BeatEnd])
            CourtPhase(FinalScene);
    }

    void Dust(Vector3 at, int count, float size) => Burst(at.x, at.y + .1f, at.z, "coal", count, size);

    // ---------------------------------------------------------------- Kamera

    /// <summary>Einstellung zum Zeitpunkt t der Bergung.</summary>
    (Vector3 focus, Vector3 offset) RescueShot(int beat) => RescueShotAt(beats[beat]);

    (Vector3 focus, Vector3 offset) RescueShotAt(float t)
    {
        Vector3 hang = HangSpot,
            tow = CarFloor + new Vector3(cfg.rescueX - cfg.towFar, 0, cfg.rescueZ);
        float close = 1 / Max(.3f, cfg.rescueZoom);
        (Vector3, Vector3) Shot(int i) =>
            i switch
            {
                0 => (LandingSpot + new Vector3(-1.8f, 1.2f, 1.5f), new Vector3(1.6f, 3, -13.5f) * close),
                1 => (HungSpot(t) + new Vector3(-.4f, .3f, 0), new Vector3(.8f, .9f, -11.5f) * close),
                2 => (tow + new Vector3(.9f, 1.05f, 0), new Vector3(4.3f, .9f, -4.4f) * close),
                3 => (new Vector3(.5f * (hang.x + tow.x) + .3f, .62f * hang.y, hang.z), new Vector3(.5f, .5f, -12) * close),
                4 => (hang + new Vector3(.3f, -.28f * hang.y, 0), new Vector3(1.6f, .4f, -10) * close),
                _ => (.5f * (HeadSpot(0) + HeadSpot(1)) + new Vector3(-.45f, .95f, 0), new Vector3(4.1f, 1, -4.1f) * close),
            };
        float at = 0;
        int now = 0;
        for (int i = 1; i <= 5; i++)
        {
            float starts = i switch
            {
                1 => beats[BeatGrip] - .3f,
                2 => beats[BeatAim] - .5f,
                3 => beats[BeatShot] - .5f * Min(1, cfg.hookAim),
                4 => beats[BeatFlip] - .4f,
                _ => beats[BeatLoose + 1] + .25f,
            };
            if (t >= starts)
                (now, at) = (i, starts);
        }
        var to = Shot(now);
        if (now == 0)
            return to;
        var from = Shot(now - 1);
        float q = Smooth01(Sat((t - at) / (now == 3 || now == 5 ? .7f : 1.2f)));
        return (Vector3.Lerp(from.Item1, to.Item1, q), Vector3.Lerp(from.Item2, to.Item2, q));
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Autokran mit Ausleger und Gabel, Abschleppauto mit Winde, Seil und Haken. Beide sind schon beim Anflug da.</summary>
    void DrawRescueCrew(Vector3 floor)
    {
        if (!AfterCrash)
            BuildBeats();
        float t = RescueClock;
        Vector3 fork = ForkSpot(t),
            pivot = CranePivot,
            look = t > beats[BeatAim] && t < beats[BeatRip] ? TowSpot(t) + Vector3.up : fork;
        // Das Kranauto ist müde und traurig: hängende Lider, nach dem Ruck etwas weniger (Regler craneMood)
        DrawLiveCar("craneBase", CranePlace, 180, t > beats[BeatRip] ? cfg.craneMood * .6f : cfg.craneMood, 60, look, 0, 0, 1);
        Vector3 flat = fork - pivot;
        float slew = Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
        Quaternion cab = Quaternion.Euler(0, slew, 0);
        ExtraPiece("craneCab", pivot, cab, Vector3.one);
        Vector3 joint = pivot + cab * new Vector3(-.1f, .88f, -.1f);
        float far = Dist(fork.x - joint.x, fork.z - joint.z),
            crown = fork.y + 2.13f * PodScale, // Öse der Gabel
            tipHigh = Max(joint.y + Mathf.Sqrt(Max(0, Sq(CraneBoomLong) - far * far)), crown + .7f);
        var tip = new Vector3(fork.x, tipHigh, fork.z);
        // Reicht der Mast nicht, fährt er wie ein Teleskop aus
        ExtraPiece("craneBoom", joint, Quaternion.LookRotation(tip - joint), new Vector3(1, 1, (tip - joint).magnitude / CraneBoomLong));
        Bar("ashRail", tip, new Vector3(fork.x, crown, fork.z), .05f);
        Quaternion yaw = CellYaw(t);
        Matrix4x4 yoke = Matrix4x4.TRS(fork, yaw, Vector3.one * PodScale);
        RescuePiece("craneYoke", yoke);
        for (int s = -1; s <= 1; s += 2)
            RescuePiece(
                "craneArm",
                yoke
                    * Matrix4x4.TRS(new Vector3(.95f * s, 1.62f, 0), Quaternion.Euler(0, s < 0 ? 180 : 0, 0), Vector3.one)
                    * Matrix4x4.Rotate(Quaternion.Euler(0, 0, ForkOpen(t)))
            );

        Vector3 ring = RingSpot(t);
        bool shot = t >= beats[BeatShot];
        Matrix4x4 car = DrawLiveCar("towCar", TowSpot(t), 90, -.35f, 62, t < beats[BeatAim] ? podCentre : ring, 0, TowNose(t), 1);
        Vector3 winch = car.MultiplyPoint3x4(new Vector3(0, 1.21f, 1.1f));
        Quaternion aim = Quaternion.Slerp(
            Quaternion.Euler(-8, 90, 0),
            Quaternion.LookRotation(ring - winch),
            Smooth01(Between(t, beats[BeatAim], beats[BeatShot] - .2f * cfg.hookAim))
        );
        ExtraPiece("towWinch", winch, aim, Vector3.one);
        Vector3 muzzle = winch + aim * new Vector3(0, .02f, .5f),
            way = ring - muzzle;
        Vector3 hook = muzzle + way.normalized * -.25f,
            tight = ring - way.normalized * .4f;
        if (shot)
        {
            float q = Between(t, beats[BeatShot], beats[BeatHooked]);
            hook = Vector3.Lerp(hook, tight, q) + Vector3.up * (.35f * Sin(q * Mathf.PI));
        }
        ExtraPiece("towHook", hook, shot ? Quaternion.LookRotation(way) : aim, Vector3.one);
        if (shot)
        {
            // Unter Zug ist das Seil gerade, sonst hängt es durch
            float sag = t > beats[BeatRip] ? .35f * Between(t, beats[BeatRip], beats[BeatRip] + .4f) : .1f * (1 - DoorTension(t));
            Vector3 last = muzzle;
            for (int i = 1; i <= 6; i++)
            {
                float q = i / 6f;
                Vector3 next = Vector3.Lerp(muzzle, hook, q) + Vector3.down * (sag * 4 * q * (1 - q));
                next.y = Max(next.y, CarFloor.y + .05f);
                Bar("ashRail", last, next, .022f);
                last = next;
            }
        }
    }

    void RescuePiece(string id, Matrix4x4 at)
    {
        Matrix4x4 old = parent;
        parent = at;
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = old;
    }

    /// <summary>Ab dem Einschlag ist die Zelle verbogen, ihre Tür ist ein eigenes Teil.</summary>
    void DrawBentCell()
    {
        Matrix4x4 cell = Matrix4x4.TRS(podCentre, podTurn, Vector3.one * PodScale),
            door = AfterCrash ? DoorMatrix(RescueClock) : DoorInFrame(cell, 0);
        RescuePiece("bentFrame", cell);
        RescuePiece("bentDoor", door);
        var tint = new Color(.4f, .78f, 1);
        if (IceShell("bentShell") is Mesh shell)
            DrawHolo(HoloGlow, shell, cell, .8f * cfg.cellGlow, tint);
        if (IceShell("doorShell") is Mesh pane)
            DrawHolo(HoloGlow, pane, door, .8f * cfg.cellGlow, tint);
        TrailFX(ExtraFX.FrostFx, podCentre, Vector3.up * .6f, Color.cyan, PodScale, .2f * cfg.cellFrost);
        DrawDizzyStars();
    }

    /// <summary>Sterne kreisen nach der Kopflandung um beide Köpfe.</summary>
    void DrawDizzyStars()
    {
        if (!AfterCrash || InYard || cfg.dizzyStars <= 0)
            return;
        for (int i = 0; i < 2; i++)
        {
            float since = RescueClock - beats[BeatLand + i];
            if (since <= 0)
                continue;
            // Im Kopfstand kreisen sie auf Kniehöhe über dem Boden, im Liegen über dem Gesicht
            float lies = Between(since, cfg.headStand, cfg.headStand + cfg.toppleTime);
            Vector3 middle = HeadSpot(i) + new Vector3(-.12f * lies, Lerp(.32f, .72f, lies), 0);
            // Beim Aufstehen kreisen sie über dem Kopf mit und verlieren sich
            float woke = WakePart(i),
                gone = WakeScene ? 1 - Between(courtClock, WakeSecondsAll - 1.2f, WakeSecondsAll) : 1;
            if (woke > 0)
                middle = Vector3.Lerp(middle, podCentre + occupant[i] + rescueTurn[i] * new Vector3(0, 1.22f, 0), Smooth01(woke * 4));
            for (int k = 0; k < 4; k++)
            {
                float a = clock * (mild ? 1 : 3.2f) + k * 1.5708f + i;
                Vector3 at = middle + new Vector3(.46f * Cos(a), .05f * Sin(2 * a), .46f * Sin(a));
                ExtraPiece("skyStar", at, Quaternion.Euler(0, 180 + 60 * Sin(a), 0), Vector3.one * (.085f * cfg.dizzyStars * gone * Sat(since * 5)));
            }
        }
    }
}

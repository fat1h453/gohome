using UnityEngine;

// Füße und Beine der Spielfigur. Reine Darstellung.
//
// Beim Laufen hat jeder Fuß zu jeder Schrittphase einen Platz unter dem Körper (StepPlace). Im Stand wandert dieser
// Platz genau so schnell nach hinten, wie die Figur läuft, der Fuß steht also fest in der Welt. Dreht sich die Figur,
// drehen sich beide Beine sofort mit und laufen in der neuen Richtung weiter. Die Füße gleiten dabei kurz über den
// Boden. Das ist Absicht: Die Steuerung soll direkt wirken, nicht wie eine träge Physik.
//
// Im Stand setzt die Figur die Füße einzeln nach, sobald sie sich dreht oder schief steht. Die Beine rechnet SolveLeg
// von der Hüfte zum Knöchel aus. Messen lässt sich alles mit FernMotion, ansehen mit FernShow.
public sealed partial class Fernlicht
{
    class Foot
    {
        public readonly int side; // 1 = rechts, -1 = links
        public Vector3 at; // Punkt am Boden unter dem Knöchel, in der Welt
        public float yaw; // Richtung der Zehen
        public float pitch; // positiv = Ferse oben, negativ = Zehen oben
        public float slope; // Neigung des Bodens
        public float roll; // so weit rollt der Schuh zusätzlich ab, damit der Knöchel nicht überdehnt, siehe FollowShin
        public bool swinging; // Fuß ist in der Luft auf dem Weg zum nächsten Stand
        public float t; // Fortschritt des Schritts von 0 bis 1
        public Vector3 drift; // Abweichung vom vorgesehenen Platz, klingt schnell ab
        public bool aimed; // goal (im Stand) oder drift (im Laufen) ist gültig
        public Vector3 goal; // Landepunkt, wandert weich zum gewünschten Ziel
        public Vector3 from; // Ausgangspunkt des Schritts
        public float fromPitch;

        // Ergebnis von SolveLeg
        public Vector3 hip; // Hüftgelenk relativ zur Hüfte der Figur
        public float thigh;
        public float shin;
        public float spread;
        public float knee; // Winkel im Knie, Pi = gestreckt
        public Vector3 miss; // Abstand zwischen gewünschtem und erreichtem Knöchel

        public Foot(int side)
        {
            this.side = side;
        }
    }

    const float ThighLength = .413f,
        ShinLength = .36f, // Knie bis Knöchel, passt zu ANKLE in Blender/split_boots.py
        AnkleHeight = .08f,
        HipDrop = .051f, // Hüftgelenk unter dem Drehpunkt des Oberkörpers
        BallFront = .14f, // Fußballen vor dem Knöchel
        ToeFront = .222f, // vordere Kante der Sohle, darüber rollt der starre Schuh ab
        HeelBack = .122f; // hintere Kante der Sohle

    readonly Foot[] feet = { new Foot(-1), new Foot(1) };
    float stepPhase = 0; // Schrittphase, bei 0 setzt der rechte Fuß auf, bei Pi der linke
    float stepDuty = .5f; // Anteil des Schritts, in dem ein Fuß am Boden steht
    float bodyGait = 0; // gait im letzten Bild
    float legDrop = 0; // so weit ziehen weit gespreizte Beine die Hüfte nach unten
    float strideFront = 0; // geglättetes Tempo der Schritte nach vorne, von der Figur aus gesehen
    float strideSide = 0; // und nach rechts, nur beim Zielen und Angreifen
    float strideU = 0; // dasselbe in der Welt
    float strideW = 0;
    float feetFace = 0; // Blickrichtung, zu der die Füße des letzten Bildes gehören
    float strideX = 0; // Laufrichtung als Einheitsvektor
    float strideZ = 1;
    float restTime = 0; // Sekunden seit der letzten Laufbewegung
    bool wasWalking = false;
    bool wasAirborne = false;
    int airLead = 1; // Bein, das im Sprung vorne ist
    float staggerX = 0; // Ausfallschritt nach einem Treffer
    float staggerZ = 0;

    /// <summary>Bewegt beide Füße. Läuft nach StepJoints, weil Haltung und Hüfte dann feststehen.</summary>
    void UpdateFeet(float h, float dt, bool jumped)
    {
        float speed = Dist(bodyU, bodyW),
            follow = jumped ? 1 : Ease(20, dt);
        float si = Sin(bodyFace),
            co = Cos(bodyFace);
        // Die Schritte gehen immer dorthin, wohin die Figur schaut. Nur beim Zielen läuft sie auch seitwärts.
        bool facing = aim || shoot || attack > .13f; // gleiche Bedingung wie in Travel
        strideFront = Lerp(strideFront, facing ? bodyU * si + bodyW * co : speed, follow);
        strideSide = Lerp(strideSide, facing ? bodyU * co - bodyW * si : 0, follow);
        strideU = strideFront * si + strideSide * co;
        strideW = strideFront * co - strideSide * si;
        float turned = Delta(bodyFace - feetFace);
        feetFace = bodyFace;
        float pace = Dist(strideU, strideW);
        if (pace > .25f)
        {
            strideX = strideU / pace;
            strideZ = strideW / pace;
        }
        AimHips(speed);
        float advance = Abs(gait - bodyGait);
        bodyGait = gait;
        staggerX = Lerp(staggerX, 0, Ease(3.5f, dt));
        staggerZ = Lerp(staggerZ, 0, Ease(3.5f, dt));
        // Im UFO steht die Figur auf einem Boden, der mit ihr fliegt: Die Füße bleiben immer unter der Hüfte
        if (jumped || characterEditorOpen || advance > 3 || AboardUfo)
        {
            PlaceFeet(h, speed);
            return;
        }

        if (Airborne(h))
        {
            if (!wasAirborne)
            {
                // Das Bein, das gerade hinten steht, stößt ab. Das andere zieht nach vorne.
                float right = Along(feet[1]),
                    left = Along(feet[0]);
                airLead =
                    Abs(right - left) < .08f ? 1
                    : right > left ? 1
                    : -1;
            }
            wasAirborne = true;
            wasWalking = false;
            stepPhase = Mathf.Repeat(stepPhase + advance, 6.2831853f);
            foreach (Foot foot in feet)
                AirFoot(foot, h, dt);
            return;
        }

        // Beim Wenden steht die Figur nur für einen Augenblick, das ist noch kein Anhalten
        restTime = speed > .3f ? 0 : restTime + dt;
        bool walking = restTime < .1f && (wasWalking || restTime == 0);
        if (walking)
        {
            float seconds = StepSeconds(pace);
            if (!wasWalking)
                stepPhase = FirstPhase();
            else
                stepPhase = Mathf.Repeat(stepPhase + 6.2831853f * dt / seconds, 6.2831853f);
            foreach (Foot foot in feet)
            {
                if (!wasWalking)
                    foot.aimed = false;
                TurnFoot(foot, turned);
                StrideFoot(foot, h, pace, seconds, dt);
            }
        }
        else
        {
            if (wasWalking)
                foreach (Foot foot in feet)
                    if (foot.swinging)
                        LiftFoot(foot); // den angefangenen Schritt im Stand zu Ende führen
            RestFeet(h, dt);
        }
        wasWalking = walking;
        wasAirborne = false;
    }

    /// <summary>Schrittphase beim Losgehen: Das hintere Bein hebt ab. Nach einem Sprung trägt das vordere zuerst.</summary>
    float FirstPhase()
    {
        if (wasAirborne)
            return airLead == 1 ? 0 : 3.1415927f;
        bool right = feet[1].swinging || !feet[0].swinging && Along(feet[1]) <= Along(feet[0]);
        return 6.2831853f * Mathf.Repeat(stepDuty + (right ? 0 : .5f), 1);
    }

    /// <summary>Schrittfrequenz in rad/s: beim Gehen gut zwei, beim Rennen gut drei Schritte je Sekunde.</summary>
    float GaitRate(float speed) =>
        cfg.cadence
        * Lerp(
            Min(12, speed * 2.4f + Min(1, speed) * 2),
            Min(15.3f, 6.5f + speed * .8f),
            sprintBlend
        );

    /// <summary>Lage eines Fußes entlang der Laufrichtung, von der Figur aus gesehen.</summary>
    float Along(Foot foot) => (foot.at.x - bodyX) * strideX + (foot.at.z - bodyZ) * strideZ;

    /// <summary>
    /// Beim Zielen und Angreifen schaut die Figur nicht in Laufrichtung. Dann dreht sich das Becken zur Seite,
    /// rückwärts bleibt es dem Blick zugewandt.
    /// </summary>
    void AimHips(float speed)
    {
        float goal = 0;
        bool facing = aim || shoot || attack > .13f; // gleiche Bedingung wie in Travel
        if (facing && speed > .4f && state == StatePlaying && !Airborne(bodyY))
        {
            goal = Delta(Atan2(strideX, strideZ) - bodyFace);
            if (Abs(goal) > 1.8f)
                goal = Delta(goal + 3.1415927f);
            goal = Mathf.Clamp(goal, -1.05f, 1.05f);
        }
        hipTurn.goal = goal;
    }

    /// <summary>
    /// Dauer eines Doppelschritts. Setzt dazu die Standdauer passend zum Tempo. Unter Gehtempo bleibt der Takt gleich,
    /// die Schritte werden dafür kürzer.
    /// </summary>
    float StepSeconds(float speed)
    {
        float seconds = 6.2831853f / Max(5, GaitRate(speed)),
            reach =
                Lerp(.94f - .1f * runness, 1.02f, bodyLow)
                * (1 - .1f * poseSnow)
                * (1 - .12f * injury);
        stepDuty = Mathf.Clamp(reach / Max(.1f, speed * seconds), .2f, .6f);
        stepDuty = Min(stepDuty, Lerp(.6f, .38f, runness));
        return seconds;
    }

    /// <summary>Abstand des Fußes von der Körpermitte zur Seite.</summary>
    float FootWidth()
    {
        float walk = Lerp(.1f, .075f, runness) + .03f * poseSnow + .035f * poseWet + .03f * bodyLow;
        return Lerp(.128f + .03f * poseAlert, walk, striding);
    }

    /// <summary>Höhe des Bodens unter einem Fuß. Auf Plattformen gilt die Höhe der Figur.</summary>
    float FootGround(float a, float c, float h)
    {
        if (characterEditorOpen || h > StandFloor(bodyX, bodyZ) + .12f)
            return h;
        return Mathf.Clamp(StandFloor(a, c), h - .34f, h + .3f) - .025f * poseSnow;
    }

    /// <summary>
    /// Boden, auf dem der Körper an dieser Stelle steht: Gelände, Wrackdach und das Holzdeck der Lavastrecke.
    /// Füße und Körper nehmen dieselbe Höhe, sonst ruckelt der Fuß oder bleibt am falschen Boden hängen.
    /// </summary>
    float StandFloor(float a, float c) => DeckFloor(a, c, Max(footSolid, H(a, c)));

    float footSolid = -100; // Standhöhe auf Hindernissen, wie die Figur sie in ihrem letzten Schritt bestimmt hat

    /// <summary>
    /// Platz eines Fußes zur Schrittphase, ohne Höhe. Im Stand wandert er mit der Laufgeschwindigkeit nach hinten, im
    /// Schwung in einem weichen Bogen wieder nach vorne.
    /// </summary>
    Vector3 StepPlace(Foot foot, float phase, float duty, float seconds, float heading)
    {
        float lead = duty * Lerp(.47f, .42f, runness) * (foot.side == 1 ? 1 - .25f * injury : 1),
            ahead = lead - phase;
        if (phase >= duty)
        {
            // Hermite-Kurve: Der Fuß verlässt den Boden und erreicht ihn mit fast der Geschwindigkeit des Bodens
            float s = (phase - duty) / (1 - duty),
                q = s * s,
                c = q * s,
                pull = -.6f * (1 - duty);
            ahead =
                (lead - duty) * (2 * c - 3 * q + 1)
                + pull * (c - 2 * q + s)
                + lead * (3 * q - 2 * c)
                + pull * (c - q);
        }
        ahead *= seconds;
        // Am Umkehrpunkt stehen die Füße breiter, sonst sehen die Beine wie eines aus
        float width = foot.side * (FootWidth() + .06f * (1 - Sat(Dist(strideU, strideW) * .7f)));
        return new Vector3(
            bodyX + strideU * ahead + Cos(heading) * width,
            0,
            bodyZ + strideW * ahead - Sin(heading) * width
        );
    }

    /// <summary>Ein Fuß im Gehen oder Rennen: steht auf dem Boden oder schwingt zum nächsten Auftritt.</summary>
    void StrideFoot(Foot foot, float h, float speed, float seconds, float dt)
    {
        float phase = Mathf.Repeat(stepPhase / 6.2831853f + (foot.side == 1 ? 0 : .5f), 1),
            // Verletzt: Das rechte Bein trägt nur kurz
            duty = stepDuty * (foot.side == 1 ? 1 - .22f * injury : 1),
            heading = bodyFace + hipTurn.at,
            vigor = Sat(speed * .7f), // am Umkehrpunkt nur kleine, flache Schritte
            touch = Lerp(-.24f, -.12f, runness) * (1 - poseSnow); // Zehen beim Aufsetzen oben
        touch = vigor * Lerp(touch, cfg.stepTouchLow, Max(bodyLow, poseWet * .8f)); // schleichend und im Wasser fast flach
        Vector3 place = StepPlace(foot, phase, duty, seconds, heading);
        if (phase < duty)
        {
            foot.swinging = false;
            float stand = phase / duty,
                push = vigor * Lerp(Lerp(cfg.stepPush, cfg.stepPushLow, bodyLow), 1, runness) * (1 - .3f * poseHeat),
                pitch = touch * (1 - Sat(stand / .2f)) + push * Curve(Sat((stand - .58f) / .42f));
            if (!foot.aimed)
                foot.drift = foot.at - place;
            foot.aimed = true;
            foot.drift *= 1 - Ease(12, dt);
            foot.at.x = place.x + foot.drift.x;
            foot.at.z = place.z + foot.drift.z;
            foot.yaw += Delta(heading + foot.side * .09f - foot.yaw) * Ease(20, dt);
            StandFoot(foot, h, pitch, dt);
            return;
        }

        float t = (phase - duty) / (1 - duty);
        if (!foot.swinging)
        {
            LiftFoot(foot);
            foot.t = t;
        }
        float lift =
            Lerp(Lerp(cfg.stepLift, cfg.stepLiftLow, bodyLow), .3f, runness)
            + .11f * poseSnow * (1 - runness)
            + .1f * poseWet * (1 - runness)
            - .03f * poseHeat
            + .02f * poseEase;
        lift *= (foot.side == 1 ? 1 - .5f * injury : 1) * Lerp(.4f, 1, vigor);
        lift *= 1 - .7f * Sat(-landing.at * 9); // tief eingefedert bleibt kein Platz unter der Hüfte
        // Beim Gehen kommt der ganze Fuß früh vom Boden, erst danach schwingt er nach vorne
        float arc = Sin(3.1415927f * Mathf.Pow(t, Lerp(cfg.stepEarly, .8f, runness))),
            low = Lerp(.75f, .35f, runness);
        place.y = FootGround(place.x, place.z, h) + lift * arc * (low + (1 - low) * arc);
        // Was der Fuß beim Abheben von seinem Platz abwich, verliert sich bis zum Aufsetzen
        if (!foot.aimed)
            foot.drift = foot.at - place;
        foot.aimed = true;
        foot.drift *= Sat((1 - Curve(t)) / Max(.001f, 1 - Curve(foot.t)));
        foot.t = t;
        foot.at = place + foot.drift;
        foot.at.y = Max(Min(foot.at.y, h + .45f), FootGround(foot.at.x, foot.at.z, h));
        float turn = Delta(heading + foot.side * .09f - foot.yaw);
        foot.yaw += Mathf.Clamp(turn * Ease(17, dt), -15 * dt, 15 * dt);
        foot.pitch = Lerp(
            Lerp(foot.fromPitch, vigor * Lerp(Lerp(cfg.stepPush, cfg.stepPushLow, bodyLow), 1.3f, runness), Curve(Sat(t * 2.7f))),
            touch,
            // Im Gehen senkt sich die Ferse schon beim Vorschwingen, der Fuß hängt nicht mit den Zehen nach unten
            Curve(Sat((t - Lerp(.1f, .34f, runness)) / Lerp(.55f, .6f, runness)))
        );
        foot.slope = Lerp(foot.slope, FootSlope(foot, h), Curve(t));
    }

    /// <summary>Dreht einen Fuß mit der Figur um deren Mitte, damit die Beine einer neuen Richtung sofort folgen.</summary>
    void TurnFoot(Foot foot, float angle)
    {
        float si = Sin(angle),
            co = Cos(angle),
            dx = foot.at.x - bodyX,
            dz = foot.at.z - bodyZ;
        foot.at.x = bodyX + dx * co + dz * si;
        foot.at.z = bodyZ - dx * si + dz * co;
        foot.drift = new Vector3(
            foot.drift.x * co + foot.drift.z * si,
            foot.drift.y,
            foot.drift.z * co - foot.drift.x * si
        );
        foot.yaw += angle;
    }

    /// <summary>Beginn eines Schritts.</summary>
    void LiftFoot(Foot foot)
    {
        foot.swinging = true;
        foot.aimed = false;
        foot.t = 0;
        foot.from = foot.at;
        foot.fromPitch = foot.pitch;
    }

    /// <summary>
    /// Dreht sich der Körper über dem stehenden Fuß weg, folgt der Fuß auf dem Ballen, mit leicht gehobener Ferse.
    /// </summary>
    void PivotFoot(Foot foot, float heading, ref float pitch, float dt)
    {
        float turn = Delta(heading + foot.side * .09f - foot.yaw),
            beyond = Abs(turn) - .4f;
        if (beyond <= 0)
            return;
        var ball = foot.at + new Vector3(Sin(foot.yaw), 0, Cos(foot.yaw)) * BallFront;
        foot.yaw += (turn < 0 ? -1 : 1) * beyond * Ease(15, dt);
        foot.at = ball - new Vector3(Sin(foot.yaw), 0, Cos(foot.yaw)) * BallFront;
        pitch = Max(pitch, .4f * Sat(beyond * 2.5f));
    }

    /// <summary>Der Fuß steht. Nur Höhe und Abrollen ändern sich.</summary>
    void StandFoot(Foot foot, float h, float pitch, float dt)
    {
        foot.at.y = Mathf.MoveTowards(foot.at.y, FootGround(foot.at.x, foot.at.z, h), dt * 7);
        foot.pitch += Mathf.Clamp((pitch - foot.pitch) * Ease(28, dt), -dt * 12, dt * 12);
    }

    /// <summary>Nachsetzen im Stand: führt einen Fuß auf einem Bogen zum Ziel und setzt ihn dort ab.</summary>
    void SwingFoot(
        Foot foot,
        float h,
        Vector3 target,
        float heading,
        float lift,
        float touch,
        float dt
    )
    {
        // Wechselt das Ziel mitten im Schritt, biegt der Fuß weich dorthin ab
        foot.goal = foot.aimed ? Vector3.Lerp(foot.goal, target, Ease(16, dt)) : target;
        foot.aimed = true;
        float t = foot.t,
            along = Curve(t),
            ground = FootGround(foot.goal.x, foot.goal.z, h);
        foot.at.x = foot.from.x + (foot.goal.x - foot.from.x) * along;
        foot.at.z = foot.from.z + (foot.goal.z - foot.from.z) * along;
        // Beginnt der Schritt schon in der Luft, kommt nur die fehlende Höhe dazu
        lift = Max(0, lift - Max(0, foot.from.y - FootGround(foot.from.x, foot.from.z, h)));
        float arc = Sin(3.1415927f * Mathf.Pow(t, .8f));
        foot.at.y = foot.from.y + (ground - foot.from.y) * along + lift * arc * (.35f + .65f * arc);
        // Nicht durch Buckel im Gelände
        foot.at.y = Max(Min(foot.at.y, h + .45f), FootGround(foot.at.x, foot.at.z, h));
        float turn = Delta(heading + foot.side * .09f - foot.yaw);
        foot.yaw += Mathf.Clamp(turn * Ease(17, dt), -15 * dt, 15 * dt);
        foot.pitch = Lerp(
            Lerp(foot.fromPitch, .35f, Curve(Sat(t * 2.7f))),
            touch,
            Curve(Sat((t - .34f) / .6f))
        );
        foot.slope = Lerp(foot.slope, FootSlope(foot, h), Curve(t));
        if (t < 1)
            return;
        foot.swinging = false;
        foot.at.y = ground;
    }

    /// <summary>Neigung des Bodens in Richtung der Zehen.</summary>
    float FootSlope(Foot foot, float h)
    {
        float dx = Sin(foot.yaw) * .13f,
            dz = Cos(foot.yaw) * .13f;
        float rise =
            FootGround(foot.at.x + dx, foot.at.z + dz, h)
            - FootGround(foot.at.x - dx, foot.at.z - dz, h);
        return Mathf.Clamp(-Atan2(rise, .26f), -.45f, .45f);
    }

    /// <summary>Ruheplatz eines Fußes im Stand.</summary>
    Vector3 FootHome(Foot foot, float h)
    {
        float side = FootWidth() * foot.side,
            // Ein Fuß steht leicht vor, kampfbereit deutlich. Beim Schlag folgt das hintere Bein nicht.
            front = foot.side * (-.025f - .1f * poseAlert) - .02f;
        if (bodyLow > .3f)
            front -= foot.side * .09f * bodyLow;
        // Auf den Knien liegen die Füße hinter der Figur
        front = Lerp(front, -.27f - .03f * foot.side, Kneel(foot)) + RiseStep(foot);
        front = Lerp(front, .4f, visitSeat); // auf dem Stuhl stehen beide Füße vor der Figur
        float a = bodyX + staggerX + side * Cos(bodyFace) + front * Sin(bodyFace),
            c = bodyZ + staggerZ - side * Sin(bodyFace) + front * Cos(bodyFace);
        return new Vector3(a, FootGround(a, c, h), c);
    }

    /// <summary>Im Stand: Füße einzeln nachsetzen, sobald sie zu weit vom Ruheplatz weg sind.</summary>
    void RestFeet(float h, float dt)
    {
        bool kneeling = Fallen && deathTimer > .3f || Rising && RiseShare < .85f,
            sitting = visitSeat > 0;
        // Gleich nach dem Anhalten darf ein Fuß etwas versetzt stehen, erst später rückt er bequem nach
        float room = Lerp(.14f, .075f, Sat(restTime * 2.5f - .6f)) - .04f * poseAlert;
        float worst = 0;
        Foot next = null;
        foreach (Foot foot in feet)
        {
            if (foot.swinging)
                continue;
            Vector3 home = FootHome(foot, h);
            float turn = Abs(Delta(bodyFace + foot.side * .12f - foot.yaw));
            float need = Dist(home.x - foot.at.x, home.z - foot.at.z) / room + turn / .6f;
            if (need > 1 && need > worst)
            {
                worst = need;
                next = foot;
            }
        }
        // Der zweite Fuß darf erst los, wenn der erste fast steht
        bool free = true;
        foreach (Foot foot in feet)
            free &= !foot.swinging || foot.t > .8f;
        if (next != null && (free || kneeling || sitting))
            LiftFoot(next);

        foreach (Foot foot in feet)
        {
            float toes = !kneeling
                ? 0
                : 1.35f * (Rising ? Kneel(foot) : Curve(Sat((deathTimer - .4f) * 2.5f)));
            if (!foot.swinging)
            {
                PivotFoot(foot, bodyFace, ref toes, dt);
                StandFoot(foot, h, Lerp(foot.pitch, toes, Ease(13, dt)), dt);
                continue;
            }
            Vector3 home = FootHome(foot, h);
            float way = Dist(home.x - foot.from.x, home.z - foot.from.z);
            foot.t = Min(1, foot.t + dt / Lerp(.27f, .42f, Sat(way * 1.6f)));
            float lift = kneeling ? .02f : Min(.1f, .035f + way * .14f) + .05f * poseSnow;
            SwingFoot(foot, h, home, bodyFace + foot.side * .03f, lift, toes, dt);
        }
    }

    /// <summary>Beinhaltung in der Luft, relativ zur Figur.</summary>
    void AirFoot(Foot foot, float h, float dt)
    {
        foot.swinging = false;
        float front,
            up,
            pitch,
            side = .115f;
        bool leading = foot.side == airLead;
        if (grapple > 0)
        {
            float t = 1 - grapple,
                arrive = Curve(Sat((t - .62f) * 3.2f)),
                sway = .07f * Sin(t * 11 + foot.side * .7f);
            front = Lerp((leading ? -.2f : -.4f) + sway, leading ? .34f : .2f, arrive);
            up = Lerp(leading ? .2f : .14f, .1f, arrive);
            pitch = Lerp(leading ? .7f : 1, -.3f, arrive);
        }
        else if (SaddleFoot(out front, out up, out pitch, ref side)) { }
        else if (SwimFoot(foot, out front, out up, out pitch))
            side = .08f;
        else if (NetFoot(out front, out up, out pitch, ref side)) { }
        else if (PoleFoot(out front, out up, out pitch, ref side)) { }
        else if (BoostFoot(foot, out front, out up, out pitch))
            side = .075f;
        else if (state != StatePlaying)
        {
            front = -.05f + .05f * Sin(clock * 1.7f + foot.side);
            up = -.02f + (leading ? .06f : 0);
            pitch = .6f;
        }
        else
        {
            float rise = Sat(v * .16f),
                fall = Sat(-v * .15f),
                speed = Sat(Dist(bodyU, bodyW) * .25f);
            // Oben sind die Beine angezogen, beim Fallen strecken sie sich dem Boden entgegen
            float tuck = Lerp(leading ? .24f : .17f, leading ? .34f : .16f, speed);
            front = Lerp(leading ? .1f : -.03f, leading ? .3f : -.34f, speed);
            front = Lerp(front, leading ? .16f : -.04f, fall);
            up = Lerp(tuck, .03f, Max(rise * (leading ? .55f : 1), fall));
            pitch = Lerp(leading ? .3f : .8f, leading ? -.12f : .15f, fall);
            pitch = Lerp(pitch, leading ? .6f : 1.05f, rise);
        }
        float heading = bodyFace + hipTurn.at;
        var goal = new Vector3(
            side * foot.side * Cos(heading) + front * Sin(heading),
            up,
            -side * foot.side * Sin(heading) + front * Cos(heading)
        );
        // Der Fuß wird mit der Figur mitgenommen und gleitet in die neue Haltung
        Vector3 local = foot.at - lastBody;
        local = Vector3.Lerp(local, goal, Ease(Lerp(9, 17, Sat(airTime * 5)), dt));
        foot.at = new Vector3(bodyX, h, bodyZ) + local;
        if (grapple <= 0 && state == StatePlaying)
            foot.at.y = Max(foot.at.y, FootFloor(foot.at.x, foot.at.z, h));
        foot.pitch = Lerp(foot.pitch, pitch, Ease(14, dt));
        foot.slope = Lerp(foot.slope, 0, Ease(14, dt));
        foot.yaw += Delta(heading + foot.side * .06f - foot.yaw) * Ease(14, dt);
    }

    Vector3 lastBody; // Standort der Figur, zu dem die Füße des letzten Bildes gehören

    /// <summary>Gelände unter einem Fuß in der Luft.</summary>
    float FootFloor(float a, float c, float h) => Min(StandFloor(a, c), h + .2f);

    /// <summary>Setzt beide Füße sofort passend zur Schrittphase, nach Zeitsprüngen und im Figureneditor.</summary>
    void PlaceFeet(float h, float speed)
    {
        hipTurn.Snap();
        stepPhase = Mathf.Repeat(gait, 6.2831853f);
        feetFace = bodyFace;
        bool walking = speed > .35f && !characterEditorOpen && !AboardUfo && state == StatePlaying;
        float seconds = StepSeconds(speed);
        wasWalking = walking;
        wasAirborne = false;
        restTime = walking ? 0 : 9;
        staggerX = staggerZ = 0;
        foreach (Foot foot in feet)
        {
            foot.swinging = false;
            foot.pitch = foot.slope = 0;
            foot.yaw = bodyFace + foot.side * .12f;
            foot.at = FootHome(foot, h);
            if (!walking)
                continue;
            float phase = Mathf.Repeat(stepPhase / 6.2831853f + (foot.side == 1 ? 0 : .5f), 1);
            foot.at = StepPlace(foot, phase, stepDuty, seconds, bodyFace);
            foot.at.y = FootGround(foot.at.x, foot.at.z, h);
            StrideFoot(foot, h, speed, seconds, .001f);
        }
    }

    /// <summary>
    /// Hüfthöhe über dem Boden, begrenzt durch die Reichweite der stehenden Beine, damit kein Fuß abhebt.
    /// Rechnet danach beide Beine aus.
    /// </summary>
    float SolveLegs(float h)
    {
        float height = hipHeight.at + landing.at,
            drop = 0;
        for (int i = 0; i < 2; i++)
        {
            Foot foot = feet[i];
            foot.roll = 0;
            Vector3 joint = HipJoint(foot),
                ankle = Ankle(foot);
            // Auch der schwingende Fuß zählt: So senkt sich die Hüfte schon vor dem Aufsetzen und nicht mit einem Ruck
            if (wasAirborne)
                continue;
            float away = Dist(ankle.x - joint.x, ankle.z - joint.z),
                leg = (ThighLength + ShinLength) * .985f;
            float limit = ankle.y - h + Sqrt(Max(.04f, leg * leg - away * away)) + HipDrop;
            drop = Max(drop, height - limit);
        }
        // Höchstens 14 cm, sonst sitzt die Figur im Spagat, und nicht ruckartig. Nach oben langsamer, sonst hüpft
        // die Hüfte bei jedem Abstoß.
        drop = Min(drop, .14f);
        legDrop =
            frameTime > 0
                ? Mathf.MoveTowards(legDrop, drop, frameTime * (drop > legDrop ? 1.2f : .5f))
                : drop;
        height = Max(.3f, height - legDrop);
        foreach (Foot foot in feet)
            FollowShin(foot, h + height);
        return height;
    }

    /// <summary>Waagerechter Ort des Hüftgelenks in der Welt.</summary>
    Vector3 HipJoint(Foot foot)
    {
        float heading = bodyFace + hipTurn.at - .5f * torsoTwist.at * striding,
            a = bodyX + hipSide.at * Cos(bodyFace) + hipFront.at * Sin(bodyFace),
            c = bodyZ - hipSide.at * Sin(bodyFace) + hipFront.at * Cos(bodyFace);
        float side = .127f * foot.side;
        return new Vector3(a + side * Cos(heading), 0, c - side * Sin(heading));
    }

    /// <summary>Knöchel in der Welt. Die Ferse hebt über der Schuhspitze ab, die Zehen heben über der Ferse ab.</summary>
    Vector3 Ankle(Foot foot)
    {
        float pitch = foot.pitch + foot.roll,
            tilt = pitch + foot.slope,
            // Der Schuh ist starr: Über dem Ballen gedreht, steckte seine Spitze im Boden
            pivot = pitch > 0 ? Lerp(BallFront, ToeFront, cfg.stepRoll * Sat(pitch * 5)) : -HeelBack;
        // Drehpunkt auf dem geneigten Boden, dann zurück zum Knöchel
        float front = pivot * Cos(foot.slope) - pivot * Cos(tilt) + AnkleHeight * Sin(tilt),
            up = -pivot * Sin(foot.slope) + pivot * Sin(tilt) + AnkleHeight * Cos(tilt);
        return foot.at + new Vector3(front * Sin(foot.yaw), up, front * Cos(foot.yaw));
    }

    /// <summary>
    /// Löst das Bein und lässt den Schuh dem Schienbein folgen. Ein Knöchel beugt nur begrenzt: Neigt sich das
    /// Schienbein weiter, zum Beispiel beim geduckten Laufen, hebt sich die Ferse mit. Der Schuh blieb hier früher
    /// waagerecht stehen und hing dem Bein sichtbar hinterher. Das Abrollen hebt den Knöchel und ändert damit wieder das
    /// Schienbein, deshalb nähert sich die Rechnung in wenigen Schritten.
    /// </summary>
    void FollowShin(Foot foot, float hipWorld)
    {
        float before = foot.knee;
        SolveLeg(foot, hipWorld);
        if (cfg.stepFollow <= 0 || visitSeat > 0 || characterEditorOpen)
            return;
        // Unter Last gibt der Knöchel weiter nach, sonst stünde die Figur geduckt nur auf den Zehen
        float load = foot.swinging ? Sat(1 - foot.t * 4) + Sat((foot.t - .75f) * 4) : 1,
            up = (cfg.stepFlex + cfg.stepLoad * load) * Mathf.Deg2Rad,
            down = cfg.stepPoint * Mathf.Deg2Rad;
        for (int i = 0; i < 6; i++)
        {
            float bend = foot.pitch + foot.roll + foot.slope - foot.shin,
                over = bend < -up ? -up - bend : bend > down ? down - bend : 0;
            if (Abs(over) < .01f)
                break;
            foot.roll = Mathf.Clamp(foot.roll + .7f * over, -.9f, 1.4f);
            foot.knee = before;
            SolveLeg(foot, hipWorld);
        }
        if (cfg.stepFollow >= 1)
            return;
        foot.roll *= cfg.stepFollow;
        foot.knee = before;
        SolveLeg(foot, hipWorld);
    }

    /// <summary>Zwei-Knochen-Kette von der Hüfte zum Knöchel, das Knie zeigt nach vorne.</summary>
    void SolveLeg(Foot foot, float hipWorld)
    {
        float heading = bodyFace + hipTurn.at;
        Vector3 joint = HipJoint(foot);
        joint.y = hipWorld - HipDrop;
        Vector3 way = Ankle(foot) - joint;
        // In das Koordinatensystem des Beckens drehen
        float dx = way.x * Cos(heading) - way.z * Sin(heading),
            dz = way.x * Sin(heading) + way.z * Cos(heading),
            dy = way.y;
        foot.spread = Mathf.Asin(Mathf.Clamp(dx / (ThighLength + ShinLength), -.7f, .7f));
        float shrink = Cos(foot.spread),
            upper = ThighLength * shrink,
            lower = ShinLength * shrink,
            wanted = Dist(dy, dz),
            reach = Max(.28f, Stretch(wanted, upper + lower)), // Knie höchstens 135 Grad gebeugt
            bend = KneeAngle(upper, lower, reach);
        // Schnellste Beugung des Knies in rad/s
        float most = Max(1, cfg.stepKnee) * frameTime;
        if (frameTime > 0 && Abs(bend - foot.knee) > most)
        {
            // Ein gestrecktes Bein knickt sonst in einem einzigen Bild ein. Der Fuß folgt dafür etwas später.
            bend = foot.knee + (bend < foot.knee ? -1 : 1) * most;
            reach = Sqrt(upper * upper + lower * lower - 2 * upper * lower * Cos(bend));
        }
        foot.knee = bend;
        float line = Atan2(-dz, -dy),
            open = Mathf.Acos(
                Mathf.Clamp(
                    (upper * upper + reach * reach - lower * lower) / (2 * upper * reach),
                    -1,
                    1
                )
            );
        foot.thigh = line - open;
        foot.shin = foot.thigh + 3.1415927f - bend;
        foot.hip = joint;
        foot.miss = way * (reach / Max(.01f, wanted) - 1);
    }

    static float KneeAngle(float upper, float lower, float reach) =>
        Mathf.Acos(
            Mathf.Clamp(
                (upper * upper + lower * lower - reach * reach) / (2 * upper * lower),
                -1,
                1
            )
        );

    /// <summary>
    /// Abstand von der Hüfte zum Knöchel, den das Bein wirklich erreicht. Kurz vor dem Durchstrecken gibt es weich
    /// nach, sonst schnappt das Knie auf dem letzten Zentimeter gerade.
    /// </summary>
    static float Stretch(float wanted, float length)
    {
        float soft = length * .965f,
            rest = length * .9985f - soft;
        return wanted <= soft ? wanted : soft + rest * (1 - Mathf.Exp((soft - wanted) / rest));
    }

    /// <summary>Zeichnet ein Bein aus Oberschenkel, Schienbein und Stiefel.</summary>
    void DrawLeg(Foot foot, int look)
    {
        float heading = bodyFace + hipTurn.at;
        Root(foot.hip.x, foot.hip.y, foot.hip.z, heading, 0, 0, 1);
        Part(ThighModels[look], 0, 0, 0, foot.thigh, foot.spread);
        Vector3 knee = Bone(ThighLength, foot.thigh, foot.spread);
        // Die Sprungstiefel ersetzen die alten Schuhe ganz: Ihr Schaft folgt dem Schienbein, der Schuh dem Fuß
        bool jumpers = WearingBoots;
        shoeMesh = jumpers || look % 2 == 0 ? null : // nur der Winterstiefel hat einen Schaft, sonst träfe es den Hosensaum
             ShoeModel(ShinModels[look]);
        Part(
            (jumpers ? BareShinModels : ShinModels)[look],
            knee.x,
            knee.y,
            knee.z,
            foot.shin,
            foot.spread
        );
        Vector3 ankle = knee + Bone(ShinLength, foot.shin, foot.spread);
        if (jumpers)
        {
            DrawBoot(
                FootModels[look],
                ankle,
                Rotation(Delta(foot.yaw - heading), foot.pitch + foot.roll + foot.slope, 0),
                Rotation(0, foot.shin, foot.spread)
            );
            return;
        }
        if (characterEditorOpen && renderingPlayer && foot.side < 0)
            editorShoe = parent * Matrix4x4.TRS(ankle, Rotation(Delta(foot.yaw - heading), foot.pitch + foot.roll + foot.slope, 0), Vector3.one);
        shoeMesh = ShoeModel(FootModels[look]);
        Put(
            FootModels[look],
            ankle.x,
            ankle.y,
            ankle.z,
            Delta(foot.yaw - heading),
            foot.pitch + foot.roll + foot.slope,
            0,
            1,
            1,
            1,
            true
        );
    }

    /// <summary>Ende eines Knochens, der im Ruhezustand nach unten zeigt.</summary>
    static Vector3 Bone(float length, float swing, float spread) =>
        new Vector3(
            length * Sin(spread),
            -length * Cos(spread) * Cos(swing),
            -length * Cos(spread) * Sin(swing)
        );
}

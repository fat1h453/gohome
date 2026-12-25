using UnityEngine;

// Füße und Beine der Spielfigur. Reine Darstellung.
//
// Ein Fuß steht fest in der Welt, bis er wieder abhebt. Er rutscht deshalb bei keinem Tempo. Schrittlänge und
// Standdauer folgen aus Laufgeschwindigkeit und Schrittphase (gait). Im Stand setzt die Figur die Füße einzeln nach,
// sobald sie sich dreht oder schief steht. Die Beine rechnet SolveLeg von der Hüfte zum Knöchel aus.
public sealed partial class Fernlicht
{
    class Foot
    {
        public readonly int side; // 1 = rechts, -1 = links
        public Vector3 at; // Punkt am Boden unter dem Knöchel, in der Welt
        public float yaw; // Richtung der Zehen
        public float pitch; // positiv = Ferse oben, negativ = Zehen oben
        public float slope; // Neigung des Bodens
        public bool swinging; // Fuß ist in der Luft auf dem Weg zum nächsten Stand
        public float t; // Fortschritt des Schritts von 0 bis 1
        public float late; // Fortschritt, bei dem der Schritt begonnen hat
        public bool rethink; // Ziel hat gewechselt, der Schritt beginnt von der jetzigen Stelle aus neu
        public Vector3 from; // Ausgangspunkt des Schritts
        public float fromYaw;
        public float fromPitch;

        // Ergebnis von SolveLeg
        public Vector3 hip; // Hüftgelenk relativ zur Hüfte der Figur
        public float thigh;
        public float shin;
        public float spread;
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
        HeelBack = .11f, // Ferse hinter dem Knöchel
        SwingReach = .62f; // größter Abstand eines schwingenden Fußes von der Körpermitte

    readonly Foot[] feet = { new Foot(-1), new Foot(1) };
    float stepPhase = 0; // Schrittphase, bei 0 setzt der rechte Fuß auf, bei Pi der linke
    float stepDuty = .5f; // Anteil des Schritts, in dem ein Fuß am Boden steht
    float bodyGait = 0; // gait im letzten Bild
    float legDrop = 0; // so weit ziehen weit gespreizte Beine die Hüfte nach unten
    float strideX = 0; // Laufrichtung als Einheitsvektor
    float strideZ = 1;
    bool wasWalking = false;
    bool wasAirborne = false;
    int airLead = 1; // Bein, das im Sprung vorne ist
    float staggerX = 0; // Ausfallschritt nach einem Treffer
    float staggerZ = 0;

    /// <summary>Bewegt beide Füße. Läuft nach StepJoints, weil Haltung und Hüfte dann feststehen.</summary>
    void UpdateFeet(float h, float dt, bool jumped)
    {
        float speed = Dist(bodyU, bodyW);
        if (speed > .3f)
        {
            bool reversed = !jumped && strideX * bodyU + strideZ * bodyW < -.2f * speed;
            float follow = jumped || reversed ? 1 : Ease(16, dt);
            strideX = Lerp(strideX, bodyU / speed, follow);
            strideZ = Lerp(strideZ, bodyW / speed, follow);
            wasWalking &= !reversed; // nach einer Kehrtwende beginnt der Schritt neu
        }
        AimHips(speed);
        float advance = Abs(gait - bodyGait);
        bodyGait = gait;
        staggerX = Lerp(staggerX, 0, Ease(3.5f, dt));
        staggerZ = Lerp(staggerZ, 0, Ease(3.5f, dt));
        if (jumped || characterEditorOpen || advance > 3)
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
            stepPhase += advance;
            foreach (Foot foot in feet)
                AirFoot(foot, h, dt);
            return;
        }

        bool walking = advance > 0 && speed > .3f;
        if (walking != wasWalking)
            foreach (Foot foot in feet)
                foot.rethink = foot.swinging;
        if (walking)
        {
            float span = StepSpan(speed);
            if (!wasWalking)
                StartStep(span);
            stepPhase = Mathf.Repeat(stepPhase + advance, 6.2831853f);
            foreach (Foot foot in feet)
                StrideFoot(foot, h, speed, span, dt);
        }
        else
            RestFeet(h, dt);
        wasWalking = walking;
        wasAirborne = false;
    }

    /// <summary>
    /// Wählt die Schrittphase passend zur Lage der Füße: Das vordere Bein trägt und ist so weit im Stand, wie es
    /// steht. Das hintere holt sofort zum ersten Schritt aus.
    /// </summary>
    void StartStep(float span)
    {
        bool right = wasAirborne ? airLead == 1 : Along(feet[1]) > Along(feet[0]);
        float along = Along(feet[right ? 1 : 0]),
            stand = stepDuty * Mathf.Clamp(.47f - along / Max(.1f, span), .05f, .8f);
        stepPhase = 6.2831853f * (stand + (right ? 0 : .5f));
    }

    /// <summary>Schrittfrequenz in rad/s, gleiche Formel wie für gait in Travel.</summary>
    float GaitRate(float speed) =>
        cfg.cadence
        * Lerp(
            Min(15, speed * 2.15f + Min(1, speed) * 1.76f),
            Min(15.3f, 8.35f + speed * .94f),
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

    /// <summary>Weg der Figur während ein Fuß steht. Setzt dazu die Standdauer passend zu Tempo und Schrittfrequenz.</summary>
    float StepSpan(float speed)
    {
        float cycle = speed * 6.2831853f / Max(.5f, GaitRate(speed)); // Weg je Doppelschritt
        float reach = Lerp(.94f, 1.02f, bodyLow) * (1 - .1f * poseSnow) * (1 - .12f * injury);
        stepDuty = Mathf.Clamp(reach / Max(.1f, cycle), .2f, .6f);
        stepDuty = Min(stepDuty, Lerp(.6f, .38f, runness));
        return stepDuty * cycle;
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
        if (characterEditorOpen || h > H(bodyX, bodyZ) + .12f)
            return h;
        return Mathf.Clamp(H(a, c), h - .34f, h + .3f) - .025f * poseSnow;
    }

    /// <summary>Ein Fuß im Gehen oder Rennen: steht fest oder schwingt zum nächsten Auftritt.</summary>
    void StrideFoot(Foot foot, float h, float speed, float span, float dt)
    {
        float phase = Mathf.Repeat(stepPhase / 6.2831853f + (foot.side == 1 ? 0 : .5f), 1);
        // Verletzt: Das rechte Bein trägt nur kurz
        float duty = stepDuty * (foot.side == 1 ? 1 - .22f * injury : 1);
        float heading = bodyFace + hipTurn.at,
            touch = Lerp(-.24f, -.12f, runness) * (1 - poseSnow); // Zehen beim Aufsetzen oben
        touch = Lerp(touch, .22f, Max(bodyLow, poseWet * .8f)); // schleichend und im Wasser zuerst die Zehen
        // Nach einer Kehrtwende steht der Fuß zu weit weg: sofort nachsetzen
        bool stretched = !foot.swinging && Dist(foot.at.x - bodyX, foot.at.z - bodyZ) > .6f;
        if (stretched || foot.rethink)
            LiftFoot(foot, phase < duty ? 0 : (phase - duty) / (1 - duty));
        if (foot.swinging && phase < duty && foot.t < .999f)
        {
            // Der Schritt hinkt der Phase hinterher, etwa beim Anlaufen: zügig zu Ende führen
            foot.t = Min(1, foot.t + dt / .15f);
        }
        else if (phase >= duty)
        {
            float t = (phase - duty) / (1 - duty);
            if (!foot.swinging)
            {
                if (t > .6f) // zu spät für diesen Schritt, der Fuß bleibt stehen
                {
                    StandFoot(foot, h, foot.pitch * (1 - Ease(14, dt)), dt);
                    return;
                }
                LiftFoot(foot, t);
            }
            // Verspätete Schritte dürfen aufholen, aber nicht springen
            float due = (t - foot.late) / Max(.05f, 1 - foot.late);
            foot.t = Max(foot.t, Min(due, foot.t + dt / .11f));
        }
        else
        {
            foot.swinging = false;
            float stand = phase / duty;
            float push = Lerp(.72f, 1, runness) * (1 - .35f * bodyLow) * (1 - .3f * poseHeat);
            float pitch = touch * (1 - Sat(stand / .2f)) + push * Curve(Sat((stand - .58f) / .42f));
            StandFoot(foot, h, pitch, dt);
            return;
        }

        // Landepunkt: so weit vor der Figur, dass sie den Fuß in der Mitte der Standzeit überholt
        float cycle = 6.2831853f / Max(.5f, GaitRate(speed)),
            rest = phase >= duty ? (1 - phase) * cycle : 0,
            ahead = span * Lerp(.47f, .4f, runness) * (foot.side == 1 ? 1 - .25f * injury : 1);
        float a = bodyX + bodyU * rest + strideX * ahead + Cos(heading) * foot.side * FootWidth(),
            c = bodyZ + bodyW * rest + strideZ * ahead - Sin(heading) * foot.side * FootWidth();
        float lift =
            Lerp(.075f, .3f, runness)
            + .11f * poseSnow * (1 - runness)
            + .1f * poseWet * (1 - runness)
            - .03f * poseHeat
            + .02f * poseEase;
        lift *= foot.side == 1 ? 1 - .5f * injury : 1;
        lift *= 1 - .7f * Sat(-landing.at * 9); // tief eingefedert bleibt kein Platz unter der Hüfte
        SwingFoot(foot, h, a, c, heading, lift, Lerp(.8f, 1.3f, runness), touch);
    }

    /// <summary>Beginn eines Schritts.</summary>
    static void LiftFoot(Foot foot, float late)
    {
        foot.swinging = true;
        foot.rethink = false;
        foot.t = 0;
        foot.late = late;
        foot.from = foot.at;
        foot.fromYaw = foot.yaw;
        foot.fromPitch = foot.pitch;
    }

    /// <summary>Der Fuß steht. Nur Höhe und Abrollen ändern sich.</summary>
    void StandFoot(Foot foot, float h, float pitch, float dt)
    {
        foot.at.y = Mathf.MoveTowards(foot.at.y, FootGround(foot.at.x, foot.at.z, h), dt * 7);
        foot.pitch = Mathf.MoveTowards(foot.pitch, pitch, dt * 16);
    }

    /// <summary>Führt einen Fuß auf einem Bogen zum Ziel und setzt ihn dort ab.</summary>
    void SwingFoot(
        Foot foot,
        float h,
        float a,
        float c,
        float heading,
        float lift,
        float kick,
        float touch
    )
    {
        float t = foot.t,
            along = Curve(t),
            ground = FootGround(a, c, h);
        foot.at.x = foot.from.x + (a - foot.from.x) * along;
        foot.at.z = foot.from.z + (c - foot.from.z) * along;
        // Ein schwingender Fuß bleibt in Reichweite des Beins, auch nach Kehrtwenden und bei wenigen Bildern
        float far = Dist(foot.at.x - bodyX, foot.at.z - bodyZ);
        if (far > SwingReach)
        {
            foot.at.x = bodyX + (foot.at.x - bodyX) * SwingReach / far;
            foot.at.z = bodyZ + (foot.at.z - bodyZ) * SwingReach / far;
        }
        // Beginnt der Schritt schon in der Luft, kommt nur die fehlende Höhe dazu
        lift = Max(0, lift - Max(0, foot.from.y - FootGround(foot.from.x, foot.from.z, h)));
        foot.at.y =
            foot.from.y
            + (ground - foot.from.y) * along
            + lift * Sin(3.1415927f * Mathf.Pow(t, .8f));
        // Nicht durch Buckel im Gelände
        foot.at.y = Max(Min(foot.at.y, h + .45f), FootGround(foot.at.x, foot.at.z, h));
        float toes = heading + foot.side * .09f;
        foot.yaw = foot.fromYaw + Delta(toes - foot.fromYaw) * along;
        foot.pitch = Lerp(
            Lerp(foot.fromPitch, kick, Curve(Sat(t * 2.7f))),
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
        if (state == StateDying || state == StateDead)
        {
            // Auf den Knien liegen die Füße hinter der Figur
            float kneel = Curve(Sat((deathTimer - .3f) * 2));
            front = Lerp(front, -.27f - .03f * foot.side, kneel);
        }
        float a = bodyX + staggerX + side * Cos(bodyFace) + front * Sin(bodyFace),
            c = bodyZ + staggerZ - side * Sin(bodyFace) + front * Cos(bodyFace);
        return new Vector3(a, FootGround(a, c, h), c);
    }

    /// <summary>Im Stand: Füße einzeln nachsetzen, sobald sie zu weit vom Ruheplatz weg sind.</summary>
    void RestFeet(float h, float dt)
    {
        bool kneeling = (state == StateDying || state == StateDead) && deathTimer > .3f;
        float worst = 0;
        Foot next = null;
        foreach (Foot foot in feet)
        {
            if (foot.swinging)
                continue;
            Vector3 home = FootHome(foot, h);
            float turn = Abs(Delta(bodyFace + foot.side * .12f - foot.yaw));
            float need = Dist(home.x - foot.at.x, home.z - foot.at.z) / .1f + turn / .42f;
            if (need > 1 && need > worst)
            {
                worst = need;
                next = foot;
            }
        }
        // Der zweite Fuß darf erst los, wenn der erste fast steht
        bool free = true;
        foreach (Foot foot in feet)
            free &= !foot.swinging || foot.t > .75f;
        if (next != null && (free || kneeling))
            LiftFoot(next, 0);

        foreach (Foot foot in feet)
        {
            float toes = kneeling ? 1.35f * Curve(Sat((deathTimer - .4f) * 2.5f)) : 0;
            if (foot.rethink)
                LiftFoot(foot, 0);
            if (!foot.swinging)
            {
                StandFoot(foot, h, Lerp(foot.pitch, toes, Ease(13, dt)), dt);
                continue;
            }
            Vector3 home = FootHome(foot, h);
            float way = Dist(home.x - foot.from.x, home.z - foot.from.z);
            foot.t = Min(1, foot.t + dt / (kneeling ? .34f : Lerp(.2f, .27f, Sat(way * 2))));
            float lift = kneeling ? .02f : Min(.1f, .035f + way * .16f) + .05f * poseSnow;
            SwingFoot(foot, h, home.x, home.z, bodyFace + foot.side * .03f, lift, .35f, toes);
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
    float FootFloor(float a, float c, float h) => Min(H(a, c), h + .2f);

    /// <summary>Setzt beide Füße sofort passend zur Schrittphase, nach Zeitsprüngen und im Figureneditor.</summary>
    void PlaceFeet(float h, float speed)
    {
        hipTurn.Snap();
        stepPhase = Mathf.Repeat(gait, 6.2831853f);
        bool walking = speed > .35f && !characterEditorOpen && state == StatePlaying;
        float span = walking ? StepSpan(speed) : 0;
        wasWalking = walking;
        wasAirborne = false;
        staggerX = staggerZ = 0;
        foreach (Foot foot in feet)
        {
            foot.swinging = false;
            foot.pitch = foot.slope = 0;
            foot.yaw = bodyFace + foot.side * .12f;
            foot.at = FootHome(foot, h);
            if (!walking)
                continue;
            float phase = Mathf.Repeat(stepPhase / 6.2831853f + (foot.side == 1 ? 0 : .5f), 1),
                ahead = span * .47f;
            foot.at.x = bodyX + Cos(bodyFace) * foot.side * FootWidth();
            foot.at.z = bodyZ - Sin(bodyFace) * foot.side * FootWidth();
            float offset = ahead - span * Min(1, phase / stepDuty);
            foot.at.x += strideX * offset;
            foot.at.z += strideZ * offset;
            foot.at.y = FootGround(foot.at.x, foot.at.z, h);
            if (phase >= stepDuty)
            {
                LiftFoot(foot, 0);
                foot.fromPitch = .7f;
            }
            StrideFoot(foot, h, speed, span, .02f);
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
            Vector3 joint = HipJoint(foot),
                ankle = Ankle(foot);
            if (foot.swinging || wasAirborne)
                continue;
            float away = Dist(ankle.x - joint.x, ankle.z - joint.z),
                leg = (ThighLength + ShinLength) * .997f;
            float limit = ankle.y - h + Sqrt(Max(.04f, leg * leg - away * away)) + HipDrop;
            drop = Max(drop, height - limit);
        }
        // Höchstens 14 cm, sonst sitzt die Figur im Spagat, und nicht ruckartig
        drop = Min(drop, .14f);
        legDrop = frameTime > 0 ? Mathf.MoveTowards(legDrop, drop, frameTime * 1.8f) : drop;
        height = Max(.3f, height - legDrop);
        foreach (Foot foot in feet)
            SolveLeg(foot, h + height);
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

    /// <summary>Knöchel in der Welt. Die Ferse hebt über dem Ballen ab, die Zehen heben über der Ferse ab.</summary>
    static Vector3 Ankle(Foot foot)
    {
        float tilt = foot.pitch + foot.slope,
            pivot = foot.pitch > 0 ? BallFront : -HeelBack;
        // Drehpunkt auf dem geneigten Boden, dann zurück zum Knöchel
        float front = pivot * Cos(foot.slope) - pivot * Cos(tilt) + AnkleHeight * Sin(tilt),
            up = -pivot * Sin(foot.slope) + pivot * Sin(tilt) + AnkleHeight * Cos(tilt);
        return foot.at + new Vector3(front * Sin(foot.yaw), up, front * Cos(foot.yaw));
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
            reach = Mathf.Clamp(wanted, .28f, (upper + lower) * .9995f); // Knie höchstens 135 Grad gebeugt
        float line = Atan2(-dz, -dy),
            open = Mathf.Acos(
                Mathf.Clamp(
                    (upper * upper + reach * reach - lower * lower) / (2 * upper * reach),
                    -1,
                    1
                )
            ),
            bend = Mathf.Acos(
                Mathf.Clamp(
                    (upper * upper + lower * lower - reach * reach) / (2 * upper * lower),
                    -1,
                    1
                )
            );
        foot.thigh = line - open;
        foot.shin = foot.thigh + 3.1415927f - bend;
        foot.hip = joint;
        foot.miss = way * (reach / Max(.01f, wanted) - 1);
    }

    /// <summary>Zeichnet ein Bein aus Oberschenkel, Schienbein und Stiefel.</summary>
    void DrawLeg(Foot foot, string kind)
    {
        float heading = bodyFace + hipTurn.at;
        Root(foot.hip.x, foot.hip.y, foot.hip.z, heading, 0, 0, 1);
        Part("newthigh" + kind, 0, 0, 0, foot.thigh, foot.spread);
        Vector3 knee = Bone(ThighLength, foot.thigh, foot.spread);
        Part("newshin" + kind, knee.x, knee.y, knee.z, foot.shin, foot.spread);
        Vector3 ankle = knee + Bone(ShinLength, foot.shin, foot.spread);
        Put(
            "newfoot" + kind,
            ankle.x,
            ankle.y,
            ankle.z,
            Delta(foot.yaw - heading),
            foot.pitch + foot.slope,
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

using UnityEngine;

// Darstellung und Animation von Gorilla, Wolf, Eichhörnchen, Käfer, Krabbe und Biene.
// Haltung (Pose), Stand, Joint, Limb und Step stehen in Fernlicht.SpeciesRendering.cs, die Modelle in
// Blender/build_creatures.py. Jede Art hat eine eigene Ausholbewegung, die man auch aus der Ferne erkennt:
// Gorilla trommelt und hebt die Fäuste, Wolf duckt sich, Eichhörnchen richtet sich auf, Käfer klappt die
// Flügeldecken auf, Krabbe reckt die Scheren in die Höhe.
public sealed partial class Fernlicht
{
    /// <summary>
    /// Zeichnet ein Glied von einem Punkt zum anderen. sideways: das Modell zeigt nach rechts (+x) statt nach unten (-y).
    /// pole gibt an, wohin die Oberseite (sideways) oder die Vorderseite des Modells zeigt.
    /// </summary>
    void Bone(string id, Vector3 from, Vector3 to, Vector3 pole, float side, bool sideways, float lengthScale = 1)
    {
        Vector3 along = (to - from).normalized;
        // Ohne pole dreht sich das Teil wie ein Scharnier um die Querachse mit. Das bleibt stetig, wenn der Arm von
        // unten nach vorne und über den Kopf wandert, eine feste Richtung würde ihn dabei um sich selbst drehen.
        Vector3 face =
            pole == Vector3.zero
                ? Vector3.Cross(along, Vector3.right)
                : pole - along * Vector3.Dot(pole, along);
        Quaternion turn;
        if (sideways)
        {
            Vector3 right = along * side;
            turn = Quaternion.LookRotation(Vector3.Cross(right, face), face);
        }
        else
            turn = Quaternion.LookRotation(face, -along);
        Matrix4x4 before = parent;
        parent = parent * Matrix4x4.TRS(from, turn, new Vector3(side, lengthScale, 1));
        Put(id, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        parent = before;
    }

    /// <summary>
    /// Zweiteiliges Glied im Raum von root bis tip. Das Gelenk knickt in Richtung bend aus.
    /// Anders als Limb kann es auch zur Seite greifen, etwa für Käferbeine und Gorillaarme.
    /// </summary>
    void Reach(
        string upper,
        string lower,
        Vector3 root,
        Vector3 tip,
        float upperLength,
        float lowerLength,
        Vector3 bend,
        Vector3 pole,
        float side,
        bool sideways,
        float lengthScale = 1
    )
    {
        Vector3 way = tip - root;
        float span = Mathf.Clamp(
            way.magnitude,
            Abs(upperLength - lowerLength) + .01f,
            (upperLength + lowerLength) * .998f
        );
        Vector3 along = way.normalized;
        Vector3 off = (bend - along * Vector3.Dot(bend, along)).normalized;
        float part =
            (upperLength * upperLength + span * span - lowerLength * lowerLength) / (2 * span);
        Vector3 joint =
            root + along * part + off * Mathf.Sqrt(Max(0, upperLength * upperLength - part * part));
        Bone(upper, root, joint, pole, side, sideways, lengthScale);
        Bone(lower, joint, root + along * span, pole, side, sideways, lengthScale);
        if (keyFlight >= 0 && lower == "apeWrist" && side > 0)
            storyPalm = parent.MultiplyPoint3x4(root + along * span);
    }

    /// <summary>Gorilla im Knöchelgang. Vor dem Schlag steht er auf, trommelt auf die Brust und hebt beide Fäuste.</summary>
    void DrawGorilla(Animal e, Pose p, float sink)
    {
        // Mit Sprungstiefeln steht er hinten höher und stützt sich weiter auf die Fäuste
        ApeAct act = apeAct; // Haltung aus der Reise hinter der Burg, sonst leer
        float lift = PoseLeap(e, ref p, out float crouch),
            worn = lift > 0 ? 1 : 0,
            flying = e.health > 0 && e.leapSpan > 0 ? 1 : 0;
        float rear = Curve(Sat(p.windup * 3.6f)) * p.held;
        float drum = Sat(p.windup * 7 - 1.2f) * Sat((.66f - p.windup) * 9) * p.held;
        float raise = Curve(Sat((p.windup - .6f) * 4.2f)) * p.held;
        float swing = 4 * raise * (1 - p.held); // die Fäuste fahren im Bogen vor dem Körper herab
        float sniff =
            Sq(Max(0, Sin(p.time * .7f))) * Sat(1 - p.pace * 3) * (1 - p.angry) * (1 - p.fallen);
        // Freund oder unter dem Felsen, siehe Fernlicht.JunglePeace.cs. Liegend stützt nur noch der Boden den Rumpf.
        Mood mood = p.mood;
        ApePower power = PowerOf(e);
        if (power.on)
        {
            act.upright = Max(act.upright, Max(power.flex, .55f * power.air));
            rear = Max(rear, Max(power.drum, .5f * power.air));
            raise = Max(raise, Curve(Sat(power.air * 1.6f)));
            p.held = 1;
            drum = Max(drum, power.drum);
            crouch = Max(crouch, .9f * power.charge);
            p.pace = 0;
        }
        float prone = Curve(mood.prone),
            effort = mood.effort * prone,
            shiver = effort * Sin(clock * 43);
        Stand(e, p, .46f * p.strike - .14f * rear, .5f, sink, ApeSize);
        if (power.air > 0)
            parent *= Matrix4x4.Translate(Vector3.up * (cfg.apeShowLeap * power.air));
        Matrix4x4 ground = parent;
        Matrix4x4 trunk = Tilted(
            Lerp(
                1.14f
                    + .05f * Abs(Sin(p.step)) * p.pace
                    + .016f * Sin(p.time * 1.9f) * (1 - p.fallen)
                    + .1f * rear
                    + .08f * act.upright
                    - .13f * p.strike
                    + .8f * lift
                    - .26f * crouch
                    - .2f * mood.bow,
                .5f + .17f * effort + .012f * shiver,
                prone
            ),
            0,
            Lerp(
                -.78f * rear
                    + (.2f * worn + .16f * crouch) * (1 - rear)
                    + .24f * p.strike
                    + .06f * Sin(p.step * 2) * p.pace
                    + .1f * sniff
                    + .5f * mood.bow
                    - .16f * p.recoil
                    - .62f * act.upright,
                -.04f - .27f * effort,
                prone
            ),
            .07f * Sin(p.step) * p.pace
                + .07f * drum * Sin(clock * 24)
                + .025f * (power.charge + .5f * power.flex) * Sin(clock * 47),
            new Vector3(0, -.3f, -.4f)
        );
        for (int s = -1; s <= 1; s += 2)
        {
            float phase = p.step + (s == 1 ? 0 : 3.14159f);
            Vector3 hip = trunk.MultiplyPoint3x4(new Vector3(.33f * s, -.22f, -.36f));
            Vector3 foot = Step(.36f * s, -.3f, phase + 2.6f, .34f, .17f, p.pace);
            foot += new Vector3(
                (.1f * p.fallen + .08f * worn) * s,
                .3f * p.fallen + lift + .16f * flying,
                .1f * rear
            );
            // Unter dem Felsen liegen die Beine ausgestreckt
            foot = Vector3.Lerp(foot, new Vector3(.42f * s, .1f, -1.12f), prone);
            Reach(
                "apeHip",
                "apeCalf",
                hip,
                foot,
                .431f,
                .53f,
                new Vector3(.35f * s, 0, 1),
                Vector3.forward,
                s,
                false
            );
            DrawApeBoot(e, foot, lift);

            Vector3 shoulder = trunk.MultiplyPoint3x4(new Vector3(.653f * s, .341f, .136f));
            Vector3 hand = Step(.6f * s, .42f, phase, .4f, .24f, p.pace);
            hand.y += .02f + .14f * sniff * (s > 0 ? 1 : 0);
            hand.z += .1f * sniff * (s > 0 ? 1 : 0);
            // Trommeln: abwechselnd auf die Brust, dann beide Fäuste über den Kopf
            float beat = Max(0, Sin(clock * 24 + (s > 0 ? 0 : 3.14159f)));
            Vector3 chest = trunk.MultiplyPoint3x4(new Vector3(.22f * s, .06f, .66f + .3f * beat));
            Vector3 high = trunk.MultiplyPoint3x4(new Vector3(.42f * s, 1.45f, .62f));
            hand = Vector3.Lerp(hand, chest, rear);
            hand = Vector3.Lerp(hand, high, raise);
            hand = Vector3.Lerp(hand, new Vector3(.3f * s, .16f, 1.25f), p.strike);
            hand.z += .75f * swing;
            hand = Vector3.Lerp(
                hand,
                trunk.MultiplyPoint3x4(new Vector3(.6f * s, -.5f, .75f)),
                p.fallen
            );
            // Verbeugung mit einer Faust am Boden, Winken, und im Liegen krallen sich die Hände vor ihm in die Erde
            hand = Vector3.Lerp(
                hand,
                new Vector3(.5f * s, s > 0 ? .06f : .62f, s > 0 ? 1.05f : .55f),
                mood.bow
            );
            if (s > 0)
                hand = Vector3.Lerp(
                    hand,
                    new Vector3(1.05f + .3f * Sin(clock * 8), 2.2f, .5f),
                    mood.wave
                );
            hand = Vector3.Lerp(
                hand,
                s > 0 ? act.rightAt : act.leftAt,
                s > 0 ? act.right : act.left
            );
            if (power.on)
            {
                // In der Luft beide Fäuste nach oben, zum Schluss der doppelte Bizeps
                hand = Vector3.Lerp(
                    hand,
                    trunk.MultiplyPoint3x4(new Vector3(.95f * s, 1.02f, -.02f)),
                    power.flex
                );
                hand = Vector3.Lerp(
                    hand,
                    trunk.MultiplyPoint3x4(new Vector3(.4f * s, -.28f, .95f)),
                    power.charge * (1 - power.drum)
                );
            }
            float claw = Max(0, Sin(p.time * 3.1f + (s > 0 ? 0 : 3.14159f))) * (1 - effort);
            hand = Vector3.Lerp(
                hand,
                new Vector3(
                    .66f * s,
                    .05f + .14f * claw,
                    1.3f - .34f * effort + .2f * claw + .02f * shiver
                ),
                prone
            );
            Reach(
                "apeArm",
                "apeWrist",
                shoulder,
                hand,
                .656f,
                .8f,
                trunk.MultiplyVector(
                    Vector3.Lerp(
                        new Vector3(.9f * s, .1f - .9f * rear, -.6f),
                        new Vector3(1.4f * s, -.35f, .05f),
                        power.flex
                    )
                ),
                Vector3.zero,
                s,
                false
            );
        }
        DrawIceArms(p, trunk, raise, rear, power);
        parent = apeTrunk = ground * trunk;
        // Mit den Eisarmen ist er auch breiter gebaut
        float muscle =
            1
            + .1f * Curve(apeIceGrown)
            + (.05f + .02f * Sin(clock * 11)) * Max(power.flex, .6f * power.charge);
        Put("silverback", 0, 0, 0, 0, 0, 0, muscle, 1 + .04f * (muscle - 1) * 10, muscle, true);
        Matrix4x4 body = Joint(
            "apeFace",
            0,
            .66f,
            .48f,
            Lerp(.34f, .05f, p.angry) * Sin(p.time * .8f) * p.still,
            .3f * sniff
                + .5f * rear
                - .5f * raise
                + .2f * power.charge
                - .06f * Sin(p.step * 2) * p.pace
                + .12f * p.strike
                + .35f * mood.bow
                + .5f * act.upright
                + prone * (.18f - .75f * effort + .05f * shiver)
                + .3f * p.fallen,
            -.05f * Sin(p.step) * p.pace + .12f * prone * Sin(p.time * 1.3f)
        );
        apeHead = parent;
        Part(
            "apeJaw",
            0,
            -.19f,
            .24f,
            .03f
                + .5f * rear
                + .55f * p.bite
                + .2f * p.strike
                + .3f * p.recoil
                + .22f * p.fallen * (1 - .7f * mood.sleep)
                + .38f * effort
                + .5f * power.roar
                + .02f * Sin(p.time * 2),
            0
        );
        Eyes(p, .165f, .338f, .114f);
        parent = body;
    }

    /// <summary>
    /// Frostwolf. Streift im Trab umher, jagt im Galopp, duckt sich vor dem Sprung und heult nachts, solange er
    /// die Spielfigur nicht bemerkt hat.
    /// </summary>
    void DrawWolf(Animal e, Pose p, float sink)
    {
        float hunt = p.angry * (1 - Curve(Sat((e.alert - .35f) / .45f))) * p.pace;
        float howl = Curve(Sat(Sin(p.time * .43f) * 5 - 3.6f)) * p.night * p.still * (1 - p.angry);
        float crouch = p.charge;
        Stand(e, p, .64f * p.strike - .2f * crouch, .25f, sink, 1);
        Matrix4x4 ground = parent;
        float leap = .26f * p.leap;
        Matrix4x4 trunk = Tilted(
            .881f
                + .04f * Sin(p.step * 2) * p.pace * (1 - hunt)
                + .08f * Sin(p.step + 1.2f) * hunt
                + .009f * Sin(p.time * 2.6f) * p.still
                + leap
                - .2f * crouch,
            0,
            .17f * Sin(p.step + 2.4f) * hunt
                + .16f * crouch
                - .38f * p.leap
                + .1f * p.strike
                - .12f * howl
                - .18f * p.recoil,
            .04f * Sin(p.step) * p.pace,
            new Vector3(0, 0, -.2f)
        );
        for (int s = -1; s <= 1; s += 2)
        for (int end = -1; end <= 1; end += 2)
        {
            float rest = end > 0 ? .37f : -.5f;
            Vector3 hip = trunk.MultiplyPoint3x4(new Vector3(.19f * s, -.06f, rest));
            // Trab: Beine über Kreuz. Galopp: Vorder- und Hinterbeine paarweise.
            float trot = s == end ? 0 : 3.14159f;
            float gallop = (end > 0 ? 0 : 3.6f) + .5f * s;
            float phase = p.step + Lerp(trot, gallop, hunt);
            Vector3 foot = Step(
                hip.x,
                rest + (end > 0 ? .04f : -.04f),
                phase,
                Lerp(.33f, .44f, hunt),
                Lerp(.17f, .28f, hunt),
                p.pace
            );
            foot.y += leap * (end > 0 ? 1.7f : .3f) + .3f * p.fallen;
            foot.z += end > 0 ? .2f * crouch + .42f * p.strike : -.06f * crouch - .22f * p.strike;
            Limb(
                end > 0 ? "wolfLeg" : "haunch",
                "houndPaw",
                hip,
                foot,
                .4f,
                .48f,
                end > 0 ? -1 : 1,
                s
            );
        }
        parent = ground * trunk;
        Put("wolf", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Put("circuit3", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Matrix4x4 body = Joint(
            "wolfTail",
            0,
            .103f,
            -.69f,
            .3f * Sin(p.time * 2.1f) * p.still + .22f * Sin(p.step - .8f) * p.pace,
            .25f
                - .55f * hunt
                - .5f * crouch
                + .1f * Sin(p.step * 2 - .7f) * p.pace
                + .4f * p.fallen,
            .1f * Sin(p.time * 1.3f)
        );
        parent = body;
        Joint(
            "wolfHead",
            0,
            .342f,
            .557f,
            .42f * Sin(p.time * .85f) * p.still * (1 - .8f * p.angry) * (1 - howl),
            -.95f * howl
                - .14f * Sin(p.step + 2.4f) * hunt
                + .24f * hunt
                + .3f * crouch
                - .2f * p.leap
                + .26f * p.strike
                + .05f * Sin(p.step * 2 + 1) * p.pace
                + .35f * p.fallen,
            .12f * Sin(p.time * .6f) * p.still * (1 - howl),
            1.2f
        );
        Part(
            "wolfJaw",
            0,
            .005f,
            .2f,
            .03f
                + .12f * p.angry * (1 - Sat(p.strike - p.bite))
                + (.42f + .05f * Sin(clock * 27)) * p.charge
                + .6f * p.bite
                + .5f * howl
                + .35f * p.recoil
                + .25f * p.fallen,
            0
        );
        Eyes(p, .14f, .254f, .111f);
        parent = body;
    }

    /// <summary>Eichhörnchen. Hüpft mit wippendem Schwanz, putzt sich und reißt vor dem Biss die Arme hoch.</summary>
    void DrawSquirrel(Animal e, Pose p, float sink)
    {
        float up = p.charge;
        float nibble =
            Curve(Sat(Sin(p.time * .61f) * 4 - 1.6f)) * Sat(1 - p.pace * 4) * (1 - p.angry);
        float air = Max(0, Sin(p.step)) * p.pace; // Flugphase des Hüpfers
        Stand(e, p, .5f * p.strike - .1f * up, .27f, sink, 1);
        Matrix4x4 ground = parent;
        float tilt =
            .3f * p.pace
            - .3f * Cos(p.step) * p.pace
            - .3f * up
            + .62f * p.strike
            - .25f * p.recoil
            + .05f * nibble;
        float height =
            .516f
            + .27f * air
            - .05f * Max(0, -Sin(p.step)) * p.pace
            + .05f * up
            + .22f * p.leap
            + .009f * Sin(p.time * 3.4f) * p.still;
        Matrix4x4 trunk = Tilted(height, 0, tilt, 0, new Vector3(0, -.3f, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 hip = trunk.MultiplyPoint3x4(new Vector3(.2f * s, -.17f, .02f));
            Put(
                "paw",
                hip.x,
                Max(hip.y, .346f - .1f * p.fallen),
                hip.z,
                .12f * s,
                .75f * air
                    - .35f * Max(0, -Sin(p.step + .8f)) * p.pace
                    + .5f * p.leap
                    + .2f * p.strike
                    - .7f * p.fallen,
                0,
                s,
                1,
                1,
                true
            );
        }
        parent = ground * trunk;
        Put("squirrel", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Put("circuit1", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        for (int s = -1; s <= 1; s += 2)
            Put(
                "clutch",
                .225f * s,
                .15f,
                .09f,
                -s * (.12f + .42f * nibble - .3f * up),
                -.15f
                    + .5f * air
                    - (.45f + .16f * Sin(p.time * 13 + s)) * nibble
                    - (1.95f + .16f * Sin(clock * 25 + s)) * up
                    - .55f * p.strike
                    - .5f * p.fallen,
                s * (.1f + .35f * up),
                s,
                1,
                1,
                true
            );
        // Schwanz als Kette: S-Form, die dem Körper verzögert folgt
        Matrix4x4 body = parent;
        for (int i = 0; i < 5; i++)
        {
            float bend =
                i == 0 ? -1.05f - tilt * .6f
                : i < 3 ? .46f
                : -.4f;
            bend +=
                (.13f * Sin(p.step - .9f - i * .7f)) * p.pace
                + .05f * Sin(p.time * 2.2f - i * .8f) * p.still
                - .1f * up
                + .16f * p.strike
                - (i == 0 ? .5f : .14f) * p.fallen;
            Joint(
                "squirrelTail",
                0,
                i == 0 ? -.2f : .165f,
                i == 0 ? -.2f : 0,
                0,
                bend,
                .09f * Sin(p.time * 1.7f - i * .7f) * p.still,
                i == 0 ? .82f
                    : i < 3 ? 1.13f
                    : .98f
            );
        }
        Joint("squirrelTip", 0, .165f, 0, 0, -.4f + .1f * Sin(p.step - 4.2f) * p.pace, 0);
        parent = body;
        Joint(
            "squirrelHead",
            0,
            .39f,
            .11f,
            .5f * Sin(p.time * 1.05f) * p.still * (1 - .8f * p.angry) * (1 - nibble),
            -tilt * .75f
                + (.18f + .05f * Sin(p.time * 13)) * nibble
                - .1f * up
                + .1f * p.strike
                + .3f * p.fallen,
            .16f * Sin(p.time * .8f) * p.still,
            1.13f
        );
        Part(
            "squirrelJaw",
            0,
            .005f,
            .19f,
            .02f
                + .1f * Abs(Sin(p.time * 13)) * nibble
                + .55f * p.charge
                + .6f * p.bite
                + .3f * p.recoil,
            0
        );
        Eyes(p, .167f, .228f, .149f);
        parent = body;
    }

    /// <summary>
    /// Körper von Käfer und Krabbe. Sie kippen beim Sterben auf den Rücken, statt sich auf die Seite zu legen.
    /// Liefert die Lage des Rumpfs über dem Boden, height ist die Höhe der Körpermitte.
    /// </summary>
    Matrix4x4 Crawl(
        Animal e,
        Pose p,
        float lunge,
        float turn,
        float height,
        float back,
        float tilt,
        float roll,
        float sink,
        float size
    )
    {
        float forward = lunge - .24f * p.recoil;
        Root(
            e.x + Sin(e.dir) * forward,
            e.y - sink,
            e.z + Cos(e.dir) * forward,
            e.dir + turn,
            e.slope * Cos(turn),
            e.slope * Sin(turn) + .1f * p.recoil * Sin(clock * 47),
            size
        );
        return Matrix4x4.TRS(
            new Vector3(0, Lerp(height, back, p.fallen) + .3f * Sin(p.fallen * 3.14159f), 0),
            Rotation(0, tilt, roll + 3.02f * p.fallen),
            Vector3.one
        );
    }

    /// <summary>
    /// Laufbein von Käfer und Krabbe. foot ist der Bodenpunkt; stirbt das Tier, zieht es die Beine über dem Bauch
    /// zusammen und zuckt noch kurz.
    /// </summary>
    void CrawlerLeg(
        string upper,
        string lower,
        Matrix4x4 trunk,
        Vector3 hip,
        Vector3 foot,
        float upperLength,
        float lowerLength,
        float side,
        Pose p
    )
    {
        float twitch = .05f * Sin(clock * 31 + hip.z * 20) * Sat(1.4f - p.fallen) * p.fallen;
        Vector3 curled = trunk.MultiplyPoint3x4(
            new Vector3(hip.x + .1f * side, hip.y - .42f + twitch, hip.z * .6f)
        );
        Vector3 rise = trunk.MultiplyVector(Vector3.up);
        Reach(
            upper,
            lower,
            trunk.MultiplyPoint3x4(hip),
            Vector3.Lerp(foot, curled, p.fallen),
            upperLength,
            lowerLength,
            rise + trunk.MultiplyVector(new Vector3(.9f * side * p.fallen, 0, 0)),
            rise,
            side,
            true
        );
    }

    /// <summary>
    /// Nashornkäfer. Klappt vor dem Stoß die Flügeldecken auf, surrt mit den Flügeln und senkt das Horn, das er
    /// beim Zustoßen nach oben reißt.
    /// </summary>
    void DrawBeetle(Animal e, Pose p, float sink)
    {
        float open = Max(p.charge, .3f * Sat(p.strike));
        Matrix4x4 trunk = Crawl(
            e,
            p,
            .55f * p.strike - .2f * open,
            .05f * Sin(p.step) * p.pace,
            .49f
                + .022f * Sin(p.step * 2) * p.pace
                + .01f * Sin(p.time * 2.4f) * p.still
                - .04f * open
                + .07f * p.strike,
            .34f,
            .17f * open - .3f * p.strike,
            .035f * Sin(p.step + .8f) * p.pace,
            sink,
            1
        );
        Matrix4x4 ground = parent;
        for (int s = -1; s <= 1; s += 2)
        for (int j = -1; j <= 1; j++)
        {
            float phase = p.step + (j == 0 == s > 0 ? 0 : 3.14159f); // Dreifußgang
            Vector3 foot = Step(
                s * (j == 0 ? .84f : .74f),
                .43f * j + .02f,
                phase,
                .22f,
                .15f,
                p.pace
            );
            CrawlerLeg(
                "bugLeg",
                "bugShin",
                trunk,
                new Vector3(.33f * s, -.07f, .24f * j + .03f),
                foot,
                .34f,
                .56f,
                s,
                p
            );
        }
        parent = ground * trunk;
        Matrix4x4 body = parent;
        Put("beetle", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Put("circuit2", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        float lid = open * (1 + .05f * Sin(clock * 38)) + .3f * p.fallen + .1f * p.recoil;
        for (int s = -1; s <= 1; s += 2)
        {
            Put(
                "beetleShell",
                .012f * s,
                .2f,
                .16f,
                -.62f * s * lid,
                .52f * lid,
                .5f * s * lid,
                s,
                1,
                1,
                true
            );
            if (open > .05f)
                Put(
                    "wing",
                    .1f * s,
                    .23f,
                    .06f,
                    .75f * s,
                    .2f,
                    s * (.35f + .4f * Sin(clock * 53)),
                    .72f * s * open,
                    .72f,
                    .72f * open,
                    true
                );
        }
        Joint(
            "beetleHead",
            0,
            0,
            .49f,
            .2f * Sin(p.time * .9f) * p.still * (1 - p.angry),
            .36f * open
                - .62f * p.strike
                + .06f * Sin(p.step * 2) * p.pace
                + .07f * Sin(p.time * 2.7f) * p.still
                + .3f * p.fallen,
            0
        );
        Eyes(p, .05f, .19f, .176f);
        parent = body;
    }

    /// <summary>
    /// Krabbe. Läuft seitwärts, die Scheren bleiben der Spielfigur zugewandt. Zum Angriff dreht sie sich nach vorne,
    /// reckt beide Scheren in die Höhe und schlägt sie dann zusammen.
    /// </summary>
    void DrawCrab(Animal e, Pose p, float sink)
    {
        float up = p.charge;
        float way = Sin(e.phase * 7.3f) > 0 ? 1 : -1; // jede Krabbe hat ihre Laufseite
        float side =
            way
            * 1.2f
            * Curve(Sat(p.pace * 1.4f))
            * (1 - p.charge)
            * (1 - Sat(p.strike))
            * (1 - p.fallen);
        Matrix4x4 trunk = Crawl(
            e,
            p,
            .5f * p.strike - .12f * up,
            side,
            .484f
                + .03f * Sin(p.step * 2) * p.pace
                + .01f * Sin(p.time * 2.2f) * p.still
                + .1f * up
                - .05f * p.strike,
            .27f,
            -.32f * up + .2f * p.strike,
            .05f * Sin(p.step) * p.pace,
            sink,
            1.16f
        );
        Matrix4x4 ground = parent;
        // Laufrichtung vom Körper aus gesehen
        Vector3 travel = new Vector3(-Sin(side), 0, Cos(side));
        for (int s = -1; s <= 1; s += 2)
        for (int j = -1; j <= 1; j++)
        {
            float phase = p.step + (j == 0 == s > 0 ? 0 : 3.14159f) + .35f * j;
            Vector3 foot =
                new Vector3(
                    s * (j == 0 ? .86f : .78f),
                    .13f * Max(0, -Sin(phase)) * p.pace,
                    .34f * j - .02f
                )
                + travel * (.21f * Cos(phase) * p.pace);
            CrawlerLeg(
                "crabLeg",
                "crabShin",
                trunk,
                new Vector3(.43f * s, -.04f, .19f * j - .02f),
                foot,
                .32f,
                .52f,
                s,
                p
            );
        }
        parent = ground * trunk;
        Matrix4x4 body = parent;
        Put("crab", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Put("circuit4", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        float menace = .42f * p.angry * p.still + .3f * p.angry * p.pace;
        for (int s = -1; s <= 1; s += 2)
        {
            float size = s == way ? 1.08f : .88f; // eine Knackschere, eine Greifschere
            float wave = Sin(p.time * 1.7f + s * 1.3f) * (1 - p.fallen);
            Joint(
                "crabArm",
                .4f * s,
                .05f,
                .22f,
                s * (.62f - .1f * up - .3f * p.strike + .06f * wave) - .5f * side,
                -.25f
                    - menace
                    - .85f * up
                    + .3f * p.strike
                    + .07f * wave * p.still
                    + .5f * p.fallen,
                0,
                size,
                s
            );
            Joint(
                "pincer",
                0,
                0,
                .32f,
                -.75f + .55f * up - .2f * p.strike,
                .2f + .5f * menace - .28f * up + .1f * p.strike + .06f * Sin(p.time * 2.3f + s),
                0
            );
            float gape =
                .06f
                + .1f * Max(0, Sin(p.time * 3.1f + s))
                + .25f * p.angry
                + (.45f + .1f * Sin(clock * 33 + s)) * up;
            Part("crabFinger", 0, -.06f, .27f, gape * (1 - Sat(p.strike - p.bite)), 0);
            parent = body;
        }
        Joint(
            "crabEyes",
            0,
            .19f,
            .27f,
            -.25f * side + .12f * Sin(p.time * 1.1f) * p.still,
            .1f * Sin(p.time * 2.9f) * p.still - .25f * p.charge + .2f * p.recoil + .9f * p.fallen,
            .06f * Sin(p.time * 1.9f) + .1f * Sin(p.step) * p.pace
        );
        Eyes(p, .255f, .11f, .172f);
        parent = body;
    }

    /// <summary>
    /// Riesenbiene am Bezugspunkt aus Root. beat ist der Ausschlag der Flügel (Bogenmaß), curl krümmt den Hinterleib
    /// mit dem Stachel nach vorne. body tauscht den Körper aus, beeHurt und beeFlee haben gemalte Augen.
    /// </summary>
    void DrawBee(float beat, float curl, float nightLevel, string body = "bee")
    {
        Put(body, 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        Put(
            BeeArmed ? "beeBelly" : "beeBellyBare",
            0,
            .03f,
            -.3f,
            .07f * Sin(clock * 2.1f),
            -.12f - curl + .05f * Sin(clock * 5.2f),
            0,
            1,
            1 + .02f * Sin(clock * 5.2f),
            1,
            true
        );
        for (int s = -1; s <= 1; s += 2)
            Put("wing", .23f * s, .27f, -.098f, 0, 0, s * (.38f + beat), s, 1, 1, true);
        if (nightLevel > .03f)
            AnimalEyes(.095f, .585f, .2f, nightLevel);
    }
}

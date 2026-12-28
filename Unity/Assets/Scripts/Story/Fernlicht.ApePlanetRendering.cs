using UnityEngine;

// Darstellung des Gorillaplaneten: Tempel, X-Pfahl mit Magnetfesseln, Gorillas, Halle und Porträt.
public sealed partial class Fernlicht
{
    static readonly Vector3 PortraitSpot = new Vector3(0, 4.05f, HallEnd - .45f);

    void DrawApePlanet()
    {
        Vector3 at = ApesPoint(Vector3.zero);
        Obj("apeIsle", at.x, 0, at.z, 0, 1);
        Obj("apeTemple", at.x, 0, at.z + TempleZ, 0, 1);
        DrawApeJungle(at);
        // Schwebende Steine über dem Tempel und um die Insel
        for (int i = 0; i < 9; i++)
        {
            float turn = i * .698f + clock * .05f,
                far = i % 3 == 0 ? 9 : 45,
                high = i % 3 == 0 ? 20 : -3 + 9 * Scatter(i + 3);
            Put(
                "apeRelic",
                at.x + Sin(turn) * far,
                high + .7f * Sin(clock * .6f + i),
                at.z + TempleZ + 14 + Cos(turn) * far,
                turn + clock * .1f,
                0,
                0,
                1.2f + Scatter(i),
                1.2f + Scatter(i),
                1.2f + Scatter(i),
                false
            );
        }
        DrawApeTorches(at);
        DrawPole(at);
        DrawCageNet();
        if (story < StoryBoard || story == StoryCaged)
            for (int i = 0; i <= ApeGuards; i++)
                DrawApeFolk(apes[i], at, i < ApeGuards && ApeLady(i));
        DrawPortrait(at);
        if (story != StoryRide)
            DrawUfoAt(ApesPoint(PadSpot + Vector3.up * padDrop), 0, true);

    }

    void DrawApeTorches(Vector3 at)
    {
        for (int i = 0; i < 8; i++)
        {
            float s = i % 2 == 0 ? -1 : 1;
            Vector3 lamp =
                at
                + (
                    i < 2 ? new Vector3(s * 3.6f, 2.3f, TempleZ - 2.4f)
                    : i < 4 ? new Vector3(s * 8.5f, 2.3f, -6)
                    : new Vector3(s * 6.9f, 3.1f, TempleZ + (i < 6 ? 12.5f : 20))
                );
            if (Vector3.Distance(lamp, new Vector3(cx, cy, cz)) > 60)
                continue;
            if (i < 4)
                Obj("apeTorch", lamp.x, 0, lamp.z, 0, 1);
            DrawFlames(lamp, .6f, 3, .1f);
            DrawGlow(
                lamp + Vector3.up * .3f,
                5,
                .6f + .05f * Sin(clock * 9 + i),
                new Color(1, .62f, .25f)
            );
        }
    }

    /// <summary>Der Pfahl dreht sich mit der gefesselten Figur um die Achse nach vorne.</summary>
    void DrawPole(Vector3 at)
    {
        Vector3 hub = at + PoleSpot + Vector3.up * (1.35f + 1.05f);
        // Kreuz und Fesseln zeigen zum Tempeleingang
        Obj("poleStand", hub.x, 0, hub.z - .55f, 3.1415927f, 1);
        parent = Matrix4x4.TRS(
            hub + Vector3.back * .3f,
            Quaternion.Euler(0, 0, -poleTurn * Mathf.Rad2Deg) * Quaternion.Euler(0, 180, 0),
            Vector3.one
        );
        Part("xPole", 0, 0, 0, 0, 0);
        if (story != StoryPole)
            return;
        for (int i = 0; i < 4; i++)
        {
            bool hand = i > 1;
            float side = i % 2 == 0 ? -1 : 1,
                shut = Curve(Sat((storyTime - .25f - .28f * i) / .25f)),
                gone = Curve(Sat((storyTime - Max(3, cfg.sacrificeTime) - 4.8f) / .4f)),
                away = 1.5f * (1 - shut) + 1.2f * gone;
            Vector3 clamp = hand
                ? new Vector3(.7f * side, .82f, -.3f)
                : new Vector3(.45f * side, -.9f, -.3f);
            Matrix4x4 before = parent;
            Vector3 place = clamp + clamp.normalized * away;
            Put(
                "magShackle",
                place.x,
                place.y,
                place.z,
                0,
                0,
                hand ? -.7f * side : .45f * side,
                1,
                1,
                1,
                true
            );
            DrawGlow(
                before.MultiplyPoint3x4(place),
                1.1f,
                (.5f + .3f * Sin(clock * 12 + i)) * shut * (1 - gone),
                new Color(.45f, .8f, 1)
            );
            parent = before;
        }
    }

    void DrawApeFolk(ApeFolk e, Vector3 planet, bool lady)
    {
        Vector3 at = planet + e.at;
        if (!(e.king && keyFlight >= 0) && !InView(at.x, at.z, 3))
            return;
        float size = e.king ? cfg.apeKingSize : 1;
        if (e.point > 0)
        {
            // Der Arm zeigt auf den Punkt, umgerechnet in die Blickrichtung des Gorillas
            Vector3 way =
                Quaternion.Inverse(Rotation(e.dir, 0, 0)) * (e.pointAt - e.at) / size
                - new Vector3(.6f, 1.3f, 0);
            float k = Curve(e.point);
            apeAct = new ApeAct
            {
                upright = .75f * k,
                right = k,
                rightAt = new Vector3(.6f, 1.45f, 0) + way.normalized * 1.45f,
            };
        }
        Mood mood = default;
        mood.bow = Curve(e.bow);
        apeActSize = size;
        if (!e.king)
        {
            dress = lady ? PinkDress() : null;
            DrawPirateApe(
                at,
                e.dir,
                Curve(e.gun),
                e.kick,
                mood,
                lady ? "apeFlower" : "pirateHat",
                e.pace,
                e.step
            );
            dress = null;
            return;
        }
        if (keyFlight >= 0)
        {
            float offer = 1 - Curve(Sat(portraitTaken * 1.6f));
            apeAct = new ApeAct
            {
                upright = offer,
                right = offer,
                rightAt = new Vector3(.62f, 1.2f, 1.28f),
            };
        }
        DrawStoryApe(at, e.dir, mood, e.pace, e.step);
        kingPalm = storyPalm;
        parent = apeHead;
        Put("bananaCrown", 0, .4f, .1f, 0, -.1f, 0, 1, 1, 1, true);
        parent = apeTrunk;
        Put("apeCape", 0, .5f, -.46f, 0, .2f + .04f * Sin(clock * 2), 0, 1.2f, .78f, 1, true);
    }

    /// <summary>Rahmen aus goldenen Bananen und das Gemälde. Gemalt wird es in Fernlicht.Portrait.cs.</summary>
    void DrawPortrait(Vector3 planet)
    {
        Vector3 at = planet + PortraitSpot;
        if (Vector3.Distance(at, new Vector3(cx, cy, cz)) > 70)
            return;
        Matrix4x4 wall = Matrix4x4.TRS(at, Quaternion.Euler(0, 180, 0), Vector3.one);
        parent = wall;
        Part("bananaFrame", 0, 0, 0, 0, 0);
        DrawPicture(wall, cfg.portraitLight * (.82f + .22f * portraitLight));
        float lit = .25f + .75f * portraitLight;
        for (int i = -1; i <= 1; i++)
            DrawGlow(
                at + new Vector3(2.7f * i, 3.9f, -1),
                3.4f,
                .5f * lit,
                new Color(1, .85f, .5f)
            );
        DrawGlow(at + Vector3.back * .6f, 11, .13f * lit, new Color(1, .82f, .5f));
    }

    /// <summary>Der Zugang schwebt über der Hand des Königs, bis die Figur ihn holt.</summary>
    void DrawUfoKey()
    {
        if (ufoKey)
            return;
        Vector3 at = KeyInHand + Vector3.up * (cfg.keyArc * .1f * Sin(clock * 2.1f));
        ShowUfoKey(at, cfg.keySize);
    }

    void ShowUfoKey(Vector3 at, float size)
    {
        float spin = clock * cfg.keyTurn;
        Obj("ufoKey", at.x, at.y, at.z, spin, size);
        Color gold = new Color(1, .77f, .24f);
        DrawGlow(at, 1.5f + .3f * Sin(clock * 3), cfg.keyGlow, gold);
        if (cfg.keyGlow <= 0)
            return;
        for (int i = 0; i < 8; i++)
        {
            float a = spin + i * Mathf.PI / 4;
            Vector3 spark = at + new Vector3(.31f * Cos(a), .14f * Sin(2 * a), .31f * Sin(a));
            DrawGlow(spark, .11f, .85f * cfg.keyGlow, gold);
        }
    }

    /// <summary>Das Harpunennetz bleibt nach der Landung um die Figur, auf dem UFO und vor dem Tempel.</summary>
    void DrawCageNet()
    {
        if (story != StoryLanding && story != StoryCaged)
            return;
        float jerk = .04f * Sin(clock * 13) * Sat(Sin(clock * 1.4f) * 3);
        // Rumpf und Kopf liegen links neben den Füßen, das Netz umschließt alles
        Vector3 middle = HeroPoint + Rotation(dir, 0, 0) * new Vector3(-cfg.netShift, 0, .12f);
        Put("harpoonNet", middle.x, y - .04f, middle.z, dir + jerk, jerk, 0, cfg.netSize, .42f * cfg.netSize, cfg.netSize, false);
        if (story != StoryLanding)
            return;
        Vector3 ship = ApesPoint(PadSpot + Vector3.up * padDrop);
        for (int i = 0; i < 2; i++)
        {
            Vector3 post = ship + UfoPosts[i] + Vector3.up * 1.3f;
            Beam(post.x, post.y, post.z, x, y + .3f, z, .022f);
        }
    }
}

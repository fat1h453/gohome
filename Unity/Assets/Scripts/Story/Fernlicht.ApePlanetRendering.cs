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
        if (story < StoryBoard)
            for (int i = 0; i <= ApeGuards; i++)
                DrawApeFolk(apes[i], at);
        DrawPortrait(at);
        if (story != StoryRide)
            DrawUfoAt(ApesPoint(PadSpot + Vector3.up * padDrop), 0, true);
        if (keyFlight >= 0)
            DrawUfoKey();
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
        Obj("poleStand", hub.x, 0, hub.z + .55f, 0, 1);
        parent = Matrix4x4.TRS(
            hub + Vector3.forward * .3f,
            Quaternion.Euler(0, 0, -poleTurn * Mathf.Rad2Deg),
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

    void DrawApeFolk(ApeFolk e, Vector3 planet)
    {
        Vector3 at = planet + e.at;
        if (!InView(at.x, at.z, 3))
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
            DrawPirateApe(at, e.dir, Curve(e.gun), 0, mood, "pirateHat", e.pace, e.step);
            return;
        }
        DrawStoryApe(at, e.dir, mood, e.pace, e.step);
        parent = apeHead;
        Put("bananaCrown", 0, .4f, .1f, 0, -.1f, 0, 1, 1, 1, true);
        parent = apeTrunk;
        Put("apeCape", 0, .5f, -.46f, 0, .2f + .04f * Sin(clock * 2), 0, 1.2f, .78f, 1, true);
    }

    MaterialPropertyBlock portraitBlock;

    /// <summary>Rahmen aus goldenen Bananen und das Gemälde. Haut und Haare darin haben die Farben der Spielfigur.</summary>
    void DrawPortrait(Vector3 planet)
    {
        Vector3 at = planet + PortraitSpot;
        if (Vector3.Distance(at, new Vector3(cx, cy, cz)) > 70)
            return;
        Matrix4x4 wall = Matrix4x4.TRS(at, Quaternion.Euler(0, 180, 0), Vector3.one);
        parent = wall;
        Part("bananaFrame", 0, 0, 0, 0, 0);
        if (meshes.TryGetValue("portrait", out Mesh picture))
        {
            // Im Licht der Strahler leuchtet das Bild in seinen eigenen Farben
            portraitBlock ??= ReefBlock(.8f);
            float shine = 1 + .72f * portraitLight;
            portraitBlock.SetVector("_CharacterTint", new Vector4(1.06f, 1, .82f) * shine);
            Graphics.DrawMesh(picture, wall, materials[12], 0, viewCamera, 0, portraitBlock);
        }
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

    /// <summary>Der Zugang schwebt aus der Hand des Königs zur Figur.</summary>
    void DrawUfoKey()
    {
        float t = Curve(keyFlight);
        Vector3 from = ApesPoint(ApeKing.at) + new Vector3(0, 1.7f, 0),
            at =
                Vector3.Lerp(from, new Vector3(x, 1.25f, z), t)
                + Vector3.up * (.5f * Sin(t * 3.1415927f));
        Obj("ufoKey", at.x, at.y, at.z, clock * 3, 1.4f);
        DrawGlow(at, 1.8f, 1, new Color(1, .85f, .35f));
    }
}

using System.Collections.Generic;
using UnityEngine;

// Seit der Inuit in der Eiszelle sitzt, verteidigt der König sie mit einem Magiestoß: Wer gegen die Zelle schlägt oder
// das Königspaar angreift, fliegt waagerecht durch Halle und Hof bis vor den Burgeingang. Während er den Stab auflädt,
// kann sich die Figur noch bewegen und den Schildkrötenschild ausrichten, siehe Fernlicht.MagpieMagnet.cs.
// Regler: Debug-Seite "Diamond Quest".
public sealed partial class Fernlicht
{
    float cellJolt; // Wackeln der Zelle nach einem Schlag, klingt von 1 auf 0 ab
    float agonyNext; // Zeit bis zum nächsten Schmerzenslaut (s)
    int agonyVoice;
    float shoveDir; // Flugrichtung im Hof, die Figur blickt zurück zum König
    bool shoveFlies; // die Magie hat sie erfasst

    float ShoveHits => Max(.2f, cfg.shoveCharge) + ShoveBolt;
    const float ShoveBolt = .38f; // so lange fliegt die Magie vom Stab zur Figur (s)

    float CellRadius => 1.15f * cfg.cellSize;

    /// <summary>Faustschlag gegen die Zelle. Liefert true, wenn er sie trifft.</summary>
    bool PunchCell()
    {
        if (!inuitJailed)
            return false;
        Vector3 cell = CellAt;
        if (
            D(cell.x, cell.z) - CellRadius > cfg.punchReach
            || Abs(Delta(Atan2(cell.x - x, cell.z - z) - yaw)) > 1.1f
        )
            return false;
        StrikeCell();
        return true;
    }

    void StrikeCell()
    {
        Vector3 cell = CellAt,
            to = (new Vector3(x, cell.y - .3f, z) - cell).normalized,
            at = cell + to * CellRadius;
        hit = .157f;
        cellJolt = 1;
        SoundAt("icecrack", .8f * cfg.realmVolume, at.x, at.y, at.z);
        Sound("hit", .4f);
        Burst(at.x, at.y, at.z, "iceShard", 7, .12f);
        Agony(.9f);
        if (story == StoryNone)
            StartShove();
    }

    void Agony(float volume)
    {
        Vector3 cell = CellAt;
        SoundAt("inuitAgony" + agonyVoice, volume * cfg.agonyVolume, cell.x, cell.y, cell.z);
        agonyVoice = (agonyVoice + 1) % 3;
        agonyNext = Rand(.8f, 1.4f) * Max(.3f, cfg.agonyEvery);
    }

    /// <summary>Wackeln und Schmerzenslaute, solange das Feuer die Zelle trifft.</summary>
    void TickCell(float dt, float near)
    {
        cellJolt = Max(0, cellJolt - dt * .8f);
        agonyNext -= dt;
        if (torchHeat > .6f && agonyNext <= 0 && near < 32)
            Agony(.7f);
    }

    /// <summary>Zusätzliche Lage der Zelle nach einem Schlag.</summary>
    Matrix4x4 CellWobble()
    {
        float jolt = cellJolt * cellJolt * cfg.cellWobble;
        return Matrix4x4.TRS(
            new Vector3(
                .12f * jolt * Sin(clock * 21),
                .06f * jolt * Sin(clock * 27),
                .1f * jolt * Cos(clock * 19)
            ),
            Rotation(
                .12f * jolt * Sin(clock * 13),
                .3f * jolt * Sin(clock * 16),
                .34f * jolt * Cos(clock * 18)
            ),
            Vector3.one
        );
    }

    void StartShove()
    {
        if (Audience) return;
        wrathKing = wrathQueen = null;
        foreach (Folk f in knightFolk)
            if (f.kind == FolkKing)
                wrathKing = f;
        if (wrathKing == null)
            return;
        shoveFlies = false;
        StartStory(StoryShove);
        Sound("royalMagic", .8f * cfg.realmVolume);
        Remark(ShieldReady ? "feedback.shoveShield" : "feedback.shove", 2.4f);
    }

    void TickShove(float dt)
    {
        if (!shoveFlies)
        {
            float charge = Max(.2f, cfg.shoveCharge);
            if (storyTime - dt < charge && storyTime >= charge)
                Sound("royalToss", .8f * cfg.realmVolume);
            if (storyTime < ShoveHits)
                return;
            if (DeflectShove())
                return;
            StartShoveFlight();
            return;
        }
        float span = Max(.5f, cfg.shoveTime),
            t = Sat((storyTime - ShoveHits) / span);
        Vector3 at = TossPoint(tossLength * (1 - Mathf.Pow(1 - t, 1.6f)));
        (x, y, z) = (at.x, Max(at.y, H(at.x, at.z) + .15f), at.z);
        camY = y;
        v = 0;
        grounded = false;
        dir += Delta(shoveDir + 3.1415927f - dir) * Sat(dt * 14);
        if (Whole(storyTime * 24) != Whole((storyTime - dt) * 24))
            Burst(x, y + 1, z, "kitGlowSpark", 3, .06f);
        if (t < 1)
            return;
        StartStory(StoryNone);
        SettleFigure();
        shake = Max(shake, .16f);
        Burst(x, y + .2f, z, "light", 16, .09f);
    }

    /// <summary>Waagerecht durch das Portal der Halle, über den Hof und durch das Tor.</summary>
    void StartShoveFlight()
    {
        shoveFlies = true;
        RoyalHurt(cfg.shoveDamage);
        var stops = new List<Vector3> { new Vector3(x, y + .3f, z) };
        const float high = 1;
        if (Abs(x - RealmX) < 8.4f && z < KeepZ + 7.4f)
        {
            stops.Add(new Vector3(Lerp(x, RealmX, .7f), high + .3f, Min(z + 3, KeepZ + 4)));
            stops.Add(new Vector3(RealmX, high + .1f, KeepZ + 8.6f));
        }
        if (z < 13)
            stops.Add(new Vector3(RealmX, high, 13.5f));
        stops.Add(new Vector3(RealmX, high, 19));
        stops.Add(new Vector3(RealmX, .4f, ShoveEnd));
        PlanTossPath(stops);
        shoveDir = Atan2(RealmX - x, ShoveEnd - z);
        grounded = false;
        shake = Max(shake, .2f);
        Sound("royalToss", cfg.realmVolume);
        Burst(x, y + 1, z, "kitGlowSpark", 26, .09f);
    }

    const float ShoveEnd = 26; // hier endet der Flug, vor dem Tor auf der Seite der Brücke

    /// <summary>Lage im Flug: fast waagerecht, mit den Füßen voran vom König weg.</summary>
    Quaternion ShoveTumble()
    {
        float t = Sat((storyTime - ShoveHits) / Max(.5f, cfg.shoveTime)),
            flat = Curve(Sat(t * 6)) * (1 - Curve(Sat((t - .82f) / .18f)));
        return Rotation(dir, 0, 0)
            * Quaternion.Euler(-74 * flat, 0, 14 * flat * Sin(clock * 9))
            * Quaternion.Inverse(Rotation(dir, 0, 0));
    }

    /// <summary>Hände des Königs: Der Stab wird erhoben und dann auf die Figur gestoßen.</summary>
    void ShoveHands(int s, ref Vector3 hand, ref Vector3 point)
    {
        if (story == StoryDeflect)
            return; // verblüfft lässt er den Stab sinken
        float charge = story == StoryHurl ? HurlRelease : Max(.2f, cfg.shoveCharge),
            rise = Curve(Sat(storyTime / charge * 1.6f)),
            thrust =
                Curve(Sat((storyTime - charge + .08f) / .16f))
                * (1 - Curve(Sat((storyTime - charge - .9f) * 2)));
        if (s > 0)
        {
            hand = Vector3.Lerp(hand, new Vector3(.34f, .84f, .16f), rise);
            point = Vector3.Lerp(point, new Vector3(.05f, 1, -.25f), rise);
            hand = Vector3.Lerp(hand, new Vector3(.2f, .46f, .5f), thrust);
            point = Vector3.Lerp(point, new Vector3(0, .25f, 1), thrust);
        }
        else
            hand = Vector3.Lerp(hand, new Vector3(-.34f, .42f, .34f), rise);
    }

    void DrawShove()
    {
        if (story != StoryShove || wrathKing == null)
            return;
        float charge = Max(.2f, cfg.shoveCharge);
        var violet = new Color(.72f, .35f, 1);
        var gold = new Color(1, .78f, .3f);
        Vector3 body = new Vector3(x, y + 1, z),
            rod = RodTip(wrathKing);
        float load = Curve(Sat(storyTime / charge)) * (1 - Sat((storyTime - charge - .3f) * 3));
        DrawGlow(rod, (.6f + 1.6f * load) * load, 1.5f * load, violet);
        for (int i = 0; i < 12; i++)
        {
            float turn = i * .5236f + clock * 7,
                wide = .9f * (1 - Mathf.Repeat(clock * 1.8f + i * .37f, 1));
            DrawGlow(
                rod + new Vector3(Sin(turn), Cos(turn * 1.3f), Cos(turn)) * wide,
                .22f * load,
                load,
                i % 2 == 0 ? violet : gold
            );
        }
        float bolt = (storyTime - charge) / ShoveBolt;
        if (bolt > 0 && bolt < 1)
            DrawShoveBolt(rod, body, bolt, violet, gold);
        if (!shoveFlies)
            return;
        float power = 1 - .5f * Sat((storyTime - ShoveHits) / Max(.5f, cfg.shoveTime));
        DrawGlow(body, 3.2f * power, .8f * power, violet);
        DrawGlow(body, 1.6f * power, .6f * power, gold);
        Vector3 back = -Vector3.forward;
        for (int i = 0; i < 18; i++)
        {
            // Schweif hinter der Figur
            float t = Mathf.Repeat(clock * 2 + i / 18f, 1);
            DrawGlow(
                body + back * (4.5f * t) + new Vector3(Sin(i * 2.1f), Cos(i * 1.7f), 0) * (.5f * t),
                .7f * (1 - t),
                .7f * power,
                i % 2 == 0 ? violet : gold
            );
        }
    }

    /// <summary>Kopf aus Licht mit Ringen, der vom Stab zum Ziel fliegt. Auch für den abgeprallten Stoß.</summary>
    void DrawShoveBolt(Vector3 from, Vector3 to, float t, Color a, Color b)
    {
        for (int i = 0; i < 12; i++)
        {
            float p = Sat(t - .035f * i);
            Vector3 at =
                Vector3.Lerp(from, to, p)
                + new Vector3(Sin(clock * 19 + i), Cos(clock * 17 + i), Sin(clock * 13 + 2 * i))
                    * (.025f * i);
            DrawGlow(
                at,
                (1.5f - .1f * i) * (i == 0 ? 1.3f : 1),
                1.3f - .09f * i,
                i % 2 == 0 ? a : b
            );
        }
    }
}

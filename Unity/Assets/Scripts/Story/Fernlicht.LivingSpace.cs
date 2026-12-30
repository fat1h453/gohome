using UnityEngine;

// Belebtes Universum im Zellenflug: Nebel, Galaxien, Sternenfeld, Planeten, Asteroidengürtel, Verkehr, Kometen, ein Gefecht
// und fliegende Drachen, dazu elf verschiedene Zusammenstöße. Reine Darstellung aus der Szenenuhr, ohne Zufallsaufrufe.
// Regler: Debug-Seite "Living Space".
public sealed partial class Fernlicht
{
    const int HitPlanet = 0,
        HitRock = 1,
        HitUfo = 2,
        HitStar = 3,
        HitProbe = 4,
        HitDragon = 5,
        HitComet = 6,
        HitShip = 7,
        HitWater = 8,
        HitShower = 9,
        HitConvoy = 10,
        HitKinds = 11;

    static readonly string[] SpaceTraffic = { "skyUfo", "skyCapsule", "skyProbe", "skyShip", "skyTurbine", "skyPlane" };
    readonly Drake[] spaceDrakes = new Drake[4];
    readonly Drake hitDrake = new Drake { style = StyleEmber };

    /// <summary>Lage eines Hintergrundobjekts vor (+) oder hinter (-) der Zelle. grown blendet beide Enden weich aus.</summary>
    float Drift(int i, int count, float share, float span, out float grown)
    {
        float along = Mathf.Repeat(i * span / Max(1, count) - FlightPart(courtClock) * cfg.flightLong * share, span) - .4f * span;
        grown = Smooth01(Sat((.6f * span - along) / 35)) * Smooth01(Sat((along + .4f * span) / 35));
        return along;
    }

    int SpaceCrowd(float number) => Whole(number * cfg.spaceLife * (liteGraphics ? .45f : 1));

    static Vector3 Around(float turn, float far) => new Vector3(far * Cos(turn), .72f * far * Sin(turn), 0);

    void DrawLivingSpace(Vector3 eye)
    {
        float t = courtClock;
        // Farbige Nebel, sehr groß und fern
        int clouds = SpaceCrowd(14);
        for (int i = 0; i < clouds; i++)
        {
            float z = Drift(i, clouds, .12f, 420, out float grown);
            Vector3 at = podCentre + Around(i * 2.4f, 95 + 55 * Scatter(i + 3)) + Vector3.forward * z;
            Color tint = CloudTints[i % (CloudHues - 1)];
            DrawGlow(at, 130 + 50 * Scatter(i), .3f * cfg.spaceNebula * grown, tint);
            DrawGlow(at + new Vector3(24, 16, 20), 70, .26f * cfg.spaceNebula * grown, CloudTints[(i + 2) % (CloudHues - 1)]);
        }
        // Dichtes Sternenfeld
        int stars = SpaceCrowd(150);
        for (int i = 0; i < stars; i++)
        {
            float z = Drift(i, stars, .3f, 380, out float grown),
                size = (.22f + .5f * Scatter(i + 11)) * grown;
            Vector3 at = podCentre + Around(i * 2.39996f, 50 + 90 * Scatter(i + 77)) + Vector3.forward * z;
            Bar("ionRay", at, at + Vector3.forward * (size + (mild ? 0 : 5 * Hyper)), .5f * size);
        }
        // Spiralgalaxien
        for (int g = 0; g < Mathf.Min(3, SpaceCrowd(3)); g++)
        {
            float z = Drift(g, 3, .06f, 420, out float grown);
            Vector3 heart = podCentre + Around(.9f + 2.2f * g, 120) + Vector3.forward * z;
            Quaternion lay = Quaternion.Euler(35 + 25 * g, 20 * g, 9 * t);
            DrawGlow(heart, 34, .8f * grown, new Color(1, .88f, .66f));
            for (int i = 0; i < 26; i++)
            {
                float q = i / 26f,
                    a = (i % 2) * 3.1416f + q * 5.2f;
                DrawGlow(heart + lay * new Vector3(Cos(a), Sin(a), 0) * (6 + 34 * q), 13 - 7 * q, .55f * (1 - .6f * q) * grown, Color.Lerp(new Color(1, .75f, .9f), CloudTints[(g + 1) % CloudHues], q));
            }
        }
        // Asteroidengürtel, der die Flugbahn umschließt
        int rocks = SpaceCrowd(38);
        for (int i = 0; i < rocks; i++)
        {
            float z = Drift(i, rocks, .85f, 300, out float grown),
                size = (.7f + 3 * Sq(Scatter(i + 40))) * grown;
            Vector3 at = podCentre + Around(i * 2.4f + .1f * t, 25 + 34 * Scatter(i + 21)) + Vector3.forward * z;
            ExtraPiece("skyRock", at, Quaternion.Euler(31 * t + 40 * i, 23 * t, i), Vector3.one * size);
        }
        // Verkehr in beide Richtungen
        int ships = SpaceCrowd(20);
        for (int i = 0; i < ships; i++)
        {
            bool meets = i % 2 == 0;
            float z = Drift(i, ships, meets ? 1.15f : .35f, 320, out float grown),
                size = (4 + 3.5f * Scatter(i + 8)) * grown;
            Vector3 way = new Vector3(.35f * Jitter(i + 4), .2f * Jitter(i + 6), meets ? -1 : 1).normalized,
                at = podCentre + Around(i * 2.1f + .6f, 24 + 30 * Scatter(i + 60)) + new Vector3(3 * Sin(t + i), 2 * Sin(1.3f * t + i), z);
            ExtraPiece(SpaceTraffic[i % SpaceTraffic.Length], at, Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, 25 * Sin(t * .9f + i)), Vector3.one * size);
            Color jet = i % 3 == 0 ? new Color(.4f, .9f, 1) : new Color(1, .6f, .22f);
            for (int k = 0; k < 4; k++)
                DrawGlow(at - way * (size * (.5f + .35f * k)), size * (.55f - .1f * k), .6f * grown * (1 - .22f * k), jet);
        }
        // Kometen ziehen quer durch das Bild
        for (int i = 0; i < SpaceCrowd(5); i++)
        {
            float q = Mathf.Repeat(t * (.13f + .05f * Scatter(i)) + .23f * i, 1),
                fade = Sin(q * Mathf.PI);
            Vector3 way = new Vector3(i % 2 == 0 ? 1 : -1, -.35f - .3f * Scatter(i + 2), .3f * Jitter(i)).normalized,
                at = podCentre + new Vector3(0, 34 - 12 * i, 55 + 24 * i - 50 * (i % 2)) + way * (190 * (q - .5f));
            ExtraPiece("skyMeteor", at, Quaternion.LookRotation(way), Vector3.one * (4 * fade));
            for (int k = 0; k < 9; k++)
                DrawGlow(at - way * (3.2f * k), 5.5f - .5f * k, .55f * fade * (1 - k / 9f), new Color(.55f, .9f, 1));
        }
        // Zwei Schiffe liefern sich ein Gefecht
        if (cfg.spaceLife > 0)
            for (int s = 0; s < 2; s++)
            {
                Vector3 a = podCentre + new Vector3(-46 + 92 * s, 25 - 6 * s, 62 + 14 * Sin(.8f * t + s)),
                    b = a + new Vector3(24, 6 * Sin(t), 9);
                ExtraPiece("skyUfo", a, Quaternion.Euler(0, 40 * t, 12), Vector3.one * 7);
                ExtraPiece("skyShip", b, Quaternion.Euler(0, -90, 14 * Sin(t)), Vector3.one * 9);
                float shot = Mathf.Repeat(t * 1.7f + .5f * s, 1);
                if (shot > .55f)
                    continue;
                bool fromA = Whole(t * 1.7f + .5f * s) % 2 == 0;
                Vector3 from = fromA ? a : b,
                    to = fromA ? b : a;
                Vector3 bolt = Vector3.Lerp(from, to, shot / .55f);
                Bar("ionRay", bolt, bolt + (to - from).normalized * 4, .22f);
                DrawGlow(bolt, 5, .8f, fromA ? new Color(.4f, 1, .5f) : new Color(1, .35f, .3f));
                if (shot > .42f)
                    DrawGlow(to, 12, flashes ? .8f : .2f, new Color(1, .7f, .3f));
            }
        // Drachen begleiten die Zelle
        for (int i = 0; i < Mathf.Min(spaceDrakes.Length, SpaceCrowd(4)); i++)
        {
            Drake d = spaceDrakes[i] ??= new Drake { style = StyleStorm + i, size = 1.3f + .25f * i };
            float s = i % 2 == 0 ? 1 : -1;
            d.at = podCentre + new Vector3(s * (22 + 4 * i + 4 * Sin(.5f * t + i)), -7 + 6 * i + 4 * Sin(.7f * t + 2 * i), 26 * Sin(.33f * t + 1.7f * i) + 14);
            d.dir = .3f * Cos(.33f * t + 1.7f * i);
            d.bank = .3f * Sin(.5f * t + i);
            d.flap = .75f * t + .3f * i;
            d.growl = Sat(4 * Sin(.9f * t + 2 * i) - 3);
            d.look = -.5f * s;
            DrawDrake(d);
        }
    }

    // ---------------------------------------------------------------- Zusammenstöße

    /// <summary>Geräusch des getroffenen Gegenstands, zusätzlich zur Explosion.</summary>
    void ObstacleSound(int k)
    {
        string call = (k % HitKinds) switch
        {
            HitRock => "rocketHit",
            HitUfo => "ufoHit",
            HitStar => "starBye",
            HitProbe or HitConvoy => "magnetClang",
            HitDragon => "dragonRoar",
            HitComet or HitShower => "iceShards",
            HitWater => "bigSplash",
            _ => "",
        };
        if (call != "")
            Sound(call, .9f * cfg.cellBoomGain);
        if (k % HitKinds == HitShip)
            Cue(ExtraSound.CarHorn, "carHorn", podCentre);
    }

    /// <summary>Jeder dritte Schlag und der letzte vor dem Überschallflug wird groß gefeiert.</summary>
    static bool GreatHit(int k) => k % 3 == 1;

    /// <summary>Druckwelle, Trümmer und Lichtblitz eines Aufpralls.</summary>
    void DrawImpact(int k, Vector3 spot, Vector3 outward, float since)
    {
        float power = cfg.impactShow * (GreatHit(k) ? 1.5f : 1);
        if (since < 0 || since > 1.6f || power <= 0)
            return;
        float q = since / 1.6f,
            fade = Sq(1 - q),
            bright = flashes ? 1 : .3f;
        Vector3 at = spot + outward * PodScale,
            side = Vector3.Cross(outward, Vector3.forward).normalized;
        Color hot = Color.Lerp(new Color(1, .95f, .8f), new Color(1, .35f, .1f), Sat(q * 2.2f)),
            cold = new Color(.5f, .85f, 1);
        DrawGlow(at, (9 + 26 * Mathf.Sqrt(q)) * power, 1.2f * bright * fade, hot);
        DrawGlow(at, 60 * power, .7f * bright * Sat(1 - since * 6), Color.white);
        // Zwei Ringe laufen auseinander, einer quer und einer längs zur Flugbahn
        float wide = (3 + 34 * (1 - Sq(1 - q))) * power;
        for (int i = 0; i < 30; i++)
        {
            float a = i * .20944f;
            DrawGlow(at + (Vector3.forward * Cos(a) + side * Sin(a)) * wide, 4.2f + 3 * q, .75f * fade, cold);
            if (i % 2 == 0)
                DrawGlow(at + (outward * Cos(a) + side * Sin(a)) * (.75f * wide), 4, .6f * fade, hot);
        }
        // Glühende Splitter mit Schweif
        int bits = liteGraphics ? 10 : 24;
        for (int i = 0; i < bits; i++)
        {
            Vector3 way = (outward * .5f + new Vector3(Jitter(k * 7 + i), Jitter(k * 5 + i + 50), Jitter(k * 3 + i + 90))).normalized;
            float pace = (12 + 26 * Scatter(i + k)) * power;
            Vector3 bit = at + way * (pace * since);
            ExtraPiece(i % 3 == 0 ? "iceShard" : "skyRock", bit, Quaternion.Euler(400 * since * Jitter(i), 60 * i, 500 * since), Vector3.one * ((.25f + .6f * Scatter(i + 9)) * (1 - q)));
            DrawGlow(bit, 1.6f * (1 - q), .8f * fade, hot);
        }
    }

    void DrawObstacle(int k, Vector3 spot, Vector3 outward, float since)
    {
        float after = Max(0, since),
            before = Max(0, -since),
            size = cfg.obstacleSize * (.85f + .45f * Scatter(k + 20));
        // Bewegliche Hindernisse kreuzen die Bahn und treffen genau im richtigen Augenblick
        Vector3 cross = Vector3.Cross(outward, Vector3.forward).normalized,
            comes = (outward * .75f + cross * (k % 2 == 0 ? .7f : -.7f) + Vector3.forward * .5f) * (Min(before, 6) * 17),
            flung = outward * (15 * after) + Vector3.forward * (7 * after);
        switch (k % HitKinds)
        {
            case HitPlanet:
            {
                float r = 11 * size;
                Vector3 at = spot + outward * (PodScale + r);
                ExtraPiece("passingOrb", at, Quaternion.Euler(12, 30 * k + 9 * clock, 8), Vector3.one * r);
                DrawGlow(at, 3.1f * r, .35f, new Color(1, .6f, .3f));
                Belt(at, 1.7f * r, 26, .5f * size);
                break;
            }
            case HitRock:
            {
                // Ein Brocken zerspringt in viele
                Vector3 at = spot + outward * (PodScale + 3 * size) + comes * .35f;
                if (after <= 0)
                    ExtraPiece("skyRock", at, Quaternion.Euler(clock * 50, clock * 71, k), Vector3.one * (3.6f * size));
                for (int i = 0; i < 14; i++)
                {
                    float a = i * .9f + k;
                    Vector3 bit = at + new Vector3(Cos(a), Sin(a * 1.7f), Sin(a)) * ((after > 0 ? .8f + 17 * after : 5 + Scatter(i)) * size) + flung * .5f;
                    ExtraPiece("skyRock", bit, Quaternion.Euler(90 * a, clock * 90, 0), Vector3.one * ((.6f + 1.1f * Scatter(i + k)) * size));
                }
                break;
            }
            case HitUfo:
            {
                Vector3 at = spot + outward * (PodScale + 2.4f * size) + comes + flung;
                ExtraPiece("skyUfo", at, Quaternion.Euler(420 * after, 160 * clock, 14 + 300 * after), Vector3.one * (8 * size));
                DrawGlow(at + Vector3.down * 2 * size, 9 * size, .7f, new Color(.4f, 1, .55f));
                break;
            }
            case HitStar:
            {
                Vector3 at = spot + outward * (PodScale + 3.2f * size + 9 * after);
                ExtraPiece("skyStar", at, Quaternion.Euler(0, 180, 20 * Sin(clock * 3) + 500 * after), Vector3.one * (3.6f * size));
                DrawGlow(at, 20 * size, .8f, new Color(1, .8f, .3f));
                for (int i = 0; i < 10; i++)
                    DrawGlow(at + (cross * Cos(i * .628f + clock) + outward * Sin(i * .628f + clock)) * ((5 + 14 * after) * size), 3, .6f, new Color(1, .65f, .2f));
                break;
            }
            case HitProbe:
            {
                Vector3 at = spot + outward * (PodScale + 2 * size) + comes * .5f;
                if (after <= 0)
                    ExtraPiece("skyProbe", at, Quaternion.Euler(20, 40 * clock, 10), Vector3.one * (7 * size));
                else
                    for (int i = 0; i < 7; i++) // sie bricht in Einzelteile
                        ExtraPiece(
                            i == 0 ? "skyProbe" : i % 2 == 0 ? "skyTurbine" : "skyFragment",
                            at + flung + new Vector3(Jitter(i + k), Jitter(i + 20), Jitter(i + 40)) * (16 * after),
                            Quaternion.Euler(300 * after + 50 * i, 420 * after, 70 * i),
                            Vector3.one * ((i == 0 ? 5 : 2.2f) * size)
                        );
                break;
            }
            case HitDragon:
            {
                // Die Zelle prallt gegen einen dösenden Drachen, der empört davonwirbelt
                Drake d = hitDrake;
                d.at = spot + outward * (PodScale + 3.4f * size) + comes * .8f + flung;
                d.dir = Atan2(-comes.x, -comes.z - .01f) + 5 * after;
                d.bank = 6 * after;
                d.pitch = 2 * Sin(4 * after);
                d.flap = clock * (after > 0 ? 2.6f : .8f);
                d.growl = Sat(after * 8);
                d.size = 1.5f * size;
                DrawDrake(d);
                break;
            }
            case HitComet:
            {
                Vector3 at = spot + outward * (PodScale + 2.2f * size) + comes * 1.4f + flung * .4f,
                    tail = (comes + outward * .01f).normalized;
                if (after <= 0)
                    ExtraPiece("skyMeteor", at, Quaternion.LookRotation(-tail), Vector3.one * (6 * size));
                for (int i = 0; i < 16; i++)
                    if (after <= 0)
                        DrawGlow(at + tail * (2.1f * i), (8 - .4f * i) * size, .6f * (1 - i / 16f), new Color(.45f, .85f, 1));
                    else
                        ExtraPiece("iceShard", at + new Vector3(Jitter(i), Jitter(i + 16), Jitter(i + 32)) * (22 * after), Quaternion.Euler(70 * i, 300 * after, 0), Vector3.one * (1.5f * size));
                break;
            }
            case HitWater:
            {
                float r = 9 * size;
                Vector3 at = spot + outward * (PodScale + r);
                // Der Wasserplanet wabbelt nach dem Aufprall, Fontänen steigen auf
                float wave = .16f * Mathf.Exp(-2 * after) * Sin(13 * after);
                ExtraPiece("seaGlobe", at, Quaternion.Euler(0, 12 * clock, 9), new Vector3(1 + wave, 1 - wave, 1 + wave) * r);
                ExtraPiece("seaIsles", at, Quaternion.Euler(0, 12 * clock, 9), new Vector3(1 + wave, 1 - wave, 1 + wave) * r);
                DrawGlow(at, 3 * r, .4f, new Color(.3f, .8f, 1));
                for (int i = 0; i < 22 && after > 0 && after < 2; i++)
                {
                    Vector3 jet = (-outward + 1.1f * (cross * Cos(i * 2.4f) + Vector3.forward * Sin(i * 2.4f)) * Scatter(i)).normalized;
                    DrawGlow(spot + outward * PodScale + jet * ((9 + 12 * Scatter(i + 5)) * after), 2.4f, .8f * (1 - .5f * after), new Color(.5f, .9f, 1));
                }
                break;
            }
            case HitShower:
                for (int i = 0; i < 26; i++)
                {
                    float a = i * 2.4f,
                        r = 1 + 6 * Scatter(i + k);
                    Vector3 at =
                        spot
                        + outward * (PodScale + 2 + 12 * after)
                        + new Vector3(Cos(a) * r, Sin(a) * r, 9 * (Scatter(i) - .5f)) * (1 + 3 * after)
                        + new Vector3(-16, 11, 0) * (Mathf.Repeat(clock * .7f + i * .13f, 1) - .5f);
                    ExtraPiece("skyStar", at, Quaternion.Euler(0, 180, 200 * clock + 40 * i), Vector3.one * (.6f * size));
                    Bar("ionRay", at, at + new Vector3(4.6f, -3.1f, 0), .08f);
                    DrawGlow(at, 2.2f, .55f, new Color(1, .85f, .45f));
                }
                break;
            case HitConvoy:
                // Kapseln stehen wie Kegel im Raum und fliegen auseinander
                for (int i = 0; i < 6; i++)
                {
                    int row = i < 1 ? 0 : i < 3 ? 1 : 2;
                    float place = i - (row == 0 ? 0 : row == 1 ? 1.5f : 4);
                    Vector3 at = spot + outward * (PodScale + (2 + 3.4f * row) * size) + cross * (3.6f * place * size);
                    at += (outward + cross * (.7f * place) + Vector3.forward * Jitter(i)) * (16 * Max(0, after - .06f * row));
                    float spin = 420 * Max(0, after - .06f * row);
                    ExtraPiece("skyCapsule", at, Quaternion.Euler(-90 + spin, 60 * i, spin), Vector3.one * (4.6f * size));
                    DrawGlow(at, 3, .5f, new Color(1, .5f, .16f));
                }
                break;
            default:
            {
                Vector3 at = spot + outward * (PodScale + 2.4f * size) + comes + flung;
                ExtraPiece("skyShip", at, Quaternion.Euler(8, 180 + 24 * Scatter(k) + 260 * after, 14 + 340 * after), Vector3.one * (2 * size));
                DrawGlow(at + Vector3.forward * 5 * size, 5, .9f, new Color(1, .5f, .16f));
                break;
            }
        }
        DrawImpact(k, spot, outward, since);
    }

    /// <summary>Ring aus Eis und Gestein um einen Planeten.</summary>
    void Belt(Vector3 at, float wide, int count, float size)
    {
        Quaternion lay = Quaternion.Euler(22, 0, 17);
        for (int i = 0; i < count; i++)
        {
            float a = i * 6.2832f / count + .25f * clock;
            ExtraPiece("skyRock", at + lay * new Vector3(Cos(a), 0, Sin(a)) * (wide * (1 + .1f * Jitter(i))), Quaternion.Euler(50 * i, 40 * clock, 0), Vector3.one * (size * (.6f + Scatter(i))));
        }
    }
}

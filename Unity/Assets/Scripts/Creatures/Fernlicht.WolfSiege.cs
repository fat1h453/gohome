using UnityEngine;

// Solange der Inuit wach vor seinem Iglu steht, greifen ihn die Wölfe an und er wehrt sie ab (Fernlicht.Guard.cs). Sie
// kommen aus einem Bogen vor dem Iglu heran, umkreisen ihn und schnappen nach ihm. Besiegte Wölfe kehren nach siegeBack
// Sekunden zurück, so geht der Kampf ohne Ende weiter. Kommt die Figur einem Wolf zu nahe, gilt sie als Beute.
// Regler: Debug-Seite "Inuit".
public sealed partial class Fernlicht
{
    /// <summary>Dieser Wolf gehört zu denen, die das Iglu belagern.</summary>
    bool SiegeWolf(Animal e)
    {
        if (e.kind != KindWolf || cfg.guardEnabled < .5f)
            return false;
        int place = SiegeSlot(e);
        return place >= 0 && place < Whole(cfg.siegeCount);
    }

    /// <summary>Platz des Wolfs im Rudel. Zuerst kommt der, der am Iglu zu Hause ist.</summary>
    int SiegeSlot(Animal e)
    {
        if (creatures.Count > 9 && e == creatures[9])
            return 0;
        int place = 1;
        for (int i = 0; i < creatures.Count; i++)
        {
            if (i == 9 || creatures[i].kind != KindWolf)
                continue;
            if (creatures[i] == e)
                return place;
            place++;
        }
        return -1;
    }

    /// <summary>Der Wolf kämpft gerade gegen den Inuit und beachtet die Figur nicht.</summary>
    bool Besieges(Animal e, float distance) =>
        InuitHome && SiegeWolf(e) && !Peaceful(e) && !(distance < cfg.siegeTurn && e.flash <= 0 && invul < 1.53f) && e.hunt <= 0;

    /// <summary>Richtung vom Inuit weg vom Iglu, dort hat er freie Sicht.</summary>
    float SiegeFront => Atan2(nx - IglooX, nz - IglooZ);

    Vector2 SiegeSpot(int place, float far)
    {
        // Mitte, links, rechts, weiter links ...
        float side = place == 0 ? 0 : (place % 2 == 0 ? 1 : -1) * ((place + 1) / 2),
            turn = SiegeFront + .62f * side + .34f * Sin(clock * .55f + place * 2.1f);
        return new Vector2(nx + Sin(turn) * far, nz + Cos(turn) * far);
    }

    /// <summary>Heran an den Ring, dort umherschleichen, ab und zu vorstoßen und wieder zurückweichen.</summary>
    void Siege(int index, Animal e, Species species, ref float tx, ref float tz, ref float speed, float dt)
    {
        int place = SiegeSlot(e);
        float far = Dist(nx - e.x, nz - e.z),
            beat = Mathf.Repeat(clock + 1.7f * place, Max(1, cfg.siegeEvery)),
            ring = beat < 1.1f ? 1.5f : cfg.siegeRing;
        Vector2 goal = SiegeSpot(place, ring);
        (tx, tz) = (goal.x, goal.y);
        float left = Dist(tx - e.x, tz - e.z);
        speed = Min(cfg.siegePace, left * 2.5f);
        // Hängt er an einem Hindernis fest, gräbt er sich ein und kommt an einer freien Stelle wieder heraus
        e.siegeLag = left > 2 && e.pace < .25f && e.flash <= 0 ? e.siegeLag + dt : 0;
        if (e.siegeLag > 1.5f)
        {
            e.siegeLag = 0;
            e.health = 0;
            e.wind = e.recovery = 0;
            e.death = BurrowSeconds;
            e.respawn = BurrowSeconds + RiseSeconds + .1f;
            speed = 0;
            return;
        }
        if (left < .5f)
        {
            // Am Platz schaut er den Inuit an
            (tx, tz) = (nx, nz);
            speed = 0;
        }
        if (e.wind <= 0 && far < 2.6f && beat < 1.1f && e.timer <= 0)
        {
            e.wind = e.windSpan = species.windup;
            e.timer = 1.2f;
            SoundAt(clips.ContainsKey(e.id + "Atk") ? e.id + "Atk" : e.id, .5f, e.x, e.y + 1, e.z);
            Burst(e.x, e.y + .2f, e.z, "flake", 6, .08f);
        }
    }

    /// <summary>Ein besiegter Wolf taucht am Rand des Bogens wieder auf. Liefert false, wenn dort kein Platz ist.</summary>
    bool PlaceSiege(Animal e)
    {
        if (!InuitHome || !SiegeWolf(e))
            return false;
        int place = SiegeSlot(e);
        for (int i = 0; i < 24; i++)
        {
            float turn = SiegeFront + Random.Range(-1.1f, 1.1f),
                far = cfg.siegeFrom * Random.Range(.8f, 1.15f),
                a = nx + Sin(turn) * far,
                c = nz + Cos(turn) * far;
            if (Zone(a, c) != BiomeSnow || Edge(a, c) > -4 || D(a, c) < 5 || !SiegeWay(a, c))
                continue;
            e.x = a;
            e.z = c;
            e.dir = Atan2(nx - a, nz - c);
            return true;
        }
        return false;
    }

    /// <summary>Freier, nicht zu steiler Weg vom Punkt bis zum Inuit.</summary>
    bool SiegeWay(float a, float c)
    {
        float last = H(a, c);
        for (int j = 1; j <= 12; j++)
        {
            float q = j / 12f * .85f,
                high = H(Lerp(a, nx, q), Lerp(c, nz, q));
            if (Abs(high - last) > 1.2f)
                return false;
            last = high;
        }
        float eye = H(nx, nz) + 1.3f,
            dx = (a - nx) * .9f,
            dz = (c - nz) * .9f;
        return Segment(nx + dx * .12f, eye, nz + dz * .12f, dx * .88f, H(a, c) + 1 - eye, dz * .88f, .1f, false) > .95f;
    }
}

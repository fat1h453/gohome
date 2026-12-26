using UnityEngine;

// Ausrüstung der Bären: Chromschuhe des Braunbären, Chrom-Schlagringe des Eisbären und deren Feuer.
// Ein Prankenhieb des Eisbären setzt die Spielfigur kurz in Brand. Werte: Debug-Menü, Seite Animals.
public sealed partial class Fernlicht
{
    bool renderingChrome = false; // gerade wird ein verchromtes Teil gezeichnet, siehe Put
    Vector3 limbKnee; // unteres Gelenk des zuletzt gezeichneten Beins, siehe Limb
    float limbTilt; // Neigung seines Unterteils
    float burnLeft = 0; // Restzeit des Feuers an der Spielfigur (s)
    float burnRate = 0; // Lebensverlust pro Sekunde
    float burnSpark = 0; // Zeit bis zur nächsten Flamme

    /// <summary>
    /// Zieht dem zuletzt mit Limb gezeichneten Bein ein verchromtes Teil über. size vergrößert es um die Pfotenmitte.
    /// </summary>
    void Wear(string id, float side, float size)
    {
        Matrix4x4 before = parent;
        parent = before * PawMatrix(side);
        Vector3 shift = BearPawCentre * (1 - size);
        renderingChrome = true;
        Put(id, shift.x, shift.y, shift.z, 0, 0, 0, size, size, size, true);
        renderingChrome = false;
        parent = before;
    }

    Matrix4x4 PawMatrix(float side) =>
        Matrix4x4.TRS(limbKnee, Rotation(0, limbTilt, 0), new Vector3(side, 1, 1));

    /// <summary>
    /// Vier Flammen auf dem Schlagring. Sie züngeln immer, lodern beim Ausholen auf und schlagen beim Hieb nach hinten.
    /// </summary>
    void KnuckleFlames(Animal e, Pose p, float side)
    {
        float blaze = cfg.bearFlameSize * (1 - p.fallen) * FlameGlow();
        if (blaze <= .01f)
            return;
        Matrix4x4 paw = parent * PawMatrix(side);
        creatureRendering = false;
        for (int i = 0; i < knuckleFlamesAt.Length; i++)
        {
            // Die Wurzeln wandern mit der Größe des Schlagrings
            Vector3 root = paw.MultiplyPoint3x4(
                BearPawCentre + (knuckleFlamesAt[i] - BearPawCentre) * cfg.bearKnuckleSize
            );
            float outer = i - 1.5f;
            float beat = clock * 23 + i * 2.1f + side;
            float high =
                blaze
                * (.22f - .03f * Abs(outer) + .38f * p.charge + .5f * p.strike)
                * (1 + .2f * Sin(beat) + .1f * Sin(beat * 2.7f));
            float wide = blaze * (.13f + .14f * p.charge + .18f * p.strike);
            Put(
                "knuckleFlame",
                root.x,
                root.y,
                root.z,
                e.dir,
                -1.1f * p.strike - .3f * p.pace + .12f * Sin(beat * .8f),
                .12f * outer + .1f * Sin(beat * 1.3f),
                wide,
                high,
                wide,
                false
            );
        }
        creatureRendering = true;
    }

    /// <summary>Feuerstoß vor dem Eisbären, wenn die Pranke niedergeht.</summary>
    void FlamePunch(Animal e)
    {
        SoundAt("flameFist", .7f, e.x, e.y + 1.2f, e.z);
        for (int i = 0; i < 3; i++)
            Burst(
                e.x + Sin(e.dir) * (1.5f + i * .4f),
                e.y + 1.25f - i * .2f,
                e.z + Cos(e.dir) * (1.5f + i * .4f),
                i == 1 ? "ember" : "flame",
                4,
                .12f + i * .03f
            );
    }

    /// <summary>Setzt die Spielfigur in Brand. Der Feuerschaden verteilt sich auf die Brenndauer.</summary>
    void Ignite(Animal e, float nightLevel)
    {
        if (cfg.bearFlameDamage <= 0 || cfg.damage <= 0)
            return;
        burnLeft = Max(.1f, cfg.bearBurnTime);
        burnRate =
            cfg.bearFlameDamage * cfg.damage * DamageFactor(AnimalConfig(e), nightLevel) / burnLeft;
        burnSpark = 0;
        Sound("burn", .36f);
    }

    /// <summary>Feuer an der Spielfigur. Wasser löscht es sofort.</summary>
    void TickBurn(float dt)
    {
        if (burnLeft <= 0)
            return;
        if (y < -.7f)
        {
            burnLeft = 0;
            Burst(x, y + .8f, z, "flake", 6, .08f);
            return;
        }
        life -= burnRate * Min(dt, burnLeft);
        burnLeft -= dt;
        burnSpark -= dt;
        if (burnSpark <= 0)
        {
            burnSpark = .11f;
            Burst(x + Rand(-.2f, .2f), y + Rand(.5f, 1.3f), z + Rand(-.2f, .2f), "flame", 1, .09f);
        }
        if (life > 0)
            return;
        burnLeft = 0;
        BeginDeath();
    }

    /// <summary>Löscht Feuer und Raketen, zum Beispiel beim Tod und beim Erscheinen an einem neuen Ort.</summary>
    void ClearHazards()
    {
        burnLeft = 0;
        rockets.Clear();
        ClearBubbles();
    }
}

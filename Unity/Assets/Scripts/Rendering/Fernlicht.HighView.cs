using UnityEngine;

// Sicht aus großer Höhe. Beim Flug mit Drache oder Libelle liegt die ganze Insel im Bild. Die Sichtweiten am Boden gelten
// waagerecht und die Sichtprüfung kennt keine Neigung. Von oben sprangen deshalb Dinge ins Bild. Hier zählt der räumliche
// Abstand, die Prüfung folgt der echten Kamera, und am Rand der Sichtweite wachsen die Objekte weich heran.
public sealed partial class Fernlicht
{
    const float LandReach = 440; // die ganze Insel

    /// <summary>Gilt bis zum Ende des Übergangs nach der Landung. Dann verdeckt der Nebel den Rückfall wieder.</summary>
    bool Aloft => !InRealm && dragonView > 0 && cfg.flightStable > .5f;

    int flightNumber = 1; // zählt die Flüge, siehe AddFromAbove
    bool wasAloft;

    Vector3 sightAt, sightAhead, sightRight, sightUp; // Kamera des laufenden Bilds
    float sightWide, sightTall;

    void AimSight()
    {
        if (wasAloft && !Aloft)
            flightNumber++;
        wasAloft = Aloft;
        Transform eye = viewCamera.transform;
        (sightAt, sightAhead, sightRight, sightUp) = (eye.position, eye.forward, eye.right, eye.up);
        sightTall = Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
        sightWide = viewWidth;
    }

    /// <summary>Kugel mit dem Halbmesser room gegen den Sichtkegel. Eher zu viel als zu wenig.</summary>
    bool InSight(float a, float b, float c, float room)
    {
        Vector3 to = new Vector3(a, b, c) - sightAt;
        float ahead = Vector3.Dot(to, sightAhead);
        return ahead > -room
            && Abs(Vector3.Dot(to, sightRight)) < Max(0, ahead) * sightWide + room * (1 + sightWide)
            && Abs(Vector3.Dot(to, sightUp)) < Max(0, ahead) * sightTall + room * (1 + sightTall);
    }

    /// <summary>Größe am Rand der Sichtweite: außen 0, innerhalb des Saums weich bis 1.</summary>
    float GrowIn(float distance, float range) =>
        Smooth01(Sat((range - distance) / Max(.01f, range * cfg.flightSeam)));

    float SightTo(float a, float b, float c) =>
        Vector3.Distance(new Vector3(a, b, c), sightAt);

    void AddFromAbove(Thing thing)
    {
        bool grass = thing.id[0] == 'g',
            high = thing.id == "cloud" || thing.id == "peak";
        float range = high ? LandReach
            : grass ? Reach(cfg.flightGrass, 60)
            : Reach(cfg.flightSight, 200);
        float distance = SightTo(thing.x, thing.y, thing.z);
        if (distance >= range || !InSight(thing.x, thing.y, thing.z, (high ? 24 : 11) * Max(1, thing.s)))
            return;
        float grown = high ? 1 : GrowIn(distance, range);
        if (grown <= .01f)
            return;
        if (!ReferenceEquals(thing.batchId, thing.id))
        {
            thing.batch = BatchOf(thing.id);
            thing.batchId = thing.id;
        }
        Batch batch = thing.batch;
        if (!batch.mesh)
            return;
        // Im Flug gilt eine eigene, weite Grenze. Einmal volle Stufe bleibt bis zur Landung voll, so springt nichts hin und her
        if (distance <= Reach(cfg.flightDetail, LiteFlightDetail))
            thing.fineFlight = flightNumber;
        if (batch.far != null && thing.fineFlight != flightNumber)
            batch = batch.far;
        batch.visibleAt[batch.visible++] = Matrix4x4.TRS(
            new Vector3(thing.x, thing.y, thing.z),
            Rotation(thing.a, 0, 0),
            Vector3.one * (thing.s * grown * ModelSize(batch.group))
        );
        if (batch.visible == BatchSize)
            FlushVisible(batch);
    }

    void DrawDecorFromAbove()
    {
        float range = Reach(cfg.flightDecor, 110);
        foreach (DecorItem item in decor)
        {
            float distance = SightTo(item.x, item.y, item.z);
            if (distance >= range || !InSight(item.x, item.y, item.z, 5 * Max(1, item.size)))
                continue;
            float size = item.size;
            item.size *= GrowIn(distance, range);
            if (item.size > .01f)
                DrawDecorItem(item);
            item.size = size;
        }
    }

    float skyFree; // 1 = die Kamera folgt frei durch die Luft, siehe CameraPose

    /// <summary>
    /// Am Drachen und an der Libelle rissen Bäume, Burgzinnen und Masten die Kamera heran. Solange der Flug dauert, gilt nur
    /// der Abstand zum Boden. Beim Absetzen kehrt die übliche Prüfung weich zurück.
    /// </summary>
    void TickSkyFree()
    {
        bool flies = DragonHolds && cfg.flyCamFree > .5f;
        float dt = Mathf.Clamp(clock - lastCameraTime, 0, .1f);
        skyFree = Mathf.MoveTowards(skyFree, flies ? 1 : 0, dt / Max(.05f, cfg.flyCamBlend));
    }
}

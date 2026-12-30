using UnityEngine;

// Neue Antenne: Der Jeti verliert sie, wenn der Gorilla mit den Eisarmen ihn besiegt. Aufgehoben ersetzt sie die kaputte
// Antenne am Rucksack. Ihre LED blinkt, bis der Drache die Figur abholt, sendet Funkwellen aus und schickt Lichtsignale in den Himmel. Nach einigen
// Minuten hört das der Erddrache, siehe Creatures/Fernlicht.Dragon.cs. Regler: Debug-Seite "Antenna and Dragon".
public sealed partial class Fernlicht
{
    const float BeaconHeight = .487f; // LED über dem Fuß der Antenne (m), passend zu Blender

    bool antennaOwned;
    bool antennaDropped;
    Vector3 antennaDrop;
    Vector3 antennaFrom;
    float antennaDropClock;
    float dragonWait = -1; // Sekunden, bis der Drache kommt, -1 = noch nicht ausgelost
    float beaconPing; // Zeit bis zum nächsten Funkton
    float beaconSky; // Zeit bis zum nächsten Lichtsignal
    Vector3 beaconAt; // LED in der Welt, aus dem letzten Bild

    void ResetAntenna()
    {
        antennaOwned = antennaDropped = false;
        dragonWait = -1;
        beaconPing = beaconSky = 1;
    }

    void DropAntenna(Animal yeti)
    {
        if (mastBroken || antennaOwned)
            return;
        ShedAntenna(new Vector3(yeti.x, yeti.y, yeti.z), yeti);
        Remark("feedback.yeti", 3);
    }

    /// <summary>Lässt eine Antenne neben den Jeti fallen. Es liegt immer nur eine in der Welt, eine ältere verschwindet.</summary>
    void ShedAntenna(Vector3 at, Animal yeti)
    {
        if (mastBroken) return;
        if (antennaDropped)
            Burst(antennaDrop.x, antennaDrop.y + .6f, antennaDrop.z, "kitGlowFlake", 16, .08f);
        (yeti.x, yeti.y, yeti.z) = (at.x, at.y, at.z);
        antennaDropped = true;
        antennaFrom = at + Vector3.up * 2;
        antennaDrop = LootPlace(yeti);
        antennaDropClock = clock;
        Sound("reward", .5f);
        Burst(at.x, at.y + 2, at.z, "light", 20, .1f);
    }

    void TakeAntenna()
    {
        StartStow("antenna", antennaDrop + Vector3.up * cfg.lootHeight);
        antennaOwned = true;
        antennaDropped = false;
        dragonWait = -1;
        Sound("take", .7f);
        Sound("antennaPing", .6f);
        Remark("feedback.antenna", 3.6f);
    }

    /// <summary>Die neue Antenne sitzt am Rucksack.</summary>
    bool AntennaWorn => antennaOwned && !Stowing("antenna");

    /// <summary>
    /// Sie sendet: Funkton, Licht und Wellen. Sobald der Drache die Figur abholt, verstummt sie, auch nach der Rückkehr.
    /// Nur wenn er laut Debug-Menü wiederkommen soll, sendet sie zu Hause erneut.
    /// </summary>
    bool AntennaSends =>
        AntennaWorn
        && !InRealm
        && dragonAct < DragonGrabs
        && (RadioReady || !mastBroken && !greenDragonLost && (!realmVisited || cfg.dragonAgain >= .5f));

    /// <summary>Helligkeit der LED: zwei kurze Blitze, dann eine Pause.</summary>
    float BeaconLight()
    {
        float beat = Mathf.Repeat(clock * cfg.antennaBlink, 1);
        float light = Max(0, 1 - Abs(beat - .08f) * 16) + Max(0, 1 - Abs(beat - .26f) * 16);
        return flashes ? light : .35f + .4f * light;
    }

    /// <summary>Funkton, Lichtsignale und die Wartezeit bis zum Drachen. Läuft aus TickDrops.</summary>
    void TickAntenna(float dt)
    {
        if (antennaDropped && Touches(antennaDrop, antennaDropClock))
            TakeAntenna();
        if (!AntennaSends || state != StatePlaying)
            return;
        beaconPing -= dt;
        if (beaconPing <= 0)
        {
            beaconPing = Max(1, cfg.antennaPingEvery);
            if (cfg.antennaVolume > 0)
                Sound("antennaPing", .28f * cfg.antennaVolume);
        }
        beaconSky -= dt;
        if (beaconSky <= 0 && cfg.antennaSkyEvery > 0)
        {
            beaconSky = cfg.antennaSkyEvery;
            SendSkySpark(beaconAt, cfg.starSkyHeight * 1.2f, "kitGlowBeacon", cfg.antennaSkySize);
        }
        if (RadioReady) { AwaitFly(dt); return; }
        if (realmVisited && cfg.dragonAgain < .5f || DragonBusy)
            return;
        if (dragonWait < 0)
            dragonWait =
                60
                * Random.Range(
                    Min(cfg.dragonWaitMin, cfg.dragonWaitMax),
                    Max(cfg.dragonWaitMin, cfg.dragonWaitMax)
                );
        dragonWait = Max(0, dragonWait - dt);
        if (dragonWait <= 0 && DragonMayCome())
            CallDragon();
    }

    /// <summary>Antenne am Rucksack, alt oder neu. Der Bezugspunkt ist das Rückengerät, siehe DrawGear.</summary>
    void DrawMast(float width, float swing)
    {
        if (characterEditorOpen)
            return; // sie wird erst im Spiel verraten
        float tilt = -.1f - mastSwing * cfg.antennaWobble,
            side = -.05f + swing * .06f;
        if (!AntennaWorn)
        {
            Part("newGearMast", .092f * width, .622f, -.36f, tilt, side);
            return;
        }
        Matrix4x4 pack = parent;
        parent =
            pack
            * Matrix4x4.TRS(
                new Vector3(.092f * width, .622f, -.36f),
                Rotation(0, tilt * .8f, side),
                Vector3.one
            );
        Put("kitMastNew", 0, 0, 0, 0, 0, 0, 1, 1, 1, true);
        if (AntennaSends)
        {
            float size = .015f + .010f * BeaconLight();
            Put("kitGlowBeacon", 0, BeaconHeight, 0, 0, 0, 0, size, size, size, true);
        }
        beaconAt = parent.MultiplyPoint3x4(new Vector3(0, BeaconHeight, 0));
        parent = pack;
    }

    /// <summary>Funkwellen um die LED: Ringe, die nach außen und oben laufen und dabei dünner werden.</summary>
    void DrawBeaconWaves()
    {
        if (antennaDropped)
        {
            Vector3 at = Hover(
                Falling(antennaFrom, antennaDrop, antennaDropClock),
                antennaDropClock,
                out float turn,
                out float sway,
                out float settled
            );
            Put("kitMastNew", at.x, at.y, at.z, turn, .25f + sway, sway, 1.9f, 1.9f, 1.9f, false);
            Vector3 tip =
                at + Rotation(turn, .25f + sway, sway) * (Vector3.up * (BeaconHeight * 1.9f));
            Obj("kitGlowBeacon", tip.x, tip.y, tip.z, turn, .03f + .03f * BeaconLight());
            LootGlow(antennaDrop, at + Vector3.up * .5f, "light");
        }
        if (!AntennaSends || characterEditorOpen || cfg.antennaWave <= .01f)
            return;
        for (int i = 0; i < 4; i++)
        {
            float t = Mathf.Repeat(clock * .55f + i * .25f, 1),
                wide = (.05f + .95f * t) * cfg.antennaWave,
                thin = Sat(t * 8) * (1 - t);
            Put(
                "kitGlowWave",
                beaconAt.x,
                beaconAt.y + .55f * t * cfg.antennaWave,
                beaconAt.z,
                clock,
                .12f * Sin(clock + i),
                0,
                wide,
                thin * 1.4f,
                wide,
                false
            );
        }
        DrawGlow(
            beaconAt,
            .28f + .5f * BeaconLight(),
            .25f + .8f * BeaconLight(),
            new Color(1, .35f, .22f)
        );
    }
}

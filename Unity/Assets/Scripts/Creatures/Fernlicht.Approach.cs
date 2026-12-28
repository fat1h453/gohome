using UnityEngine;

// Ankunft von Drache und Roboterlibelle: Beben beim Anflug, Fluglage der Libelle und die Fäuste im Ritteruniversum.
public sealed partial class Fernlicht
{
    float quakeTime; // Sekunden seit dem Auftauchen
    float rotorPace; // geglättetes Tempo der Libelle (m/s)
    float rotorPush; // geglättete Beschleunigung (m/s²)
    bool arrivedInRealm;

    /// <summary>Die Karte bebt, wenn der Drache zum Abholen erscheint, und noch einmal kurz vor dem Zugriff.</summary>
    void TickQuake(float dt)
    {
        if (dragonAct != DragonComes || flyActive && cfg.quakeFly < .5f)
            return;
        quakeTime += dt;
        float span = flyActive ? cfg.flyApproach : Max(1.5f, cfg.dragonComeTime),
            first = Sat(1 - quakeTime / Max(.05f, cfg.quakeTime)),
            last = Sat(1 - (span - quakeTime) / Max(.05f, cfg.quakeTime * .5f)) * .7f;
        shake = Max(shake, cfg.quakePower * Max(first, last));
        if (Whole(quakeTime * 9) == Whole((quakeTime - dt) * 9) || Max(first, last) <= .05f)
            return;
        // Aufgewirbelter Boden rund um die Figur
        float turn = Rand(0, 6.283f),
            far = Rand(1.5f, 6);
        float a = x + Sin(turn) * far,
            c = z + Cos(turn) * far;
        Burst(a, H(a, c) + .1f, c, "leaf", 3, .09f);
    }

    /// <summary>
    /// Fluglage wie bei einem Hubschrauber: Beim Beschleunigen senkt sich die Nase, beim Bremsen hebt sie sich, in der
    /// Kurve legt sich der Rumpf hinein. Steigen und Sinken ändern die Neigung nicht.
    /// </summary>
    void SteerRotor(float flat, Vector3 move, float dt)
    {
        float pace = flat / dt,
            before = rotorPace;
        rotorPace = Lerp(rotorPace, pace, dt * 4);
        rotorPush = Lerp(rotorPush, (rotorPace - before) / dt, dt * 3);
        float turn = flat > .0005f && pace > .4f ? Delta(Atan2(move.x, move.z) - dragonDir) : 0;
        dragonDir += turn * Sat(dt * cfg.flyTurn);
        float cruise = Sat(rotorPace / Max(1, cfg.flyVelocity)),
            nose = cfg.flyNose * cruise + cfg.flyFlare * Mathf.Clamp(rotorPush / Max(1, cfg.flyAccel), -1, 1);
        dragonPitch = Lerp(dragonPitch, nose * Mathf.Deg2Rad, dt * cfg.flySettle);
        float limit = cfg.flyBank * Mathf.Deg2Rad;
        dragonBank = Lerp(dragonBank, Mathf.Clamp(-turn * 2.2f, -1, 1) * limit * Sat(cruise * 1.5f), dt * cfg.flySettle);
        // Im Schweben wiegt sie sich leicht
        float hover = (1 - cruise) * cfg.flySway * Mathf.Deg2Rad;
        dragonPitch += hover * dt * 2 * Sin(clock * 1.9f);
        dragonBank += hover * dt * 2 * Cos(clock * 1.5f);
    }

    /// <summary>
    /// Wirkt der Schneeballhandschuh in der Burg nicht, legt die Figur ihn und die Angel schon beim Aufsetzen im
    /// Ritteruniversum ab und nimmt die Fäuste.
    /// </summary>
    void TickArrivalFists()
    {
        if (!InKnightLand)
        {
            arrivedInRealm = false;
            return;
        }
        if (arrivedInRealm || !grounded || Carried || SwappingHands || attack > .1f)
            return;
        arrivedInRealm = true;
        if (cfg.realmFists < .5f || cfg.castleNoGlove < .5f || !gloveOn && !rodInHand)
            return;
        gloveOn = rodInHand = false;
        swapReady = clock + cfg.gloveSwapTime;
        Sound("snowThrow", .22f);
    }

    // ---------------------------------------------------------------- Absturzstelle

    // Grundfläche des Wracks im eigenen Raum: Mitte vorne, halbe Breite, halbe Länge
    static readonly Vector3[] WreckBlocks =
    {
        new Vector3(0, 1.35f, 5.1f), // Rumpf
        new Vector3(0, 6.8f, 1.45f), // Flügel
        new Vector3(-5.27f, 2.7f, .85f), // Leitwerk
        new Vector3(0, 4.1f, 2.2f), // Triebwerke
    };

    /// <summary>
    /// Hält ein Tier außerhalb des Wracks, egal ob es läuft, gräbt, schläft oder folgt. Die Hindernisse allein reichen nicht:
    /// Der Rumpf liegt schräg, unter Heck und Flügeln wäre für kleine Tiere Platz.
    /// </summary>
    void KeepOffWreck(Animal e)
    {
        if (InRealm || cfg.wreckGap < 0 || e.health <= 0 || e.kind == KindWasp || e.kind == KindFish)
            return;
        float far = Sq(e.x - WreckX) + Sq(e.z - WreckZ);
        if (far > 169 || e.y > H(e.x, e.z) + 1.8f) // im Sprung oder auf einem Baum
            return;
        float a = e.x,
            c = e.z;
        // Der Entwickler-Affe untersucht das Wrack aus der Nähe und weicht über seinen eigenen Pfad aus
        if (!PushFromWreck(ref a, ref c, Crafting(e) ? .3f : SpeciesOf(e).radius + cfg.wreckGap))
            return;
        e.x = a;
        e.z = c;
        e.y = H(a, c);
        // Auch der Heimatplatz liegt danach frei, sonst läuft es immer wieder dagegen
        a = e.ox;
        c = e.oz;
        if (PushFromWreck(ref a, ref c, SpeciesOf(e).radius + cfg.wreckGap + 3.2f))
            (e.ox, e.oz) = (a, c);
    }

    bool PushFromWreck(ref float a, ref float c, float room)
    {
        float ca = Cos(WreckTurn),
            sa = Sin(WreckTurn);
        float side = (a - WreckX) * ca - (c - WreckZ) * sa,
            front = (a - WreckX) * sa + (c - WreckZ) * ca;
        bool moved = false;
        for (int pass = 0; pass < 3; pass++)
            foreach (Vector3 block in WreckBlocks)
            {
                float wide = block.y + room,
                    deep = block.z + room,
                    along = front - block.x;
                if (Abs(side) >= wide || Abs(along) >= deep)
                    continue;
                moved = true;
                if (wide - Abs(side) < deep - Abs(along))
                    side = side < 0 ? -wide : wide;
                else
                    front = block.x + (along < 0 ? -deep : deep);
            }
        if (!moved)
            return false;
        a = WreckX + side * ca + front * sa;
        c = WreckZ - side * sa + front * ca;
        return true;
    }

    /// <summary>Feuer an der Absturzstelle, zu hören bis cfg.wreckSoundRange.</summary>
    void TickWreckSound()
    {
        if (InRealm || state != StatePlaying || cfg.wreckFire <= 0 || cfg.wreckSoundGain <= 0)
            return;
        Vector3 at = WreckPlace(0).MultiplyPoint3x4(WreckFires[0]);
        if ((at - HeroPoint).sqrMagnitude < Sq(cfg.wreckSoundRange))
            Cue(ExtraSound.WreckFire, "wreckFire", at, true);
    }
}

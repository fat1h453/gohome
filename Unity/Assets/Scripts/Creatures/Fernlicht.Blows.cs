using UnityEngine;

// Sichtbarer Ablauf eines Angriffs, für alle Tiere gleich: ausholen, zuschlagen, treffen, kurz nachhalten, weich
// zurückkehren. Die Spielregeln stehen in Fernlicht.Creatures.cs und kennen nur die Ausholzeit (wind) und den Biss an
// ihrem Ende. Dieser Ablauf hängt sich an die Ausholzeit: Der Schlag beginnt kurz davor, sodass die Pranke genau beim
// Biss ankommt, und läuft danach mit eigener Uhr (blow) zu Ende. Deshalb bricht er nie ab, auch wenn die Figur dabei
// stirbt, das Tier abdreht oder besiegt wird. Werte: Debug-Menü, Seiten Wildlife (alle Arten) und Animals (je Art).
public sealed partial class Fernlicht
{
    const float BlowOver = 99; // Stand der Uhr, wenn kein Angriff läuft
    const float QuickestBlow = .06f; // schneller schlägt kein Tier zu, sonst sähe man es nicht (s)

    /// <summary>Haltung eines Tiers im Angriff. Alle Werte laufen stetig, meist von 0 bis 1.</summary>
    struct BlowPose
    {
        public float windup; // Fortschritt des Ausholens, bleibt danach stehen
        public float held; // Spannung: 1 beim Ausholen, fällt mit dem Schlag auf 0
        public float strike; // Schlag: steigt bis zum Treffer, hält kurz und geht zurück
        public float leap; // Sprung: Bogen vom Absprung bis zur Landung
        public float bite; // Maul: beim Schlag aufgerissen, schnappt mit dem Treffer zu
        public float retreat; // Zurückweichen in die Ausgangslage
        public float angry; // greift an
        public float recoil; // wurde getroffen

        public static BlowPose Mix(BlowPose a, BlowPose b, float part) =>
            new BlowPose
            {
                windup = Mathf.Lerp(a.windup, b.windup, part),
                held = Mathf.Lerp(a.held, b.held, part),
                strike = Mathf.Lerp(a.strike, b.strike, part),
                leap = Mathf.Lerp(a.leap, b.leap, part),
                bite = Mathf.Lerp(a.bite, b.bite, part),
                retreat = Mathf.Lerp(a.retreat, b.retreat, part),
                angry = Mathf.Lerp(a.angry, b.angry, part),
                recoil = Mathf.Lerp(a.recoil, b.recoil, part),
            };
    }

    /// <summary>Zeiten eines Schlags in Sekunden.</summary>
    struct BlowTiming
    {
        public float strike; // vom Beginn des Schlags bis zum Treffer
        public float late; // so viel nach dem Biss kommt der Treffer; 0, außer bei Schützen und winziger Ausholzeit
        public float follow; // Durchschwingen nach dem Treffer
        public float hold; // Nachhalten
        public float back; // Zurückführen

        /// <summary>Ab hier darf der nächste Angriff den Ablauf übernehmen.</summary>
        public float Free => late + follow + Mathf.Max(.05f, .6f * hold);
    }

    BlowTiming TimingOf(Animal e)
    {
        speciesTable.TryGetValue(e.id, out Species species);
        float swing = species?.swing ?? 1,
            linger = species?.linger ?? 1;
        // Höchstens die letzten 45 % der Ausholzeit, damit das Warnsignal erkennbar bleibt
        float room = .45f * Max(.02f, e.windSpan);
        var t = new BlowTiming { strike = Max(QuickestBlow, Min(cfg.blowStrike * swing, room)) };
        // Wespen schießen erst am Ende des Zielens, bei ihnen ist der Schlag der Rückstoß danach
        t.late = e.kind == KindWasp ? t.strike : Max(0, t.strike - room);
        t.follow = t.strike * .3f;
        t.hold = cfg.blowHold * linger;
        t.back = Max(.08f, cfg.blowReturn * swing);
        return t;
    }

    /// <summary>
    /// Führt den sichtbaren Angriff eines Tiers um einen Schritt weiter. Endet das Ausholen vorzeitig, entspannt es
    /// sich wieder. Hat der Schlag schon begonnen, wird er zu Ende geführt.
    /// </summary>
    void TickBlow(Animal e, float dt)
    {
        BlowTiming t = TimingOf(e);
        bool running = e.blow > t.late - t.strike && e.blow < t.Free;
        if (e.wind > 0 && !running)
            e.blow = -e.wind;
        else if (e.blow < -1.01f * dt && !running)
            e.blow = BlowOver; // abgebrochen
        else if (e.blow < BlowOver)
            e.blow += dt;

        ref BlowPose look = ref e.look;
        float since = e.blow - t.late, // Zeit nach dem Treffer
            part = e.blow < BlowOver ? Sat((since + t.strike) / t.strike) : 0,
            afterwards = since - t.follow - t.hold;
        if (e.wind > 0)
        {
            float progress = Sat((e.windSpan - e.wind) / Max(.01f, e.windSpan - t.strike + t.late));
            if (progress > look.windup || look.held < .001f)
                look.windup = progress;
        }

        // Spannung
        bool tense = e.blow < BlowOver && part < 1;
        look.held = Mathf.MoveTowards(
            look.held,
            tense ? 1 - Curve(part) : 0,
            dt * (tense && part <= 0 ? 10 : 1.7f / (part > 0 ? t.strike : t.back))
        );

        // Der Schlag wird bis zum Treffer immer schneller und schwingt ohne Knick durch
        float contact = t.strike / (t.strike + t.follow);
        float goal =
            part <= 0 ? 0
            : since < 0 ? contact * part * part
            : since < t.follow ? 1 - (1 - contact) * Sq(1 - since / t.follow)
            : 1 - Curve(Sat(afterwards / t.back));
        look.strike = Mathf.MoveTowards(
            look.strike,
            goal,
            dt * (goal > look.strike ? 2.3f * contact / t.strike : 1.7f / t.back)
        );

        float flight = (since + t.strike) / (t.strike + t.follow + .6f * t.hold);
        look.leap = part > 0 && flight < 1 ? Sin(3.14159f * flight) : 0;
        look.bite = since < 0 ? Curve(part) : 1 - Curve(Sat(since / (t.follow + .05f)));
        look.retreat = Mathf.MoveTowards(
            look.retreat,
            part > 0 && afterwards > 0 && afterwards < t.back
                ? Sin(3.14159f * afterwards / t.back)
                : 0,
            dt * 8
        );
        look.angry = Mathf.MoveTowards(look.angry, e.angry ? 1 : 0, dt * 5);
        float hurt = Sat(e.flash * 4.57f);
        look.recoil = Mathf.MoveTowards(look.recoil, hurt, dt * (hurt > look.recoil ? 22 : 9));
    }

    /// <summary>Sofort in Ruhe, zum Beispiel nach der Wiederkehr an einem anderen Ort.</summary>
    static void ClearBlow(Animal e)
    {
        e.blow = BlowOver;
        e.look = default;
    }

    /// <summary>
    /// Tiere, solange das Spiel für die Figur ruht: beim Sterben, bei der Rettung und im Abspann. Sie führen begonnene
    /// Schläge zu Ende, laufen aus und kommen zur Ruhe, statt mitten in der Bewegung einzufrieren. Neue Angriffe gibt
    /// es nicht, und Schaden verhindert Pain, solange der Zustand nicht StatePlaying ist.
    /// </summary>
    void CalmAnimals(float dt)
    {
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal e = creatures[i];
            e.wind = 0;
            e.flash = Max(0, e.flash - dt);
            e.recovery = Max(0, e.recovery - dt);
            e.alert = Max(0, e.alert - dt);
            if (e.health <= 0)
            {
                // Wer gerade flieht, sich eingräbt oder auftaucht, bringt auch das zu Ende
                if (TickGift(e, dt))
                    continue;
                if (e.death > 0)
                    TickDefeated(i, e, dt);
                else if (e.rising && e.night == null)
                    TickRise(e, dt);
            }
            else
            {
                e.pace = Lerp(e.pace, 0, dt * 7);
                if (e.kind == KindFish)
                    SwimFish(e, dt);
                else if (e.kind == KindShark)
                    FloatShark(e, dt);
            }
            TickBlow(e, dt);
        }
        rockets.RemoveAll(rocket => rocket.wait >= 0); // was noch im Rohr steckt, bleibt dort
        TickRockets(dt);
        if (diver >= 0)
        {
            diveHit = true;
            if (birds[diver].wind > 0)
                LeaveDive(birds[diver]);
        }
        TickBirds(dt);
    }

    // Die Biene ist kein Animal. Sie sticht ohne Ausholzeit, sobald die Figur in Reichweite kommt. Deshalb spannt sie
    // sich schon beim Näherkommen und stößt so vor, dass der Stachel mit dem Schaden ankommt.
    struct BeePose
    {
        public Vector3 at;
        public float turn; // gezeigte Blickrichtung, dreht weich
        public float tense; // Hinterleib nach vorne gekrümmt
        public float sting; // Vorstoß
        public float away; // Flucht
    }

    const float BeeTense = .9f; // so weit vor der Stichweite krümmt sie sich (m)
    BeePose beeBody,
        beeBefore,
        beeNow;

    /// <summary>Führt die sichtbare Haltung der Biene um einen Schritt weiter.</summary>
    void TickBeeLook(float dt)
    {
        if (!beePresent)
        {
            beeBody.tense = beeBody.sting = beeBody.away = 0;
            return;
        }
        float distance = D(beeX, beeZ),
            since = cfg.stingPause - beeAttackCooldown; // Zeit seit dem letzten Stich
        bool stung = beeAttackCooldown > 0 && since < .7f,
            ready =
                BeeArmed
                && flee <= 0
                && beeAttackCooldown < .35f
                && state == StatePlaying
                && Abs(y + 1.1f - beeY) < 1.9f;
        float near = ready ? Sat((cfg.stingReach + BeeTense - distance) / BeeTense) : 0,
            thrust = stung ? 1 - Curve(Sat((since - .12f) / .5f))
            : ready ? .6f * Sat((cfg.stingReach + .3f - distance) / .3f)
            : 0;
        beeBody.tense = Mathf.MoveTowards(beeBody.tense, stung && since < .1f ? 1 : near, dt * 4);
        beeBody.sting = Mathf.MoveTowards(
            beeBody.sting,
            thrust,
            dt * (thrust > beeBody.sting ? 8 : 3)
        );
        beeBody.away = Mathf.MoveTowards(beeBody.away, Sat(flee), dt * 4);
        float aim =
            beeAngle
            + Delta(Atan2(x - beeX, z - beeZ) - beeAngle) * Max(beeBody.tense, beeBody.sting);
        beeBody.turn += Delta(aim - beeBody.turn) * (1 - Mathf.Exp(-9 * dt));
    }

    void RememberBee()
    {
        beeBefore = beeBody;
        beeBefore.at = new Vector3(beeX, beeY, beeZ);
    }

    void BlendBee(float part)
    {
        beeNow = beeBody;
        beeNow.at = new Vector3(beeX, beeY, beeZ);
        Vector3 at = Between(beeBefore.at, beeNow.at, part);
        beeX = at.x;
        beeY = at.y;
        beeZ = at.z;
        beeBody = new BeePose
        {
            at = at,
            turn = beeBefore.turn + Delta(beeNow.turn - beeBefore.turn) * part,
            tense = Lerp(beeBefore.tense, beeNow.tense, part),
            sting = Lerp(beeBefore.sting, beeNow.sting, part),
            away = Lerp(beeBefore.away, beeNow.away, part),
        };
    }

    void RestoreBee()
    {
        Vector3 shown = beeBody.at;
        Back(ref beeX, shown.x, beeNow.at.x);
        Back(ref beeY, shown.y, beeNow.at.y);
        Back(ref beeZ, shown.z, beeNow.at.z);
        beeBody = beeNow;
    }
}

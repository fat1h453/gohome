using UnityEngine;

// Regeln der Holzburg: Sprungstiefel und Schneeball-Handschuh sind innerhalb der Mauern gesperrt. Wer dort jemanden
// schlägt, bekommt von ihm genau einen Gegenangriff:
//   Eidechse  Salto mit beiden gekreuzten Schwertern und Doppelhieb
//   Büffel    zwei Schüsse, die die Figur zurückstoßen
//   Fuchs     arrogante Rückhandschelle
// Eidechsen und Füchse schießen dafür in einem Satz heran, Büffel treffen aus der Entfernung.
// König und Königin antworten gemeinsam, siehe Fernlicht.RoyalWrath.cs. Regler: Debug-Seite "Castle Fight".
public sealed partial class Fernlicht
{
    const int CounterNone = 0,
        CounterReel = 1, // getroffen, taumelt und wendet sich der Figur zu
        CounterClose = 2, // geht auf sie zu
        CounterStrike = 3,
        CounterReturn = 4; // zurück an seinen Platz
    const float LizardStrike = 1.5f, // Dauer der Gegenangriffe (s)
        BuffaloStrike = 1.7f,
        FoxStrike = 1.75f,
        SaltoEnd = .66f, // Landung nach dem Salto
        SlashFirst = .72f,
        SlashSecond = .92f,
        ShotFirst = .55f,
        ShotSecond = .8f,
        SlapAt = .62f;

    float castleHint; // Pause zwischen zwei Hinweisen auf die Sperren (s)

    /// <summary>Innerhalb der Burg gelten eigene Regeln. castleReach zählt vom Mittelpunkt des Hofs.</summary>
    bool InCastle => InKnightLand && Max(Abs(x - RealmX), Abs(z)) < cfg.castleReach;

    bool BootsLocked => cfg.castleNoBoots > .5f && InCastle;
    bool GloveLocked => cfg.castleNoGlove > .5f && InCastle;

    void CastleHint(string key)
    {
        if (castleHint > 0)
            return;
        castleHint = 5;
        Remark(key, 2.6f);
    }

    /// <summary>Zieht den Handschuh am Burgtor aus.</summary>
    void TickCastleRules(float dt)
    {
        castleHint = Max(0, castleHint - dt);
        if (!GloveLocked || !GloveWorn || SwappingHands || attack > .1f)
            return;
        gloveOn = false;
        swapReady = clock + cfg.gloveSwapTime;
        Sound("snowThrow", .22f);
        CastleHint("feedback.gloveLocked");
    }

    float FolkRoom(Folk f) =>
        f.kind == FolkBuffalo ? .45f * cfg.buffaloSize * cfg.buffaloBulk : .4f;

    /// <summary>Faustschlag gegen Burgbewohner. Liefert true, wenn jemand getroffen ist.</summary>
    bool PunchFolk()
    {
        Folk best = null;
        float least = 99;
        foreach (Folk f in knightFolk)
        {
            float far = D(f.at.x, f.at.z) - FolkRoom(f);
            if (
                far > cfg.punchReach
                || far >= least
                || Abs(f.at.y - y) > 2
                || Abs(Delta(Atan2(f.at.x - x, f.at.z - z) - yaw)) > 1.1f
                || Blocked(f.at)
            )
                continue;
            least = far;
            best = f;
        }
        if (best == null)
            return PunchCell() || PunchTroll() || PunchSnail();
        StrikeFolk(best, best.at + Vector3.up * 1.2f);
        return true;
    }

    /// <summary>Zwischen der Figur und dem Punkt steht eine Mauer.</summary>
    bool Blocked(Vector3 at) =>
        Segment(x, y + 1.24f, z, at.x - x, at.y - y, at.z - z, .017f, false) < .984f;

    /// <summary>Schneeball gegen die Bewohner vor der Burg.</summary>
    bool SnowballHitsFolk(Vector3 delta)
    {
        foreach (Folk f in knightFolk)
        {
            Vector3 centre = f.at + Vector3.up * 1.1f;
            if (!Crosses(snowballPosition, delta, centre, .75f))
                continue;
            Burst(centre.x, centre.y, centre.z, "flake", 12, .13f);
            StrikeFolk(f, centre);
            return true;
        }
        if (inuitJailed && Crosses(snowballPosition, delta, CellAt, CellRadius))
        {
            StrikeCell();
            return true;
        }
        return SnowballHitsTroll(delta) || SnowballHitsSnail(delta);
    }

    /// <summary>Der Weg delta ab from kommt dem Punkt näher als radius.</summary>
    static bool Crosses(Vector3 from, Vector3 delta, Vector3 centre, float radius)
    {
        float t = Mathf.Clamp01(
            Vector3.Dot(centre - from, delta) / Mathf.Max(.0001f, delta.sqrMagnitude)
        );
        return (from + delta * t - centre).sqrMagnitude < radius * radius;
    }

    void StrikeFolk(Folk f, Vector3 at)
    {
        hit = .157f;
        Sound("hit", .457f);
        Burst(at.x, at.y, at.z, "ember", 7, .09f);
        if (story != StoryNone)
            return;
        if (f.kind == FolkKing || f.kind == FolkQueen)
        {
            // Ist der Inuit gefangen, wirft der König nicht mehr hoch zum Drachen, sondern vor das Tor
            if (inuitJailed)
                StartShove();
            else
                StartWrath();
            return;
        }
        // Läuft sein Gegenangriff schon, bleibt es bei diesem einen
        if (f.counter != CounterNone)
            return;
        f.counterHome = f.at;
        SetCounter(f, CounterReel);
    }

    static void SetCounter(Folk f, int step)
    {
        f.counter = step;
        f.counterTime = 0;
        f.counterHits = 0;
        f.landed = false;
    }

    static float StrikeSeconds(Folk f) =>
        f.kind == FolkLizard ? LizardStrike
        : f.kind == FolkBuffalo ? BuffaloStrike
        : FoxStrike;

    /// <summary>Nahkämpfer schießen in einem Satz heran, Büffel treffen aus der Ferne.</summary>
    static bool Dashes(Folk f) => f.kind != FolkBuffalo;

    /// <summary>Abstand, aus dem der Gegenangriff beginnt (m).</summary>
    float StrikeFrom(Folk f) =>
        f.kind == FolkLizard ? 2.4f
        : f.kind == FolkBuffalo ? 7
        : 1.05f;

    /// <summary>Der Partner eines Fechtpaars wartet, solange der andere mit der Figur beschäftigt ist.</summary>
    bool PartnerBusy(Folk f)
    {
        if (f.role == RoleSpar)
            foreach (Folk other in knightFolk)
                if (other != f && other.heart == f.heart && other.role == RoleSpar)
                    return other.counter != CounterNone;
        return false;
    }

    /// <summary>Ein Schritt des Gegenangriffs, ersetzt solange das übliche Verhalten.</summary>
    void TickCounter(Folk f, float dt)
    {
        f.counterTime += dt;
        float t = f.counterTime,
            near = D(f.at.x, f.at.z),
            toFigure = Atan2(x - f.at.x, z - f.at.z),
            speed = 0;
        f.notice = Mathf.MoveTowards(f.notice, 0, dt * 4);
        f.seat = Mathf.MoveTowards(f.seat, 0, dt * 2);
        switch (f.counter)
        {
            case CounterReel:
                // Zwei Schritte zurück, dann fester Stand
                StepFolk(f, toFigure + 3.1415927f, f.kind == FolkFrog ? HopPace(f, t < .2f, dt) : 1.7f * Sat(1 - t * 3), dt);
                f.dir += Delta(toFigure - f.dir) * Sat(dt * 9);
                if (t > (Dashes(f) ? cfg.counterReel : .5f))
                {
                    SetCounter(f, CounterClose);
                    if (Dashes(f) && near > StrikeFrom(f))
                        SoundAt("dashRush", .8f * cfg.realmVolume, f.at.x, f.at.y + 1, f.at.z);
                }
                break;
            case CounterClose:
                f.dir += Delta(toFigure - f.dir) * Sat(dt * 8);
                if (f.kind == FolkFrog)
                {
                    float hop = HopPace(f, near > StrikeFrom(f), dt);
                    StepFolk(f, f.dir, Min(hop, Max(0, near - .9f) / dt), dt);
                    if (f.hop <= 0 || t > Max(5, cfg.counterChase))
                    {
                        SetCounter(f, CounterStrike);
                        f.hop = 0;
                        f.counterAim = new Vector3(x, y, z);
                        f.leapFrom = f.at;
                    }
                    break;
                }
                if (near > StrikeFrom(f) || f.kind == FolkBuffalo && Blocked(f.at))
                    speed = Dashes(f) ? cfg.counterDash : cfg.counterPace;
                if (Dashes(f) && speed > 0 && Whole(t * 40) != Whole((t - dt) * 40))
                    Burst(f.at.x, f.at.y + .5f, f.at.z, "light", 2, .07f);
                StepFolk(f, toFigure, Min(speed, Max(0, near - .9f) / dt), dt);
                // Wer weit genug wegläuft, sieht den Hieb nur noch aus der Ferne
                if (speed <= 0 || t > cfg.counterChase)
                {
                    SetCounter(f, CounterStrike);
                    f.counterAim = new Vector3(x, y, z);
                    f.leapFrom = f.at;
                    if (f.kind == FolkLizard)
                        SoundAt("swordSwing", .7f * cfg.realmVolume, f.at.x, f.at.y + 1, f.at.z);
                }
                break;
            case CounterStrike:
                if (f.kind == FolkLizard)
                    TickSalto(f, t);
                else if (f.kind == FolkBuffalo)
                    TickDoubleShot(f, t, toFigure, dt);
                else if (f.kind == FolkFrog)
                    TickGuitar(f, toFigure, dt);
                else if (f.kind == FolkBadger)
                    TickUpper(f, toFigure, dt);
                else
                    TickSlap(f, t, toFigure, dt);
                if (t >= StrikeSeconds(f) / (f.kind == FolkFrog ? cfg.frogSwing : 1))
                    SetCounter(f, CounterReturn);
                break;
            case CounterReturn:
            {
                float a = f.counterHome.x - f.at.x,
                    c = f.counterHome.z - f.at.z,
                    far = Dist(a, c);
                // Streifengänger setzen ihren Weg von hier aus fort, die anderen gehen an ihren Platz zurück
                if (f.role == RoleStroll || far < .3f && f.hop <= 0 || t > 20)
                {
                    f.counter = CounterNone;
                    f.settle = 1;
                    f.leapFrom = f.at;
                    f.wait = Max(f.wait, .6f);
                    break;
                }
                float home = Atan2(a, c);
                f.dir += Delta(home - f.dir) * Sat(dt * 5);
                if (f.kind == FolkFrog)
                {
                    StepFolk(f, f.dir, Min(HopPace(f, far >= .3f, dt), far / dt), dt);
                    break;
                }
                speed = 1.4f * Sat(1.3f - Abs(Delta(home - f.dir)));
                StepFolk(f, f.dir, speed, dt);
                break;
            }
        }
        f.pace = Lerp(f.pace, speed, dt * 9);
        f.walked += f.pace * dt;
    }

    /// <summary>Bewegt einen Bewohner und lässt ihn an Mauern entlanggleiten.</summary>
    void StepFolk(Folk f, float heading, float speed, float dt)
    {
        if (speed <= 0)
            return;
        Resolve(
            f.at.x + Sin(heading) * speed * dt,
            f.at.y,
            f.at.z + Cos(heading) * speed * dt,
            .35f,
            1.7f,
            false
        );
        f.at.x = solvedX;
        f.at.z = solvedZ;
    }

    /// <summary>Salto auf die Figur zu, danach zwei Hiebe mit gekreuzten Klingen.</summary>
    void TickSalto(Folk f, float t)
    {
        if (t < .3f)
            f.counterAim = new Vector3(x, y, z);
        Vector3 way = f.counterAim - f.leapFrom;
        way.y = 0;
        float far = way.magnitude,
            reach = Mathf.Clamp(far - 1.05f, 0, 5);
        Vector3 along = far > .01f ? way / far : new Vector3(Sin(f.dir), 0, Cos(f.dir));
        Vector3 place = f.leapFrom + along * (reach * Curve(Sat((t - .08f) / (SaltoEnd - .08f))));
        if (!Walled(f.at, place))
        {
            f.at.x = place.x;
            f.at.z = place.z;
        }
        f.dir += Delta(Atan2(along.x, along.z) - f.dir) * .3f;
        if (f.counterHits == 0 && t >= SlashFirst || f.counterHits == 1 && t >= SlashSecond)
        {
            f.counterHits++;
            SoundAt("swordClash", .6f * cfg.realmVolume, f.at.x, f.at.y + 1.2f, f.at.z);
            SoundAt("swordSwing", .6f * cfg.realmVolume, f.at.x, f.at.y + 1.2f, f.at.z);
            Vector3 spark = f.at + along + Vector3.up * 1.2f;
            Burst(spark.x, spark.y, spark.z, "kitGlowSpark", 7, .06f);
            if (D(f.at.x, f.at.z) < 2.1f && Abs(y - f.at.y) < 1.8f)
                Smack(f, cfg.counterLizard * .5f, along, 2.2f, 0);
        }
    }

    bool Walled(Vector3 from, Vector3 to) =>
        Segment(from.x, from.y + 1, from.z, to.x - from.x, 0, to.z - from.z, .3f, false) < .99f;

    /// <summary>Zwei Schüsse kurz nacheinander, einer aus jedem Revolver.</summary>
    void TickDoubleShot(Folk f, float t, float toFigure, float dt)
    {
        if (t < ShotSecond)
            f.dir += Delta(toFigure - f.dir) * Sat(dt * 12);
        if (f.counterHits == 0 && t >= ShotFirst || f.counterHits == 1 && t >= ShotSecond)
        {
            f.counterHits++;
            var way = new Vector3(x - f.at.x, 0, z - f.at.z).normalized;
            SoundAt("sixShooter", .85f * cfg.realmVolume, f.at.x, f.at.y + 1.4f, f.at.z);
            f.counterAim = new Vector3(x, y + 1.15f, z);
            if (D(f.at.x, f.at.z) < cfg.counterRange && !Blocked(f.at))
            {
                Burst(x, y + 1.15f, z, "ember", 8, .07f);
                Smack(f, cfg.counterBuffalo * .5f, way, cfg.counterPush, 2.6f);
            }
        }
    }

    /// <summary>Der Fuchs schaut zur Seite, hebt gelangweilt die Hand und schlägt mit dem Handrücken zu.</summary>
    void TickSlap(Folk f, float t, float toFigure, float dt)
    {
        if (t < SlapAt)
            f.dir += Delta(toFigure - f.dir) * Sat(dt * 9);
        if (f.counterHits > 0 || t < SlapAt)
            return;
        f.counterHits = 1;
        if (D(f.at.x, f.at.z) > 1.75f || Abs(y - f.at.y) > 1.6f)
            return;
        SoundAt("foxSlap", .9f * cfg.realmVolume, x, y + 1.6f, z);
        slapped = clock;
        // Die Hand kommt von links nach rechts aus Sicht des Fuchses
        var side = new Vector3(Cos(f.dir), 0, -Sin(f.dir));
        Smack(f, cfg.counterFox, side, 2.4f, 0);
    }

    float slapped = -9; // Spieluhr der letzten Ohrfeige

    /// <summary>
    /// Treffer eines Gegenangriffs mit Rückstoß. Der zweite Hieb desselben Angriffs trifft auch dann, wenn die Figur
    /// nach dem ersten noch kurz unverwundbar ist.
    /// </summary>
    void Smack(Folk f, float damage, Vector3 way, float push, float lift)
    {
        if (f.landed && invul <= cfg.grace)
            invul = 0;
        if (invul > 0 || state != StatePlaying)
            return;
        f.landed = true;
        float let = ShieldPass(FolkSpecies(f), f.at);
        Assault(FolkSpecies(f), f.at, damage);
        push *= Lerp(cfg.blockPush, 1, let);
        lift *= let;
        if (state != StatePlaying)
            return;
        // Rückstoß wie am Speicherknopf: Solange die Figur in der Luft ist, lenkt sie nicht dagegen
        u = way.x * push;
        w = way.z * push;
        if (lift > 0)
        {
            v = lift;
            grounded = false;
            ResetBoost();
            keyFling = true;
            keyFlingAngle = Atan2(way.x, way.z);
            keyFlingPace = push;
        }
        shake = Max(shake, .2f);
    }

    // ---------------------------------------------------------------- Darstellung

    /// <summary>Körperhaltung im Gegenangriff: Sprunghöhe, Salto und Neigung.</summary>
    void CounterBody(Folk f, ref float jump, ref float flip, ref float lean)
    {
        float t = f.counterTime;
        if (f.kind == FolkFrog || f.kind == FolkBadger)
            return; // eigene Haltung, siehe StrikePose
        if (f.counter == CounterReel)
        {
            lean -= .5f * Sin(Sat(t / .5f) * 3.1415927f);
            return;
        }
        if (f.counter == CounterClose && Dashes(f))
        {
            lean += .62f * Sat(f.pace / Max(1, cfg.counterDash) * 2); // flach nach vorne gestreckt
            return;
        }
        if (f.counter != CounterStrike)
            return;
        if (f.kind == FolkLizard)
        {
            float air = Sat((t - .08f) / (SaltoEnd - .08f));
            jump = 1.5f * Sin(air * 3.1415927f);
            flip = 6.2831853f * Curve(air);
            lean += .34f * Sat((t - SaltoEnd) * 9) * (1 - Sat((t - 1.15f) * 4));
        }
        else if (f.kind == FolkBuffalo)
        {
            float kickBack =
                Mathf.Exp(-Max(0, t - ShotFirst) * 9) * (t >= ShotFirst ? 1 : 0)
                + Mathf.Exp(-Max(0, t - ShotSecond) * 9) * (t >= ShotSecond ? 1 : 0);
            lean -= .1f * kickBack;
        }
        else
            lean -= .13f * Curve(Sat(t * 4)); // Brust heraus, Nase hoch
    }

    /// <summary>Hände im Gegenangriff, im Raum des Beckens. gun: wie weit der Revolver gezogen ist.</summary>
    void CounterHands(Folk f, int s, ref Vector3 hand, ref Vector3 point, ref float gun)
    {
        float t = f.counterTime;
        if (f.counter == CounterNone || f.counter == CounterReturn)
            return;
        if (f.kind == FolkFrog || f.kind == FolkBadger)
        {
            StrikeHands(f, s, ref hand, ref point);
            return;
        }
        bool strikes = f.counter == CounterStrike;
        if (f.kind == FolkLizard)
        {
            // Vor der Brust gekreuzt, im Salto über dem Kopf, dann zweimal überkreuz nach unten
            float up = strikes ? Curve(Sat(t / .25f)) : 0,
                one = strikes ? Curve(Sat((t - SlashFirst + .06f) / .1f)) : 0,
                again = strikes ? Curve(Sat((t - SlashFirst - .06f) / .1f)) : 0,
                two = strikes ? Curve(Sat((t - SlashSecond + .04f) / .1f)) : 0;
            hand = Vector3.Lerp(
                new Vector3(-.06f * s, .42f, .4f),
                new Vector3(-.07f * s, .93f, .12f),
                up
            );
            point = Vector3.Lerp(
                new Vector3(-.75f * s, .8f, .2f),
                new Vector3(-.7f * s, .75f, -.35f),
                up
            );
            Vector3 low = new Vector3(.34f * s, .14f, .46f),
                cut = new Vector3(.8f * s, -.25f, .75f);
            hand = Vector3.Lerp(hand, low, one);
            point = Vector3.Lerp(point, cut, one);
            hand = Vector3.Lerp(hand, new Vector3(.3f * s, .8f, .2f), again);
            point = Vector3.Lerp(point, new Vector3(.7f * s, .8f, -.2f), again);
            hand = Vector3.Lerp(hand, new Vector3(-.1f * s, .24f, .52f), two);
            point = Vector3.Lerp(point, new Vector3(-.8f * s, .05f, .8f), two);
        }
        else if (f.kind == FolkBuffalo)
        {
            float draw = strikes
                    ? Curve(Sat((t - .12f) / .2f)) * (1 - Curve(Sat((t - 1.35f) / .3f)))
                    : 0,
                fired = s > 0 ? ShotFirst : ShotSecond,
                recoil = strikes && t >= fired ? Mathf.Exp(-(t - fired) * 8) : 0;
            hand = Vector3.Lerp(
                new Vector3(.42f * s, 0, .08f),
                new Vector3(.2f * s, .47f, .5f),
                draw
            );
            point = Vector3.Lerp(Vector3.down, Vector3.forward, draw);
            hand += new Vector3(0, .1f, -.14f) * recoil;
            point += Vector3.up * (.9f * recoil);
            gun = draw;
        }
        else if (s > 0)
        {
            // Ausholen quer vor der Brust zur linken Schulter, dann mit dem Handrücken nach rechts durch
            float raise = strikes ? Curve(Sat((t - .12f) / .32f)) : 0,
                slap = strikes ? Curve(Sat((t - SlapAt + .09f) / .13f)) : 0,
                wipe = strikes ? Curve(Sat((t - 1) / .25f)) : 0;
            hand = Vector3.Lerp(NobleHand, new Vector3(-.2f, .74f, .36f), raise);
            hand = Vector3.Lerp(hand, new Vector3(.4f, .74f, .32f), slap);
            hand = Vector3.Lerp(hand, new Vector3(.16f + .03f * Sin(clock * 15), .3f, .4f), wipe);
        }
        else if (strikes)
            // Danach wischt er sich die Pfote ab
            hand = Vector3.Lerp(
                new Vector3(-.16f, .1f, -.2f),
                new Vector3(.02f, .28f, .3f),
                Curve(Sat((t - 1) / .25f))
            );
    }

    /// <summary>Kopf im Gegenangriff: Der Fuchs würdigt die Figur keines Blickes.</summary>
    void CounterHead(Folk f, ref float look, ref float nod)
    {
        if (f.kind != FolkNoble || f.counter != CounterStrike)
            return;
        float t = f.counterTime,
            bored =
                Curve(Sat(t * 3))
                * (1 - Curve(Sat((t - SlapAt + .12f) / .1f)) * (1 - Curve(Sat((t - .95f) * 4))));
        look = -.95f * bored;
        nod = -.32f;
    }

    /// <summary>Mündungsfeuer und Leuchtspur des Doppelschusses.</summary>
    void DrawCounterShot(Folk f, int s, Vector3 muzzle)
    {
        float since = f.counterTime - (s > 0 ? ShotFirst : ShotSecond);
        if (f.counter != CounterStrike || since < 0 || since > .09f)
            return;
        DrawGlow(muzzle, 1.1f, 1.6f, new Color(1, .8f, .35f));
        Vector3 end = f.counterAim;
        Beam(muzzle.x, muzzle.y, muzzle.z, end.x, end.y, end.z, .014f);
    }

    /// <summary>Kopf der Figur fliegt bei der Ohrfeige zur Seite.</summary>
    void PoseSlapped()
    {
        float t = clock - slapped;
        if (t < 0 || t > 1.1f)
            return;
        float weight = Curve(Sat(t * 14)) * (1 - Curve(Sat((t - .45f) / .6f)));
        headTurn.Aim(-.95f, weight);
        headTilt.Aim(.3f, weight);
        torsoTwist.goal -= .4f * weight;
    }
}

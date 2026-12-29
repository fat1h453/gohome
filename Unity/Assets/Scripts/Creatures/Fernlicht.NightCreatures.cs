using UnityEngine;

// Die Biom-Bosse, ohne eigene Einstellung nur nachts da: Eule mit Gummifüßen (Herbst), Riesenschnecke auf vier Reifen
// (Dschungel), Jeti auf dem Schwebebrett (Schnee) und Königstintenfisch mit Monitor und Zepter (Wasser).
//
// Hier stehen Erscheinen und Verschwinden, Bewegung und Angriffe. Gezeichnet werden sie in
// Fernlicht.NightCreatureRendering.cs, die Modelle baut Blender/build_night_creatures.py, die Blubberblasen stehen in
// Fernlicht.SquidBubbles.cs. Werte: Debug-Menü, Seiten Animals und Wildlife.
//
// Jeder Angriff hat drei Abschnitte: Ausholen (e.wind, mit Warnklang und Warnzeichen), Schlag und Rückkehr. Kurz vor
// dem Schlag steht die Richtung fest, ein Schritt zur Seite genügt dann.
public sealed partial class Fernlicht
{
    // Abschnitt des Angriffs (NightState.phase)
    const int NightCalm = 0;
    const int NightWindup = 1;
    const int NightStrike = 2;
    const int NightReturn = 3;

    const float NightAimed = .72f; // ab diesem Anteil des Ausholens steht die Richtung fest

    /// <summary>Zustand eines Nachttiers. Bei allen anderen Tieren ist Animal.night leer.</summary>
    class NightState
    {
        public bool here; // ist in dieser Nacht erschienen
        public float shown; // 0 = ganz im Boden, 1 = ganz da
        public int phase; // Abschnitt des Angriffs, siehe oben
        public float time; // Zeit seit Beginn des Abschnitts (s)
        public float span; // Dauer des Abschnitts (s)
        public bool landed; // dieser Angriff hat schon getroffen
        public Vector2 speed; // Geschwindigkeit am Boden (m/s)
        public Vector2 goal; // Ziel beim Umherstreifen
        public float goalTime; // so lange gilt das Ziel noch (s)
        public float side = 1; // Eule: tretendes Bein; Schnecke und Jeti: Drehsinn; 1 = rechts, -1 = links
        public float reach; // Eule: ausgestreckte Länge des Beins (m)
        public float hop; // Eule und Tintenfisch: Ablauf eines Sprungs 0 bis 1
        public float hopRate; // Sprünge je Sekunde
        public float hopSize; // Höhe der Sprünge, bei der Eule der Flughöhe, 0 bis 1, geglättet
        public float spin; // Sägehände: Drehwinkel
        public float spinRate; // Drehtempo (Bogenmaß/s)
        public float lean; // Schräglage in der Kurve
        public Vector2 tread; // Schnecke: gelaufener Weg der linken und rechten Kette (m)
        public float steer; // Schnecke: Blick in die Kurve; Eule: letzte Blickrichtung
        public float smoke; // Zeit bis zur nächsten Staubwolke
        public float whirr; // Zeit bis zum nächsten Geräusch von Säge, Propeller oder Kette
        public float jolt; // Restzeit eines Stoßes: Aufprall oder Überrollen
        public float laugh; // Jeti: Restzeit des Lachens
        public int sent; // Tintenfisch: Blasen dieses Angriffs
        public bool reverse; // Schnecke: greift rückwärts an
        public float back; // Anteil des Schulterblicks dabei
        public bool moving; // Jeti: gräbt sich ein, um bei der Figur wieder aufzutauchen
    }

    /// <summary>
    /// Setzt je Biom ein Nachttier in die Welt. Läuft nach allen anderen Arten mit eigener Zufallsfolge, bekannte
    /// Seeds und die übrigen Tiere bleiben dadurch gleich.
    /// </summary>
    void PlaceNightCreatures()
    {
        layoutState = (int)((worldSeed * 6271L + 7368787) % 2147483646) + 1;
        foreach (string id in new[] { "rubberOwl", "tireSnail", "yeti", "kingSquid" })
        {
            PlaceGroup(id, 1);
            creatures[creatures.Count - 1].night = new NightState();
        }
        layoutState = 0;
    }

    /// <summary>Nachttiere sind außerhalb der Nacht unsichtbar, auch wenn sie schon in der Liste stehen.</summary>
    static bool NightHidden(Animal e) => e.night != null && e.night.shown <= 0;

    /// <summary>Beim Überrollen und Durchfahren schiebt das Tier die Figur nicht vor sich her.</summary>
    static bool RunsOver(Animal e) =>
        e.night != null
        && (e.kind == KindSnail || e.kind == KindYeti)
        && e.night.phase >= NightStrike;

    /// <summary>
    /// Anschluss für die friedliche Rückkehr in den Dschungel: Die Riesenschnecke bleibt auch dann feindlich.
    /// </summary>
    static bool AlwaysHostile(Animal e) => e.kind == KindSnail;

    // ------------------------------------------------------------------ Erscheinen, Verschwinden, Besiegen
    // Anschlussstelle für das Bohren: Alles, was man beim Auftauchen und Abtauchen sieht und hört, steckt in
    // RiseFromGround, SinkIntoGround und NightDefeated sowie im Wert shown.

    /// <summary>
    /// Ein Simulationsschritt eines Nachttiers. Liefert false, solange es besiegt ist: Dann gelten die allgemeinen
    /// Regeln für Besiegen und Wiederkehr in Wildlife.
    /// </summary>
    bool NightCreature(int index, Animal e, float nightLevel, float dt)
    {
        NightState n = e.night;
        bool wanted = cfg.nightCreatures > .5f && BossHour(e, nightLevel, n.here);
        if (e.kind == KindYeti && !YetiComes(e, ref wanted, dt))
            return true;
        if (e.health <= 0 && e.respawn >= 0 && (e.death > 0 || wanted))
        {
            if (n.here)
                NightDefeated(e);
            return false;
        }
        if (!n.here)
        {
            if (!wanted)
            {
                // Tagsüber nicht vorhanden. respawn < 0 heißt: kehrt nicht nach Ablauf einer Zeit zurück
                e.health = 0;
                e.death = 0;
                e.respawn = -1;
                n.shown = 0;
                return true;
            }
            RiseFromGround(e);
        }
        if (!wanted && n.shown >= 1)
            SinkIntoGround(e);
        n.shown = Mathf.MoveTowards(n.shown, wanted ? 1 : 0, dt / RiseSeconds);
        if (n.shown <= 0 && !wanted)
        {
            n.here = false;
            return true;
        }
        NightLife(index, e, nightLevel, dt);
        return true;
    }

    const int HoursNight = 0,
        HoursDay = 1,
        HoursAlways = 2;

    /// <summary>Tageszeit, zu der ein Boss erscheint. Wer schon da ist, bleibt in der Dämmerung etwas länger.</summary>
    bool BossHour(Animal e, float nightLevel, bool here)
    {
        int hours = Whole(AnimalConfig(e).hours);
        float dusk = Max(.02f, cfg.nightCreaturesFrom),
            dawn = Max(.02f, cfg.nightCreaturesFrom - .2f);
        return hours == HoursAlways
            || (
                hours == HoursDay
                    ? nightLevel < (here ? dusk : dawn)
                    : nightLevel >= (here ? dawn : dusk)
            );
    }

    /// <summary>Das Tier taucht an einer zufälligen Stelle seines Bioms auf, nicht direkt neben der Figur.</summary>
    void RiseFromGround(Animal e)
    {
        NightState n = e.night;
        Species species = SpeciesOf(e);
        for (int attempt = 0; attempt < 40; attempt++)
            if (FindHome(species, out float a, out float c) && D(a, c) > 16)
            {
                e.ox = a;
                e.oz = c;
                break;
            }
        if (e.kind == KindYeti)
            YetiArrives(e);
        e.x = e.ox;
        e.z = e.oz;
        e.y = H(e.x, e.z);
        e.health = e.life;
        e.death = 0;
        e.respawn = 0;
        e.angry = false;
        e.wind = 0;
        e.recovery = 0;
        e.flash = 0;
        e.timer = 1.5f;
        e.voice = Rand(1, 4);
        e.dir = Atan2(x - e.x, z - e.z);
        n.here = true;
        n.shown = 0;
        n.goalTime = 0;
        CalmDown(e);
        DrillSound(e, true);
    }

    /// <summary>Der Morgen kommt: Das Tier zieht sich in den Boden zurück.</summary>
    void SinkIntoGround(Animal e)
    {
        e.angry = false;
        CalmDown(e);
        DrillSound(e, false);
    }

    /// <summary>Besiegt, wird einmal aufgerufen. Bild und Wiederkehr laufen danach wie bei allen Tieren.</summary>
    void NightDefeated(Animal e)
    {
        e.night.here = false;
        CalmDown(e);
        if (e.kind == KindSquid)
            FadeBubbles();
        if (e.kind == KindYeti)
            yetiWait = YetiPause();
    }

    /// <summary>Bricht den Angriff ab.</summary>
    void CalmDown(Animal e)
    {
        NightState n = e.night;
        if (e.kind == KindSnail)
            PickGear(n);
        e.wind = 0;
        n.phase = NightCalm;
        n.time = 0;
        n.reach = 0;
        n.speed = Vector2.zero;
        n.laugh = 0;
        n.landed = false;
    }

    /// <summary>Aufgewirbelter Boden, passend zum Biom.</summary>
    void GroundPuff(Animal e, int count, float size = .13f, float back = 0)
    {
        if (D(e.x, e.z) > 60)
            return;
        Burst(
            e.x - Sin(e.dir) * back,
            e.y + .15f,
            e.z - Cos(e.dir) * back,
            e.kind == KindYeti || e.kind == KindSquid ? "flake" : "coal",
            count,
            size
        );
    }

    /// <summary>Holt das Nachttier dieses Bioms vor die Figur (Debug-Menü, Seite Actions).</summary>
    void CallNightCreature()
    {
        foreach (Animal e in creatures)
        {
            if (e.night == null || SpeciesOf(e).biome != biome || e.health <= 0 || !e.night.here)
                continue;
            for (float far = 11; far > 4; far -= 1)
            {
                float a = x + Sin(yaw) * far,
                    c = z + Cos(yaw) * far;
                if (!NightGround(e, a, c, H(a, c)))
                    continue;
                e.x = a;
                e.z = c;
                e.y = H(a, c);
                CalmDown(e);
                return;
            }
        }
    }

    // ------------------------------------------------------------------ Gemeinsames Verhalten

    /// <summary>Aufmerksamkeit, Laute, Angriffsablauf und Bewegung eines anwesenden Nachttiers.</summary>
    void NightLife(int index, Animal e, float nightLevel, float dt)
    {
        NightState n = e.night;
        Species species = SpeciesOf(e);
        float dis = D(e.x, e.z);
        // Wer im selben Biom ist, wird auch aus der Ferne umschlichen
        if (dis > Max(57, cfg.seeAnimals) && biome != species.biome)
            return;
        e.timer -= dt;
        e.voice -= dt;
        e.breathTimer -= dt;
        e.flash = Max(0, e.flash - dt);
        e.alert = Max(0, e.alert - dt);
        n.jolt = Max(0, n.jolt - dt);
        n.laugh = Max(0, n.laugh - dt);
        n.time += dt;
        bool ready = n.shown >= 1;
        if (n.phase == NightCalm || !ready)
        {
            if (Notice(e, species, dis, nightLevel, ready && Abs(y - e.y) < 6))
                e.timer = Max(e.timer, .8f);
        }
        if (e.voice <= 0 && dis < 22 && ready)
        {
            SoundAt(e.id, e.angry ? .5f : .34f, e.x, e.y + 1.4f, e.z);
            e.voice = Rand(3.2f, 6.5f);
        }
        if (e.kind == KindYeti && dis < 36 && e.breathTimer <= 0)
        {
            SpawnBreath(
                e.x + Sin(e.dir) * species.mouthForward,
                e.y + species.mouthY,
                e.z + Cos(e.dir) * species.mouthForward,
                e.dir,
                species.breath
            );
            e.breathTimer = Rand(1.4f, 2.4f);
        }
        float rush = (1 + cfg.nightRush * nightLevel) * (e.angry ? cfg.chase : cfg.patrol);
        if (!ready)
            rush = 0;
        switch (e.kind)
        {
            case KindOwl:
                OwlLife(index, e, species, dis, nightLevel, rush, dt);
                break;
            case KindSnail:
                SnailLife(index, e, species, dis, nightLevel, rush, dt);
                break;
            case KindYeti:
                YetiLife(index, e, species, dis, nightLevel, rush, dt);
                break;
            case KindSquid:
                SquidLife(index, e, species, dis, nightLevel, rush, dt);
                break;
        }
        float dx = .8f * Sin(e.dir),
            dz = .8f * Cos(e.dir);
        e.slope = Lerp(
            e.slope,
            Mathf.Clamp((H(e.x - dx, e.z - dz) - H(e.x + dx, e.z + dz)) * .62f, -.4f, .4f),
            dt * 9
        );
    }

    void Enter(NightState n, int phase, float span)
    {
        n.phase = phase;
        n.time = 0;
        n.span = span;
    }

    /// <summary>Beginnt den Angriff: Warnklang, Warnzeichen und sichtbares Ausholen.</summary>
    void BeginWindup(Animal e, Species species, float nightLevel)
    {
        NightState n = e.night;
        e.wind = e.windSpan = species.windup * Mathf.Lerp(1, cfg.nightWindup, nightLevel);
        e.timer = species.cooldown * Mathf.Lerp(1, cfg.nightPause, nightLevel);
        n.landed = false;
        n.side = -n.side;
        Enter(n, NightWindup, e.windSpan);
        SoundAt(e.id + "Atk", .75f, e.x, e.y + 1.2f, e.z);
    }

    /// <summary>Zählt das Ausholen herunter und richtet das Tier aus. Liefert true, wenn der Schlag beginnt.</summary>
    bool TickWindup(Animal e, float turn, float dt, float offset = 0)
    {
        NightState n = e.night;
        if (n.time < NightAimed * n.span)
            TurnTo(e, Atan2(x - e.x, z - e.z) + offset, turn, dt);
        e.wind = Max(0, n.span - n.time);
        return n.time >= n.span;
    }

    void TurnTo(Animal e, float goal, float rate, float dt) =>
        e.dir += Mathf.Clamp(Delta(goal - e.dir), -rate * dt, rate * dt);

    bool NightSees(Animal e) =>
        Segment(e.x, e.y + 1.1f, e.z, x - e.x, y + 1.1f - e.y - 1.1f, z - e.z, .1f, false) > .97f;

    /// <summary>Schaden samt Stoß in Schlagrichtung.</summary>
    void NightHit(Animal e, float nightLevel, Vector2 way, float push)
    {
        e.night.landed = true;
        bool hurts = state == StatePlaying && invul <= 0 && grapple <= 0;
        Bite(e, nightLevel);
        if (!hurts || state != StatePlaying)
            return;
        u += way.x * push;
        w += way.y * push;
        shake = Max(shake, .2f);
    }

    /// <summary>
    /// Ziel beim Umherstreifen. Ist die Figur im Biom, kreist das Tier meist in einiger Entfernung um sie herum, sonst
    /// begegnete man einem einzelnen Tier fast nie.
    /// </summary>
    Vector2 ProwlGoal(Animal e, Species species, float dt)
    {
        NightState n = e.night;
        n.goalTime -= dt;
        if (n.goalTime > 0 && Dist(n.goal.x - e.x, n.goal.y - e.z) > 1.6f)
            return n.goal;
        bool stalk = biome == species.biome && Rand(0, 1) < cfg.nightProwl;
        n.goal = new Vector2(e.ox, e.oz);
        for (int attempt = 0; attempt < 14; attempt++)
        {
            float angle = Rand(0, 6.283f),
                far = stalk ? Rand(12, 21) : Rand(4, 24);
            float a = (stalk ? x : e.ox) + Sin(angle) * far,
                c = (stalk ? z : e.oz) + Cos(angle) * far;
            if (Zone(a, c) != species.biome || Edge(a, c) > -5 || H(a, c) < -.6f)
                continue;
            n.goal = new Vector2(a, c);
            break;
        }
        n.goalTime = Rand(5, 10);
        return n.goal;
    }

    /// <summary>Boden, auf dem ein Nachttier stehen darf: eigenes Biom, nicht am Weltrand, nicht im tiefen Wasser.</summary>
    bool NightGround(Animal e, float a, float c, float height) =>
        Zone(a, c) == SpeciesOf(e).biome && Edge(a, c) < -2.4f && height > -1.2f;

    bool NightStep(Animal e, Species species, float dx, float dz)
    {
        Resolve(e.x + dx, e.y, e.z + dz, species.radius, 1.6f, false);
        float ground = H(solvedX, solvedZ);
        if (Abs(ground - e.y) > .26f || !NightGround(e, solvedX, solvedZ, ground))
            return false;
        e.x = solvedX;
        e.z = solvedZ;
        return true;
    }

    /// <summary>
    /// Bewegt ein Nachttier am Boden, notfalls an Hindernissen entlang. Liefert den Anteil des gewünschten Wegs, der
    /// möglich war: Kleine Werte bedeuten, dass etwas im Weg steht.
    /// </summary>
    float NightMove(int index, Animal e, Species species, Vector2 speed, float dt)
    {
        float oldX = e.x,
            oldZ = e.z;
        Vector2 apart = KeepApart(index, species) * .5f;
        float dx = (speed.x + apart.x) * dt,
            dz = (speed.y + apart.y) * dt;
        if (!NightStep(e, species, dx, dz) && !NightStep(e, species, dx, 0))
            NightStep(e, species, 0, dz);
        e.y = H(e.x, e.z);
        float travel = Dist(e.x - oldX, e.z - oldZ),
            wished = speed.magnitude * dt;
        e.pace = Lerp(e.pace, Sat(travel / (dt * 2.4f)), dt * 8);
        e.stride += travel * cfg.animalCadence * species.step;
        return wished < .001f ? 1 : travel / wished;
    }

    // ------------------------------------------------------------------ Eule: fliegt mit vier Hubpropellern und tritt mit Gummibeinen

    void OwlLife(
        int index,
        Animal e,
        Species species,
        float dis,
        float nightLevel,
        float rush,
        float dt
    )
    {
        NightState n = e.night;
        var way = new Vector2(Sin(e.dir), Cos(e.dir));
        Vector2 speed = Vector2.zero;
        if (n.phase == NightWindup)
        {
            if (TickWindup(e, 6, dt))
            {
                Enter(n, NightStrike, Max(.05f, cfg.owlKickTime));
                SoundAt("owlKick", .8f, e.x, e.y + 1, e.z);
            }
        }
        else if (n.phase == NightStrike)
        {
            // Der Fuß schießt geradeaus. Eine Wand hält ihn auf.
            float before = n.reach;
            n.reach = cfg.owlKickLength * Sat(n.time / n.span);
            float free = Segment(
                e.x,
                e.y + .9f,
                e.z,
                way.x * n.reach,
                0,
                way.y * n.reach,
                .12f,
                false
            );
            bool blocked = free < .99f;
            if (blocked)
                n.reach *= free;
            float ahead = (x - e.x) * way.x + (z - e.z) * way.y,
                beside = Abs((x - e.x) * way.y - (z - e.z) * way.x);
            if (
                !n.landed
                && ahead > Min(before, .3f) - .35f
                && ahead < n.reach + .35f
                && beside < .5f
                && Abs(y + .2f - e.y) < 1.4f
            )
            {
                // Der Fuß bleibt am Ziel stehen und federt von dort zurück
                n.reach = Max(.3f, ahead - .15f);
                NightHit(e, nightLevel, way, cfg.owlPush);
                Burst(x, y + 1, z, "ember", 8, .08f);
                blocked = true;
            }
            if (blocked || n.time >= n.span)
                Enter(n, NightReturn, .55f);
        }
        else if (n.phase == NightReturn)
        {
            n.reach *= Mathf.Pow(.0009f, dt / n.span);
            if (n.time >= n.span)
            {
                n.reach = 0;
                Enter(n, NightCalm, 0);
            }
        }
        else
        {
            float tx,
                tz;
            if (e.angry)
            {
                // Zwischen zwei Tritten springt sie seitlich um die Figur herum
                float ring = Min(species.strike, cfg.owlKickLength) * .72f;
                float bearing = Atan2(e.x - x, e.z - z) + (e.timer > 0 ? .5f * n.side : 0);
                tx = x + Sin(bearing) * ring;
                tz = z + Cos(bearing) * ring;
                if (
                    e.timer <= 0
                    && dis < Min(species.strike, cfg.owlKickLength - .3f)
                    && dis > .8f
                    && grapple <= 0
                    && NightSees(e)
                )
                {
                    BeginWindup(e, species, nightLevel);
                    return;
                }
            }
            else
            {
                Vector2 goal = ProwlGoal(e, species, dt);
                tx = goal.x;
                tz = goal.y;
            }
            float far = Dist(tx - e.x, tz - e.z);
            float wished = (e.angry ? species.speed : species.stroll) * rush * Sat(far - .3f);
            // Die Propeller tragen sie gleichmäßig, sie beschleunigt und bremst weich
            var wanted = new Vector2(tx - e.x, tz - e.z) / Max(.01f, far) * wished;
            speed = Vector2.Lerp(n.speed, wanted, dt * 3.2f);
            if (e.flash > 0)
                speed = new Vector2(e.x - x, e.z - z).normalized * 2.9f;
            TurnTo(
                e,
                e.angry ? Atan2(x - e.x, z - e.z) : Atan2(tx - e.x, tz - e.z),
                species.turn * cfg.turnRate,
                dt
            );
        }
        float oldDir = n.steer;
        n.steer = e.dir;
        n.speed = speed;
        // Zum Tritt sinkt sie auf Beinhöhe herab, sonst hält sie ihre Flughöhe
        n.hopSize = Lerp(
            n.hopSize,
            n.phase != NightCalm ? 0
                : e.angry && dis < 5 ? .55f
                : 1,
            dt * 2.6f
        );
        n.lean = Lerp(n.lean, Mathf.Clamp(-Delta(e.dir - oldDir) / dt * .16f, -.4f, .4f), dt * 4);
        n.whirr -= dt;
        if (n.whirr <= 0)
        {
            n.whirr = .92f;
            if (D(e.x, e.z) < 34)
                SoundAt("rotorHum", e.angry ? .5f : .38f, e.x, e.y + OwlHeight(e), e.z);
        }
        NightMove(index, e, species, speed, dt);
    }

    /// <summary>Höhenverlauf eines Sprungs: erst ducken (0), dann ein Bogen bis 1 und zurück.</summary>
    static float HopAir(float hop) => hop < .3f ? 0 : Sin((hop - .3f) / .7f * 3.14159f);

    void TickHop(Animal e, bool moving, float rate, string landing, float dt)
    {
        NightState n = e.night;
        n.hopSize = Lerp(n.hopSize, moving ? 1 : 0, dt * 6);
        n.hopRate = moving || n.hop > .02f ? rate * cfg.animalCadence : 0;
        float before = n.hop;
        n.hop += n.hopRate * dt;
        if (n.hop < 1)
            return;
        n.hop = moving ? n.hop - 1 : 0;
        if (D(e.x, e.z) > 26 || before <= .5f)
            return;
        SoundAt(landing, .36f, e.x, e.y + .2f, e.z);
        GroundPuff(e, 4, .06f);
    }

    // ------------------------------------------------------------------ Riesenschnecke: fährt auf Ketten wie ein Panzer, driftet und überrollt

    void SnailLife(
        int index,
        Animal e,
        Species species,
        float dis,
        float nightLevel,
        float rush,
        float dt
    )
    {
        NightState n = e.night;
        // Rückwärts: Das Heck zeigt zur Figur, alles andere läuft gleich
        float heading = n.reverse ? -1 : 1,
            rear = n.reverse ? 3.1415927f : 0;
        n.back = Mathf.MoveTowards(n.back, n.reverse && e.angry ? 1 : 0, dt * 2.5f);
        var way = new Vector2(Sin(e.dir), Cos(e.dir)) * heading;
        float push = 0, // Antrieb in Blickrichtung (m/s)
            pull = 2.6f, // so schnell nimmt sie das Tempo auf
            grip = 3.4f; // so schnell endet das Rutschen zur Seite
        float oldDir = e.dir;
        if (n.phase == NightWindup)
        {
            // Bremse getreten, die Ketten drehen durch
            pull = 7;
            grip = 8;
            n.spinRate = Lerp(n.spinRate, 46 * heading, dt * 4);
            Smoke(e, .07f, dt);
            if (TickWindup(e, 3.4f, dt, rear))
            {
                Enter(n, NightStrike, cfg.snailChargeTime);
                SoundAt("tireDrift", .8f, e.x, e.y + .5f, e.z);
                GroundPuff(e, 9, .2f, 1);
            }
        }
        else if (n.phase == NightStrike)
        {
            TurnTo(e, Atan2(x - e.x, z - e.z) + rear, dis > 3 ? cfg.snailSteer : 0, dt);
            push = cfg.snailCharge * (n.reverse ? -cfg.snailReverseSpeed : 1);
            pull = 6;
            grip = 6;
            Smoke(e, .12f, dt);
            if (n.time >= n.span || n.landed && n.time > .25f)
                StartDrift(e, 1.25f);
        }
        else if (n.phase == NightReturn)
        {
            // Handbremse: Das Heck bricht aus, sie rutscht quer weiter
            float spin = cfg.snailDrift * n.side * Sq(1 - Sat(n.time / n.span));
            if (n.jolt <= 0)
                e.dir += spin * dt;
            pull = 1.5f;
            grip = .9f;
            Smoke(e, .06f, dt);
            if (n.time >= n.span)
            {
                Enter(n, NightCalm, 0);
                PickGear(n);
            }
        }
        else
        {
            Vector2 goal = e.angry ? new Vector2(x, z) : ProwlGoal(e, species, dt);
            float bearing = Atan2(goal.x - e.x, goal.y - e.z);
            float off = Abs(Delta(bearing - e.dir));
            push = (e.angry ? species.speed : species.stroll) * rush;
            // Im Rückwärtsgang dreht sie der Figur das Heck zu
            bool backs = n.reverse && e.angry && !(dis < 4.2f && e.timer > 0);
            if (backs)
            {
                bearing += rear;
                off = Abs(Delta(bearing - e.dir));
            }
            // Zu nah zum Anfahren: Ohne neuen Anlauf bliebe sie für immer in der Figur stehen
            if (e.angry && dis <= 2.2f && e.timer <= 0)
                e.timer = 1.2f;
            if (e.angry && dis < 4.2f && e.timer > 0)
            {
                // Nach dem Angriff holt sie im Bogen neuen Anlauf
                bearing = Atan2(e.x - x, e.z - z) + .7f * n.side;
                off = 0;
            }
            else if (
                e.angry
                && e.timer <= 0
                && dis < species.strike
                && dis > 2.2f
                && off < 1.1f
                && grapple <= 0
                && NightSees(e)
            )
            {
                BeginWindup(e, species, nightLevel);
                if (n.reverse)
                    SoundAt("snailBeep", cfg.snailBeep, e.x, e.y + 1, e.z);
                return;
            }
            // Wie ein Panzer: erst auf der Stelle drehen, die Ketten laufen gegeneinander, dann geradeaus anfahren
            push *= Sat((cfg.snailPivot - off) / Max(.1f, cfg.snailPivot * .6f)) * (backs ? -cfg.snailReverseSpeed : 1);
            TurnTo(e, bearing, cfg.snailTurn * cfg.turnRate, dt);
            pull = 1.7f;
            grip = cfg.snailGrip * 9; // Ketten rutschen nicht zur Seite
            if (e.flash > 0)
                push *= .3f;
        }
        Drive(index, e, species, push, pull, grip, dt, out float moved);
        RunOverAnimals(index, e, n);
        float along = Vector2.Dot(n.speed, new Vector2(Sin(e.dir), Cos(e.dir)));
        float turned = Delta(e.dir - oldDir) / dt;
        if (n.phase != NightWindup)
            n.spinRate = Lerp(n.spinRate, along / TrackRadius, dt * 9);
        // Beim Drehen läuft die äußere Kette schneller als die innere
        float twist = n.phase == NightWindup ? 0 : turned * TrackSide * .88f;
        n.tread +=
            new Vector2(n.spinRate * TrackRadius + twist, n.spinRate * TrackRadius - twist) * dt;
        n.whirr -= dt * (Abs(along) + Abs(twist) + .15f * Abs(n.spinRate));
        if (n.whirr <= 0)
        {
            n.whirr = 1.5f; // je anderthalb Meter Kette ein Rasseln
            if (D(e.x, e.z) < 34)
                SoundAt("trackClank", .42f, e.x, e.y + .3f, e.z);
        }
        float slide = n.speed.x * Cos(e.dir) - n.speed.y * Sin(e.dir); // Rutschen nach rechts
        n.steer = Lerp(
            n.steer,
            n.phase == NightReturn ? -.55f * n.side : Mathf.Clamp(turned * .35f, -.5f, .5f),
            dt * 7
        );
        n.lean = Lerp(n.lean, Mathf.Clamp(slide * .055f + turned * .05f, -.3f, .3f), dt * 6);
        if (n.phase == NightStrike || n.phase == NightReturn && n.speed.magnitude > 5)
        {
            float ahead = (x - e.x) * way.x + (z - e.z) * way.y,
                beside = Abs((x - e.x) * way.y - (z - e.z) * way.x);
            if (!n.landed && ahead > -1.5f && ahead < 1.75f && beside < .95f && Abs(y - e.y) < 1.5f)
            {
                NightHit(e, nightLevel, way, 4.5f);
                n.jolt = .4f;
            }
            if (n.phase == NightStrike && moved < .4f && n.time > .15f)
            {
                // Gegen einen Baum gefahren: Sie braucht einen Moment, bis sie sich fängt
                n.jolt = .9f;
                n.speed *= -.3f;
                shake = Max(shake, .16f * Sat(1 - dis / 16));
                SoundAt("thump", .8f, e.x, e.y + 1, e.z);
                GroundPuff(e, 14, .2f, -heading);
                StartDrift(e, 1.9f);
            }
        }
    }

    /// <summary>Entscheidet nach jedem Angriff, ob sie den nächsten vorwärts oder im Rückwärtsgang fährt.</summary>
    void PickGear(NightState n) => n.reverse = Rand(0, 1) < cfg.snailReverse;

    /// <summary>
    /// Die Schnecke achtet nicht auf andere Tiere: Wer ihr im Weg steht, wird platt gefahren und flieht danach in den
    /// Boden. Verschont bleiben Freunde, Gorilla, Erfinder und der Träger des Seils, damit keine Quest darunter leidet.
    /// </summary>
    void RunOverAnimals(int index, Animal e, NightState n)
    {
        float speed = n.speed.magnitude;
        if (cfg.snailSquash < .5f || speed < cfg.snailSquashSpeed)
            return;
        Vector2 way = n.speed / speed;
        for (int i = 0; i < creatures.Count; i++)
        {
            Animal other = creatures[i];
            if (
                i == index
                || other.health <= 0
                || other.night != null
                || other.kind is KindFish or KindShark or KindWasp or KindBird or KindGorilla
                || other == inventor
                || other == ropeCarrier
                || Peaceful(other)
                || Abs(other.y - e.y) > 1
            )
                continue;
            float dx = other.x - e.x,
                dz = other.z - e.z,
                ahead = dx * way.x + dz * way.y,
                beside = Abs(dx * way.y - dz * way.x);
            if (ahead < -.4f || ahead > cfg.snailSquashReach || beside > .95f)
                continue;
            other.health = 0;
            other.flat = true;
            other.wind = other.recovery = 0;
            other.death = BurrowSeconds + cfg.snailFlat;
            StartRespawn(other);
            n.jolt = Max(n.jolt, .4f);
            SoundAt("snailSquash", cfg.snailSquashVolume, other.x, other.y + .4f, other.z);
            SoundAt(other.id, .5f, other.x, other.y + .5f, other.z);
            Burst(other.x, other.y + .3f, other.z, "coal", 10, .1f);
        }
    }

    void StartDrift(Animal e, float span)
    {
        NightState n = e.night;
        n.side = Delta(Atan2(x - e.x, z - e.z) - e.dir) < 0 ? -1 : 1;
        if (n.reverse)
            n.side = -n.side; // wirft die Schnauze herum wie bei einer Rückwärtswende
        Enter(n, NightReturn, span);
        SoundAt("tireDrift", .6f, e.x, e.y + .5f, e.z);
    }

    /// <summary>Fährt auf Rädern oder Schwebebrett: Antrieb nur in Blickrichtung, zur Seite rutscht es aus.</summary>
    void Drive(
        int index,
        Animal e,
        Species species,
        float push,
        float pull,
        float grip,
        float dt,
        out float moved
    )
    {
        NightState n = e.night;
        var front = new Vector2(Sin(e.dir), Cos(e.dir));
        var right = new Vector2(front.y, -front.x);
        float along = Vector2.Dot(n.speed, front),
            across = Vector2.Dot(n.speed, right);
        along = Lerp(along, push, pull * dt);
        across *= Mathf.Exp(-grip * dt);
        n.speed = front * along + right * across;
        moved = NightMove(index, e, species, n.speed, dt);
        if (moved < .3f)
            n.speed *= .9f;
    }

    /// <summary>Rauch der Reifen oder Schnee unter dem Brett.</summary>
    void Smoke(Animal e, float pause, float dt)
    {
        NightState n = e.night;
        n.smoke -= dt;
        if (n.smoke > 0 || D(e.x, e.z) > 45)
            return;
        n.smoke = pause;
        for (int s = -1; s <= 1; s += 2)
            Burst(
                e.x - Sin(e.dir) * .8f + Cos(e.dir) * .6f * s,
                e.y + .12f,
                e.z - Cos(e.dir) * .8f - Sin(e.dir) * .6f * s,
                e.kind == KindYeti ? "flake" : "coal",
                1,
                e.kind == KindYeti ? .09f : .2f
            );
    }

    // ------------------------------------------------------------------ Jeti: Slalom auf dem Brett, Sägehände voraus

    void YetiLife(
        int index,
        Animal e,
        Species species,
        float dis,
        float nightLevel,
        float rush,
        float dt
    )
    {
        NightState n = e.night;
        float push = 0,
            pull = 2.4f,
            grip = 2.6f,
            whirl = 0;
        float oldDir = e.dir;
        if (n.phase == NightWindup)
        {
            pull = 5;
            grip = 5;
            whirl = 34 * Sat(n.time / n.span * 1.2f);
            if (TickWindup(e, 4, dt))
            {
                Enter(n, NightStrike, cfg.yetiChargeTime);
                n.whirr = 0;
                GroundPuff(e, 10, .13f, 1);
            }
        }
        else if (n.phase == NightStrike)
        {
            whirl = 34;
            push = cfg.yetiCharge;
            pull = 5;
            grip = 4;
            TurnTo(e, Atan2(x - e.x, z - e.z), dis > 2.4f ? cfg.yetiSteer : 0, dt);
            Smoke(e, .05f, dt);
            var way = new Vector2(Sin(e.dir), Cos(e.dir));
            float ahead = (x - e.x) * way.x + (z - e.z) * way.y,
                beside = Abs((x - e.x) * way.y - (z - e.z) * way.x);
            if (
                !n.landed
                && ahead > -.5f
                && ahead < 1.75f * cfg.yetiSawSize
                && beside < .85f * cfg.yetiSawSize
                && Abs(y - e.y) < 2
            )
            {
                NightHit(e, nightLevel, way, 5);
                Burst(x, y + 1.2f, z, "flake", 14, .1f);
                SoundAt("flameFist", .5f, x, y + 1, z);
            }
            if (n.time >= n.span || n.landed && n.time > .4f)
                StartCarve(e);
        }
        else if (n.phase == NightReturn)
        {
            // Ausschwingen: Er zieht im Bogen vorbei, die Hände laufen aus
            whirl = 34 * Sq(1 - Sat(n.time / n.span));
            push = species.speed * .8f;
            e.dir += 1.9f * n.side * dt;
            Smoke(e, .08f, dt);
            if (n.time >= n.span)
                Enter(n, NightCalm, 0);
        }
        else if (n.laugh > 0)
        {
            pull = 4;
            TurnTo(e, Atan2(x - e.x, z - e.z), 4, dt);
        }
        else
        {
            Vector2 goal = e.angry ? new Vector2(x, z) : ProwlGoal(e, species, dt);
            float bearing = Atan2(goal.x - e.x, goal.y - e.z);
            float off = Abs(Delta(bearing - e.dir));
            push = (e.angry ? species.speed : species.stroll) * rush;
            if (e.angry && e.timer > 0)
                bearing = Atan2(e.x - x, e.z - z) + n.side * (dis < 6 ? .9f : 1.9f);
            else if (
                e.angry
                && dis < species.strike
                && dis > 2.4f
                && off < 1.2f
                && grapple <= 0
                && NightSees(e)
            )
            {
                BeginWindup(e, species, nightLevel);
                return;
            }
            bearing += .45f * Sin(clock * 1.9f + e.phase);
            TurnTo(e, bearing, species.turn * cfg.turnRate, dt);
            if (e.flash > 0)
                push *= .3f;
        }
        Drive(index, e, species, push, pull, grip, dt, out float moved);
        if (n.phase == NightStrike && moved < .4f && n.time > .15f)
        {
            n.jolt = .5f;
            n.speed *= -.4f;
            SoundAt("thump", .6f, e.x, e.y + 1, e.z);
            StartCarve(e);
        }
        n.spinRate = Lerp(n.spinRate, whirl, dt * 7);
        n.spin = Mathf.Repeat(n.spin + n.spinRate * dt, 6.2831853f);
        n.whirr -= dt;
        if (n.phase == NightStrike && n.whirr <= 0)
        {
            SoundAt("sawHands", .7f, e.x, e.y + 1.5f, e.z);
            n.whirr = 1;
        }
        float turned = Delta(e.dir - oldDir) / dt;
        n.lean = Lerp(
            n.lean,
            Mathf.Clamp(-turned * .14f, -.38f, .38f) * Sat(n.speed.magnitude * .4f),
            dt * 5
        );
    }

    void StartCarve(Animal e)
    {
        e.night.side = Delta(Atan2(x - e.x, z - e.z) - e.dir) < 0 ? 1 : -1;
        Enter(e.night, NightReturn, 1.1f);
    }

    /// <summary>
    /// Anschluss für den Schneeball: Er schadet dem Jeti nicht, der Jeti lacht darüber. Dasselbe tut er über
    /// die Hiebe des Gorillas, solange der noch keine Eisarme hat (Creatures/Fernlicht.IceBanana.cs).
    /// </summary>
    bool LaughAtSnowball(Animal e)
    {
        if (e.kind != KindYeti)
            return false;
        NightState n = e.night;
        if (n.phase == NightCalm && n.laugh <= 0)
        {
            n.laugh = 1.9f;
            SoundAt("yetiLaugh", .8f, e.x, e.y + 2, e.z);
        }
        return true;
    }

    // ------------------------------------------------------------------ Königstintenfisch: hüpft und schickt Blubberblasen

    void SquidLife(
        int index,
        Animal e,
        Species species,
        float dis,
        float nightLevel,
        float rush,
        float dt
    )
    {
        NightState n = e.night;
        Vector2 speed = Vector2.zero;
        if (n.phase == NightWindup)
        {
            TurnTo(e, Atan2(x - e.x, z - e.z), 5, dt);
            if (TickWindup(e, 5, dt))
            {
                n.sent = 0;
                Enter(n, NightStrike, 1);
                SoundAt("squidBubbles", .75f, e.x, e.y + 2, e.z);
            }
        }
        else if (n.phase == NightStrike)
        {
            TurnTo(e, Atan2(x - e.x, z - e.z), 2, dt);
            int count = Mathf.RoundToInt(cfg.squidBubbles);
            while (n.sent < count && n.time >= n.span * n.sent / count)
                SendBubble(e, n.sent++);
            if (n.time >= n.span)
                Enter(n, NightReturn, .7f);
        }
        else if (n.phase == NightReturn)
        {
            if (n.time >= n.span)
                Enter(n, NightCalm, 0);
        }
        else
        {
            float tx,
                tz;
            if (e.angry)
            {
                if (
                    e.timer <= 0
                    && dis < species.strike
                    && n.hop < .25f
                    && grapple <= 0
                    && NightSees(e)
                )
                {
                    BeginWindup(e, species, nightLevel);
                    return;
                }
                // Hält Abstand und umkreist die Figur
                float bearing = Atan2(e.x - x, e.z - z) + .45f * n.side;
                tx = x + Sin(bearing) * cfg.squidDistance;
                tz = z + Cos(bearing) * cfg.squidDistance;
            }
            else
            {
                Vector2 goal = ProwlGoal(e, species, dt);
                tx = goal.x;
                tz = goal.y;
            }
            float far = Dist(tx - e.x, tz - e.z);
            float wished = (e.angry ? species.speed : species.stroll) * rush * Sat(far - .3f);
            speed =
                new Vector2(tx - e.x, tz - e.z)
                / Max(.01f, far)
                * wished
                * (HopAir(n.hop) > 0 ? 1.4f : .05f);
            if (e.flash > 0)
                speed = new Vector2(e.x - x, e.z - z).normalized * 2.6f;
            TurnTo(
                e,
                e.angry ? Atan2(x - e.x, z - e.z) : Atan2(tx - e.x, tz - e.z),
                species.turn * cfg.turnRate,
                dt
            );
            TickHop(e, wished > .3f, e.angry ? 1.5f : 1.1f, "squidHop", dt);
        }
        if (n.phase != NightCalm)
        {
            n.hop = 0;
            n.hopRate = 0;
            n.hopSize = Lerp(n.hopSize, 0, dt * 9);
        }
        // Hängt er an einem Hindernis, umkreist er die Figur andersherum
        if (NightMove(index, e, species, speed, dt) < .2f && speed.sqrMagnitude > 1)
        {
            n.jolt += dt * 2;
            if (n.jolt > .4f)
            {
                n.side = -n.side;
                n.jolt = 0;
                n.goalTime = 0;
            }
        }
    }
}

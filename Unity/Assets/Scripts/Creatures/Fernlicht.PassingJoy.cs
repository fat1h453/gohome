using UnityEngine;

// Befreundete Dschungeltiere freuen sich jedes Mal, wenn die Figur an ihnen vorbeiläuft: Sie drehen sich zu ihr, zeigen
// ein paar Gesten ihrer Art und jubeln. Affen klettern dafür vom Baum, Papageien kommen herunter und drehen eine Runde um
// sie. Erst wer außer Reichweite war, freut sich wieder. Nachts schlafen sie, siehe Fernlicht.JunglePeace.cs.
// Regler: Debug-Seite Jungle, Zeilen "Passing by".
public sealed partial class Fernlicht
{
    /// <summary>Bemerkt die Figur und zählt die Freude weiter. Liefert true, solange sich das Tier freut.</summary>
    bool Rejoices(Animal e, float distance, float radius, float dt)
    {
        if (cfg.passJoy < .5f || state != StatePlaying)
        {
            e.glad = 0;
            return false;
        }
        if (distance > radius * 1.15f + .3f)
            e.gladSeen = false; // beim nächsten Vorbeilaufen wieder
        if (e.glad > 0)
        {
            e.glad -= dt;
            if (e.glad <= 0)
                e.gladRest = cfg.passPause;
            return true;
        }
        e.gladRest = Max(0, e.gladRest - dt);
        if (e.gladSeen || distance > radius || e.gladRest > 0)
            return false;
        e.gladSeen = true;
        e.glad = e.gladSpan = Max(.2f, cfg.passTime) * Rand(.85f, 1.15f);
        e.moodClock = Whole(Rand(0, 5)) * Max(.3f, cfg.passBeat); // nicht immer mit derselben Geste anfangen
        e.voice = Rand(0, .25f);
        return true;
    }

    /// <summary>Dieses Tier darf sich gerade freuen: keine Szene, kein Felsen, kein Schlaf.</summary>
    bool MayRejoice(Animal e) =>
        jungleScene == SceneNone
        && !Flinging
        && (!JungleSleeps || cfg.passNight > .5f)
        && !(BoulderScene && (e.kind == KindGorilla || e.kind == KindMonkey))
        && !(apeFollows && e.kind == KindGorilla);

    /// <summary>Freude am Boden: zur Figur schauen, Gesten zeigen, jubeln.</summary>
    void TickGlad(Animal e, ref Mood goal, float dt)
    {
        FaceFriend(e, x, z, dt);
        e.moodClock += dt;
        int[] list = JoyList(e);
        float beat = e.moodClock / Max(.3f, cfg.passBeat);
        ShowJoy(list[Whole(beat) % list.Length], beat - Whole(beat), ref goal);
        if (e.voice > 0)
            return;
        JungleSound(HappySound(e), .55f * cfg.passVolume, e.x, e.y + 1, e.z);
        e.voice = Rand(1.3f, 2.4f);
    }

    /// <summary>Ein Papagei bemerkt die Figur unter sich. Er kommt herunter, kreist einmal um sie und krächzt fröhlich.</summary>
    void TickGladBird(Animal bird, float dt)
    {
        if (!Peaceful(bird) || !MayRejoice(bird))
        {
            bird.glad = 0;
            return;
        }
        bird.voice -= dt;
        if (!Rejoices(bird, D(bird.x, bird.z), cfg.passBirds, dt) || bird.voice > 0)
            return;
        SoundAt("parrotHappy", .5f * cfg.passVolume * cfg.jungleVolume, bird.x, bird.y, bird.z);
        bird.voice = Rand(1.4f, 2.6f);
    }

    /// <summary>Blendet einen fröhlichen Papagei von seiner Kreisbahn auf eine enge Runde um die Figur.</summary>
    void GladFlight(int i, Animal bird)
    {
        if (bird.glad <= 0)
            return;
        float since = bird.gladSpan - bird.glad,
            part = Curve(Sat(since / 1.3f)) * Curve(Sat(bird.glad / 1.3f)),
            turn = clock * 2.4f + i * .8976f;
        BlendBird(
            bird,
            new Vector3(
                x + 2.9f * Sin(turn),
                y + 2.9f + .35f * (i % 3) + .5f * Abs(Sin(clock * 5 + i)),
                z + 2.9f * Cos(turn)
            ),
            turn + 1.5707963f,
            part
        );
    }
}

using UnityEngine;

// Angeln von Hand: Ist die Angel ausgerüstet, wirft die Angriffstaste sie aus. Ein Fisch in Reichweite beißt an, am
// Riesenfelsen verhakt sich der Haken, sonst holt die Figur die Schnur leer wieder ein. Es gibt absichtlich keinen
// Hinweis dazu, man soll selbst darauf kommen. Haltung und Schnur: Fernlicht.Gestures.cs.
public sealed partial class Fernlicht
{
    const float ReelBack = .55f; // so lange holt sie die leere Schnur ein (s)

    float castRun = -1; // Sekunden seit dem Auswerfen, -1 = Schnur ist eingeholt
    Vector3 castAt; // dort landet der Schwimmer
    Vector3 castFrom; // hier stand die Figur beim Auswerfen

    bool Casting => castRun >= 0;

    /// <summary>Angriffstaste mit der Angel in der Hand.</summary>
    void CastRod()
    {
        if (Casting || catchTime > 0 || !grounded || gesture != GestureNone)
            return;
        if (BoulderInReach())
        {
            StartFling();
            return;
        }
        int fish = FishInReach(0);
        dir = fish >= 0 ? Atan2(creatures[fish].x - x, creatures[fish].z - z) : yaw;
        float far = 4.2f;
        castAt = new Vector3(x + Sin(dir) * far, 0, z + Cos(dir) * far);
        castAt.y = Max(H(castAt.x, castAt.z) + .04f, InRealm ? -99 : -.93f);
        castFrom = new Vector3(x, y, z);
        castRun = 0;
        Sound("snowThrow", .3f);
    }

    /// <summary>Nummer des nächsten Fischs in Reichweite der Angel oder -1.</summary>
    int FishInReach(float extra)
    {
        int fish = InRealm ? -1 : NearestFish();
        return
            fish >= 0
            && D(creatures[fish].x, creatures[fish].z) < cfg.fishing + extra
            && Abs(creatures[fish].y - y) < 4
            ? fish
            : -1;
    }

    /// <summary>Lässt die Schnur fliegen und den Fisch anbeißen. Läuft einmal je Simulationsschritt.</summary>
    void TickCast(float dt)
    {
        if (!Casting)
            return;
        if (!RodWorn || !grounded || grapple > 0 || D(castFrom.x, castFrom.z) > 1.6f)
        {
            castRun = -1;
            return;
        }
        float before = castRun;
        castRun += dt;
        int fish = FishInReach(1);
        if (fish >= 0) // der Schwimmer treibt zum Fisch
        {
            Animal target = creatures[fish];
            float turn = Atan2(target.x - x, target.z - z),
                far = Mathf.Clamp(D(target.x, target.z), 2.2f, 5);
            castAt = new Vector3(x + Sin(turn) * far, -.93f, z + Cos(turn) * far);
            dir += Delta(turn - dir) * Sat(dt * 6);
        }
        if (before < 1.05f && castRun >= 1.05f && castAt.y < -.8f)
        {
            Sound("splash", .25f);
            Burst(castAt.x, castAt.y, castAt.z, "flake", 4, .04f);
        }
        float bite = Max(1.1f, cfg.biteTime);
        if (before < bite && castRun >= bite && fish >= 0)
        {
            castRun = -1;
            FishWithRod(1);
        }
        else if (castRun > bite + ReelBack)
            castRun = -1;
    }
}

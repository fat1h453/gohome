using UnityEngine;

// Kühlung in der Wüste: Mit erhobenem Schild speit die Schildkröte eine Fontäne in die Luft. Das Wasser steigt auf und
// fällt in einem Bogen auf die Figur. Darunter sinkt die Hitze, es bleibt nur der gewöhnliche Klimaschaden.
// Regler: Debug-Seite "Turtle Spray".
public sealed partial class Fernlicht
{
    Vector3 SprayTarget => HeroPoint + Vector3.up * (OnShell ? 1.05f : 1.72f - crouch * .31f);

    /// <summary>Wurfgeschwindigkeit und Flugzeit eines Tropfens vom Maul über den Scheitel auf den Kopf der Figur.</summary>
    void SprayArc(Vector3 start, out Vector3 launch, out float duration)
    {
        Vector3 target = SprayTarget;
        float fall = Max(1, cfg.spraySpeed),
            top = Max(start.y, target.y) + Max(.1f, cfg.sprayReach),
            rise = Sqrt(2 * fall * (top - start.y));
        duration = rise / fall + Sqrt(2 * (top - target.y) / fall);
        launch = (target - start) / duration;
        launch.y = rise;
    }

    void SprayWater(Matrix4x4 head)
    {
        Vector3 start = head.MultiplyPoint3x4(
            new Vector3(cfg.sprayMouthX, .273f + cfg.sprayMouthY, cfg.sprayMouthZ)
        );
        SprayArc(start, out Vector3 launch, out float duration);
        float fall = Max(1, cfg.spraySpeed);
        int n = Whole(cfg.sprayDrops * (liteGraphics ? .5f : 1));
        for (int i = 0; i < n; i++)
        {
            float age = Mathf.Repeat(clock / duration + (i + .4f * Scatter(i)) / n, 1),
                t = age * duration,
                // Der Strahl bleibt am Maul gebündelt und fächert erst im Fallen auf
                fan = age * age * Mathf.Tan(cfg.sprayArc * .5f * Mathf.Deg2Rad) * 1.5f,
                turn = i * 2.4f + .4f * Sin(6.283f * cfg.sprayHz * (clock - t));
            Vector3 p = start + launch * t + Vector3.down * (.5f * fall * t * t);
            p += new Vector3(Sin(turn), 0, Cos(turn)) * (fan * Sqrt(Scatter(i + 40)));
            Vector3 way = launch + Vector3.down * (fall * t);
            float size = cfg.spraySize * (.7f + .6f * Scatter(i + 7));
            ExtraPiece(
                "dropAqua",
                p,
                Quaternion.LookRotation(way),
                new Vector3(size, size, size * (1 + .16f * way.magnitude))
            );
        }
        // Tropfen springen von Kopf und Schultern ab
        Vector3 crown = SprayTarget;
        for (int i = 0; i < n / 4; i++)
        {
            float t = Mathf.Repeat(clock * 2.3f + i * .618f, 1),
                turn = i * 2.4f + Whole(clock * 2.3f + i * .618f);
            Vector3 p = crown + new Vector3(Sin(turn), 0, Cos(turn)) * (.1f + .5f * t)
                + Vector3.up * (.9f * t - 2.6f * t * t);
            ExtraPiece("dropAqua", p, Quaternion.identity, Vector3.one * (cfg.spraySize * .6f * (1 - t)));
        }
        if (n > 0)
        {
            TrailFX(ExtraFX.PlumeFx, start + launch * .12f, launch * .12f, Color.cyan, .1f, .16f);
            TrailFX(ExtraFX.PlumeFx, crown, Vector3.down * .5f, Color.cyan, .3f, .2f);
        }
    }
}

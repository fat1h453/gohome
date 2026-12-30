using UnityEngine;

// Der Schuss der Laserpistole des Inuit: ein heller, schnell fallender Pfeifton, im Speicher erzeugt. Tonhöhe und Dauer
// stehen im Debug-Menü, bei einer Änderung entsteht der Klang beim nächsten Schuss neu.
public sealed partial class Fernlicht
{
    const string LaserClip = "laserShot";

    float laserPitchMade,
        laserSecondsMade;

#if UNITY_EDITOR
    int laserShots; // für Prüfungen
#endif

    void MakeLaserSound()
    {
        const int rate = 22050;
        laserPitchMade = cfg.laserPitch;
        laserSecondsMade = cfg.laserSeconds;
        float length = Mathf.Clamp(cfg.laserSeconds, .08f, .6f),
            pitched = Mathf.Clamp(cfg.laserPitch, .5f, 2),
            phase = 0;
        var data = new float[(int)(rate * length)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)rate,
                q = i / (float)data.Length,
                tone = (260 + 2300 * Mathf.Exp(-q * 4.2f)) * pitched;
            phase += tone / rate * 6.2831853f;
            // Rechteck und Sinus gemischt klingt nach altem Spielautomaten, das Zittern nach Strahl
            float wave = .45f * Mathf.Sign(Sin(phase)) + .55f * Sin(phase * 1.5f),
                buzz = .75f + .25f * Sin(t * 6.2831853f * 58);
            data[i] = wave * buzz * .7f * Sat(t * 400) * Mathf.Pow(1 - q, 1.4f);
        }
        AddClip(LaserClip, data, rate);
    }

    /// <summary>Ein Schuss, near: 1 = direkt daneben, 0 = außer Hörweite.</summary>
    void LaserShot(float near)
    {
        // Ohne Klangausgabe (Prüfwelten) wurde nie ein Klang erzeugt
        if (laserPitchMade > 0 && (cfg.laserPitch != laserPitchMade || cfg.laserSeconds != laserSecondsMade))
            MakeLaserSound();
#if UNITY_EDITOR
        laserShots++;
#endif
        Sound(LaserClip, cfg.laserVolume * near);
    }
}

using System.Globalization;
using UnityEngine;

// Bewegungsdaten und Posen.
public sealed partial class Fernlicht
{
    /// <summary>Lädt die Bewegungsdaten aus RunCycle.csv (79 Kanäle je Bild, erzeugt mit Blender).</summary>
    void LoadRunCycle()
    {
        TextAsset asset = Resources.Load<TextAsset>("RunCycle");
        if (asset == null)
            return;
        string[] values = asset.text.Split(
            new char[] { ',', '\r', '\n' },
            System.StringSplitOptions.RemoveEmptyEntries
        );
        if (values.Length % 79 != 0)
            return;
        runCycleCount = values.Length / 79;
        runCycleData = new float[values.Length];
        for (int i = 0; i < values.Length; i++)
            runCycleData[i] = float.Parse(values[i], CultureInfo.InvariantCulture);
    }

    /// <summary>Liest einen Bewegungskanal zu einem Zeitpunkt von 0 bis 1. Ohne Daten greift eine einfache Ersatzbewegung.</summary>
    float RunPose(int column, float phase)
    {
        if (runCycleCount < 2 || runCycleData == null)
        {
            float angle = phase * 6.2831853f;
            switch (column)
            {
                case 0:
                    return .014f - .018f * Cos(angle * 2);
                case 1:
                    return .115f + .017f * Sin(angle - .25f);
                case 2:
                    return .025f * Sin(angle);
                case 3:
                    return .53f * Sin(angle);
                case 4:
                    return -.53f * Sin(angle);
                case 5:
                    return .15f + .95f * Mathf.Pow(Max(0, -Cos(angle)), 1.35f);
                case 6:
                    return .15f + .95f * Mathf.Pow(Max(0, Cos(angle)), 1.35f);
                case 7:
                    return -.5f * Sin(angle);
                case 8:
                    return .5f * Sin(angle);
                case 9:
                    return -.297f + .12f * Cos(angle);
                case 10:
                    return -.297f - .12f * Cos(angle);
                case 11:
                    return -.062f - .012f * Sin(angle - .25f);
                case 12:
                    return -.012f * Sin(angle);
                default:
                    return 0;
            }
        }
        float frame = Mathf.Repeat(phase, 1f) * runCycleCount;
        int first = (int)frame,
            next = (first + 1) % runCycleCount;
        float blend = frame - first;
        int a = first * 79 + column,
            b = next * 79 + column;
        return Mathf.Lerp(runCycleData[a], runCycleData[b], blend);
    }

    /// <summary>Bewegungskanal für eine Schleife, Zeit im Bogenmaß.</summary>
    float LoopPose(int col, float t)
    {
        return RunPose(col, t * .15915494f);
    }

    /// <summary>Bewegungskanal für einen einmaligen Ablauf von 0 bis 1.</summary>
    float ClipPose(int col, float t)
    {
        return RunPose(col, Sat(t) * .99166666f);
    }

    /// <summary>Mischt Gehen, Laufen und Sprinten passend zur Geschwindigkeit.</summary>
    float GaitPose(int col, float t)
    {
        return Lerp(
            Lerp(RunPose(col + 13, t), RunPose(col, t), Curve(Sat((walkRate - 1.65f) / 2.3f))),
            RunPose(col + 50, t),
            sprintBlend
        );
    }
}

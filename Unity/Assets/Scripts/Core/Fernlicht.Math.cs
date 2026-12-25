using UnityEngine;

// Mathematische Kurzformen und Zufallszahlen.
public sealed partial class Fernlicht
{
    /// <summary>Quadrat.</summary>
    float Sq(float a)
    {
        return a * a;
    }

    /// <summary>Länge eines 2D-Vektors.</summary>
    float Dist(float a, float b)
    {
        return Sqrt(a * a + b * b);
    }

    /// <summary>Waagerechter Abstand der Spielfigur zu einem Punkt.</summary>
    float D(float a, float c)
    {
        return Dist(x - a, z - c);
    }

    /// <summary>Begrenzt auf 0 bis 1.</summary>
    float Sat(float a)
    {
        return Min(1, Max(0, a));
    }

    /// <summary>Überblendung mit begrenztem Anteil.</summary>
    float Lerp(float a, float b, float t)
    {
        return a + (b - a) * Sat(t);
    }

    /// <summary>Normalisiert einen Winkel auf -Pi bis Pi (kürzeste Drehung).</summary>
    float Delta(float q)
    {
        return Atan2(Sin(q), Cos(q));
    }

    /// <summary>Weiche Überblendung (Smoothstep) für Werte von 0 bis 1.</summary>
    float Curve(float t)
    {
        return t * t * (3 - 2 * t);
    }

    /// <summary>Wickelt einen Wert auf den Bereich 0 bis span.</summary>
    float Loop(float a, float span)
    {
        return a - span * Whole(a / span);
    }

    /// <summary>Sinus.</summary>
    static float Sin(float n) => Mathf.Sin(n);

    /// <summary>Kosinus.</summary>
    static float Cos(float n) => Mathf.Cos(n);

    /// <summary>Wurzel.</summary>
    static float Sqrt(float n) => Mathf.Sqrt(n);

    /// <summary>Winkel eines Vektors.</summary>
    static float Atan2(float a, float b) => Mathf.Atan2(a, b);

    /// <summary>Betrag.</summary>
    static float Abs(float n) => Mathf.Abs(n);

    /// <summary>Größerer Wert.</summary>
    static float Max(float a, float b) => Mathf.Max(a, b);

    /// <summary>Kleinerer Wert.</summary>
    static float Min(float a, float b) => Mathf.Min(a, b);

    /// <summary>Zufallszahl aus dem Seed-Generator der Welt. Jeder zusätzliche Aufruf vor oder während der Weltgenerierung verändert alle bekannten Seeds.</summary>
    float Rand(float a, float b)
    {
        if (layoutState == 0)
            return UnityEngine.Random.Range(a, b);
        layoutState = (int)((long)layoutState * 48271 % 2147483647);
        return a + (b - a) * ((layoutState >> 7) / 16777216f);
    }

    /// <summary>Länge eines Textes. Wird derzeit nirgends aufgerufen.</summary>
    static int Len(string str) => str.Length;

    /// <summary>Baut eine Drehung aus Richtung, Neigung und Rollen (Bogenmaß).</summary>
    static Quaternion Rotation(float a, float b, float r)
    {
        return Quaternion.Euler(b * Mathf.Rad2Deg, a * Mathf.Rad2Deg, r * Mathf.Rad2Deg);
    }

    /// <summary>Rundet auf die nächste ganze Zahl ab.</summary>
    static int Whole(float value) => Mathf.FloorToInt(value);
}

using UnityEngine;

// Projektion mit Fertigkeiten und Symbolen.
public sealed partial class Fernlicht
{
    Texture2D statsIconStanding;
    Texture2D statsIconRunning;
    Vector3 orbWorld; // Position der HP-Kugel in der Welt
    Vector3 guardMuzzle; // Mündung der Waffe des Inuit
    float projector; // Öffnung des Hologramms 0 bis 1
    static readonly Color BoostColor = new Color(.79f, .6f, 1); // Lila des Dämpfungssprungs

    /// <summary>Höhe des Hologramms. Mit Sprungstiefeln kommt der Dämpfungssprung dazu.</summary>
    int StatsHeight => boots ? 332 : 250;

    /// <summary>Erzeugt die Symbole für die Fertigkeitsanzeige.</summary>
    void InitializeStatsIcon()
    {
        statsIconStanding = MakeStatsPersonTexture(false);
        statsIconRunning = MakeStatsPersonTexture(true);
    }

    /// <summary>Zeichnet ein stehendes oder laufendes Männchen als Symbol.</summary>
    Texture2D MakeStatsPersonTexture(bool running)
    {
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = running ? "Running statistics icon" : "Standing statistics icon";
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color clear = new Color(1, 1, 1, 0);
        for (int py = 0; py < size; py++)
        for (int px = 0; px < size; px++)
            tex.SetPixel(px, py, clear);
        Color ink = Color.white;
        DrawIconDisc(tex, 16, 26, 3.8f, ink);
        if (running)
        {
            DrawIconLine(tex, 15, 22, 19, 14, 2.1f, ink);
            DrawIconLine(tex, 17, 20, 25, 23, 1.8f, ink);
            DrawIconLine(tex, 17, 19, 10, 16, 1.8f, ink);
            DrawIconLine(tex, 19, 14, 27, 8, 2.0f, ink);
            DrawIconLine(tex, 19, 14, 12, 5, 2.0f, ink);
        }
        else
        {
            DrawIconLine(tex, 16, 22, 16, 13, 2.1f, ink);
            DrawIconLine(tex, 16, 20, 8, 15, 1.8f, ink);
            DrawIconLine(tex, 16, 20, 24, 15, 1.8f, ink);
            DrawIconLine(tex, 16, 13, 10, 3, 2.0f, ink);
            DrawIconLine(tex, 16, 13, 22, 3, 2.0f, ink);
        }
        tex.Apply(false, true);
        return tex;
    }

    /// <summary>Zeichnet einen Kreis in eine Textur.</summary>
    void DrawIconDisc(Texture2D tex, int cx, int cy, float radius, Color color)
    {
        int r = Mathf.CeilToInt(radius);
        for (int py = -r; py <= r; py++)
        for (int px = -r; px <= r; px++)
            if (px * px + py * py <= radius * radius)
                tex.SetPixel(cx + px, cy + py, color);
    }

    /// <summary>Zeichnet eine Linie in eine Textur.</summary>
    void DrawIconLine(Texture2D tex, int x0, int y0, int x1, int y1, float thickness, Color color)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)),
            r = Mathf.CeilToInt(thickness);
        for (int i = 0; i <= steps; i++)
        {
            float q = steps == 0 ? 0 : (float)i / steps;
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, q)),
                y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, q));
            DrawIconDisc(tex, x, y, r, color);
        }
    }

    /// <summary>Zeichnet eine Linie auf dem Bildschirm.</summary>
    void RayUI(Vector2 start, Vector2 end, float size, Color tint)
    {
        var prev = GUI.matrix;
        var delta = end - start;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
        Fill(new Rect(start.x, start.y - size * .5f, delta.magnitude, size), tint);
        GUI.matrix = prev;
    }

    /// <summary>Zeichnet das Hologramm samt Lichtstrahl aus dem Rucksackgerät.</summary>
    void DrawSkillStats()
    {
        Vector3 view = viewCamera.WorldToViewportPoint(orbWorld);
        if (view.z <= 0 || projector < .001f || AllBlank(TextStats))
            return;
        Vector2 anchor = new Vector2(view.x * ScreenW, (1 - view.y) * ScreenH);
        float open = Curve(projector),
            u = Unit;
        bool right = anchor.x < ScreenW * .53f;
        Rect area = HudRect(
            hudStats,
            new Rect(
                anchor.x + (right ? 100 : -460) * u,
                anchor.y + (Sin(Time.unscaledTime * 1.9f) * 3 - StatsHeight + 20) * u,
                360 * u,
                StatsHeight * u
            )
        );
        // Das Hologramm wächst aus dem Gerät heraus
        Vector2 corner = new Vector2(
            area.center.x > anchor.x ? area.x : area.xMax,
            area.y + area.height * .72f
        );
        Vector2 at = Vector2.Lerp(anchor, corner, open);
        float grow = .45f + .55f * open;
        area = new Rect(
            at.x + (area.x - corner.x) * grow,
            at.y + (area.y - corner.y) * grow,
            area.width * grow,
            area.height * grow
        );
        float unit = area.width / 360;
        for (int i = -18; i <= 18; i++)
            RayUI(
                anchor,
                at + Vector2.up * i * 2.2f * unit,
                2.8f * unit,
                new Color(1, .81f, .14f, (i % 9 == 0 ? .37f : .055f) * open)
            );
        DrawStatsPanel(area, open);
    }

    /// <summary>Sind alle Texte einer Gruppe leer? Dann bleibt auch ihre Anzeige weg.</summary>
    bool AllBlank(string group)
    {
        foreach (TextEntry entry in Texts())
            if (entry.group == group && !Blank(entry.Text))
                return false;
        return true;
    }

    /// <summary>Inhalt des Hologramms: Tempo, Lebenspunkte und Fortschritt aller Fertigkeiten.</summary>
    void DrawStatsPanel(Rect area, float open)
    {
        Fit(area, 360);
        uiAlpha *= open;
        float t = Time.unscaledTime;
        Color text = new Color(1, .97f, .8f),
            gold = new Color(1, .84f, .32f);
        Fill(area, new Color(.11f, .075f, .01f, .84f));
        for (int i = 0; i < StatsHeight; i += 4)
            Fill(
                At(0, i, 360, 1),
                new Color(1, .8f, .1f, .05f + .1f * Sq(Max(0, Sin(i * .035f - t * 3))))
            );
        for (int i = 0; i < 4; i++)
        {
            bool left = i % 2 == 0,
                top = i < 2;
            Fill(At(left ? 0 : 326, top ? 0 : StatsHeight - 2.5f, 34, 2.5f), gold);
            Fill(At(left ? 0 : 357.5f, top ? 0 : StatsHeight - 18, 2.5f, 18), gold);
        }
        Fill(At(0, Mathf.Repeat(t * 46, StatsHeight - 2), 360, 2), new Color(1, .85f, .18f, .25f));

        float boost = Mathf.Pow(sprintSkillSpeedMultiplier, sprintSkillLevel - 1);
        Write(At(14, 6, 190, 30), Txt("stats.title"), 23, text, bold: true);
        Write(At(204, 8, 142, 26), Txt("stats.version"), 17, gold, TextAnchor.MiddleRight);
        StatsLine(39);
        StatsIcon(statsIconStanding, 14, 44);
        Write(At(52, 43, 120, 27), Txt("stats.speed", walkSpeed * boost), 20, text);
        StatsIcon(statsIconRunning, 14, 73);
        Write(At(52, 72, 120, 27), Txt("stats.speed", sprintSpeed * boost), 20, text);
        Write(
            At(172, 56, 76, 30),
            Txt("stats.boost", boost),
            20,
            gold,
            TextAnchor.MiddleCenter,
            true
        );
        Write(
            At(246, 56, 100, 30),
            Txt("stats.level", sprintSkillLevel, sprintSkillMaxLevel),
            20,
            text,
            TextAnchor.MiddleRight
        );
        StatsLine(103);
        Write(At(10, 107, 38, 28), Txt("stats.air"), 18, new Color(.45f, .9f, 1), bold: true);
        Write(At(52, 107, 150, 28), Txt("stats.life", life, maxLife), 20, text);
        Write(
            At(246, 107, 100, 28),
            Txt("stats.level", hpSkillLevel, hpSkillMaxLevel),
            20,
            text,
            TextAnchor.MiddleRight
        );
        StatsLine(139);
        float need = SprintSkillRequirement();
        bool full = sprintSkillLevel >= sprintSkillMaxLevel;
        StatsBar(149, full ? 1 : Sat(sprintSkillProgress / need), gold);
        Write(
            At(14, 161, 332, 26),
            full ? Txt("stats.maxSprint") : Txt("stats.nextSprint", need - sprintSkillProgress),
            19,
            text
        );
        need = HpSkillRequirement();
        full = hpSkillLevel >= hpSkillMaxLevel;
        StatsBar(199, full ? 1 : Sat(hpSkillProgress / need), new Color(.42f, 1, .5f));
        Write(
            At(14, 211, 332, 26),
            full ? Txt("stats.maxHealth") : Txt("stats.nextHealth", need - hpSkillProgress),
            19,
            text
        );
        if (boots)
            DrawBoostStats(text);
    }

    /// <summary>Zeilen des Dämpfungssprungs: Höhe, Stufe und Fortschritt.</summary>
    void DrawBoostStats(Color text)
    {
        StatsLine(243);
        Write(At(14, 247, 210, 28), Txt("stats.jump", BoostHeight()), 20, text);
        Write(
            At(246, 247, 100, 28),
            Txt("stats.level", boostSkillLevel, boostSkillMaxLevel),
            20,
            text,
            TextAnchor.MiddleRight
        );
        float need = BoostSkillRequirement();
        bool full = boostSkillLevel >= boostSkillMaxLevel;
        StatsBar(281, full ? 1 : Sat(boostSkillProgress / need), BoostColor);
        Write(
            At(14, 293, 332, 26),
            full ? Txt("stats.maxBoost") : Txt("stats.nextBoost", need - boostSkillProgress),
            19,
            text
        );
    }

    /// <summary>Trennlinie im Hologramm.</summary>
    void StatsLine(float top) => Fill(At(14, top, 332, 1.2f), new Color(1, .76f, .19f, .45f));

    /// <summary>Fortschrittsbalken aus 24 Feldern.</summary>
    void StatsBar(float top, float part, Color color)
    {
        for (int i = 0; i < 24; i++)
        {
            color.a = i < part * 24 ? 1 : .2f;
            Fill(At(14 + 13.9f * i, top, 11.5f, 9), color);
        }
    }

    /// <summary>Figurensymbol im Hologramm.</summary>
    void StatsIcon(Texture2D icon, float left, float top) => Picture(At(left, top, 26, 26), icon);
}

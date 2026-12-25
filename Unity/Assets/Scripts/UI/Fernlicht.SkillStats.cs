using UnityEngine;

// Projektion mit Fertigkeiten und Symbolen.
public sealed partial class Fernlicht
{
    Texture2D statsIconStanding;
    Texture2D statsIconRunning;
    Vector3 orbWorld; // Position der HP-Kugel in der Welt
    Vector3 guardMuzzle; // Mündung der Waffe des Inuit
    float projector; // Öffnung des Hologramms 0 bis 1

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
        GUI.color = tint;
        GUI.DrawTexture(
            new Rect(start.x, start.y - size * .5f, delta.magnitude, size),
            Texture2D.whiteTexture
        );
        GUI.matrix = prev;
    }

    /// <summary>Zeichnet das Hologramm mit HP- und Sprint-Stufe, das aus dem Rucksackgerät projiziert wird.</summary>
    void DrawSkillStats()
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Vector3 screen = viewCamera.WorldToScreenPoint(orbWorld);
        if (screen.z <= 0)
            return;
        Vector2 anchor = new Vector2(screen.x, Screen.height - screen.y);
        float t = Time.unscaledTime;
        var old = GUI.color;
        var oldMatrix = GUI.matrix;
        GUI.color = old;
        if (projector < .001f)
            return;
        float open = Curve(projector),
            scale =
                Min(1.38f, Min(Screen.width / 510f, Screen.height / 460f))
                * (.45f + .55f * open)
                * tabScale;
        float width = 260,
            height = 196,
            side = anchor.x < Screen.width * .53f ? 1 : -1;
        scale = Min(scale, Min(Screen.width / width, Screen.height / height));
        float left = Mathf.Clamp(
            anchor.x + (side == 1 ? 76 : -336) * scale + skillTabOffsetX,
            6,
            Screen.width - width * scale - 6
        );
        float top = Mathf.Clamp(
            anchor.y - 181 * scale + Sin(t * 1.9f) * 3 + skillTabOffsetY,
            6,
            Screen.height - height * scale - 6
        );
        Vector2 at = new Vector2(
            side == 1 ? left : left + width * scale,
            top + height * scale * .72f
        );
        at = Vector2.Lerp(anchor, at, open);
        for (int i = -18; i <= 18; i++)
        {
            float opacity = i % 9 == 0 ? .37f : .055f;
            RayUI(
                anchor,
                at + Vector2.up * i * 1.68f * scale,
                2.1f * scale,
                new Color(1, .81f, .14f, opacity * open)
            );
        }
        GUI.matrix =
            oldMatrix
            * Matrix4x4.TRS(
                at - new Vector2(side == 1 ? 0 : width, height * .72f) * scale,
                Quaternion.identity,
                Vector3.one * scale
            );
        GUI.color = new Color(.128f, .087f, .011f, .79f * open);
        GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
        for (int i = 0; i < height; i += 4)
        {
            GUI.color = new Color(
                1,
                .8f,
                .106f,
                open * (.06f + .14f * Sq(Max(0, Sin(i * .045f - t * 3))))
            );
            GUI.DrawTexture(new Rect(0, i, width, 1), Texture2D.whiteTexture);
        }
        GUI.color = new Color(1, .91f, .27f, open);
        for (int i = 0; i < 4; i++)
        {
            float l = i % 2 == 0 ? 0 : width - 2,
                h = i < 2 ? 0 : height - 2;
            GUI.DrawTexture(
                new Rect(i % 2 == 0 ? 0 : width - 26, h, 26, 2),
                Texture2D.whiteTexture
            );
            GUI.DrawTexture(new Rect(l, i < 2 ? 0 : height - 14, 2, 14), Texture2D.whiteTexture);
        }
        GUI.color = new Color(1, .85f, .18f, .28f * open);
        GUI.DrawTexture(
            new Rect(0, Mathf.Repeat(t * 46, height), width, 2),
            Texture2D.whiteTexture
        );
        if (hudFont == null)
            hudFont = Font.CreateDynamicFontFromOSFont(new string[] { "Bahnschrift", "Arial" }, 13);
        var title = new GUIStyle(GUI.skin.label)
        {
            font = hudFont,
            fontSize = Mathf.RoundToInt(15 * textScale),
            fontStyle = FontStyle.Bold,
        };
        title.normal.textColor = new Color(1, .98f, .72f, 1);
        var text = new GUIStyle(GUI.skin.label)
        {
            font = hudFont,
            fontSize = Mathf.RoundToInt(13 * textScale),
        };
        text.normal.textColor = new Color(1, .97f, .78f, 1);
        var rightText = new GUIStyle(text)
        {
            fontSize = Mathf.RoundToInt(11 * textScale),
            alignment = TextAnchor.MiddleRight,
        };
        rightText.normal.textColor = new Color(1, .96f, .72f, 1);
        var multiplierText = new GUIStyle(text)
        {
            fontSize = Mathf.RoundToInt(12 * textScale),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
        };
        multiplierText.normal.textColor = new Color(1, 1, .82f, 1);
        float sprintBoost = Mathf.Pow(sprintSkillSpeedMultiplier, sprintSkillLevel - 1);
        GUI.color = new Color(1, 1, 1, Mathf.Lerp(.88f, 1f, open));
        GUI.Label(new Rect(12, 7, 125, 24), "V-tistics", title);
        var version = new GUIStyle(GUI.skin.label)
        {
            fontSize = 9,
            fontStyle = FontStyle.Italic,
            alignment = TextAnchor.UpperRight,
        };
        version.normal.textColor = new Color(1, .89f, .52f, 1);
        GUI.Label(new Rect(142, 10, 106, 17), "BaunzTrack 1.0", version);
        DrawStatsDivider(30, open);
        DrawStatsPersonIcon(17, 34, false);
        GUI.Label(new Rect(47, 35, 91, 22), $"{walkSpeed * sprintBoost:0.0} m/s", text);
        DrawStatsPersonIcon(17, 60, true);
        GUI.Label(new Rect(47, 61, 91, 22), $"{sprintSpeed * sprintBoost:0.0} m/s", text);
        GUI.Label(new Rect(137, 43, 48, 29), $"×{sprintBoost:0.00}", multiplierText);
        GUI.Label(
            new Rect(188, 43, 60, 29),
            $"LV {sprintSkillLevel}/{sprintSkillMaxLevel}",
            rightText
        );
        DrawStatsDivider(84, open);
        DrawStatsCo2Icon(13, 91);
        GUI.Label(new Rect(47, 89, 106, 22), $"{life:0}/{maxLife:0}", text);
        GUI.Label(new Rect(186, 89, 62, 22), $"LV {hpSkillLevel}/{hpSkillMaxLevel}", rightText);
        DrawStatsDivider(115, open);
        float req = SprintSkillRequirement(),
            percent = sprintSkillLevel >= sprintSkillMaxLevel ? 1 : Sat(sprintSkillProgress / req);
        for (int i = 0; i < 24; i++)
        {
            GUI.color =
                i < percent * 24
                    ? new Color(1, .8f, .3f, open)
                    : new Color(1, .8f, .11f, .22f * open);
            GUI.DrawTexture(new Rect(14 + 9.7f * i, 124, 8, 7), Texture2D.whiteTexture);
        }
        GUI.color = new Color(1, 1, 1, Mathf.Lerp(.88f, 1f, open));
        GUI.Label(
            new Rect(12, 136, 236, 20),
            percent >= 1
                ? "SPRINT MAX LEVEL"
                : $"SPRINT NEXT    {req - sprintSkillProgress:0} s sprinting",
            text
        );
        float hpReq = HpSkillRequirement(),
            hpPercent = hpSkillLevel >= hpSkillMaxLevel ? 1 : Sat(hpSkillProgress / hpReq);
        for (int i = 0; i < 24; i++)
        {
            GUI.color =
                i < hpPercent * 24
                    ? new Color(.38f, 1, .43f, open)
                    : new Color(.38f, 1, .43f, .22f * open);
            GUI.DrawTexture(new Rect(14 + 9.7f * i, 160, 8, 7), Texture2D.whiteTexture);
        }
        GUI.color = new Color(1, 1, 1, Mathf.Lerp(.88f, 1f, open));
        GUI.Label(
            new Rect(12, 172, 236, 20),
            hpPercent >= 1 ? "HP MAX LEVEL" : $"HP NEXT    {hpReq - hpSkillProgress:0} HP healed",
            text
        );
        GUI.color = old;
        GUI.matrix = oldMatrix;
    }

    /// <summary>Trennlinie im Hologramm.</summary>
    void DrawStatsDivider(float y, float alpha)
    {
        GUI.color = new Color(1, .76f, .19f, .42f * alpha);
        GUI.DrawTexture(new Rect(14, y, 232, 1), Texture2D.whiteTexture);
    }

    /// <summary>Figurensymbol im Hologramm.</summary>
    void DrawStatsPersonIcon(float x, float y, bool running)
    {
        Color old = GUI.color;
        GUI.color = new Color(1f, .83f, .32f, .92f);
        Texture2D icon = running ? statsIconRunning : statsIconStanding;
        if (icon != null)
            GUI.DrawTexture(new Rect(x, y, 23, 23), icon);
        else
            GUI.DrawTexture(new Rect(x + 5, y, 13, 18), Texture2D.whiteTexture);
        GUI.color = old;
    }

    /// <summary>Luftsymbol im Hologramm.</summary>
    void DrawStatsCo2Icon(float x, float y)
    {
        Color old = GUI.color;
        GUI.color = new Color(.35f, .88f, 1f, .98f);
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
        };
        style.normal.textColor = GUI.color;
        GUI.Label(new Rect(x, y, 30, 18), "CO₂", style);
        GUI.color = old;
    }
}

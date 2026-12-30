using UnityEngine;

// Editor für die Spielfigur.
public sealed partial class Fernlicht
{
    bool portrait; // Nahaufnahme im Figureneditor
    bool previewWinter; // Vorschau des Schneeanzugs
    float turnAngle = -.22f; // Drehung der Figur im Editor
    float editorEdge; // rechter Rand des Fensters als Anteil der Bildbreite
    bool turning; // Figur wird gerade mit Maus oder Finger gedreht
    float portraitDash; // Fahrt des Roboters zur Nahaufnahme, 0 = Ganzkörper, 1 = Porträt

    // Schlüssel der Texte
    static readonly string[] modelNames = { "look.male", "look.female" };
    static readonly string[] hairNames =
    {
        "look.crop",
        "look.bob",
        "look.curls",
        "look.bald",
        "look.bun",
        "look.braid",
    };

    /// <summary>Zeichnet den Figureneditor beim Spielstart.</summary>
    void DrawCharacterEditor()
    {
        Rect window = Place(490, 668, characterScale, new Vector2(.03f, .5f));
        editorEdge = window.xMax / Mathf.Max(1, ScreenW);
        DrawWindow(window, Txt("look.title"));
        LookRow(58, Txt("look.model"), ref characterGender, modelNames);
        LookRow(124, Txt("look.skin"), ref characterSkinTone, null, SkinToneColors, PaintBody);
        LookRow(190, Txt("look.hair"), ref characterHairStyle, hairNames, null, BarberCut);
        LookRow(308, Txt("look.hairColor"), ref characterHairTone, null, HairToneColors, PaintHair);
        BeardRow(374, Txt("look.beardColor"));
        LookRow(440, Txt("look.pack"), ref characterPack, null, PackColors, PaintPack);
        if (MenuButton(At(28, 514, 139, 42), Txt(portrait ? "look.fullBody" : "look.portrait")))
            portrait = !portrait;
        if (MenuButton(At(323, 514, 139, 42), Txt("look.random")))
            RandomLookPressed();
        if (MenuButton(At(175, 514, 140, 42), Txt("look.winter"), previewWinter))
        {
            previewWinter = !previewWinter;
            SmashButton();
        }
        if (MenuButton(At(28, 566, 278, 56), Txt("look.start"), true, 23))
            LaunchCapsule();
        CancelButton(At(314, 566, 148, 56));
        DrawHints(At(28, 630, 434, 24), Txt("hint.look.pad"), Txt("hint.look.keys"));
        DragFigure(window);
    }

    /// <summary>Klicken und Ziehen neben dem Fenster dreht die Figur, auf dem Handy genauso mit dem Finger.</summary>
    void DragFigure(Rect window)
    {
        Event now = Event.current;
        if (
            now.type == EventType.MouseDown
            && now.button == 0
            && !window.Contains(now.mousePosition)
        )
            turning = true;
        else if (now.rawType == EventType.MouseUp)
            turning = false;
        else if (now.type == EventType.MouseDrag && turning)
        {
            // Die Vorderseite folgt der Maus. Einmal über das ganze Bild sind gut eineinviertel Umdrehungen
            TurnFigure(-now.delta.x / Mathf.Max(1, ScreenW) * 8);
            now.Use();
        }
    }

    /// <summary>Pfeiltasten und rechter Stick drehen die Figur, solange sie gehalten werden.</summary>
    void TurnFigureByKeys(float stick, float dt) =>
        TurnFigure((Held(KeyCode.LeftArrow) - Held(KeyCode.RightArrow) - stick) * 2.6f * dt);

    void TurnFigure(float angle) =>
        turnAngle = Mathf.Repeat(turnAngle + angle * cfg.lookDrag, 2 * Mathf.PI);

    const int BarberCut = -2; // Zeile der Frisuren: Friseurbewegung statt Schlag
    float cancelUntil; // bis dahin bestätigt ein zweiter Druck den Abbruch
    Texture2D crossedCircle; // Symbol "kein Bart"

    /// <summary>Zeile mit Überschrift und Auswahl aus Texten (names enthält ihre Schlüssel) oder Farben.</summary>
    /// <summary>paint: Teil der Figur, den die Farbdose bei einer Farbwahl besprüht; -1 = Schlag, BarberCut = Friseur.</summary>
    void LookRow(float top, string title, ref int value, string[] names, Color[] tones = null, int paint = -1)
    {
        Write(At(28, top, 434, 24), title, 18, Brass, bold: true);
        int count = tones == null ? names.Length : tones.Length;
        int columns = tones == null && count == 6 ? 3 : count;
        float width = 442f / columns;
        for (int i = 0; i < count; i++)
        {
            Rect area = At(28 + i % columns * width, top + 24 + i / columns * 46, width - 8, 40);
            if (MenuButton(area, tones == null ? Txt(names[i]) : null, value == i))
            {
                int before = value;
                value = i;
                RememberLook();
                SetCharacterAppearance();
                if (paint == BarberCut)
                {
                    if (before != i)
                        StartBarber(BarberHair, before, Bearded, BeardTone);
                }
                else if (paint >= 0)
                    PaintBot(paint, tones[i]);
                else
                    SmashButton();
            }
            if (tones != null)
                Fill(At(35 + i * width, top + 30, width - 22, 28), tones[i]);
        }
    }

    /// <summary>Bartfarben, ganz links der durchgestrichene Kreis: kein Bart.</summary>
    void BeardRow(float top, string title)
    {
        Write(At(28, top, 434, 24), title, 18, Brass, bold: true);
        int count = HairToneColors.Length + 1;
        float width = 442f / count;
        for (int i = 0; i < count; i++)
        {
            int tone = i - 1;
            bool chosen = i == 0 ? !Bearded : Bearded && BeardTone == tone;
            if (MenuButton(At(28 + i * width, top + 24, width - 8, 40), null, chosen))
                ChooseBeard(tone);
            if (i == 0)
                GUI.DrawTexture(At(28 + (width - 8) / 2 - 14, top + 30, 28, 28), CrossedCircle());
            else
                Fill(At(34 + i * width, top + 30, width - 20, 28), HairToneColors[tone]);
        }
    }

    /// <summary>Wahl in der Bartzeile, tone -1 = kein Bart. Kommt oder geht der Bart, arbeitet der Friseur, sonst die Dose.</summary>
    void ChooseBeard(int tone)
    {
        bool had = Bearded;
        int oldTone = BeardTone;
        characterBeard = tone < 0 ? 0 : 1;
        if (tone >= 0)
            characterBeardTone = tone;
        SetCharacterAppearance();
        if (had != Bearded)
            StartBarber(BarberBeard, characterHairStyle, had, oldTone);
        else if (Bearded)
            PaintBot(PaintBeard, HairToneColors[tone]);
    }

    /// <summary>
    /// Bricht die Expedition ab und beendet das Spiel, nach Rückfrage. Gehäuse und Taste sind eigene Modelle
    /// (Blender/hero_robot.py), gerendert in Rendering/Fernlicht.CancelModel.cs.
    /// </summary>
    void CancelButton(Rect area)
    {
        bool asking = Time.unscaledTime < cancelUntil;
        bool focus = Focused(area);
        bool hit = GUI.Button(area, GUIContent.none, GUIStyle.none);
        if (focus && menuSubmit)
        {
            menuSubmit = false;
            hit = true;
        }
        cancelLook = asking ? CancelAsking : focus || Hovered(area) ? CancelHover : CancelIdle;
        if (hit)
        {
            Sound("uiOk", .5f);
            cancelPushed = Time.unscaledTime;
        }
        DrawCancelModel(area);
        if (focus)
            DrawFocus(area);
        float shift = CancelPress * 2 * uiScale;
        Write(new Rect(area.x, area.y + shift, area.width, area.height), Txt(asking ? "look.cancelSure" : "look.cancel"),
            cfg.cancelText, Cream, TextAnchor.MiddleCenter, true);
        if (!hit)
            return;
        if (asking || cfg.cancelConfirm <= 0)
            QuitGame();
        else
            cancelUntil = Time.unscaledTime + cfg.cancelConfirm;
    }

    Texture2D CrossedCircle()
    {
        if (crossedCircle)
            return crossedCircle;
        const int n = 64;
        crossedCircle = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float a = x - (n - 1) / 2f,
                b = y - (n - 1) / 2f,
                ring = Abs(Sqrt(a * a + b * b) - 25) - 4,
                bar = Max(Abs(a - b) * .7071f - 4, Sqrt(a * a + b * b) - 26);
            float alpha = Sat(.5f - Min(ring, bar));
            crossedCircle.SetPixel(x, y, new Color(Cream.r, Cream.g, Cream.b, alpha));
        }
        crossedCircle.Apply();
        return crossedCircle;
    }
}

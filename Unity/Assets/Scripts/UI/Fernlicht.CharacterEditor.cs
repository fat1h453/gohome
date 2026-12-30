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

    /// <summary>Zeichnet den Figureneditor beim Spielstart.</summary>
    void DrawCharacterEditor()
    {
        Rect window = Place(490, 690, characterScale, new Vector2(.03f, .5f));
        editorEdge = window.xMax / Mathf.Max(1, ScreenW);
        DrawWindow(window, Txt("look.title"));
        ModelRow(58, Txt("look.model"));
        ColorRow(152, Txt("look.skin"), ref characterSkinTone, SkinToneColors, PaintBody);
        HairRow(218, Txt("look.hair"));
        ColorRow(312, Txt("look.hairColor"), ref characterHairTone, HairToneColors, PaintHair);
        BeardRow(378, Txt("look.beardColor"));
        ColorRow(462, Txt("look.pack"), ref characterPack, PackColors, PaintPack, 28, 292, PicturePack);
        ColorRow(462, Txt("look.shoes"), ref characterShoes, ShoeColors, PaintShoes, 323, 143, PictureShoes);
        if (MenuButton(At(28, 536, 139, 42), Txt(portrait ? "look.fullBody" : "look.portrait")))
            portrait = !portrait;
        if (MenuButton(At(323, 536, 139, 42), Txt("look.random")))
            RandomLookPressed();
        if (MenuButton(At(175, 536, 140, 42), Txt("look.winter"), previewWinter))
        {
            previewWinter = !previewWinter;
            SmashButton();
        }
        if (MenuButton(At(28, 588, 278, 56), Txt("look.start"), true, 23))
            LaunchCapsule();
        CancelButton(At(314, 588, 148, 56));
        DrawHints(At(28, 652, 434, 24), Txt("hint.look.pad"), Txt("hint.look.keys"));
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

    float cancelUntil; // bis dahin bestätigt ein zweiter Druck den Abbruch
    Texture2D crossedCircle; // Symbol "kein Bart"

    /// <summary>Die beiden Grundköpfe, die man bearbeiten kann.</summary>
    void ModelRow(float top, string title)
    {
        Write(At(28, top, 434, 24), title, 18, Brass, bold: true);
        for (int i = 0; i < 2; i++)
        {
            Rect area = At(28 + i * 221, top + 24, 213, 62);
            if (MenuButton(area, null, characterGender == i))
            {
                characterGender = i;
                LookChosen();
                SmashButton();
            }
            DrawPicture(area, i);
        }
    }

    /// <summary>Jede Frisur als Abbild ohne Kopf, die Glatze als durchgestrichener Kreis.</summary>
    void HairRow(float top, string title)
    {
        Write(At(28, top, 434, 24), title, 18, Brass, bold: true);
        const float width = 442f / HairStyles;
        for (int i = 0; i < HairStyles; i++)
        {
            Rect area = At(28 + i * width, top + 24, width - 8, 62);
            if (MenuButton(area, null, characterHairStyle == i))
            {
                int before = characterHairStyle;
                characterHairStyle = i;
                LookChosen();
                if (before != i)
                    StartBarber(BarberHair, before, Bearded, BeardTone);
            }
            if (i == HairBald)
                DrawNone(area);
            else
                DrawPicture(area, PictureHair + i);
        }
    }

    /// <summary>Zeile mit Farben. paint: Teil der Figur, den die Farbdose bei der Wahl besprüht.</summary>
    void ColorRow(float top, string title, ref int value, Color[] tones, int paint, float left = 28, float span = 442, int picture = -1)
    {
        Write(At(left, top, span - 8, 24), title, 18, Brass, bold: true);
        float width = span / tones.Length,
            gap = span < 442 ? 4 : 8,
            rim = span < 442 ? 4 : 7;
        for (int i = 0; i < tones.Length; i++)
        {
            float high = picture >= 0 ? 46 : 40;
            if (MenuButton(At(left + i * width, top + 24, width - gap, high), null, value == i))
            {
                value = i;
                LookChosen();
                PaintBot(paint, tones[i]);
            }
            if (picture >= 0)
                DrawPicture(
                    At(left + i * width, top + 24, width - gap, high),
                    picture + i,
                    picture == PicturePack ? Color.Lerp(tones[i], Color.white, .12f) : new Color(.46f, .59f, .6f) // die Rucksackfarbe auch als Grund, der Stoff ist klein
                );
            else
                Fill(At(left + rim + i * width, top + 30, width - gap - 2 * rim, 28), tones[i]);
        }
    }

    void LookChosen()
    {
        RememberLook();
        SetCharacterAppearance();
    }

    /// <summary>Der Bart in jeder Farbe als Abbild, ganz links der durchgestrichene Kreis: kein Bart.</summary>
    void BeardRow(float top, string title)
    {
        Write(At(28, top, 434, 24), title, 18, Brass, bold: true);
        int count = HairToneColors.Length + 1;
        float width = 442f / count;
        for (int i = 0; i < count; i++)
        {
            int tone = i - 1;
            bool chosen = i == 0 ? !Bearded : Bearded && BeardTone == tone;
            Rect area = At(28 + i * width, top + 24, width - 8, 52);
            if (MenuButton(area, null, chosen))
                ChooseBeard(tone);
            if (i == 0)
                DrawNone(area);
            else
                DrawPicture(area, PictureBeard + tone);
        }
    }

    /// <summary>Wahl in der Bartzeile, tone -1 = kein Bart. Ob Bart an, ab oder andere Farbe: immer arbeitet der Friseur.</summary>
    void ChooseBeard(int tone)
    {
        // Der gerade sichtbare Stand, damit schnelles Umwählen nicht springt
        bool had = ShownBeard;
        int oldTone = ShownBeardTone;
        characterBeard = tone < 0 ? 0 : 1;
        if (tone >= 0)
            characterBeardTone = tone;
        SetCharacterAppearance();
        if (had || Bearded)
            StartBarber(BarberBeard, characterHairStyle, had, oldTone);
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

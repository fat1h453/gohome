using UnityEngine;

// Farbkreis des Figureneditors: Rechts in jeder Zeile sitzt ein kleiner Kreis in der aktuellen Farbe. Ein Druck
// vergrößert ihn zum Colorpicker (Farbton und Sättigung im Kreis, Helligkeit darunter, die drei RGB-Anteile als Balken).
// Jede Wahl wirkt sofort, der Roboter mischt die Farbe: Maus und Finger beim Loslassen, der Controller, sobald Stick
// oder Schultertasten kurz ruhen oder A gedrückt wird. Zurück über die X-Klappe am Terminal, B oder Esc.
// Regler: Debug-Seite Color Mix.
public sealed partial class Fernlicht
{
    int pickerPart = -1; // Teil mit offenem Farbkreis, -1 = keiner
    float pickerHue,
        pickerSat,
        pickerValue;
    float pickerSince; // Zeitpunkt des Öffnens, für das Aufziehen
    Vector2 pickerFrom; // Mitte des kleinen Kreises, von dort zieht er sich auf
    int pickerDrag; // 1 = Kreis, 2 = Helligkeit
    Color32 pickerApplied; // zuletzt angewendete Farbe, nur eine andere startet die Arbeit neu
    bool pickerPending; // mit dem Controller geändert, noch nicht angewendet
    float pickerIdle; // Sekunden seit der letzten Änderung am Controller
    Texture2D wheelImage,
        ringImage,
        discImage;

    bool PickerOpen => pickerPart >= 0;

    /// <summary>Helligkeit nie ganz null, sonst hätte der Roboter keine Farbe zu sprühen.</summary>
    float PickerFloor => Mathf.Clamp(cfg.pickerMinValue, .02f, .5f);

    Color Picked => Color.HSVToRGB(pickerHue, pickerSat, Mathf.Clamp(pickerValue, PickerFloor, 1));

    void OpenPicker(int part, Vector2 from)
    {
        if (launchTime >= 0)
            return;
        pickerPart = part;
        Color.RGBToHSV(PartColor(part), out pickerHue, out pickerSat, out pickerValue);
        pickerValue = Mathf.Clamp(pickerValue, PickerFloor, 1);
        pickerSince = Time.unscaledTime;
        pickerFrom = from;
        pickerDrag = 0;
        pickerPending = false;
        pickerApplied = Picked;
        turning = false;
    }

    /// <summary>Zurück zum Figureneditor. Die gewählte Farbe bleibt.</summary>
    void ClosePicker()
    {
        if (!PickerOpen)
            return;
        if (pickerPending)
            CommitPicker();
        pickerPart = -1;
        pickerDrag = 0;
        Sound("uiMove", .5f);
    }

    /// <summary>Wendet die gewählte Farbe an, falls sie sich geändert hat.</summary>
    void CommitPicker()
    {
        pickerPending = false;
        Color32 now = Picked;
        if (now.r == pickerApplied.r && now.g == pickerApplied.g && now.b == pickerApplied.b)
            return;
        pickerApplied = now;
        Sound("uiOk", .5f);
        ApplyColor(pickerPart, now);
    }

    /// <summary>Übernimmt eine gewählte Farbe und schickt den Roboter an die Arbeit.</summary>
    void ApplyColor(int part, Color color)
    {
        // Mitten in der Arbeit geht es von der gerade sichtbaren Farbe weiter, der Arm bleibt ausgestreckt
        Color before = ShownColor(part, PartColor(part));
        bool busy = paintPart == part && paintTime >= .3f && paintTime < PaintLength - .3f;
        SetPartColor(part, color);
        // Wer noch keinen Bart hat, bekommt ihn vom Friseur gleich in der neuen Farbe
        if (part == PaintBeard && !Bearded)
        {
            LookChosen();
            ChangeBeard(true, characterBeardStyle, characterBeardTone);
            return;
        }
        PaintBot(part, color);
        if (busy)
            paintTime = .3f;
        paintFrom = before;
        LookChosen();
    }

    /// <summary>Tasten und Stick bei offenem Farbkreis, einmal je Bild.</summary>
    void TickColorPicker(Vector2 stick, float dt)
    {
        menuSubmit = false;
        if (Down(PadA) || Down(KeyCode.Return))
        {
            CommitPicker();
            return;
        }
        if (Down(PadB) || Down(KeyCode.Escape))
        {
            ClosePicker();
            return;
        }
        var keys = new Vector2(
            Held(KeyCode.RightArrow) - Held(KeyCode.LeftArrow),
            Held(KeyCode.UpArrow) - Held(KeyCode.DownArrow)
        );
        Vector2 move = Vector2.ClampMagnitude(stick + keys, 1) * (cfg.pickerSpeed * dt);
        if (move != Vector2.zero)
        {
            float angle = pickerHue * 2 * Mathf.PI;
            var point = new Vector2(Cos(angle), Sin(angle)) * pickerSat + move;
            SetWheelPoint(point);
        }
        float bright = Held(PadRightBumper) - Held(PadLeftBumper);
        pickerValue = Mathf.Clamp(pickerValue + bright * cfg.pickerValueSpeed * dt, PickerFloor, 1);
        if (move != Vector2.zero || bright != 0)
        {
            pickerPending = true;
            pickerIdle = 0;
        }
        else if (pickerPending && (pickerIdle += dt) >= cfg.pickerCommit)
            CommitPicker();
    }

    /// <summary>Punkt im Einheitskreis, y nach oben.</summary>
    void SetWheelPoint(Vector2 point)
    {
        pickerSat = Min(1, point.magnitude);
        if (pickerSat > .001f)
            pickerHue = Mathf.Repeat(Mathf.Atan2(point.y, point.x) / (2 * Mathf.PI), 1);
    }

    /// <summary>Kleiner Farbkreis am Ende einer Zeile.</summary>
    void ColorCircle(Rect area, int part)
    {
        if (MenuButton(area, null))
        {
            OpenPicker(part, area.center);
            return;
        }
        if (Event.current.type != EventType.Repaint)
            return;
        float side = Min(area.width, area.height) * cfg.pickerSwatch;
        var outer = new Rect(area.center.x - side * .5f, area.center.y - side * .5f, side, side);
        DrawColorDisc(outer, PartColor(part));
    }

    /// <summary>Farbige Scheibe im Regenbogenring.</summary>
    void DrawColorDisc(Rect outer, Color color)
    {
        MakePickerImages();
        Color old = GUI.color;
        GUI.color = new Color(1, 1, 1, old.a);
        GUI.DrawTexture(outer, ringImage);
        float inset = outer.width * .18f;
        GUI.color = new Color(color.r, color.g, color.b, old.a);
        GUI.DrawTexture(new Rect(outer.x + inset, outer.y + inset, outer.width - 2 * inset, outer.height - 2 * inset), discImage);
        GUI.color = old;
    }

    /// <summary>Der aufgezogene Farbkreis, anstelle der Zeilen im Fenster.</summary>
    void DrawColorPicker(Rect window, float top)
    {
        MakePickerImages();
        const float wheelSide = 322;
        float grow = mild ? 1 : Smooth01(Sat((Time.unscaledTime - pickerSince) / Max(.01f, cfg.pickerGrow)));
        Rect full = At(LookLeft + (LookWide - wheelSide) * .5f, top, wheelSide, wheelSide);
        float side = Lerp(full.width * .12f, full.width, grow);
        Vector2 middle = Vector2.Lerp(pickerFrom, full.center, grow);
        var wheel = new Rect(middle.x - side * .5f, middle.y - side * .5f, side, side);
        Rect bar = At(LookLeft + 30, top + wheelSide + 18, LookWide - 60, 30),
            swatch = At(LookLeft + 30, top + wheelSide + 66, 110, 110),
            channels = At(LookLeft + 160, top + wheelSide + 76, LookWide - 190, 90);
        if (PickerCloseButton())
            return;
        if (grow >= 1)
            DragPicker(wheel, bar);
        if (Event.current.type != EventType.Repaint)
            return;
        float value = Mathf.Clamp(pickerValue, PickerFloor, 1);
        Color old = GUI.color;
        GUI.color = new Color(value, value, value, old.a);
        GUI.DrawTexture(wheel, wheelImage);
        GUI.color = old;
        float angle = pickerHue * 2 * Mathf.PI,
            dot = 24 * uiScale;
        var at = wheel.center + new Vector2(Cos(angle), -Sin(angle)) * (pickerSat * wheel.width * .5f);
        DrawColorDisc(new Rect(at.x - dot * .5f, at.y - dot * .5f, dot, dot), Picked);
        // Helligkeit von der Mindesthelligkeit bis voll
        const int steps = 24;
        for (int i = 0; i < steps; i++)
        {
            float v = Lerp(PickerFloor, 1, i / (steps - 1f));
            Fill(
                new Rect(bar.x + bar.width * i / steps, bar.y + 5 * uiScale, bar.width / steps + 1, bar.height - 10 * uiScale),
                Color.HSVToRGB(pickerHue, pickerSat, v)
            );
        }
        float part = Mathf.InverseLerp(PickerFloor, 1, value);
        DrawPlate(new Rect(bar.x + bar.width * part - 8 * uiScale, bar.y, 16 * uiScale, bar.height), plateKnob);
        DrawColorDisc(swatch, Picked);
        // Die Mischung: Anteile von Rot, Grün und Blau, genau diese Dosen nimmt der Roboter
        Color mix = Picked;
        for (int i = 0; i < 3; i++)
        {
            var row = new Rect(channels.x, channels.y + channels.height * i / 3, channels.width, channels.height / 3 - 6 * uiScale);
            DrawPlate(row, plateWell);
            float amount = i == 0 ? mix.r : i == 1 ? mix.g : mix.b;
            Fill(
                new Rect(row.x + 3 * uiScale, row.y + 3 * uiScale, (row.width - 6 * uiScale) * amount, row.height - 6 * uiScale),
                Primary(i)
            );
        }
    }

    /// <summary>Maus und Finger. Beim Loslassen wirkt die Farbe.</summary>
    void DragPicker(Rect wheel, Rect bar)
    {
        Event now = Event.current;
        if (now.type == EventType.MouseDown && now.button == 0)
        {
            float far = Vector2.Distance(now.mousePosition, wheel.center);
            pickerDrag = far <= wheel.width * .53f ? 1 : bar.Contains(now.mousePosition) ? 2 : 0;
        }
        else if (now.rawType == EventType.MouseUp && pickerDrag != 0)
        {
            pickerDrag = 0;
            CommitPicker();
        }
        if (pickerDrag == 0 || now.type != EventType.MouseDown && now.type != EventType.MouseDrag)
            return;
        if (pickerDrag == 1)
        {
            Vector2 way = (now.mousePosition - wheel.center) / (wheel.width * .5f);
            SetWheelPoint(new Vector2(way.x, -way.y));
        }
        else
            pickerValue = Lerp(PickerFloor, 1, Sat((now.mousePosition.x - bar.x) / bar.width));
        now.Use();
    }

    /// <summary>Farbkreis, Ring und Scheibe entstehen einmal im Speicher.</summary>
    void MakePickerImages()
    {
        if (wheelImage)
            return;
        const int n = 256;
        Texture2D Image() =>
            new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        wheelImage = Image();
        ringImage = Image();
        discImage = Image();
        var wheel = new Color32[n * n];
        var ring = new Color32[n * n];
        var disc = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float a = (x + .5f) / n * 2 - 1,
                b = (y + .5f) / n * 2 - 1,
                far = Sqrt(a * a + b * b),
                hue = Mathf.Repeat(Mathf.Atan2(b, a) / (2 * Mathf.PI), 1),
                edge = Sat((1 - far) * n * .5f); // weicher Rand
            Color tone = Color.HSVToRGB(hue, Min(1, far), 1);
            tone.a = edge;
            wheel[y * n + x] = tone;
            Color rainbow = Color.HSVToRGB(hue, .85f, 1);
            rainbow.a = edge * Sat((far - .7f) * n * .5f);
            ring[y * n + x] = rainbow;
            disc[y * n + x] = new Color(1, 1, 1, edge);
        }
        wheelImage.SetPixels32(wheel);
        ringImage.SetPixels32(ring);
        discImage.SetPixels32(disc);
        wheelImage.Apply();
        ringImage.Apply();
        discImage.Apply();
    }
}

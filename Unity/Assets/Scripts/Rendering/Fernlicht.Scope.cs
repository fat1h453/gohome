using UnityEngine;

// Teleskop-Porträt: Das Teleskop steckt oben auf dem Rumpf in seiner Halterung, im Bild rechts vom Hebel. Wer in der
// Ganzkörper-Einstellung hineinzoomt (Mausrad oder rechter Trigger), dem nimmt es der Roboter mit dem Arm rechts im Bild,
// zieht es aus und setzt es mit ausfahrendem Arm vor die Kameralinse. Eine runde Blende schließt und öffnet auf die
// Nahaufnahme. Wer dort über den Anfang hinaus herauszoomt, bekommt alles rückwärts. Modelle aus Blender/hero_robot.py,
// Regler: Debug-Seite Robot Scope.
public sealed partial class Fernlicht
{
    // Lage des zusammengeschobenen Teleskops in der Halterung (Sockelkoordinaten), siehe scopemount in hero_robot.py
    static readonly Vector3 ScopeRestAt = new Vector3(0, 0, .215f);
    static readonly Quaternion ScopeRestTurn = Quaternion.Euler(0, 90, 0);
    const float ScopeStage = .35f; // so weit rückt jedes Rohr beim Ausziehen nach vorne

    float scopeClock; // Sekunden im Ablauf, 0 = in der Halterung
    float scopeZoom = 1,
        scopeZoomGoal = 1,
        scopeView = 1.66f; // Höhe des Blickpunkts in der Nahaufnahme
    int scopeStep; // Zoomstufe der Nahaufnahme, 0 = unteres Ende
    bool scopeWarned; // am unteren Ende: Der nächste Schritt heraus nimmt das Teleskop ab
    float scopeWarnedAt;
    int padZoomWay; // Richtung des gehaltenen Triggers, 0 = losgelassen
    float padZoomLeft; // Zeit bis zur nächsten Stufe beim Halten
    bool scopeHot; // Maus oder Controller zeigen auf das Teleskop
    Rect scopeArea; // Fläche des Teleskops im Bild, aus dem letzten gezeichneten Bild
    float scopeSoundPitch = -1; // Tonhöhe, mit der die Klänge erzeugt wurden
    Texture2D irisHole;

    float ScopeGrabTime => Max(.05f, cfg.spyGrab);
    float ScopeRaiseTime => Max(.05f, cfg.spyRaise);
    float ScopeFlyTime => Max(.05f, cfg.spyFly);
    float ScopeLength => ScopeGrabTime + ScopeRaiseTime + ScopeFlyTime;
    float ScopeReach => Smooth01(Sat(scopeClock / ScopeGrabTime));
    float ScopeLift => Smooth01(Sat((scopeClock - ScopeGrabTime) / ScopeRaiseTime));
    float ScopeFlight => Sat((scopeClock - ScopeGrabTime - ScopeRaiseTime) / ScopeFlyTime);

    /// <summary>Weg des Teleskops vor die Linse, bevor sich die Blende schließt.</summary>
    float ScopeApproach => Smooth01(Sat(ScopeFlight / .4f));

    /// <summary>Das Teleskop ist fast an der Linse, das Menü läge sonst davor.</summary>
    bool ScopeCovering => !mild && ScopeFlight > .15f && ScopeFlight < .5f;

    float ScopeZoomFloor => Mathf.Clamp(cfg.spyZoomStart, .5f, cfg.spyZoomMax);

    /// <summary>Uhr des Teleskops, einmal je Bild aus TickCapsule.</summary>
    void UpdateScope(float dt)
    {
        if (scopeSoundPitch != cfg.spyPitch)
            MakeScopeSounds();
        float goal = portrait ? ScopeLength : 0,
            before = scopeClock;
        // Reduzierte Bewegung: sofort umschalten
        scopeClock = mild ? goal : Mathf.MoveTowards(scopeClock, goal, dt * (portrait ? 1 : cfg.spyBack));
        portraitDash = (mild ? portrait : ScopeFlight >= .5f) ? 1 : 0;
        if (before <= 0 && scopeClock > 0)
        {
            scopeStep = 0;
            scopeWarned = false;
            scopeZoom = scopeZoomGoal = ScopeZoomFloor;
            scopeView = cfg.spyFace;
            BotSound("botServo", cfg.spyVolume);
        }
        if (!mild && (before < ScopeGrabTime) != (scopeClock < ScopeGrabTime))
            BotSound("botMorph", cfg.spyVolume);
        if (!mild && before > 0 && scopeClock <= 0)
            BotSound("magnetClang", .4f * cfg.spyVolume);
        // Die Linse trifft auf die Kamera und rastet ein
        float seated = ScopeGrabTime + ScopeRaiseTime + .5f * ScopeFlyTime;
        if (portrait && before < seated && scopeClock >= seated)
            BotSound("scopeLens", cfg.spyLensVolume);
        scopeZoomGoal = ScopeLevel(scopeStep);
        scopeZoom = Lerp(scopeZoom, scopeZoomGoal, Ease(cfg.spyZoomEase, dt));
    }

    int ScopeSteps => Mathf.Clamp(Mathf.RoundToInt(cfg.spyZoomSteps), 1, 20);

    /// <summary>Zoom der Stufe, gleiche Faktoren von Stufe zu Stufe.</summary>
    float ScopeLevel(int step) =>
        ScopeSteps < 2
            ? ScopeZoomFloor
            : ScopeZoomFloor * Mathf.Pow(Max(ScopeZoomFloor, cfg.spyZoomMax) / ScopeZoomFloor, Mathf.Clamp(step, 0, ScopeSteps - 1) / (ScopeSteps - 1f));

    bool ScopeLocked => launchTime >= 0 || LeverBusy || leverWanted;

    /// <summary>Klick aufs Teleskop: vor die Linse oder zurück in die Halterung.</summary>
    void ToggleScope()
    {
        if (!ScopeLocked)
            portrait = !portrait;
    }

    /// <summary>
    /// Ein Schritt im Zoom, way über 0 holt näher heran. Aus der Ganzkörper-Einstellung heraus startet das Teleskop. Am
    /// unteren Ende stoppt der Zoom mit einem Warnton, erst ein weiterer, neuer Schritt heraus (fresh) nimmt die Linse ab.
    /// </summary>
    void ZoomScope(int way, bool fresh = true)
    {
        if (ScopeLocked || way == 0)
            return;
        if (!portrait)
        {
            if (way > 0 && fresh)
                portrait = true;
            return;
        }
        if (portraitDash <= .5f)
        {
            if (way < 0 && fresh) // noch unterwegs: zurück damit
                portrait = false;
            return;
        }
        if (way > 0)
        {
            scopeWarned = false;
            if (scopeStep >= ScopeSteps - 1)
                return;
            scopeStep++;
            BotSound("scopeIn", cfg.spyZoomVolume);
        }
        else if (scopeStep > 0)
        {
            scopeStep--;
            BotSound("scopeOut", cfg.spyZoomVolume);
            if (scopeStep == 0)
                WarnScope();
        }
        else if (!scopeWarned)
            WarnScope();
        else if (fresh && Time.unscaledTime - scopeWarnedAt >= cfg.spyExitWait)
            portrait = false;
        scopeZoomGoal = ScopeLevel(scopeStep);
    }

    void WarnScope()
    {
        scopeWarned = true;
        scopeWarnedAt = Time.unscaledTime;
        BotSound("scopeStop", cfg.spyStopVolume);
    }

    /// <summary>Objektiv, Zoomstufen und Anschlag entstehen im Speicher, es gibt dafür keine Klangdateien.</summary>
    void MakeScopeSounds()
    {
        const int rate = 22050;
        float pitch = scopeSoundPitch = cfg.spyPitch;
        var noise = new System.Random(4712); // eigener Zufall, die Welt bleibt unberührt
        float[] Make(float seconds, System.Func<float, float, float> wave)
        {
            var data = new float[(int)(rate * seconds)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate,
                    white = (float)noise.NextDouble() * 2 - 1;
                data[i] = Mathf.Clamp(wave(t, white), -1, 1) * Sat((seconds - t) * 60);
            }
            return data;
        }
        float Tone(float t, float hz) => Sin(t * 6.2831853f * hz * pitch);
        float Click(float t, float white, float hz) => t < 0 ? 0 : (.6f * white + .5f * Tone(t, hz)) * Mathf.Exp(-t * 130);
        // Aufsetzen, kurzes Schleifen des Gewindes, Einrasten
        AddClip("scopeLens", Make(.34f, (t, w) => Click(t, w, 1500) + (t > .05f && t < .2f ? .14f * w * Abs(Tone(t, 34)) : 0) + Click(t - .22f, w, 2300)), rate);
        AddClip("scopeIn", Make(.12f, (t, w) => .7f * Click(t, w, 2600) + .25f * Tone(t, 620 + 2400 * t) * Mathf.Exp(-t * 28)), rate);
        AddClip("scopeOut", Make(.12f, (t, w) => .7f * Click(t, w, 2000) + .25f * Tone(t, 760 - 2000 * t) * Mathf.Exp(-t * 28)), rate);
        // Dumpfer Anschlag und zwei kurze Töne als Warnung
        AddClip(
            "scopeStop",
            Make(.36f, (t, w) => Click(t, w, 420) + (t > .07f && t < .15f || t > .2f && t < .3f ? .35f * Tone(t, 990) : 0)),
            rate
        );
    }

    /// <summary>Schwenk zwischen Haaren und Schuhen, up in Metern.</summary>
    void PanScope(float up)
    {
        if (portraitDash > .5f)
            scopeView = Mathf.Clamp(scopeView + up, Min(cfg.spyLow, cfg.spyHigh), Max(cfg.spyLow, cfg.spyHigh));
    }

    /// <summary>Ein Druck auf den Trigger ist eine Stufe, gehalten folgen weitere. Der rechte Stick schwenkt.</summary>
    void ScopeByPad(Vector2 look, float dt)
    {
        float zoom = Sat(Input.GetAxisRaw("Pad RT")) - Sat(Input.GetAxisRaw("Pad LT"));
        int way = Abs(zoom) <= .3f ? 0 : zoom > 0 ? 1 : -1;
        if (way == 0)
            padZoomWay = 0;
        else if (way != padZoomWay)
        {
            padZoomWay = way;
            padZoomLeft = cfg.spyZoomRepeat;
            ZoomScope(way);
        }
        else if ((padZoomLeft -= dt) <= 0)
        {
            padZoomLeft = cfg.spyZoomRepeat;
            ZoomScope(way, false);
        }
        if (Abs(look.y) > .2f)
            PanScope(look.y * cfg.spyPanPad * dt);
    }

    Matrix4x4 ScopeSeat =>
        Matrix4x4.TRS(
            new Vector3(-cfg.spyX, cfg.spyY * BotStretch, cfg.spyZ),
            Quaternion.Euler(cfg.spyLean, cfg.spyTurn, 0),
            Vector3.one * cfg.spySize
        );

    /// <summary>Lage des Teleskops in Roboterkoordinaten, +z zeigt zum Okular.</summary>
    Matrix4x4 ScopePose(Matrix4x4 root)
    {
        Matrix4x4 rest = ScopeSeat * Matrix4x4.TRS(ScopeRestAt, ScopeRestTurn, Vector3.one);
        float lift = ScopeLift;
        if (lift <= 0)
            return rest;
        var hold = new Vector3(cfg.spyHoldX, cfg.spyHoldY + .7f * BotRise, cfg.spyHoldZ);
        Vector3 eye = root.inverse.MultiplyPoint3x4(new Vector3(0, cfg.botFocus, -CapsuleFar));
        Quaternion turn = Quaternion.Slerp(rest.rotation, Quaternion.LookRotation(eye - hold), lift);
        Vector3 at = Vector3.Lerp(rest.GetColumn(3), hold, lift) + Vector3.forward * (.5f * Sin(lift * 3.1415927f));
        float size = cfg.spySize * Lerp(1, cfg.spyHeldSize, lift),
            near = ScopeApproach;
        if (near > 0)
        {
            // Vor die Linse: Das Okular steht am Ende knapp vor der Kamera, das Rohr zeigt genau hinein
            // Richtung und Abstand zur Linse getrennt: So rückt es früh in die Bildmitte und wächst gleichmäßig
            Vector3 into = root.inverse.MultiplyVector(Vector3.back).normalized,
                from = at - eye;
            float far = from.magnitude,
                last = (.32f + 2 * ScopeStage) * size + cfg.spyLensGap;
            at = eye + Vector3.Slerp(from / far, -into, Sat(near * 1.6f)) * (far * Mathf.Pow(last / far, near));
            turn = Quaternion.Slerp(turn, Quaternion.LookRotation(into), Sat(near * 1.5f));
        }
        return Matrix4x4.TRS(at, turn, Vector3.one * size);
    }

    /// <summary>Der Arm rechts im Bild greift das Teleskop und hält es.</summary>
    void PoseScope(Matrix4x4 root, ref BotPose p)
    {
        float reach = ScopeReach;
        // In der Nahaufnahme ist der Arm wieder frei für Dose, Pinsel und Friseur
        if (reach <= 0 || launchTime >= 0 || portraitDash > .5f)
            return;
        Matrix4x4 scope = ScopePose(root);
        Vector3 grip = scope.GetColumn(3),
            axis = scope.MultiplyVector(Vector3.forward).normalized,
            shoulder = new Vector3(-BotShoulder.x, BotShoulder.y * BotStretch, BotShoulder.z),
            back = Vector3.ProjectOnPlane(shoulder - grip, axis);
        if (back.sqrMagnitude < 1e-4f)
            back = Vector3.ProjectOnPlane(Vector3.left, axis);
        // Die Faust fasst den Zylinder wie eine Sprühdose: seine Achse liegt in ihrer y-Richtung
        Quaternion hand = Quaternion.LookRotation(back.normalized, axis);
        Vector3 wrist = grip - hand * (CanInHand * BotArm);
        p.left = Vector3.Lerp(p.left, wrist, reach) + Vector3.forward * (.4f * Sin(reach * 3.1415927f));
        p.leftTurn = hand;
        p.leftAim = reach;
        p.leftGrip = reach;
        p.elbowLeft = Max(p.elbowLeft, .5f * ScopeLift);
        p.stretch = ScopeApproach;
    }

    /// <summary>Halterung und Teleskop. In der Nahaufnahme liegt es klein am Bildrand, zum Abnehmen.</summary>
    void DrawScope(Matrix4x4 root)
    {
        bool editing = characterEditorOpen && launchTime < 0;
        scopeArea = new Rect();
        Matrix4x4 scope;
        float lift = characterEditorOpen ? ScopeLift : 0;
        if (characterEditorOpen && portraitDash > .5f)
        {
            if (!editing)
                return;
            Transform eye = viewCamera.transform;
            float size = cfg.spySize * cfg.spyCloseSize * (CloseDepth / 1.6f);
            Quaternion turn = eye.rotation * Quaternion.Euler(0, 90, 0);
            Vector3 spot = viewCamera.ViewportToWorldPoint(new Vector3(cfg.spyCloseX, cfg.spyCloseY, CloseDepth));
            scope = Matrix4x4.TRS(spot - turn * Vector3.forward * (.3f * size), turn, Vector3.one * size);
            lift = 0;
        }
        else
        {
            Matrix4x4 seat = root * ScopeSeat;
            BotPiece("botScopeMount", seat);
            scope = root * ScopePose(root);
        }
        BotPiece("botScopeOuter", scope);
        BotPiece("botScopeMid", scope * Matrix4x4.Translate(new Vector3(0, 0, .25f + ScopeStage * lift)));
        BotPiece("botScopeInner", scope * Matrix4x4.Translate(new Vector3(0, 0, .25f + 2 * ScopeStage * lift)));
        if (!editing)
            return;
        float pulse = flashes && !mild ? .5f + .5f * Sin(botClock * 3.2f) : .5f;
        DrawGlow(
            scope.MultiplyPoint3x4(new Vector3(0, 0, .3f)),
            .6f * scope.lossyScale.x,
            cfg.spyGlow * (scopeHot ? .8f : .22f + .2f * pulse),
            new Color(1, .72f, .2f)
        );
        scopeArea = ScreenArea(scope, new Vector3(-.14f, -.14f, 0), new Vector3(.14f, .14f, .62f + 2 * ScopeStage * lift));
    }

    /// <summary>Schaltfläche über dem Teleskop.</summary>
    void ScopeButton()
    {
        Rect area = scopeArea;
        if (area.width <= 0)
            return;
        bool focus = Focused(area),
            hit = GUI.Button(area, GUIContent.none, GUIStyle.none);
        if (focus && menuSubmit)
        {
            menuSubmit = false;
            hit = true;
        }
        if (Event.current.type == EventType.Repaint)
            scopeHot = focus || Hovered(area);
        if (focus)
            DrawFocus(area);
        if (!hit || ScopeLocked)
            return;
        ShowTap(area);
        ToggleScope();
    }

    /// <summary>Rechteck im Bild um einen Quader, in Pixeln der Oberfläche.</summary>
    Rect ScreenArea(Matrix4x4 pose, Vector3 from, Vector3 to)
    {
        var low = new Vector2(float.MaxValue, float.MaxValue);
        var high = -low;
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? from.x : to.x, (i & 2) == 0 ? from.y : to.y, (i & 4) == 0 ? from.z : to.z);
            Vector3 v = viewCamera.WorldToViewportPoint(pose.MultiplyPoint3x4(corner));
            var at = new Vector2(v.x * ScreenW, (1 - v.y) * ScreenH);
            low = Vector2.Min(low, at);
            high = Vector2.Max(high, at);
        }
        return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
    }

    /// <summary>Runde Blende über allem, sie schließt beim Eintauchen in die Linse und öffnet auf die Nahaufnahme.</summary>
    void DrawScopeIris()
    {
        float flight = ScopeFlight;
        if (Event.current.type != EventType.Repaint || mild || flight <= 0 || flight >= 1)
            return;
        // Offen, solange das Teleskop anfliegt, kurz davor zu, danach auf die Nahaufnahme wieder auf
        float open = Smooth01(flight < .5f ? Sat((.5f - flight) / .1f) : Sat((flight - .5f) * 2)),
            wide = Screen.width,
            high = Screen.height,
            radius = open * .5f * Sqrt(wide * wide + high * high) * 1.05f;
        if (irisHole == null)
            irisHole = IrisTexture();
        Matrix4x4 before = GUI.matrix;
        Color tint = GUI.color;
        GUI.matrix = Matrix4x4.identity;
        GUI.color = Color.black;
        var hole = new Rect(wide * .5f - radius, high * .5f - radius, radius * 2, radius * 2);
        GUI.DrawTexture(hole, irisHole);
        Texture2D black = Texture2D.whiteTexture;
        GUI.DrawTexture(new Rect(0, 0, wide, Max(0, hole.yMin + 1)), black);
        GUI.DrawTexture(new Rect(0, hole.yMax - 1, wide, Max(0, high - hole.yMax + 1)), black);
        GUI.DrawTexture(new Rect(0, hole.yMin, Max(0, hole.xMin + 1), hole.height), black);
        GUI.DrawTexture(new Rect(hole.xMax - 1, hole.yMin, Max(0, wide - hole.xMax + 1), hole.height), black);
        GUI.matrix = before;
        GUI.color = tint;
    }

    /// <summary>Weißes Quadrat mit rundem Loch.</summary>
    static Texture2D IrisTexture()
    {
        const int size = 256;
        var image = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float far = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size, size) * .5f);
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(far - size * .5f + 2)));
        }
        image.SetPixels32(pixels);
        image.Apply();
        return image;
    }
}

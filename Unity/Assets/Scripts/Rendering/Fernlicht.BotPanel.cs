using UnityEngine;

// Terminalkopf des Figureneditors: Der Kapselroboter fährt seinen Kopf am hydraulischen Hals nach links aus und dreht
// ihn zum Hochformat-Touchscreen, auf dem die Knöpfe liegen (UI/Fernlicht.CharacterEditor.cs). Beim Start fährt er auf
// den Rumpf zurück. Offener Farbkreis: an der rechten Kante klappt eine X-Taste heraus. Modelle: botPanel, botNeck*,
// botTabX aus Blender/hero_robot.py. Regler: Debug-Seite Robot Screen.
public sealed partial class Fernlicht
{
    // Maße wie in Blender/hero_robot.py
    const float PanelHalfWide = .49f, // halbe Bildschirmfläche von botPanel
        PanelHalfHigh = .7f,
        PanelEdge = .57f, // Außenkante des Rahmens
        TabSize = .17f;

    float headOut = 1; // 0 = Kopf auf dem Rumpf, 1 = als Terminal ausgefahren
    float tabOut; // X-Klappe, 0 = eingeklappt
    Rect tabArea; // Fläche der X-Klappe im Bild, aus dem letzten gezeichneten Bild

    /// <summary>Menüfläche des Terminals ist bedienbar.</summary>
    bool PanelReady => headOut > .98f;

    /// <summary>Kopf aus- und einfahren, X-Klappe, einmal je Bild aus TickCapsule.</summary>
    void TickBotPanel(float dt)
    {
        float goal = launchTime < 0 ? 1 : 0,
            before = headOut;
        headOut = mild ? goal : Mathf.MoveTowards(headOut, goal, dt * cfg.monitorSpeed / Max(.05f, goal > 0 ? cfg.headOutTime : cfg.headBackTime));
        if (before != headOut && (before <= 0 || before >= 1))
            BotSound("botServo", cfg.headVolume);
        float open = PickerOpen ? 1 : 0;
        tabOut = mild ? open : Mathf.MoveTowards(tabOut, open, dt / Max(.05f, cfg.tabTime));
    }

    /// <summary>Rechteck des Editorfensters in Pixeln, ohne die Zeichenmaße der Oberfläche zu verstellen.</summary>
    Rect PanelRect()
    {
        float scale = uiScale;
        Vector2 at = uiAt;
        Rect window = Place(490, LookHigh, characterScale, new Vector2(cfg.lookX, cfg.lookY));
        uiScale = scale;
        uiAt = at;
        return window;
    }

    Rect gearArea;
    bool gearHot, zoomArmPass;
    MaterialPropertyBlock zoomArmBlock;

    MaterialPropertyBlock ZoomArmBlock()
    {
        zoomArmBlock ??= new MaterialPropertyBlock();
        zoomArmBlock.SetFloat("_ArmDepth", CloseDepth + cfg.zoomPanelOffset + cfg.zoomArmGap);
        return zoomArmBlock;
    }

    const float CloseDepth = .5f; // Abstand von Menü und Hebel zur Kamera in der Nahaufnahme

    /// <summary>Lage des ausgefahrenen Terminals: seine Bildschirmfläche deckt sich mit dem Fenster.</summary>
    Matrix4x4 PanelPose(Vector3 neck)
    {
        Rect window = PanelRect();
        Transform eye = viewCamera.transform;
        float depth = Max(1.2f, Vector3.Dot(neck - eye.position, eye.forward) - cfg.headFront);
        // In der Nahaufnahme ganz nach vorne, sonst schnitten Figur oder Boden beim Zoomen und Schwenken hinein
        depth = Lerp(depth, Min(depth, CloseDepth + cfg.zoomPanelOffset), portraitDash);
        Vector3 World(float x, float y) => viewCamera.ViewportToWorldPoint(new Vector3(x / ScreenW, 1 - y / ScreenH, depth));
        Vector3 middle = World(window.center.x, window.center.y);
        float high = Vector3.Distance(World(window.center.x, window.yMin), World(window.center.x, window.yMax));
        return Matrix4x4.TRS(middle, eye.rotation * Quaternion.Euler(0, 180, 0), Vector3.one * (high / (2 * PanelHalfHigh) * cfg.panelSize));
    }

    /// <summary>
    /// Kopf unterwegs oder ausgefahren: Halsbuchse, Hals und Terminal. Unter halbem Weg ist es noch der
    /// Kopf mit Gesicht, dann liefert die Funktion false und DrawBotHead zeichnet ihn an der Lage head.
    /// </summary>
    bool DrawBotPanel(Matrix4x4 root, BotPose p, ref Matrix4x4 head)
    {
        tabArea = new Rect();
        if (!characterEditorOpen || headOut <= 0)
            return false;
        float far = Smooth01(headOut);
        Vector3 crown = new Vector3(0, BotCrown * BotStretch, 0),
            neck = root.MultiplyPoint3x4(crown + Vector3.up * NeckAbove);
        Matrix4x4 panel = PanelPose(neck);
        // Lage zwischen Rumpf und Terminal. In der Mitte steht er schmal, dort wechselt das Modell
        Vector3 at = Vector3.Lerp(head.GetColumn(3), panel.GetColumn(3), far);
        Quaternion turn = Quaternion.Slerp(head.rotation, panel.rotation, far);
        float size = Lerp(head.lossyScale.x, panel.lossyScale.x, far),
            narrow = Max(.08f, Abs(Mathf.Cos(far * 3.1415927f)));
        // Erst den Bildschirm über das Gelenk heben, dann ausschwenken.
        Vector3 backAxis = turn * Vector3.back;
        float clearance = .15f * cfg.neckThick + cfg.monitorGap;
        float lift = Smooth01(Sat(far * 6)) * (1 - Smooth01(Sat((far - .4f) / .55f)));
        at += root.MultiplyVector(Vector3.up) * ((NeckAbove + clearance) * lift);
        float behind = Vector3.Dot(neck - at, backAxis);
        at -= backAxis * Max(0, .25f * size + clearance - behind) * Smooth01(Sat(far * 2));
        head = Matrix4x4.TRS(at, turn, new Vector3(narrow, 1, 1) * size);
        float rise = Smooth01(Sat(far * 6));
        neck = root.MultiplyPoint3x4(crown + Vector3.up * (NeckAbove * rise));
        if (rise > .001f)
            BotPiece("botNeckSocket", root * Matrix4x4.TRS(crown, Quaternion.identity, new Vector3(1, rise, 1)));
        if (portraitDash < .5f) // in der Nahaufnahme liefe der Hals quer vor der Figur
        {
            BotPiece("botNeckJoint", Matrix4x4.TRS(neck, root.rotation, Vector3.one * (cfg.neckThick * rise)));
            if (far >= .5f)
                DrawBotNeck(neck, head, root.rotation);
            else
            {
                Vector3 socket = head.MultiplyPoint3x4(Vector3.down * .86f);
                Vector3 rod = socket - neck;
                if (rod.sqrMagnitude > .0001f)
                    BotPiece("botNeckPiston", Matrix4x4.TRS(neck, AlongX(rod, root.rotation * Vector3.forward),
                        new Vector3(rod.magnitude, cfg.neckThick, cfg.neckThick)));
            }
        }
        if (far < .5f)
            return false;
        BotPiece("botPanel", head);
        if (PanelReady)
            DrawPanelTab(head);
        return true;
    }

    /// <summary>Hals als Bogen aus drei Teleskopstücken, hinter dem Terminal oben angesetzt.</summary>
    void DrawBotNeck(Vector3 neck, Matrix4x4 head, Quaternion body)
    {
        // Das Modell des Terminals zeigt zur Kamera, sein -x liegt im Bild rechts. Der Flansch sitzt hinten in der Mitte
        Vector3 end = head.MultiplyPoint3x4(PanelFlange),
            side = (head.MultiplyVector(Vector3.left).normalized + head.MultiplyVector(Vector3.back).normalized).normalized,
            up = body * Vector3.up,
            first = neck + up * (cfg.neckArch * headOut),
            second = end + side * (cfg.neckArch * headOut) + up * (.4f * cfg.neckArch * headOut),
            from = neck;
        float thick = cfg.neckThick;
        const int parts = 3;
        for (int i = 1; i <= parts; i++)
        {
            float t = i / (float)parts,
                u = 1 - t;
            Vector3 to = u * u * u * neck + 3 * u * u * t * first + 3 * u * t * t * second + t * t * t * end,
                rear = head.MultiplyVector(Vector3.back).normalized;
            if (i < parts)
                to += rear * Max(0, .15f * thick + cfg.monitorGap - Vector3.Dot(to - end, rear));
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length > .001f)
            {
                way /= length;
                Quaternion aim = AlongX(way, up);
                BotPiece("botNeckSleeve", Matrix4x4.TRS(from, aim, new Vector3(length * .62f, thick, thick)));
                BotPiece("botNeckPiston", Matrix4x4.TRS(from + way * (length * .55f), aim, new Vector3(length * .45f, thick, thick)));
            }
            if (i < parts)
                BotPiece("botNeckJoint", Matrix4x4.TRS(to, body, Vector3.one * thick));
            from = to;
        }
    }

    static readonly Vector3 PanelFlange = new Vector3(0, 0, -.25f); // Halsansatz hinten am Terminal
    const float NeckAbove = .56f; // Gelenk über der Halsbuchse

    // Scharnier des Deckels in den Koordinaten des X, siehe tab_lid in Blender/hero_robot.py
    static readonly Vector3 TabLidPivot = new Vector3(0, -.102f, .03f);

    /// <summary>X an der rechten Kante. Ohne offenen Farbkreis liegt ein Deckel darüber, er klappt beim Öffnen auf.</summary>
    void DrawPanelTab(Matrix4x4 panel)
    {
        Matrix4x4 hinge = panel * Matrix4x4.TRS(new Vector3(-PanelEdge, cfg.tabHigh, 0), Quaternion.Euler(0, 0, 180), Vector3.one);
        BotPiece("botTabX", hinge);
        BotPiece("botTabLid", hinge * Matrix4x4.TRS(TabLidPivot, Quaternion.Euler(cfg.tabLidOpen * Smooth01(tabOut), 0, 0), Vector3.one));
        Vector2 Screen2(float x, float y)
        {
            Vector3 v = viewCamera.WorldToViewportPoint(hinge.MultiplyPoint3x4(new Vector3(x, y, 0)));
            return new Vector2(v.x * ScreenW, (1 - v.y) * ScreenH);
        }
        Vector2 a = Screen2(0, -TabSize * .5f),
            b = Screen2(TabSize, TabSize * .5f);
        tabArea = Rect.MinMaxRect(Min(a.x, b.x), Min(a.y, b.y), Max(a.x, b.x), Max(a.y, b.y));
    }

    /// <summary>Schaltfläche über der X-Klappe. Liefert true, wenn der Farbkreis dadurch geschlossen wurde.</summary>
    bool PickerCloseButton()
    {
        if (tabArea.width <= 0 || !GUI.Button(tabArea, GUIContent.none, GUIStyle.none))
            return false;
        ShowTap(tabArea);
        ClosePicker();
        return true;
    }
}

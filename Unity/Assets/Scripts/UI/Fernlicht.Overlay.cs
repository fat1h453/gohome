using UnityEngine;

// Einstieg der Oberfläche und Endbildschirme.
public sealed partial class Fernlicht
{
    /// <summary>Fängt den Mauszeiger ein oder gibt ihn frei.</summary>
    void Lock(bool enabledLock)
    {
        if (Application.isMobilePlatform)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        Cursor.lockState = enabledLock ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabledLock;
    }

    /// <summary>Von Unity aufgerufen: zeichnet alle Menüs und Anzeigen.</summary>
    void OnGUI()
    {
        if (state!=StatePaused || escapePage!=OptionPages.Length-1) advancedOpen=false;
        ApplyStyle();
        if (IntroRunning)
        {
            DrawIntro();
            return;
        }
        CatchStatsKey();
        CatchRespawnKey();
        CatchWeaponKey();
        BeginMenu(MenuKind());
        DrawOverlayGUI();
        EndMenu();
        uiAlpha = 1;
        DrawMobileControls();
    }

    /// <summary>Kennung des offenen Menüs samt Seite, siehe BeginMenu.</summary>
    int MenuKind() =>
        debugOpen ? (Searching ? 99 : 100 + toolPage)
        : characterEditorOpen && state != StatePaused ? (launchTime < 0 ? 50 : 51)
        : numberOpen ? 71
        : resolutionOpen ? 72
        : hudEditing ? 60
        : quitAsk ? 70
        : state==StatePaused && advancedOpen && escapePage==OptionPages.Length-1 ? 73
        : state * 10 + (state == StatePaused ? escapePage : 0);

    /// <summary>Zeichnet je nach Spielzustand Debug-Menü, Figureneditor, Endbildschirme, Optionen oder Anzeigen.</summary>
    void DrawOverlayGUI()
    {
        if (quitting)
        {
            if (rideActive)
                DrawPauseMenu();
            else
                DrawFarewell();
        }
        else if (debugOpen)
        {
            if (state != StatePaused)
                DrawHud();
            UseTheme(menuTheme);
            DrawDebugMenu();
        }
        else if (Launching)
        {
            DrawBeamFlash();
            DrawLaunchOverlay();
        }
        else if (characterEditorOpen && state != StatePaused)
            DrawCharacterEditor();
        else if (state == StateDead && loadingSave)
            DrawLoading();
        else if (state == StateDead)
            DrawResult(Txt("result.dead"), Txt("result.deadNote"), Coral, Txt("result.restart"));
        else if (state != StatePaused)
        {
            DrawHud();
            DrawCrashVeil();
            DrawBikeOverlay();
        }
        else if (hudEditing)
        {
            UseTheme(menuTheme);
            DrawHudEditor();
        }
        else
            DrawPauseMenu();
    }

    /// <summary>Abblenden nach dem Tod, bevor der letzte Spielstand lädt.</summary>
    void DrawLoading()
    {
        float dark = Curve(Sat(loadFade / Max(.01f, cfg.deathLoadTime * .8f)));
        Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(0, 0, 0, dark));
        Rect line = Place(700, 60, resultScale, new Vector2(.5f, .5f));
        Color tone = Cream;
        tone.a = dark;
        Write(line, Txt("result.loading"), 26, tone, TextAnchor.MiddleCenter);
    }

    /// <summary>Endbildschirm nach dem Tod.</summary>
    void DrawResult(string title, string message, Color accent, string again)
    {
        Fill(new Rect(0, 0, ScreenW, ScreenH), new Color(Petrol.r, Petrol.g, Petrol.b, .45f));
        if (quitAsk)
        {
            DrawQuitWarning(resultScale);
            return;
        }
        Rect window = Place(700, 380, resultScale, new Vector2(.5f, .5f));
        DrawWindow(window, null);
        Write(At(30, 46, 640, 74), title, 52, accent, TextAnchor.MiddleCenter, true);
        Color[] stripes = { Brass, Coral, Mint };
        for (int i = 0; i < 3; i++)
            Fill(At(240 + i * 14, 134 + i * 8, 220 - i * 28, 4), stripes[i]);
        Write(At(40, 172, 620, 40), message, 23, Cream, TextAnchor.MiddleCenter);
        if (MenuButton(At(50, 250, 290, 58), again, true, 22))
            RestartGame();
        if (MenuButton(At(360, 250, 290, 58), Txt("result.quit"), false, 22))
            AskQuit();
        DrawHints(At(40, 328, 620, 24), Txt("hint.result.pad"), "");
    }

    /// <summary>Schließt ein Untermenü, bevor Escape oder B die Pause beendet. Liefert true, wenn eines offen war.</summary>
    bool CloseSubMenu()
    {
        if (LeaveField())
            return true;
        if (numberOpen)
        {
            CancelNumber();
            return true;
        }
        if (resolutionOpen)
        {
            CloseResolutionList();
            Sound("uiBack", .5f);
            return true;
        }
        if (quitAsk)
        {
            quitAsk = false;
            Sound("uiBack", .5f);
            return true;
        }
        if (waitingForStatsKey || waitingForRespawnKey || waitingForWeaponKey > 0)
        {
            waitingForStatsKey = waitingForRespawnKey = false;
            waitingForWeaponKey = 0;
            return true;
        }
        if (!hudEditing)
            return false;
        CloseHudEditor();
        return true;
    }
}

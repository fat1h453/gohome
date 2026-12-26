using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Vorführung der Laufbewegung im sichtbaren Editor. Die Figur läuft von selbst: gehen, rennen, umkehren, Kurven.
/// Wer eine Bewegungstaste drückt, übernimmt. Mit F1 läuft die Vorführung weiter.
/// Die Vorführung schreibt in den Spielstand des Editors (nicht in den des fertigen Spiels).
/// Aufruf: Menü "Fernlicht > Laufbewegung vorführen" oder ohne -batchmode:
/// Unity.exe -projectPath Unity -mute -executeMethod FernShow.Run
/// </summary>
[InitializeOnLoad]
public static class FernShow
{
    const string Running = "FernShow";
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

    // Dauer (s), rechts/links, vor/zurück, rennen, Beschriftung
    static readonly (float time, float a, float b, bool run, string label)[] Plan =
    {
        (1, 0, 0, false, "Stehen"),
        (1.8f, 1, 0, false, "Gehen"),
        (.8f, -1, 0, false, "Umkehren im Gehen"),
        (.8f, 1, 0, false, "Umkehren im Gehen"),
        (1.8f, -1, 0, true, "Rennen"),
        (.7f, 0, 1, true, "Rennen mit W A S D"),
        (.7f, 1, 0, true, "Rennen mit W A S D"),
        (.7f, 0, -1, true, "Rennen mit W A S D"),
        (.7f, -1, 0, true, "Rennen mit W A S D"),
        (.5f, 1, 1, true, "Rennen mit W A S D"),
        (.5f, -1, 1, true, "Rennen mit W A S D"),
        (.5f, 1, -1, true, "Rennen mit W A S D"),
        (1, 1, 0, true, "Umkehren im Rennen"),
        (1, -1, 0, true, "Umkehren im Rennen"),
        (1, 1, 0, true, "Umkehren im Rennen"),
        (1, 0, 0, false, "Anhalten"),
    };

    static Fernlicht game;
    static int part;
    static float clock;
    static bool manual;

    static FernShow()
    {
        EditorApplication.playModeStateChanged += Changed;
    }

    [MenuItem("Fernlicht/Laufbewegung vorführen")]
    public static void Run()
    {
        SessionState.SetBool(Running, true);
        EditorApplication.delayCall += () =>
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Lumen.unity");
            EditorApplication.isPlaying = true;
        };
    }

    static void Changed(PlayModeStateChange change)
    {
        if (!SessionState.GetBool(Running, false))
            return;
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            // Änderungen am Code sollen eine laufende Vorführung nicht abbrechen
            AssetDatabase.DisallowAutoRefresh();
            game = UnityEngine.Object.FindFirstObjectByType<Fernlicht>();
            Prepare();
            Set("demoInput", (Action)Drive);
            EditorApplication.update += KeepRunning;
        }
        else if (change == PlayModeStateChange.ExitingPlayMode)
        {
            Set("demoInput", null);
            EditorApplication.update -= KeepRunning;
            Application.runInBackground = false;
            AssetDatabase.AllowAutoRefresh();
            SessionState.SetBool(Running, false);
        }
    }

    /// <summary>Ohne Vorspann und Figureneditor direkt auf eine freie Fläche.</summary>
    static void Prepare()
    {
        Set("introTime", 99f);
        Set("characterEditorOpen", false);
        Set("state", 1);
        Set("dayMode", 1);
        Set("daylight", 1f);
        Set("safeX", 6f);
        Set("safeZ", -14f);
        Set("safeYaw", 0f);
        Call("Spawn");
        Set("fade", 0f);
        Set("pitch", .12f);
        // Ohne Pflanzen und Tiere, damit nichts die Beine verdeckt
        foreach (string list in new[] { "props", "decor" })
            ((IList)Get(list)).Clear();
        foreach (object animal in (IList)Get("creatures"))
        {
            animal.GetType().GetField("health").SetValue(animal, 0f);
            animal.GetType().GetField("respawn").SetValue(animal, -1f);
        }
        Application.runInBackground = true;
        EditorApplication.delayCall += () => View().maximized = true;
        part = 0;
        clock = 0;
        Note();
    }

    /// <summary>Verliert das Fenster den Fokus, pausiert das Spiel. In der Vorführung läuft es weiter.</summary>
    static void KeepRunning()
    {
        if (!EditorApplication.isPlaying || !game)
            return;
        if (!manual && !Application.isFocused && (int)Get("state") == 2)
            Set("state", 1);
    }

    /// <summary>Ersetzt im Spiel die Eingabe dieses Bildes, solange niemand selbst steuert.</summary>
    static void Drive()
    {
        if (Input.GetKeyDown(KeyCode.F1))
            manual = false;
        foreach (KeyCode key in new[] { KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D })
            if (Input.GetKeyDown(key) && !manual)
            {
                manual = true;
                Show("Du steuerst. F1: Vorführung fortsetzen");
            }
        Set("life", (float)Get("maxLife"));
        if (manual)
            return;
        clock += Time.unscaledDeltaTime;
        if (clock > Plan[part].time)
        {
            clock = 0;
            part = (part + 1) % Plan.Length;
            Note();
        }
        var now = Plan[part];
        Set("yaw", 0f);
        Set("pitch", .22f);
        Call("InputFrame", now.a, now.b, 0f, 0f, now.run, false, false, false, false, false, false);
    }

    static void Note()
    {
        if (part == 0 || Plan[part].label != Plan[part - 1].label)
            Show(Plan[part].label);
    }

    static void Show(string text) => View().ShowNotification(new GUIContent(text), .7);

    static EditorWindow View() =>
        EditorWindow.GetWindow(
            typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"),
            false,
            null,
            false
        );

    static object Get(string name) => typeof(Fernlicht).GetField(name, Any).GetValue(game);

    static void Set(string name, object value)
    {
        FieldInfo field = typeof(Fernlicht).GetField(name, Any);
        if (field == null)
            throw new Exception("Feld " + name + " gibt es nicht");
        field.SetValue(game, value);
    }

    static void Call(string method, params object[] args)
    {
        foreach (MethodInfo m in typeof(Fernlicht).GetMethods(Any))
            if (m.Name == method && m.GetParameters().Length == args.Length)
            {
                m.Invoke(game, args);
                return;
            }
        throw new Exception("Methode " + method + " gibt es nicht");
    }
}

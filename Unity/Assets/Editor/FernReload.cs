using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Spielt im echten Spielmodus nach, was nach dem Tod passiert: Mit Spielstand lädt die letzte Speicherung, ohne kommt
/// das Todesmenü. Die übrigen Prüfungen laufen ohne Spielmodus und können keine Szene neu laden.
/// Aufruf mit -batchmode, aber ohne -quit: -executeMethod FernReload.Run
/// </summary>
public static class FernReload
{
    const BindingFlags Any =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static Action restore;
    static Fernlicht first; // die Welt, in der die Figur stirbt
    static int step;
    static double since; // Beginn des Schritts
    static bool failed;
    static bool optionsOn;
    static EnterPlayModeOptions options;

    public static void Run()
    {
        restore = FernCheck.BackupSave();
        foreach (string key in FernCheck.StoredKeys())
            PlayerPrefs.DeleteKey(key);
        optionsOn = EditorSettings.enterPlayModeOptionsEnabled;
        options = EditorSettings.enterPlayModeOptions;
        // Ohne Neuladen der Skripte bleibt dieser Ablauf beim Start des Spielmodus erhalten
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        EditorSceneManager.OpenScene("Assets/Scenes/Lumen.unity");
        since = EditorApplication.timeSinceStartup;
        EditorApplication.update += Step;
        EditorApplication.EnterPlaymode();
    }

    static void Step()
    {
        try
        {
            double waited = EditorApplication.timeSinceStartup - since;
            if (waited > 60)
                throw new Exception("Schritt " + step + " dauert zu lange");
            if (!EditorApplication.isPlaying)
                return;
            var game = UnityEngine.Object.FindFirstObjectByType<Fernlicht>();
            if (game == null || Get(game, "terminal") == null)
                return;
            if (step == 0)
            {
                Expect((bool)Get(game, "characterEditorOpen"), "neues Spiel beginnt nicht im Figureneditor");
                Call(game, "BeginFromCharacterEditor");
                Call(game, "Wake");
                Set(game, "coat", true);
                Set(game, "stage", 5);
                Set(game, "hpSkillLevel", 3);
                Call(game, "SaveSession");
                // Danach Erreichtes ist nicht gespeichert und muss nach dem Tod weg sein
                Set(game, "hpSkillLevel", 6);
                Set(game, "rod", true);
                first = game;
                Kill(game);
                Next();
            }
            else if (step == 1 && game != first)
            {
                Expect((int)Get(game, "state") == 1, "nach dem Laden: Zustand " + Get(game, "state"));
                Expect(!(bool)Get(game, "characterEditorOpen"), "nach dem Laden ist der Figureneditor offen");
                Expect((int)Get(game, "hpSkillLevel") == 3, "nach dem Laden: HP-Stufe " + Get(game, "hpSkillLevel"));
                Expect((bool)Get(game, "coat") && !(bool)Get(game, "rod"), "nach dem Laden: falsche Ausrüstung");
                Expect(!(bool)Get(game, "loadingSave"), "nach dem Laden wird noch einmal geladen");
                Debug.Log("FernReload: Spielstand nach " + waited.ToString("0.0") + " s geladen");
                Set(game, "sessionStored", false);
                first = game;
                Kill(game);
                Next();
            }
            else if (step == 2 && waited > 5)
            {
                Expect(game == first, "ohne Spielstand lädt die Szene trotzdem neu");
                Expect((int)Get(game, "state") == 7, "ohne Spielstand kein Todesmenü");
                End();
            }
        }
        catch (Exception problem)
        {
            Expect(false, (problem.InnerException ?? problem).ToString());
            End();
        }
    }

    static void Kill(Fernlicht game)
    {
        Set(game, "invul", 0f);
        Set(game, "life", 0f);
        Call(game, "BeginDeath");
    }

    static void Next()
    {
        step++;
        since = EditorApplication.timeSinceStartup;
    }

    static void End()
    {
        EditorApplication.update -= Step;
        restore();
        EditorSettings.enterPlayModeOptions = options;
        EditorSettings.enterPlayModeOptionsEnabled = optionsOn;
        if (!failed)
            Debug.Log("FernReload: alles in Ordnung");
        EditorApplication.Exit(failed ? 1 : 0);
    }

    static void Expect(bool ok, string text)
    {
        if (ok)
            return;
        failed = true;
        Debug.LogError("FernReload: " + text);
    }

    static object Get(Fernlicht game, string name) => typeof(Fernlicht).GetField(name, Any).GetValue(game);

    static void Set(Fernlicht game, string name, object value) =>
        typeof(Fernlicht).GetField(name, Any).SetValue(game, value);

    static void Call(Fernlicht game, string name) =>
        typeof(Fernlicht).GetMethod(name, Any, null, Type.EmptyTypes, null).Invoke(game, null);
}

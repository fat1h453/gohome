using System;
using System.Collections;
using UnityEngine;

// Prüft Kapselroboter, Start aus dem Figureneditor und Bruchlandung. Einzeln und stumm im Batchmodus:
// -executeMethod FernGear.CheckCapsuleAlone
public static partial class FernGear
{
    public static void CheckCapsuleAlone()
    {
        Action restore = FernCheck.BackupSave();
        int good = 0,
            bad = 0;
        void Require(bool fine, string description)
        {
            if (fine)
                good++;
            else
            {
                bad++;
                Debug.Log("FernCapsule: FEHLER " + description);
            }
        }
        try
        {
            foreach (string key in FernCheck.StoredKeys())
                PlayerPrefs.DeleteKey(key);
            game = new GameObject("FernCapsule").AddComponent<Fernlicht>();
            Call("Awake");
            UnityEngine.Object.DestroyImmediate((GameObject)Get("worldRoot"));
            Call("RebuildWorld", 42);
            cfg = Get("cfg");
            var camera = (Camera)Get("viewCamera");
            camera.targetTexture = RenderTexture.GetTemporary(64, 40, 24);

            foreach (string id in new[] { "botShell", "botDoor", "botHead", "botEye", "botPelvis", "botLeg", "botUpper" })
                Require(((IDictionary)Get("meshes")).Contains(id), "Modell fehlt: " + id);
            foreach (string id in new[] { "botDoor", "botServo", "botKey", "botCall" })
                Require(((IDictionary)Get("clips")).Contains(id), "Klang fehlt: " + id);

            // Der Ablauf endet bei jedem Tempo und jeder Blickrichtung der Figur im Absturz
            foreach (float pace in new[] { 1, .4f, 3 })
            {
                Put(cfg, "botPace", pace);
                OpenEditor();
                Call("TickCapsule", 1f);
                Require((float)Get("launchTime") < 0, "Der Start läuft ohne Knopfdruck los");
                Set("turnAngle", 2.4f);
                Call("LaunchCapsule");
                Tick(.5f);
                float before = (float)Get("launchTime");
                Call("LaunchCapsule");
                Require((float)Get("launchTime") == before && before > 0, "Ein zweiter Druck setzt den Start zurück");
                Require((bool)Get("characterEditorOpen"), "Der Editor endet vor dem Ablauf");
                bool drawn = true;
                float spent = .5f;
                for (int i = 0; (bool)Get("characterEditorOpen") && i < 200; i++, spent += .1f)
                {
                    drawn &= Draws();
                    Tick(.1f);
                }
                Require(drawn, "Ein Bild des Starts bricht ab");
                Require((int)Get("state") == Crash && (float)Get("sceneTime") == 0, "Nach dem Start beginnt kein Absturz");
                Require((float)Get("launchTime") < 0, "Die Startuhr bleibt stehen");
                Require(Mathf.Abs(spent - 6.8f / pace) < .3f, $"Der Start dauert {spent:0.0} s bei Tempo {pace}");
            }
            Put(cfg, "botPace", 1f);

            // Der direkte Weg der übrigen Prüfungen bleibt offen
            OpenEditor();
            Call("BeginFromCharacterEditor");
            Require((int)Get("state") == Crash && !(bool)Get("characterEditorOpen"), "Der direkte Start fehlt");

            // Bruchlandung: am Ende liegt der linke Arm genau in der Lage des Speicherarms
            var rest = (Matrix4x4)Call("ArmPose");
            Matrix4x4 somewhere = Matrix4x4.TRS(new Vector3(4, 9, -3), Quaternion.Euler(9, 80, 4), Vector3.one);
            foreach (float time in new[] { .4f, 1.25f, 2.1f })
            {
                Put(cfg, "botArmTime", time);
                Require(Apart((Matrix4x4)Call("LostArmPose", somewhere, time + .4f), rest) < .001f, "Der Arm landet daneben");
                Require(Apart((Matrix4x4)Call("LostArmPose", somewhere, time * .3f), rest) > 1, "Der Arm fliegt nicht");
            }
            Put(cfg, "botArmTime", 1.25f);
            string stored = string.Join(",", FernCheck.StoredKeys());
            bool fall = true;
            for (int i = 0; i < 400 && (int)Get("state") == Crash; i++)
            {
                if (i % 12 == 0)
                    fall &= Draws();
                Call("Sim", 1f / 60);
            }
            Require(fall, "Ein Bild des Absturzes bricht ab");
            Require((int)Get("state") == 1, "Nach dem Absturz wacht die Figur nicht auf");
            Require(Draws(), "Das erste Bild am Wrack bricht ab");
            Require(Get("savedAt") == null, "Der Start setzt einen Speicherzeitpunkt");
            Require(stored == string.Join(",", FernCheck.StoredKeys()), "Der Start speichert von selbst");
            UnityEngine.Object.DestroyImmediate(game.gameObject);
            Debug.Log($"FernCapsule: {good} Prüfungen erfolgreich, {bad} Fehler");
        }
        finally
        {
            restore();
        }
    }

    const int Crash = 4;

    static void OpenEditor()
    {
        Set("state", 0);
        Set("characterEditorOpen", true);
        Set("launchTime", -1f);
    }

    static void Tick(float seconds)
    {
        for (float t = 0; t < seconds - .001f; t += .02f)
            Call("TickCapsule", .02f);
    }

    static bool Draws()
    {
        try
        {
            Call("DrawScene", 1.6f);
            return true;
        }
        catch (Exception error)
        {
            Debug.Log("FernCapsule: " + (error.InnerException ?? error));
            return false;
        }
    }

    static float Apart(Matrix4x4 a, Matrix4x4 b)
    {
        float most = 0;
        for (int i = 0; i < 16; i++)
            most = Mathf.Max(most, Mathf.Abs(a[i] - b[i]));
        return most;
    }
}

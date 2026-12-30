#if FERN_SHOT
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

// Sichtprüfung im fertigen Programm: speichert Schuhfarben und Knopfabbilder als Bilder nach FERN_OUT und beendet sich.
// Nur im Testbuild von FernBuild.Shot enthalten. Manche Fehler gibt es nur dort, etwa nicht lesbare Modelle.
public partial class Fernlicht
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginShots()
    {
        var found = FindFirstObjectByType<Fernlicht>();
        found.StartCoroutine(found.TakeShots());
    }

    IEnumerator TakeShots()
    {
        string folder = System.Environment.GetEnvironmentVariable("FERN_OUT");
        Directory.CreateDirectory(folder);
        introTime = 999;
        var target = new RenderTexture(1280, 800, 24) { antiAliasing = 4 };
        viewCamera.targetTexture = target;
        viewCamera.aspect = 1.6f;
        for (float wait = 0; wait < 4; wait += Time.unscaledDeltaTime)
            yield return null;
        Debug.Log("FernShot: Editor offen " + characterEditorOpen + ", Modell lesbar " + meshes["n_newfoot00"].isReadable);
        characterGender = 0;
        for (int i = 0; i < 6; i++)
        {
            previewWinter = i > 2;
            characterShoes = i % 3;
            yield return null;
            yield return null;
            viewCamera.Render();
            Store(target, folder + "/build_schuhe_" + i + ".png");
            if (i > 2)
                continue;
            // Das ganze Fenster, mit wechselnden Merkmalen
            characterGender = i % 2;
            characterHairTone = i;
            yield return null;
            yield return null;
            viewCamera.Render();
            RenderTexture.active = target;
            ShotGui(EventType.Layout);
            ShotGui(EventType.Repaint);
            Store(target, folder + "/build_fenster_" + i + ".png");
            characterGender = 0;
        }
        TickLookPictures();
        Store(lookPictures, folder + "/build_abbilder.png");
        Debug.Log("FernShot: fertig");
        Application.Quit();
    }

    /// <summary>Ruft OnGUI wie Unity auf, denn ohne Fenster geschieht das nicht von selbst. Wie in Editor/FernUi.cs.</summary>
    void ShotGui(EventType type)
    {
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        System.Type utility = typeof(GUIUtility),
            clip = typeof(GUI).Assembly.GetType("UnityEngine.GUIClip");
        shotState ??= System.Activator.CreateInstance(typeof(GUI).Assembly.GetType("UnityEngine.ObjectGUIState"), true);
        uiTestSize = new Vector2Int(1280, 800);
        Event before = Event.current;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0, 1280, 800, 0);
        Event.current = new Event();
        utility.GetMethod("BeginContainer", any).Invoke(null, new[] { shotState });
        typeof(Event).GetMethod("CopyFrom", any).Invoke(Event.current, new object[] { new Event { type = type, mousePosition = new Vector2(-100, -100) } });
        GUI.skin = null;
        GUI.color = GUI.contentColor = GUI.backgroundColor = Color.white;
        GUI.matrix = Matrix4x4.identity;
        clip.GetMethod("Internal_PushParentClip", any, null, new[] { typeof(Matrix4x4), typeof(Rect) }, null)
            .Invoke(null, new object[] { Matrix4x4.identity, new Rect(0, 0, 1280, 800) });
        OnGUI();
        clip.GetMethod("Internal_PopParentClip", any).Invoke(null, null);
        utility.GetMethod("Internal_EndContainer", any).Invoke(null, null);
        if (before != null)
            Event.current = before;
        GL.PopMatrix();
    }

    static object shotState;

    static void Store(RenderTexture from, string file)
    {
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = from;
        var image = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0);
        RenderTexture.active = before;
        File.WriteAllBytes(file, image.EncodeToPNG());
        Destroy(image);
    }
}
#endif

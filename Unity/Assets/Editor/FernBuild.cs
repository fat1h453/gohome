using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FernBuild
{
    // The first import can start on an empty, unsaved editor scene.
    [InitializeOnLoadMethod]
    static void SetStartScene()
    {
        if (Application.isBatchMode)
            return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene != null)
                return;
            if (
                !string.IsNullOrEmpty(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().path
                )
            )
                return;
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Lumen.unity");
            if (scene != null)
                UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = scene;
        };
    }

    [MenuItem("Fernlicht/Build for Windows")]
    public static void Windows()
    {
        // FERN_BUILD_DIR: anderer Zielordner, falls das Spiel gerade läuft und Game-Build gesperrt ist
        string other = System.Environment.GetEnvironmentVariable("FERN_BUILD_DIR"),
            dir = string.IsNullOrEmpty(other)
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Game-Build"))
                : other;
        Directory.CreateDirectory(dir);
        var settings = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Lumen.unity" },
            locationPathName = Path.Combine(dir, "Fernlicht.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(settings);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Windows build failed: " + report.summary.result);
        Debug.Log("Fernlicht: " + settings.locationPathName);
    }

    /// <summary>Testbuild nach FERN_SHOT_DIR, macht Bilder aus dem fertigen Programm, siehe Debug/Fernlicht.BuildShot.cs.
    /// Eigener Produktname, damit er den Spielstand des Spielers nie berührt.</summary>
    public static void Shot()
    {
        string dir = System.Environment.GetEnvironmentVariable("FERN_SHOT_DIR"),
            product = PlayerSettings.productName;
        if (string.IsNullOrEmpty(dir))
            throw new System.Exception("FERN_SHOT_DIR fehlt");
        try
        {
            PlayerSettings.productName = "FernlichtShot";
            var report = BuildPipeline.BuildPlayer(
                new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/Lumen.unity" },
                    locationPathName = Path.Combine(dir, "FernlichtShot.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    extraScriptingDefines = new[] { "FERN_SHOT" },
                }
            );
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Testbuild fehlgeschlagen: " + report.summary.result);
        }
        finally
        {
            PlayerSettings.productName = product;
        }
    }

    [MenuItem("Fernlicht/Build Android APK")]
    public static void AndroidApk()
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Android-Game-Build"));
        Directory.CreateDirectory(dir);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.fernlicht.castaway");
        PlayerSettings.productName = "Fernlicht";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;
        var settings = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Lumen.unity" },
            locationPathName = Path.Combine(dir, "Fernlicht.apk"),
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(settings);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Android APK build failed: " + report.summary.result);
        Debug.Log("Fernlicht APK: " + settings.locationPathName);
    }
}

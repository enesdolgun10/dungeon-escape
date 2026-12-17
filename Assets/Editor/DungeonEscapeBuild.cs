using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editör yardımcıları:
///  - "Dungeon Escape/Sahneyi Kur": Main.unity sahnesini (kamera + GameManager ve sistem scriptleri) oluşturur.
///  - "Dungeon Escape/WebGL Build Al": WebGL ayarlarını yapar ve Build/WebGL klasörüne tarayıcı sürümünü üretir.
/// Komut satırı: Unity.exe -batchmode -quit -projectPath . -executeMethod DungeonEscapeBuild.BuildWebGLCommandLine
/// </summary>
[InitializeOnLoad]
public static class DungeonEscapeBuild
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string BuildDir = "Build/WebGL";

    static DungeonEscapeBuild()
    {
        // Proje ilk açıldığında sahne yoksa otomatik kur.
        EditorApplication.delayCall += () =>
        {
            if (Application.isBatchMode) return;
            if (!File.Exists(ScenePath)) { SetupScene(); return; }
            // Editör boş "Untitled" sahneyle açıldıysa oyunun sahnesini aç.
            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty && !EditorApplication.isPlayingOrWillChangePlaymode)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        };
    }

    [MenuItem("Dungeon Escape/Sahneyi Kur")]
    public static void SetupScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 9f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.05f, 0.045f, 0.07f);
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraFollow>();

        var gm = new GameObject("GameManager");
        gm.AddComponent<GameManager>();
        gm.AddComponent<AudioManager>();
        gm.AddComponent<LevelLoader>();
        gm.AddComponent<UIManager>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("Dungeon Escape: sahne kuruldu -> " + ScenePath);
    }

    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "Enes Dolgun";
        PlayerSettings.productName = "Dungeon Escape - The Lost Key";
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
    }

    [MenuItem("Dungeon Escape/WebGL Build Al")]
    public static void BuildWebGL()
    {
        if (!File.Exists(ScenePath)) SetupScene();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        ConfigurePlayer();

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = BuildDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("Dungeon Escape WebGL build sonucu: " + report.summary.result + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded && Application.isBatchMode)
            EditorApplication.Exit(1);
    }

    /// Hata ayıklama için: geliştirme build'i, tam istisna desteğiyle Build/WebGLDebug klasörüne.
    public static void BuildWebGLDebugCommandLine()
    {
        SetupScene();
        ConfigurePlayer();
        var prev = PlayerSettings.WebGL.exceptionSupport;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithStacktrace;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Build/WebGLDebug",
            target = BuildTarget.WebGL,
            options = BuildOptions.Development,
        });
        PlayerSettings.WebGL.exceptionSupport = prev;
        Debug.Log("Dungeon Escape WebGL DEBUG build sonucu: " + report.summary.result);
    }

    public static void BuildWebGLCommandLine()
    {
        SetupScene();
        BuildWebGL();
    }
}

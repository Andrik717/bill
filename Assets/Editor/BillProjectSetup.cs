using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class EchoIslandProjectSetup
{
    const string ScenePath = "Assets/Scenes/EchoIsland.unity";

    [MenuItem("ECHO ISLAND/Generate or Repair Game Scene")]
    public static void GenerateScene()
    {
        if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject systems = new GameObject("ECHO ISLAND - Game Systems");
        systems.AddComponent<EchoIslandGame>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "Echo Island";
        PlayerSettings.companyName = "Andrik717 Studio";
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        AssetDatabase.SaveAssets();
        Debug.Log("ECHO ISLAND: scene generated. Open Assets/Scenes/EchoIsland.unity and press Play.");
    }

    [MenuItem("ECHO ISLAND/Build Windows 64-bit")]
    public static void BuildWindows()
    {
        if (!File.Exists(ScenePath)) GenerateScene();
        string output = "Builds/Windows/EchoIsland.exe";
        Directory.CreateDirectory("Builds/Windows");
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Windows build failed: " + report.SummarizeErrors());
        Debug.Log("ECHO ISLAND: Windows build complete: " + output + " (" + report.summary.totalSize + " bytes)");
    }

    [InitializeOnLoadMethod]
    static void EnsureScene()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlaying && !File.Exists(ScenePath))
                GenerateScene();
        };
    }
}

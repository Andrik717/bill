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
        EchoIslandGame game = systems.AddComponent<EchoIslandGame>();
        game.oakTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Nature/tree-oak.glb");
        game.palmTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Nature/tree-palm.glb");
        game.pineTreePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Nature/tree-pine.glb");
        game.bushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Nature/bush.glb");
        game.rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Nature/stone-large.glb");
        game.grassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Nature/grass-large.glb");
        game.flowerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Nature/flower-purple.glb");
        game.ruinWallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/wall-half.glb");
        game.ruinCornerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/wall-corner-half.glb");
        game.ruinHalfWallPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/wall-half-modular.glb");
        game.ruinPillarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/wall-pillar.glb");
        game.ruinTowerBasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/tower-hexagon-base.glb");
        game.ruinTowerMidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/tower-hexagon-mid.glb");
        game.ruinTowerTopPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/tower-hexagon-top.glb");
        game.ruinStairsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/stairs-stone.glb");
        game.ruinRocksPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/rocks-large.glb");
        game.ruinBridgePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Ruins/bridge-straight.glb");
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

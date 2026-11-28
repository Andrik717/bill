using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class BillProjectSetup
{
    [MenuItem("BILL/Generate / Repair Scene")]
    public static void Generate()
    {
        PlayerSettings.activeInputHandler = ActiveInputHandler.Both;
        if(!Directory.Exists("Assets/Scenes"))Directory.CreateDirectory("Assets/Scenes");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("BILL Game Systems");
        root.AddComponent<VaultGame>();
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/Vault.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Vault.unity",true)};
        AssetDatabase.SaveAssets();
        Debug.Log("BILL: playable vault scene generated. Open Assets/Scenes/Vault.unity and press Play.");
    }

    [InitializeOnLoadMethod]
    static void EnsureSceneExists()
    {
        EditorApplication.delayCall += () =>
        {
            if(!EditorApplication.isPlaying && !File.Exists("Assets/Scenes/Vault.unity"))
                Generate();
        };
    }
}

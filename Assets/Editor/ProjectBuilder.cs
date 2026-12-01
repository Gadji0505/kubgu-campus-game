using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using KubGU;

[InitializeOnLoad]
public static class ProjectBuilder {
    static ProjectBuilder(){EditorApplication.delayCall+=()=>{if(!File.Exists("Assets/Scenes/Campus.unity"))Prepare();};}
    [MenuItem("KubGU/Prepare scene")]
    public static void Prepare(){
        Directory.CreateDirectory("Assets/Scenes");Directory.CreateDirectory("Assets/Prefabs");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="CampusWall";var prefab=PrefabUtility.SaveAsPrefabAsset(wall,"Assets/Prefabs/CampusWall.prefab");UnityEngine.Object.DestroyImmediate(wall);
        new GameObject("Campus Game").AddComponent<CampusGame>().wallPrefab=prefab;
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/Campus.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Campus.unity",true)};
        PlayerSettings.companyName="Student Projects";PlayerSettings.productName="KubGU - Exam Quest";
        PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=800;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        AssetDatabase.SaveAssets();
    }
    [MenuItem("KubGU/Test and build Windows")]
    public static void Build() {
        Directory.CreateDirectory("Evidence");
        File.WriteAllText("Evidence/domain-tests.txt",CampusChecks.Run());
        Prepare();
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        AssetDatabase.SaveAssets();
        var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Campus.unity"},"Build/KubGU_Quest.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed: "+result.summary.result);
        File.WriteAllText("Evidence/build-result.txt",result.summary.result+"; bytes="+result.summary.totalSize);
    }
}


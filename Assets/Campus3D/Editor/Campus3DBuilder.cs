using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using KubGU.ThreeD;

public static class Campus3DBuilder {
    [MenuItem("KubGU/3D Campus/Generate scene")]
    public static void Prepare(){
        Directory.CreateDirectory("Assets/Campus3D/Materials");Directory.CreateDirectory("Assets/Scenes");Directory.CreateDirectory("Assets/Prefabs");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var model=CampusArchitecture.Build();
        foreach(var material in CampusArchitecture.Materials){
            string file="Assets/Campus3D/Materials/"+material.name+".mat";
            var old=AssetDatabase.LoadAssetAtPath<Material>(file);
            if(!old)AssetDatabase.CreateAsset(material,file);
            else {
                EditorUtility.CopySerialized(material,old);
                foreach(var renderer in model.GetComponentsInChildren<Renderer>())if(renderer.sharedMaterial==material)renderer.sharedMaterial=old;
            }
        }
        PrefabUtility.SaveAsPrefabAssetAndConnect(model,"Assets/Prefabs/KubSU_MainBuilding.prefab",InteractionMode.AutomatedAction);
        new GameObject("Campus 3D / adventure").AddComponent<CampusAdventure>();
        var camera=new GameObject("Campus third person camera");camera.tag="MainCamera";camera.AddComponent<Camera>();camera.transform.position=new Vector3(0,10,-37);camera.transform.LookAt(new Vector3(0,9,26));
        var sky=new Material(Shader.Find("Skybox/Procedural")){name="CampusSky"};
        const string skyFile="Assets/Campus3D/Materials/CampusSky.mat";var previous=AssetDatabase.LoadAssetAtPath<Material>(skyFile);
        if(previous){EditorUtility.CopySerialized(sky,previous);RenderSettings.skybox=previous;}else{AssetDatabase.CreateAsset(sky,skyFile);RenderSettings.skybox=sky;}
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/Campus3D.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Campus3D.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Campus.unity",true)};
        PlayerSettings.companyName="Student Projects";PlayerSettings.productName="KubGU Campus 3D";PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);AssetDatabase.SaveAssets();
    }
    public static void CameraChecks(){var cam=new GameObject("Camera check").AddComponent<Camera>();var orbit=new PlayerLook();var eye=new Vector3(0,2,-36);orbit.Apply(cam,eye);var first=cam.transform.position;orbit.Yaw=90;orbit.Apply(cam,eye);if(Vector3.Distance(first,cam.transform.position)<2)throw new Exception("Camera orbit failed");var wall=new GameObject("Camera obstacle check");wall.transform.position=new Vector3(0,2,-39);var box=wall.AddComponent<BoxCollider>();box.size=new Vector3(4,4,.2f);Physics.SyncTransforms();orbit.Yaw=0;orbit.Apply(cam,eye);if(cam.transform.position.z < -38.7f)throw new Exception("Camera clipped through wall");UnityEngine.Object.DestroyImmediate(wall);UnityEngine.Object.DestroyImmediate(cam.gameObject);File.WriteAllText("Evidence/camera-tests.txt","PASS: orbit changes view at 90 degrees; sphere cast keeps camera in front of obstruction.");}
    public static void ExamChecks(){ var unsafeRun=new ExamRules();for(int i=0;i<1000&&!unsafeRun.Lost;i++)unsafeRun.Tick(.01f,true);if(!unsafeRun.Lost)throw new Exception("Uninterrupted cheating must fail"); var safe=new ExamRules();for(int i=0;i<12000&&!safe.Won&&!safe.Lost;i++)safe.Tick(.01f,!safe.Visible);if(!safe.Won)throw new Exception("Safe timing must win"); var idle=new ExamRules();idle.Tick(91,false);if(!idle.Lost)throw new Exception("Exam timeout");if(!ExamRules.InView(Vector2.zero,Vector2.up,Vector2.up*5,18,70)||ExamRules.InView(Vector2.zero,Vector2.up,Vector2.down*5,18,70))throw new Exception("Vision cone");File.WriteAllText("Evidence/exam-tests.txt","PASS: front/back vision cone; constant cheating caught; safe timing wins; idle timeout. Safe elapsed="+safe.Elapsed); }
    [MenuItem("KubGU/3D Campus/Test and build Windows")]
    public static void Build() => MemeReleaseBuilder.Build();
    public static void BuildRelease() => MemeReleaseBuilder.Build();

    static void BuildInto(string folder) {
        Directory.CreateDirectory("Evidence");File.WriteAllText("Evidence/domain-tests.txt",CampusChecks.Run());ExamChecks();StoryExamChecks();Prepare();CameraChecks();
        // Validate actual authored collider geometry, including the route through the front doors.
        var nav=new CampusNavigation();var start=new Vector3(0,0,-36);
        var report="Campus collider grid: "+nav.Map.Cells.Count+" walkable cells\n";
        foreach(var goal in CampusAdventure.Objectives){var path=nav.Path(start,goal);if(path.Count<2)throw new Exception("Unreachable objective: "+goal);report+="Route "+start+" -> "+goal+": "+path.Count+" cells\n";start=goal;}
        foreach (var terminal in new[]{CampusAdventure.DeskTerminal,CampusAdventure.BackupTerminal}) {
            var path = nav.Path(start,terminal);
            if (path.Count < 2 || Vector3.Distance(path[path.Count-1],terminal) > 2)
                throw new Exception("Unreachable final terminal: "+terminal);
            report += "Final route "+start+" -> "+terminal+": "+path.Count+" cells\n";
        }
        File.WriteAllText("Evidence/campus3d-navigation.txt",report);
        var result=BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Campus3D.unity","Assets/Scenes/Campus.unity"},folder+"/KubGU_Campus3D.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("3D build failed: "+result.summary.result);
        File.WriteAllText("Evidence/campus3d-build.txt",result.summary.result+"; bytes="+result.summary.totalSize);
    }

    static void StoryExamChecks() {
        var risk = new ExamRules();
        risk.Tick(.9f,true);
        float noticed = risk.Suspicion;
        risk.Tick(4,false);
        risk.Tick(.6f,true);
        if (noticed <= 0 || risk.Suspicion != noticed) throw new Exception("Suspicion must persist while the note is hidden or unseen.");

        var questions = new ExamRules();
        float time = questions.TimeLeft;
        if (questions.Answer(0) != AnswerOutcome.Incorrect || questions.Answer(0) != AnswerOutcome.Ignored ||
            questions.TimeLeft != time - ExamRules.WrongAnswerPenalty) throw new Exception("Wrong answer penalty is incorrect.");
        foreach (var answer in new[]{1,2,0,1,2})
            if (questions.Answer(answer) != AnswerOutcome.Correct) throw new Exception("Correct answer was rejected.");
        if (!questions.Won || questions.Answered != 5 || questions.Suspicion != 0 ||
            questions.WrongAnswers != 1 || questions.Grade != 5)
            throw new Exception("The exam must be winnable by answering all five questions.");
        var restored = JsonUtility.FromJson<ExamResult>(JsonUtility.ToJson(new ExamResult(questions)));
        if (!restored.Won || restored.Grade != 5 || restored.Answered != 5 || restored.WrongAnswers != 1)
            throw new Exception("Completed exam checkpoint did not retain its result.");
        var retryTicket = new ExamRules(1);
        foreach (var answer in new[]{0,1,2,0,1})
            if (retryTicket.Answer(answer) != AnswerOutcome.Correct) throw new Exception("Retry ticket answer key is incorrect.");
        if (!retryTicket.Won) throw new Exception("Retry ticket must be winnable by answering all questions.");
        var thirdTicket = new ExamRules(2, true);
        if (thirdTicket.TimeLeft != ExamRules.StrictTime) throw new Exception("Incorrect strict time limit.");
        foreach (var answer in new[]{2,1,0,2,0})
            if (thirdTicket.Answer(answer) != AnswerOutcome.Correct) throw new Exception("Third ticket answer key is incorrect.");
        if (!thirdTicket.Won || thirdTicket.Grade != 5) throw new Exception("Strict exam grade failed.");

        var warning = new ExamRules();
        warning.Tick(13.05f,false);
        if (warning.Visible || !warning.TurningTowardPlayer) throw new Exception("Missing advance warning.");
        warning.Tick(.55f,false);
        if (!warning.Visible || warning.TurningTowardPlayer) throw new Exception("Warning did not become direct visibility.");

        var alerted = new ExamRules();
        alerted.Tick(1.25f,true);
        if (!alerted.Alerted || alerted.Lost) throw new Exception("Expected an active high-alert patrol.");
        alerted.Tick(2.35f,false);
        if (alerted.Visible || alerted.Suspicion < ExamRules.AlertThreshold)
            throw new Exception("High-alert patrol failed to accelerate or discarded suspicion.");
        var fast = new ExamRules(strict: true);
        fast.Tick(3.5f,false);
        if (fast.Visible) throw new Exception("Strict patrol is not faster.");

        var helped = new ExamRules();
        helped.Tick(1.05f,true);
        float beforeHelp = helped.Suspicion;
        Vector2 stoppedAt = helped.Teacher;
        if (beforeHelp <= 0 || !helped.Distract() || helped.Visible || helped.Distract() ||
            new ExamRules(strict: true).Distract()) throw new Exception("Distraction must work once in standard mode only.");
        helped.Tick(2.55f,true);
        if (helped.Visible || !helped.TurningTowardPlayer || helped.Suspicion != beforeHelp ||
            helped.Teacher != stoppedAt || helped.Progress <= 12) throw new Exception("Distraction did not provide a safe opening.");
        helped.Tick(.75f,false);
        if (!helped.Visible || helped.DistractionRemaining > 0 || helped.CanDistract || helped.Suspicion != beforeHelp)
            throw new Exception("Distraction failed to resume patrol or preserve suspicion.");

        File.WriteAllText("Evidence/story-exam-tests.txt",
            "PASS: three answer keys, grade 5, wrong-answer penalty, cumulative suspicion, warning before direct visibility, faster strict and high-alert patrols, single-use distraction with safe expiry.");
    }
}



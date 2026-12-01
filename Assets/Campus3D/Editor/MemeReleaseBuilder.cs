using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using KubGU.ThreeD;

public static class MemeReleaseBuilder {
    public static void Build() => BuildFor(BuildTarget.StandaloneWindows64,
        "Build3D_Memes/KubGU_Campus3D.exe", "Evidence/meme-release.txt");

    [MenuItem("KubGU/3D Campus/Test and build macOS Universal")]
    public static void BuildMac() => BuildFor(BuildTarget.StandaloneOSX,
        "BuildMac/KubGU_Campus3D.app", "Evidence/mac-release.txt");

    static void BuildFor(BuildTarget target, string output, string evidence) {
        Directory.CreateDirectory("Evidence");
        for(int ticket=0;ticket<ExamQuestions.TicketCount;ticket++) {
            var rules=new ExamRules(ticket);
            for(int i=0;i<ExamQuestions.Count;i++) {
                var question=ExamQuestions.At(ticket,i);
                if(question.Answers.Length!=3 || question.Correct<0 || question.Correct>=3)
                    throw new Exception("Invalid graphics question");
                if(rules.Answer(question.Correct)!=AnswerOutcome.Correct)
                    throw new Exception("Ticket is not answerable");
            }
            if(!rules.Won || rules.Answered!=5) throw new Exception("Ticket completion failed");
        }
        var phone=new ExamRules();
        phone.Tick(30,true);
        if(phone.Progress!=0) throw new Exception("Reading phone must not answer questions");
        float suspicion=phone.Suspicion;
        phone.Tick(1,false);
        if(phone.Suspicion!=suspicion) throw new Exception("Suspicion was reset");
        for(int i=1;i<=20;i++)
            if(!File.Exists("Assets/Campus3D/Resources/Memes/"+i.ToString("00")+".png"))
                throw new Exception("Missing meme "+i);
        if(!File.Exists("Assets/Campus3D/Resources/Memes/exam-failure.jpg"))
            throw new Exception("Missing exam failure meme");
        Campus3DBuilder.Prepare();
        Campus3DBuilder.CameraChecks();
        var nav=new CampusNavigation();
        if(nav.Path(new Vector3(0,0,-36),CampusAdventure.Objectives[0]).Count<2)
            throw new Exception("Classroom unreachable");
        string platformName = BuildPipeline.GetBuildTargetName(target);
        string previousArchitecture = EditorUserBuildSettings.GetPlatformSettings(platformName, "Architecture");
        string previousIdentifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone);
        UnityEditor.Build.Reporting.BuildReport report;
        try {
            if (target == BuildTarget.StandaloneOSX) {
                // One application contains native players for Intel and Apple Silicon.
                EditorUserBuildSettings.SetPlatformSettings(platformName, "Architecture", OSArchitecture.x64ARM64.ToString());
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.studentprojects.kubgucampus");
            }
            report=UnityEditor.BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Campus3D.unity"},
                output,target,BuildOptions.None);
        } finally {
            if (target == BuildTarget.StandaloneOSX)
                EditorUserBuildSettings.SetPlatformSettings(platformName, "Architecture", previousArchitecture);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, previousIdentifier);
            AssetDatabase.SaveAssets();
        }
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new Exception("Meme release build failed");
        File.WriteAllText(evidence,"PASS: 23 graphics tickets, five questions each; phone does not auto-answer; cumulative suspicion; 20 original pictures; camera obstruction; route to classroom. Build succeeded. Target=" + target + "; output=" + output + "; bytes=" + report.summary.totalSize);
    }
}

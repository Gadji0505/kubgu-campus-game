using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace KubGU {
/// <summary>Explicit --record-demo only: drives ordinary game inputs and records rendered frames.
/// Never bypasses lives, guard, timer or collection. Demo does not alter the player's save.</summary>
[DefaultExecutionOrder(-50)]
public sealed class CampusDemo : MonoBehaviour {
    CampusGame game; string folder; int frame; float nextFrame; bool finished;
    IEnumerator Start(){
        game=GetComponent<CampusGame>();game.DemoActive=true;Application.runInBackground=true;
        var args=Environment.GetCommandLineArgs();int option=Array.IndexOf(args,"--capture-dir");
        folder=option>=0&&option+1<args.Length?args[option+1]:Path.Combine(Application.persistentDataPath,"DemoFrames");
        Directory.CreateDirectory(folder);nextFrame=Time.unscaledTime;
        yield return new WaitForSecondsRealtime(2);
        game.Session.Begin();
        while(!finished){
            yield return new WaitForEndOfFrame();
            if(Time.unscaledTime>=nextFrame){
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"frame-"+(frame++).ToString("D5")+".png"));
                nextFrame=Time.unscaledTime+.125f;
            }
            if(game.Session.State==SessionState.Won||game.Session.State==SessionState.Lost){
                finished=true;
                yield return new WaitForSecondsRealtime(1);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"result.png"));
                File.WriteAllText(Path.Combine(folder,"result.txt"),"State="+game.Session.State+"; floor="+game.Session.Floor+"; lives="+game.Session.Lives+"; score="+game.Session.Score+"; elapsed="+game.Session.Elapsed+"; frames="+frame);
                yield return new WaitForSecondsRealtime(2);
                Application.Quit();
            }
        }
    }
    void Update(){
        if(game==null||game.Session.Level==null||game.Session.State!=SessionState.Playing)return;
        var s=game.Session;var target=s.Level.Exit;int best=int.MaxValue;
        for(int i=0;i<s.Taken.Length;i++)if(!s.Taken[i]){
            int length=s.Level.Map.FindPath(s.Student.Target,s.Level.Credits[i]).Count;
            if(length<best){best=length;target=s.Level.Credits[i];}
        }
        var path=s.Level.Map.FindPath(s.Student.Target,target);
        game.DemoDirection=path.Count>1?path[1]-path[0]:Vector2Int.zero;
    }
}
}

using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace KubGU.ThreeD {
    // Regression capture for poster occlusion, enclosed camera orbit and ticket cursor.
    public sealed class CampusVisualAudit : MonoBehaviour {
        IEnumerator Start() {
            var game=GetComponent<CampusAdventure>();
            var camera=Camera.main;
            string folder=Path.Combine(Application.dataPath,"..","VisualAudit");
            Directory.CreateDirectory(folder);
            yield return null;
            game.enabled=false;
            camera.transform.position=new Vector3(-8.8f,2.2f,25.7f);
            camera.transform.LookAt(new Vector3(-11.23f,2.2f,25.7f));
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"poster-caption.png"));
            camera.transform.position=new Vector3(7.2f,2.2f,34);
            camera.transform.LookAt(new Vector3(11.23f,2.2f,34));
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"poster-columns.png"));
            game.enabled=true;
            game.BeginPractice(false);
            yield return new WaitForEndOfFrame();
            if(Cursor.lockState!=CursorLockMode.None || !Cursor.visible)
                throw new Exception("Ticket cursor is captured");
            var exam=GetComponent<CampusExam>();
            yield return new WaitForSeconds(23);
            var look=(PlayerLook)typeof(CampusExam).GetField("look",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(exam);
            float[] yaws={0,90,180,270,315};
            for(int i=0;i<yaws.Length;i++) {
                look.Yaw=yaws[i];look.Pitch=i==4?65:12;look.Distance=20;
                yield return new WaitForEndOfFrame();
                Vector3 local=camera.transform.position-new Vector3(0,0,210);
                if(Mathf.Abs(local.x)>=9.35f || local.z>=10.2f || local.z<=-9.85f || local.y>=4.82f)
                    throw new Exception("Orbit escaped the classroom "+local);
                foreach(string shell in new[]{"rightShell","rearShell","ceilingShell"}) {
                    var wall=(Transform)typeof(CampusExam).GetField(shell,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(exam);
                    if(!wall.gameObject.activeInHierarchy) throw new Exception("Classroom shell disabled");
                }
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"room-"+i+".png"));
                yield return null;
            }
            File.WriteAllText(Path.Combine(folder,"result.txt"),"PASS: free ticket cursor, five camera directions including ceiling, all walls active, orbit inside room.");
            yield return new WaitForSeconds(1);
            Application.Quit();
        }
    }
}

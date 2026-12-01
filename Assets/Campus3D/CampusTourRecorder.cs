using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace KubGU.ThreeD {
    /// <summary>Runs the same movement, dialogue and exam transitions as the interactive game.</summary>
    [DefaultExecutionOrder(-20)]
    public sealed class CampusTourRecorder : MonoBehaviour {
        CampusAdventure game;
        string folder;
        bool started, honest, forceRetry, didRetry, compact, strict, forceArchiveRetry, didArchiveRetry;
        int frame, stage = -1;
        float nextCapture, dialogueUntil = -1, retryAt = -1, archiveActionAt;
        bool wrongArchiveAnswer;
        Vector3? navigationTarget;
        List<Vector3> path;
        int node;
        readonly HashSet<string> captured = new HashSet<string>();

        IEnumerator Start() {
            game = GetComponent<CampusAdventure>();
            Application.runInBackground = true;
            string[] args = Environment.GetCommandLineArgs();
            int captureArgument = Array.IndexOf(args,"--capture-dir");
            folder = captureArgument >= 0 && captureArgument + 1 < args.Length
                ? args[captureArgument + 1] : Path.Combine(Application.persistentDataPath,"CampusTour");
            honest = Array.IndexOf(args,"--campus-honest") >= 0;
            forceRetry = Array.IndexOf(args,"--campus-retry") >= 0;
            compact = Array.IndexOf(args,"--compact-capture") >= 0;
            strict = Array.IndexOf(args,"--campus-strict") >= 0;
            forceArchiveRetry = Array.IndexOf(args,"--campus-finale-retry") >= 0;
            Directory.CreateDirectory(folder);
            yield return new WaitForEndOfFrame();
            Capture("00-menu.png");
            yield return new WaitForSecondsRealtime(2);
            if (strict) game.BeginPractice(true);
            else game.Begin();
            started = true;
            float deadline = Time.realtimeSinceStartup + 240;
            while (Time.realtimeSinceStartup < deadline) {
                yield return new WaitForEndOfFrame();
                CaptureFrame();
                var tram=game.GetComponent<CampusTramIntro>();
                if(tram && tram.Elapsed>5) Capture("01-tram.png");
                var exam = game.GetComponent<CampusExam>();
                if (exam && game.State == CampusAdventure.Mode.Exam) {
                    if (!exam.TicketChosen) Capture("03-tickets.png");
                    if (exam.Introducing && exam.TicketChosen && !exam.JasonArrived) Capture("04-professor.png");
                    if (exam.JasonArrived && exam.Introducing) Capture("04-jason.png");
                    if (exam.PhoneOpen && !exam.Introducing) Capture("05-phone.png");
                    if (exam.Rules.Elapsed > 5.3f) Capture("05-exam.png");
                    if (exam.Rules.TurningTowardPlayer) Capture("07-warning.png");
                    if (exam.Rules.DistractionRemaining > 1f) Capture("08-distraction.png");
                }
                if (game.State == CampusAdventure.Mode.ArchiveChoice) Capture("09-archive-choice.png");
                if (game.State == CampusAdventure.Mode.ArchivePuzzle) {
                    if (game.ArchiveChecks == 0) Capture("11-terminal.png");
                    if (game.ArchiveChecks == 2) Capture("12-checksum.png");
                    if (game.ArchiveChecks == CampusArchive.Count-1) Capture("14-digit.png");
                    if (game.ArchiveChecks == CampusArchive.Count) Capture("13-publish.png");
                }
                if (game.State == CampusAdventure.Mode.Won ||
                    (game.State == CampusAdventure.Mode.Lost && (!forceRetry || didRetry) &&
                    (!forceArchiveRetry || didArchiveRetry))) break;
            }
            game.AutoDirection = Vector3.zero;
            game.AutoInteract = false;
            float holdUntil = Time.realtimeSinceStartup + 2;
            while (Time.realtimeSinceStartup < holdUntil) {
                yield return new WaitForEndOfFrame();
                CaptureFrame();
            }
            Capture("result.png");
            File.WriteAllText(Path.Combine(folder,"result.txt"),
                FormattableString.Invariant($"State={game.State}; stage={game.Stage}; score={game.Score}; timeRemaining={game.Remaining:F3}; answered={game.LastExamAnswered}; suspicion={game.LastExamSuspicion:F3}; retry={didRetry}; grade={game.LastExamGrade}; copying={game.LastExamCopyingSeconds:F3}; strict={strict}; distraction={game.LastExamDistractionUsed}; checks={game.ArchiveChecks}; archiveErrors={game.ArchiveErrors}; backup={game.FromBackup}; published={game.Published}; finaleRetry={didArchiveRetry}; frames={frame}"));
            yield return new WaitForSecondsRealtime(2);
            Application.Quit();
        }

        void Capture(string name) {
            if (captured.Add(name)) ScreenCapture.CaptureScreenshot(Path.Combine(folder,name));
        }

        void CaptureFrame() {
            if (compact || Time.realtimeSinceStartup < nextCapture) return;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"frame-"+(frame++).ToString("D5")+".png"));
            nextCapture = Time.realtimeSinceStartup + .125f;
        }

        void Update() {
            if (!started) return;
            if (game.State == CampusAdventure.Mode.Lost && forceRetry && !didRetry) {
                if (retryAt < 0) retryAt = Time.unscaledTime + 1.4f;
                Capture("06-caught.png");
                if (Time.unscaledTime >= retryAt) {
                    didRetry = true;
                    game.RetryExam();
                }
                return;
            }
            if (game.State == CampusAdventure.Mode.Lost && forceArchiveRetry && !didArchiveRetry && game.LastExamWon) {
                Capture("15-finale-timeout.png");
                if (retryAt < 0) retryAt = Time.unscaledTime + 1.5f;
                if (Time.unscaledTime >= retryAt) {
                    didArchiveRetry = true;
                    navigationTarget = null;
                    game.RetryArchive();
                }
                return;
            }
            if (game.State == CampusAdventure.Mode.Dialogue) {
                if (dialogueUntil < 0) dialogueUntil = Time.unscaledTime + 2;
                if (dialogueUntil - Time.unscaledTime < 1.8f) Capture(game.Stage == 0 ? "01-message.png" : "03-door.png");
                if (Time.unscaledTime >= dialogueUntil) {
                    dialogueUntil = -1;
                    game.CommitDialogue(honest);
                }
                return;
            }
            if (game.State == CampusAdventure.Mode.ArchiveChoice) {
                if (dialogueUntil < 0) dialogueUntil = Time.unscaledTime + 2.7f;
                if (Time.unscaledTime >= dialogueUntil) {
                    game.PickArchiveRoute(forceRetry);
                    dialogueUntil = -1;
                }
                return;
            }
            if (game.State == CampusAdventure.Mode.ArchivePuzzle) {
                if (forceArchiveRetry && !didArchiveRetry) return;
                if (Time.unscaledTime < archiveActionAt) return;
                archiveActionAt = Time.unscaledTime + 2.4f;
                if (game.ArchiveChecks == CampusArchive.Count) game.CompleteArchive(!forceRetry);
                else if (honest && !wrongArchiveAnswer) {
                    wrongArchiveAnswer = true;
                    game.SubmitArchive((game.ArchiveCorrectSlot+1)%3);
                } else game.SubmitArchive(game.ArchiveCorrectSlot);
                return;
            }
            if (game.State != CampusAdventure.Mode.Playing || !game.NavigationTarget.HasValue) return;
            if (navigationTarget != game.NavigationTarget) {
                stage = game.Stage;
                navigationTarget = game.NavigationTarget;
                path = game.Navigation.Path(game.Student.position,navigationTarget.Value);
                node = path.Count > 1 ? 1 : 0;
                game.ShowHint();
            }
            if (stage == 0 && game.Student.position.z > -29) Capture("02-campus.png");
            if (stage > 0 && game.FromBackup && game.Student.position.z < 23) Capture("10-archive-route.png");
            Vector3 position = game.Student.position;
            Vector3 ground = new Vector3(position.x,0,position.z);
            while (node < path.Count && Vector3.Distance(ground,path[node]) < .65f) node++;
            var target = node < path.Count ? path[node] : navigationTarget.Value;
            var direction = target - position;
            direction.y = 0;
            game.AutoDirection = direction.magnitude > .05f ? direction.normalized : Vector3.zero;
            game.AutoInteract = Vector3.Distance(position,navigationTarget.Value) < 2.5f;
            archiveActionAt = Time.unscaledTime + 2f;
        }
    }
}

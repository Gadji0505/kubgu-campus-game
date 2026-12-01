using System;
using System.Collections.Generic;
using System.Text;
using KubGU;
using UnityEngine;

/// <summary>Executable domain regression checks. No test-only changes to gameplay rules.</summary>
public static class CampusChecks
{
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    public static string Run()
    {
        var report = new StringBuilder(); int paths = 0;
        for (int size = 13; size <= 17; size += 2) for (int seed = 0; seed < 40; seed++)
        {
            var map = new CampusMap(size, seed); var start = new Vector2Int(1, 1);
            var distances = map.Distances(start); var same = new CampusMap(size, seed);
            Check(distances.Count == map.Cells.Count, "Connectivity");
            foreach (var c in map.Cells)
            {
                Check(same.Walkable(c), "Seed reproducibility");
                var path = map.FindPath(start, c);
                Check(path.Count - 1 == distances[c], "A* optimality against BFS");
                Check(path[0] == start && path[path.Count - 1] == c, "Path endpoints");
                for (int i = 1; i < path.Count; i++) Check(map.Walkable(path[i]) && (path[i] - path[i - 1]).sqrMagnitude == 1, "Valid edge");
                paths++;
            }
            Check(map.FindPath(start, new Vector2Int(-1, -1)).Count == 0, "Invalid target");
        }
        report.AppendLine("PASS: 120 maps; " + paths + " A* paths verified against BFS.");
        for (int seed = 0; seed < 40; seed++) for (int floor = 1; floor <= 3; floor++)
        {
            var level = new CampusLevel(floor, seed); var unique = new HashSet<Vector2Int> { level.Start, level.Exit, level.GuardStart };
            Check(unique.Count == 3, "Spawn overlap");
            foreach (var cell in level.Credits) Check(unique.Add(cell) && level.Map.Walkable(cell), "Credit overlap or unreachable");
            Check(level.Credits.Count == floor + 2 && level.TimeLimit > 0, "Level parameters");
        }
        report.AppendLine("PASS: 120 level placements, distinct spawns and reachable credits.");
        var session = new CampusSession(); Check(session.State == SessionState.Menu, "Initial menu"); session.Begin();
        float before = session.Remaining; var original = session.Student.Position;
        session.TogglePause(); session.Tick(10, Vector2Int.up);
        Check(session.State == SessionState.Paused && session.Remaining == before && session.Student.Position == original, "Pause freeze");
        Check(session.RequestHint().Count == 0, "Paused hint"); session.TogglePause();
        var hint = session.RequestHint(); Check(hint.Count > 0 && session.Score == 0, "Hint nonnegative score");
        Check(session.RequestHint().Count == 0, "Hint cooldown");
        session.Tick(float.NaN, Vector2Int.zero); Check(session.Remaining == before, "Reject NaN dt");
        session.Tick(.1f, Vector2Int.left); Check(session.Student.Cell == session.Level.Start && !session.Student.Moving, "Wall blocks movement");
        // Arrange collision at the student's position after initial immunity expires.
        while (session.Immunity > 0) session.Tick(1f / 120, Vector2Int.zero);
        session.Guard.Teleport(session.Student.Cell); session.Tick(1f / 120, Vector2Int.zero);
        Check(session.Lives == 2, "Guard removes one life");
        session.Guard.Teleport(session.Student.Cell); session.Tick(.1f, Vector2Int.zero);
        Check(session.Lives == 2, "Immunity prevents repeat hit");
        for (int death = 0; death < 2; death++)
        {
            while (session.Immunity > 0 && session.State == SessionState.Playing) session.Tick(1f / 120, Vector2Int.zero);
            session.Guard.Teleport(session.Student.Cell); session.Tick(1f / 120, Vector2Int.zero);
        }
        Check(session.State == SessionState.Lost && session.Lives == 0, "Three-hit loss");
        before = session.Remaining; session.Tick(.1f, Vector2Int.up); Check(session.Remaining == before, "Terminal state frozen");
        session.Begin(2); Check(session.Lives == 3 && session.Score == 0 && session.Floor == 2, "Restart from unlocked floor");
        session.ReturnToMenu(); Check(session.State == SessionState.Menu, "Menu transition");
        report.AppendLine("PASS: pause, hints/cooldown, walls, invalid time, collision, immunity, terminal loss, restart, menu.");
        var timeOut = new CampusSession(); timeOut.Begin(); int timeoutTicks = 0;
        while (timeOut.State == SessionState.Playing && timeoutTicks++ < 120 * 600)
        {
            // Keep the guard remote to isolate the timer-loss condition.
            timeOut.Guard.Teleport(timeOut.Level.Exit);
            timeOut.Tick(1f / 120, Vector2Int.zero);
        }
        Check(timeOut.State == SessionState.Lost && timeOut.Remaining == 0 && timeOut.Lives == 3, "Timer-only loss");
        var sixty = new CampusSession(); var fast = new CampusSession(); sixty.Begin(); fast.Begin();
        for (int i = 0; i < 90; i++) sixty.Tick(1f / 60, Vector2Int.right);
        for (int i = 0; i < 216; i++) fast.Tick(1f / 144, Vector2Int.right);
        Check((sixty.Student.Position - fast.Student.Position).sqrMagnitude < .01f && Math.Abs(sixty.Remaining - fast.Remaining) < .02f, "Frame-rate independence");
        report.AppendLine("PASS: isolated timeout loss and 60/144 FPS movement equivalence.");
        // A real deterministic input bot follows nearest objectives with the live guard enabled.
        var run = new CampusSession(); run.Begin(); int ticks = 0; int floorSeen = 1;
        while (run.State == SessionState.Playing && ticks++ < 120 * 600)
        {
            var target = run.Level.Exit; int best = int.MaxValue;
            for (int i = 0; i < run.Taken.Length; i++) if (!run.Taken[i])
            {
                int length = run.Level.Map.FindPath(run.Student.Target, run.Level.Credits[i]).Count;
                if (length < best) { best = length; target = run.Level.Credits[i]; }
            }
            var path = run.Level.Map.FindPath(run.Student.Target, target);
            run.Tick(1f / 120, path.Count > 1 ? path[1] - path[0] : Vector2Int.zero);
            floorSeen = Math.Max(floorSeen, run.Floor);
        }
        Check(run.State == SessionState.Won && floorSeen == 3, "Full three-floor bot session failed: " + run.State + ", floor " + floorSeen + ", lives " + run.Lives);
        report.AppendLine("PASS: full three-floor session with live guard, normal movement and collection; score=" + run.Score + "; lives=" + run.Lives + "; seconds=" + run.Elapsed.ToString("F2"));
        return report.ToString();
    }
}

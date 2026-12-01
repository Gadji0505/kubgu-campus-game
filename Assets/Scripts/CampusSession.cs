using System;
using System.Collections.Generic;
using UnityEngine;

namespace KubGU
{
    public enum SessionState { Menu, Playing, Paused, Lost, Won }

    /// <summary>Deterministic level data. Rendering and input have no role in generation.</summary>
    public sealed class CampusLevel
    {
        public readonly CampusMap Map;
        public readonly Vector2Int Start = new Vector2Int(1, 1);
        public readonly Vector2Int Exit, GuardStart;
        public readonly List<Vector2Int> Credits = new List<Vector2Int>();
        public readonly float TimeLimit;

        public CampusLevel(int floor, int seed)
        {
            if (floor < 1 || floor > 3) throw new ArgumentOutOfRangeException(nameof(floor));
            Map = new CampusMap(11 + 2 * floor, seed + floor * 101);
            var distances = Map.Distances(Start);
            var sorted = new List<Vector2Int>(Map.Cells);
            // Explicit tie-breakers keep placements reproducible across runtime versions.
            sorted.Sort((a, b) => {
                int result = distances[b].CompareTo(distances[a]);
                if (result == 0) result = a.x.CompareTo(b.x);
                return result == 0 ? a.y.CompareTo(b.y) : result;
            });
            Exit = sorted[0];
            GuardStart = sorted[Math.Min(5, sorted.Count - 1)];
            var used = new HashSet<Vector2Int> { Start, Exit, GuardStart };
            for (int i = 0; i < floor + 2; i++)
            {
                int index = (i + 1) * sorted.Count / (floor + 3);
                while (used.Contains(sorted[index])) index = (index + 1) % sorted.Count;
                Credits.Add(sorted[index]);
                used.Add(sorted[index]);
            }
            TimeLimit = distances[Exit] * 1.6f + Credits.Count * 25 + 60;
        }
    }

    /// <summary>One grid edge at a time; continuous position permits crossing collision checks.</summary>
    public sealed class GridWalker
    {
        public Vector2Int Cell { get; private set; }
        public Vector2Int Target { get; private set; }
        public Vector2 Position { get; private set; }
        public bool Moving => Cell != Target;
        public GridWalker(Vector2Int start) { Teleport(start); }
        public void Teleport(Vector2Int cell) { Cell = Target = cell; Position = cell; }
        public bool TryMove(Vector2Int direction, CampusMap map)
        {
            if (Moving || Math.Abs(direction.x) + Math.Abs(direction.y) != 1 || !map.Walkable(Cell + direction)) return false;
            Target = Cell + direction;
            return true;
        }
        public void Advance(float distance)
        {
            if (!Moving) return;
            var delta = (Vector2)Target - Position;
            float length = (float)Math.Sqrt(delta.sqrMagnitude);
            if (length <= distance) { Cell = Target; Position = Target; }
            else Position += delta * (distance / length);
        }
    }

    /// <summary>Fixed-step domain simulation. Unity only supplies input and displays this state.</summary>
    public sealed class CampusSession
    {
        const float FixedStep = 1f / 120f;
        double accumulator;
        float guardStun, guardThink;
        readonly int seed;
        public SessionState State { get; private set; }
        public CampusLevel Level { get; private set; }
        public GridWalker Student { get; private set; }
        public GridWalker Guard { get; private set; }
        public int Floor { get; private set; }
        public int Lives { get; private set; }
        public int Score { get; private set; }
        public int Collected { get; private set; }
        public float Remaining { get; private set; }
        public float Elapsed { get; private set; }
        public float Immunity { get; private set; }
        public float HintCooldown { get; private set; }
        public bool[] Taken { get; private set; }
        public event Action LevelStarted;
        public event Action<int> CreditCollected;
        public event Action GuardHit;
        public event Action<SessionState> StateChanged;

        public CampusSession(int seed = 2026) { this.seed = seed; }
        public void Begin(int floor = 1)
        {
            if (floor < 1 || floor > 3) throw new ArgumentOutOfRangeException(nameof(floor));
            Floor = floor; Lives = 3; Score = 0; Elapsed = 0; accumulator = 0;
            StartFloor();
        }
        void StartFloor()
        {
            Level = new CampusLevel(Floor, seed);
            Student = new GridWalker(Level.Start); Guard = new GridWalker(Level.GuardStart);
            Taken = new bool[Level.Credits.Count]; Collected = 0;
            Remaining = Level.TimeLimit; Immunity = 2; HintCooldown = 0; guardStun = 0; guardThink = 0;
            SetState(SessionState.Playing);
            LevelStarted?.Invoke();
        }
        void SetState(SessionState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }
        public void TogglePause()
        {
            if (State == SessionState.Playing) SetState(SessionState.Paused);
            else if (State == SessionState.Paused) SetState(SessionState.Playing);
        }
        public void ReturnToMenu() { accumulator = 0; SetState(SessionState.Menu); }
        public void Tick(float seconds, Vector2Int direction)
        {
            if (State != SessionState.Playing || seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
            accumulator += seconds;
            // Bound input lag on a stalled frame. Excess wall time is deliberately discarded.
            accumulator = Math.Min(accumulator, .25);
            while (accumulator + 1e-9 >= FixedStep && State == SessionState.Playing)
            {
                accumulator -= FixedStep;
                Step(direction);
            }
        }
        void Step(Vector2Int direction)
        {
            Remaining = Math.Max(0, Remaining - FixedStep); Elapsed += FixedStep;
            Immunity = Math.Max(0, Immunity - FixedStep);
            HintCooldown = Math.Max(0, HintCooldown - FixedStep);
            if (Remaining <= 0) { SetState(SessionState.Lost); return; }
            Student.TryMove(direction, Level.Map);
            Student.Advance(FixedStep * 5.4f);
            guardStun = Math.Max(0, guardStun - FixedStep);
            guardThink = Math.Max(0, guardThink - FixedStep);
            if (guardStun <= 0 && !Guard.Moving && guardThink <= 0)
            {
                var path = Level.Map.FindPath(Guard.Cell, Student.Target);
                if (path.Count > 1) Guard.TryMove(path[1] - Guard.Cell, Level.Map);
                guardThink = .12f;
            }
            if (guardStun <= 0) Guard.Advance(FixedStep * (1.5f + Floor * .2f));
            if (Immunity <= 0 && (Student.Position - Guard.Position).sqrMagnitude < .32f)
            {
                Lives--; Immunity = 4; guardStun = 4;
                // Respawn far from the student, rather than camping at the next objective.
                var distances = Level.Map.Distances(Student.Target);
                var respawn = Level.Exit;
                foreach (var cell in Level.Map.Cells)
                    if (distances[cell] > distances[respawn]) respawn = cell;
                Guard.Teleport(respawn);
                GuardHit?.Invoke();
                // Terminal loss takes priority over collection or reaching the exit on this step.
                if (Lives <= 0) { SetState(SessionState.Lost); return; }
            }
            for (int i = 0; i < Taken.Length; i++)
            {
                if (Taken[i] || (Student.Position - (Vector2)Level.Credits[i]).sqrMagnitude >= .09f) continue;
                Taken[i] = true; Collected++; Score += 100;
                CreditCollected?.Invoke(i);
            }
            if (Student.Moving || Student.Cell != Level.Exit || Collected != Taken.Length) return;
            Score += (int)Math.Ceiling(Remaining) * 2 + 100 * Floor;
            if (Floor == 3) SetState(SessionState.Won);
            else { Floor++; Lives = Math.Min(3, Lives + 1); StartFloor(); }
        }
        public List<Vector2Int> RequestHint()
        {
            if (State != SessionState.Playing || HintCooldown > 0) return new List<Vector2Int>();
            var target = Level.Exit; int best = int.MaxValue;
            for (int i = 0; i < Taken.Length; i++)
            {
                if (Taken[i]) continue;
                var path = Level.Map.FindPath(Student.Target, Level.Credits[i]);
                if (path.Count < best) { best = path.Count; target = Level.Credits[i]; }
            }
            Score = Math.Max(0, Score - 20); HintCooldown = 12;
            return Level.Map.FindPath(Student.Target, target);
        }
    }
}

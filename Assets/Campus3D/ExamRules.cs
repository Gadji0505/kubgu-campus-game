using System;
using UnityEngine;
namespace KubGU.ThreeD {
[Serializable]
public struct ExamResult {
    [SerializeField] bool won, distractionUsed;
    [SerializeField] float timeLeft, suspicion, elapsed, copyingSeconds;
    [SerializeField] int answered, wrongAnswers, grade;
    public bool Won => won;
    public float TimeLeft => timeLeft;
    public float Suspicion => suspicion;
    public int Answered => answered;
    public float Elapsed => elapsed;
    public int WrongAnswers => wrongAnswers;
    public float CopyingSeconds => copyingSeconds;
    public int Grade => grade;
    public bool DistractionUsed => distractionUsed;

    public ExamResult(ExamRules rules) {
        won = rules.Won;
        timeLeft = rules.TimeLeft;
        suspicion = rules.Suspicion;
        answered = rules.Answered;
        elapsed = rules.Elapsed;
        wrongAnswers = rules.WrongAnswers;
        copyingSeconds = rules.CopyingSeconds;
        grade = rules.Grade;
        distractionUsed = rules.DistractionUsed;
    }
}

public enum AnswerOutcome { Ignored, Correct, Incorrect }

/// <summary>Deterministic stealth model. Vision is a distance test and dot-product cone test.</summary>
public sealed class ExamRules {
    public const float StandardTime = 240;
    public const float StrictTime = 150;
    public const float AlertThreshold = 45;
    public const float ViewDistance = 18;
    public const float ViewAngle = 70;
    public static readonly Vector2 AnyaPosition = new Vector2(-5,.25f);
    public const float DistractionDuration = 3.2f;
    public float TimeLeft {get;private set;}
    public float Progress {get;private set;}
    public float Suspicion {get;private set;}
    public float Elapsed {get;private set;}
    public bool Won=>Progress>=100&&!Lost;
    public bool Lost=>Suspicion>=100||TimeLeft<=0;
    public int Answered { get; private set; }
    public int WrongAnswers { get; private set; }
    public float CopyingSeconds { get; private set; }
    public bool Strict { get; }
    public bool Alerted => Suspicion >= AlertThreshold;
    public bool TurningTowardPlayer { get; private set; }
    public bool DistractionUsed { get; private set; }
    public float DistractionRemaining { get; private set; }
    public bool CanDistract => !Strict && !DistractionUsed && Visible && !Lost && !Won &&
        !InView(Teacher,AnyaPosition-Teacher,Student,ViewDistance,ViewAngle);
    public int Grade => !Won ? 2 : Answered >= 4 && Suspicion < 20 ? 5 : Answered >= 2 && Suspicion < 45 ? 4 : 3;
    public int QuestionIndex => Mathf.Min(ExamQuestions.Count - 1, (int)(Progress / QuestionProgress));
    public int Variant { get; }
    internal ExamQuestion CurrentQuestion => ExamQuestions.At(Variant,QuestionIndex);
    public const float WrongAnswerPenalty = 5;
    const float QuestionProgress = 100f / ExamQuestions.Count;
    int wrongQuestion = -1;
    int wrongOptions;
    float patrolClock;
    float PatrolRate => (Strict ? 1.18f : 1) * (Alerted ? 1.24f : 1);
    public Vector2 Teacher {get;private set;}
    public Vector2 Forward {get;private set;}=Vector2.up;
    public readonly Vector2 Student=new Vector2(0,5);
    public string Action {get;private set;}
    public bool Visible=>InView(Teacher,Forward,Student,ViewDistance,ViewAngle);
    public ExamRules(int variant = 0, bool strict = false) {
        Variant = variant;
        Strict = strict;
        TimeLeft = strict ? StrictTime : StandardTime;
        UpdatePose();
    }
    public bool OptionRejected(int option) =>
        option >= 0 && option < 3 && wrongQuestion == QuestionIndex && (wrongOptions & (1 << option)) != 0;

    public bool Distract() {
        if (!CanDistract) return false;
        DistractionUsed = true;
        DistractionRemaining = DistractionDuration;
        UpdatePose();
        UpdateWarning();
        return true;
    }

    public AnswerOutcome Answer(int option) {
        if (Won || Lost || option < 0 || option >= 3 || OptionRejected(option)) return AnswerOutcome.Ignored;
        int question = QuestionIndex;
        if (CurrentQuestion.Correct == option) {
            Progress = (question + 1) * QuestionProgress;
            Answered++;
            return AnswerOutcome.Correct;
        }
        if (wrongQuestion != question) {
            wrongQuestion = question;
            wrongOptions = 0;
        }
        wrongOptions |= 1 << option;
        WrongAnswers++;
        TimeLeft = Math.Max(0, TimeLeft - WrongAnswerPenalty);
        return AnswerOutcome.Incorrect;
    }
    public static bool InView(Vector2 eye,Vector2 forward,Vector2 target,float distance,float angle){
        var delta=target-eye;if(delta.sqrMagnitude>distance*distance)return false;
        if(delta.sqrMagnitude<.00001f)return true;
        return Vector2.Dot(forward.normalized,delta.normalized)>=Math.Cos(angle*.5*Math.PI/180);
    }
    static readonly Vector2 Board = new Vector2(0,-5.4f);
    public bool Walking { get; private set; }

    struct PatrolPose {
        public Vector2 Position, Direction;
        public bool Moving;
        public string Description;
    }

    PatrolPose PoseAt(float time) {
        // Three aisles, all four desk rows and each column of seated students.
        float t=time%80;
        int column=(int)(time/20)%4;
        float[] aisles={-7.5f,-2.5f,2.5f,7.5f};
        float x=aisles[column];
        float phase=t%20;
        Vector2 front=new Vector2(x,-4), rear=new Vector2(x,9);
        if(phase<2) return Walk(new Vector2(aisles[(column+3)%4],-4),front,phase/2,"Проверяет передний ряд");
        if(phase<9) return Walk(front,rear,(phase-2)/7,"Проверяет телефоны между рядами");
        if(phase<12) return new PatrolPose {Position=rear,Direction=Vector2.left,Description="Проверяет задние парты"};
        if(phase<19) return Walk(rear,front,(phase-12)/7,"Проверяет другую сторону ряда");
        return new PatrolPose {Position=front,Direction=Vector2.right,Description="Переходит к соседнему ряду"};
    }

    static PatrolPose Walk(Vector2 start, Vector2 end, float progress, string action) {
        return new PatrolPose { Position=Vector2.Lerp(start,end,progress), Direction=(end-start).normalized,
            Moving=true, Description=action };
    }

    void UpdatePose() {
        PatrolPose pose = PoseAt(patrolClock);
        Teacher = pose.Position;
        if (DistractionRemaining > 0) {
            Forward = (AnyaPosition - Teacher).normalized;
            Walking = false;
            Action = "Отвечает Тане";
            return;
        }
        Forward = pose.Direction;
        Walking = pose.Moving;
        Action = pose.Description;
    }

    void UpdateWarning() {
        TurningTowardPlayer = false;
        if (Visible || Lost || Won) return;
        if (DistractionRemaining > 0) {
            TurningTowardPlayer = DistractionRemaining <= .8f;
            return;
        }
        for (int sample = 1; sample <= 8; sample++) {
            PatrolPose soon = PoseAt(patrolClock + sample * .10f * PatrolRate);
            if (InView(soon.Position,soon.Direction,Student,ViewDistance,ViewAngle)) {
                TurningTowardPlayer = true;
                return;
            }
        }
    }
    public void Tick(float seconds,bool copy){
        if(seconds<=0||float.IsNaN(seconds)||float.IsInfinity(seconds))return;
        float left=seconds;
        while (left > 0 && !Won && !Lost) {
            float dt = Math.Min(left,1f/120);
            left -= dt;
            Elapsed += dt;
            TimeLeft = Math.Max(0,TimeLeft-dt);
            float distractedFor = Math.Min(dt,DistractionRemaining);
            DistractionRemaining -= distractedFor;
            patrolClock += (dt - distractedFor) * PatrolRate;
            UpdatePose();
            if (copy) {
                CopyingSeconds += dt;
                // Reading the phone reveals hints. Answers are submitted explicitly.
                if (Visible) Suspicion = Math.Min(100, Suspicion + (Strict ? 47 : 38) * dt);
            }
        }
        UpdateWarning();
    }
}
}

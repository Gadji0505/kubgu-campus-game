using System;
using System.Collections.Generic;
using UnityEngine;

namespace KubGU.ThreeD {
/// <summary>Third-person campus game: continuous physical movement, A* navigation and quest state.</summary>
public sealed class CampusAdventure : MonoBehaviour {
    public enum Mode { Menu,Tram,Playing,Paused,Dialogue,Exam,ArchiveChoice,ArchivePuzzle,Won,Lost }
    public Mode State {get;private set;}
    public int Stage {get;private set;}
    public int Score {get;private set;}
    public const float CampusTimeLimit = 180;
    public float Remaining {get;private set;}=CampusTimeLimit;
    public Transform Student {get;private set;}
    public CampusNavigation Navigation {get;private set;}
    public bool Demo {get;private set;}
    public bool AutoInteract {get;set;}
    public bool FreeRoam { get; private set; }
    public bool ExamPractice { get; private set; }
    public bool StrictExam { get; private set; }
    public Vector3 AutoDirection {get;set;}
    public static readonly Vector3[] Objectives = { new Vector3(6,0,41) };
    public static readonly Vector3 DeskTerminal = new Vector3(-6,0,29.7f);
    public static readonly Vector3 BackupTerminal = new Vector3(-16,0,13);
    public Vector3? NavigationTarget => FreeRoam ? null : archive != null
        ? (archive.FromBackup ? BackupTerminal : DeskTerminal)
        : Stage < Objectives.Length ? Objectives[Stage] : (Vector3?)null;
    const string GoalTitle = "Добраться на экзамен";
    const string GoalDescription = "Аудитория 101 справа в конце холла.";
    readonly PlayerLook look=new PlayerLook();
    CampusMapHud mapHud;
    CampusPedestrians pedestrians;
    bool showMap = true;
    bool studied;
    bool exhausted, guardAlert, arrivalMessage, timeWarning;
    bool resultFromExam;
    ExamResult examResult;
    CampusArchive archive;
    Mode resumeMode;
    bool awaitingArchive, published;
    int archiveOrder, archiveStartScore;
    float archiveFeedback;
    public int ArchiveChecks => archive?.Step ?? 0;
    public int ArchiveErrors => archive?.Errors ?? 0;
    public int ArchiveCorrectSlot => archive?.CorrectSlot ?? 0;
    public bool FromBackup => archive?.FromBackup ?? false;
    public bool Published => published;
    CampusCheckpoint checkpoint;
    Renderer[] studentRenderers;
    CharacterController controller,guardController;CampusAvatar avatar,guardAvatar;
    Transform guard,anyaInLobby;Camera cameraView;AudioSource audioSource;
    AudioSource ambience;
    readonly AudioClip[] footsteps = new AudioClip[4];
    int nextFootstep;
    readonly Dictionary<(float,float,float),AudioClip> effects = new Dictionary<(float,float,float),AudioClip>();
    public bool LastExamWon => resultFromExam && examResult.Won;
    public int LastExamAnswered => resultFromExam ? examResult.Answered : 0;
    public float LastExamSuspicion => resultFromExam ? examResult.Suspicion : 0;
    public int LastExamGrade => resultFromExam ? examResult.Grade : 0;
    public float LastExamCopyingSeconds => resultFromExam ? examResult.CopyingSeconds : 0;
    public bool LastExamDistractionUsed => resultFromExam && examResult.DistractionUsed;
    int examAttempts;
    int practiceTicket;
    bool strictPracticeSelected;
    float verticalSpeed,stamina=100,elapsed,invincible,guardThink,stepSound,toastTime,hintCooldown;
    float hintVisible,volume=.35f,walkingSpeed;bool muted;string toast="";
    float routeRefresh;
    Vector3 lastRouteStart;
    int lives=3,questBest;List<Vector3> guardPath=new List<Vector3>();int guardNode,patrolIndex;
    readonly Vector3[] patrol={new Vector3(-11,0,-19),new Vector3(10,0,-19),new Vector3(10,0,9),new Vector3(-10,0,9)};
    readonly List<Transform> collectibles=new List<Transform>();readonly List<Transform> markers=new List<Transform>();
    readonly List<Material> materials=new List<Material>();LineRenderer route;Material cyan,gold;
    GUIStyle title,body,small,button,primaryButton,heading;readonly Color ink=new Color(.035f,.09f,.13f,.93f),accent=new Color(.2f,.85f,.78f);

    Material Mat(string name,Color c){var m=new Material(Shader.Find("Standard")){name=name,color=c};materials.Add(m);return m;}
    Transform Shape(string name,PrimitiveType type,Vector3 p,Vector3 scale,Material m,bool solid=false){
        var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.position=p;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=m;if(!solid)Destroy(o.GetComponent<Collider>());return o.transform;
    }
    void Awake(){
        Demo=Array.IndexOf(Environment.GetCommandLineArgs(),"--campus-demo")>=0;
        Application.targetFrameRate=60;Application.runInBackground=Demo;
        if (!Demo) {
            volume = PlayerPrefs.GetFloat("KubGU.3D.Volume",.35f);
            muted = PlayerPrefs.GetInt("KubGU.3D.Muted",0) != 0;
            questBest = PlayerPrefs.GetInt("KubGU.3D.Best",0);
            checkpoint = CampusCheckpoint.Load();
        }
        cyan=Mat("Quest turquoise",new Color(.035f,.56f,.48f));gold=Mat("Notebook gold",new Color(.8f,.45f,.055f));
        audioSource=gameObject.AddComponent<AudioSource>();audioSource.volume=volume;
        for (int i = 0; i < footsteps.Length; i++) footsteps[i] = CampusAudio.CreateFootstep(i);
        ambience=gameObject.AddComponent<AudioSource>();
        ambience.clip=CampusAudio.CreateAmbience();
        ambience.loop=true;
        ambience.volume=muted?0:volume*.4f;
        ambience.Play();
        cameraView=Camera.main;if(!cameraView){var c=new GameObject("Third person camera");cameraView=c.AddComponent<Camera>();c.tag="MainCamera";}
        if (!FindAnyObjectByType<AudioListener>()) cameraView.gameObject.AddComponent<AudioListener>();
        cameraView.fieldOfView=57;cameraView.nearClipPlane=.15f;cameraView.farClipPlane=300;
        SetupLighting();CreateGoalMarker();
        Student=CreateCharacter("Student / player",new Vector3(0,.1f,-36),false,out controller,out avatar);
        studentRenderers = Student.GetComponentsInChildren<Renderer>();
        guard=CreateCharacter("Campus security / A star",patrol[0],true,out guardController,out guardAvatar);
        var friend = new GameObject("Anya / final lobby conversation");
        friend.transform.SetPositionAndRotation(new Vector3(3.8f,.10f,38.8f),Quaternion.Euler(0,40,0));
        friend.AddComponent<CampusAvatar>().Make(outfit:new Color(.54f,.22f,.34f),variation:2);
        anyaInLobby = friend.transform;
        friend.SetActive(false);
        // Bake the occupancy grid after authored scenery and physical props exist.
        Navigation=new CampusNavigation();
        mapHud = new CampusMapHud(Navigation);
        pedestrians = new CampusPedestrians(Navigation);
        route=new GameObject("A star route").AddComponent<LineRenderer>();route.sharedMaterial=new Material(Shader.Find("Sprites/Default"));route.startColor=route.endColor=new Color(.1f,1,.8f);route.widthMultiplier=.14f;route.positionCount=0;
        CampusMemes.Gallery(GameObject.Find("KUBSU / Stavropolskaya 149").transform,false);
        gameObject.AddComponent<CampusStreetLife>();
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--campus-visual-audit")>=0)
            gameObject.AddComponent<CampusVisualAudit>();
        else if(Demo)gameObject.AddComponent<CampusTourRecorder>();
    }
    void SetupLighting(){
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.58f,.72f,.8f);RenderSettings.ambientEquatorColor=new Color(.45f,.47f,.36f);RenderSettings.ambientGroundColor=new Color(.19f,.2f,.14f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.67f,.8f,.86f);RenderSettings.fogDensity=.0038f;
        cameraView.clearFlags=CameraClearFlags.Skybox;
        var sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_SkyTint",new Color(.38f,.62f,.85f));sky.SetFloat("_AtmosphereThickness",.85f);sky.SetFloat("_Exposure",1.1f);RenderSettings.skybox=sky;materials.Add(sky);
        var sun=new GameObject("Warm afternoon sun").AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.91f,.77f);sun.intensity=1.05f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.7f;sun.transform.rotation=Quaternion.Euler(43,-35,0);RenderSettings.sun=sun;
        QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowDistance=100;QualitySettings.antiAliasing=4;
        DynamicGI.UpdateEnvironment();
    }
    Transform CreateCharacter(string name,Vector3 p,bool security,out CharacterController cc,out CampusAvatar appearance){
        var o=new GameObject(name);o.layer=2;o.transform.position=p;
        cc=o.AddComponent<CharacterController>();cc.height=2.2f;cc.radius=.35f;cc.center=new Vector3(0,1.1f,0);cc.stepOffset=.35f;cc.skinWidth=.04f;
        appearance=o.AddComponent<CampusAvatar>();appearance.Make(security);return o.transform;
    }
    void CreateGoalMarker(){
        for(int i=0;i<Objectives.Length;i++){
            var p=Objectives[i];
            var marker=Shape("Quest marker "+(i+1),PrimitiveType.Cylinder,p+Vector3.up*.04f,new Vector3(2.4f,.04f,2.4f),cyan);
            markers.Add(marker);
        }
    }
    public void Begin() {
        if (!Demo) CampusCheckpoint.Clear();
        checkpoint = null;
        BeginRun(null);
    }

    public void BeginPractice(bool strict) => BeginRun(null,practice:true,strict:strict);

    void BeginRun(CampusCheckpoint saved, bool freeRoam = false, bool practice = false, bool strict = false) {
        FreeRoam = freeRoam;
        ExamPractice = practice;
        StrictExam = practice && strict;
        resultFromExam = false;
        archive = null;
        awaitingArchive = published = false;
        anyaInLobby.gameObject.SetActive(false);
        examAttempts = 0;
        studied = practice || (saved?.Studied ?? false);
        Stage = saved?.Stage ?? 0;
        Score = saved?.Score ?? 0;
        Remaining = saved?.Remaining ?? CampusTimeLimit;
        lives = saved?.Lives ?? 3;
        elapsed = CampusTimeLimit - Remaining;
        exhausted = guardAlert = arrivalMessage = timeWarning = false;
        stamina = 100;
        invincible = 6;
        guardThink = 0;
        stepSound = 0;
        nextFootstep = 0;
        verticalSpeed = walkingSpeed = 0;
        hintCooldown = hintVisible = 0;
        guardPath.Clear();
        guardNode = patrolIndex = 0;

        Vector3 spawn = Stage == 0 ? new Vector3(0,.1f,-36) : Objectives[Stage - 1] + Vector3.up * .1f;
        controller.enabled = false;
        Student.SetPositionAndRotation(spawn, Quaternion.identity);
        controller.enabled = true;
        guardController.enabled = false;
        guard.position = patrol[0];
        guardController.enabled = true;
        for (int i = 0; i < collectibles.Count; i++)
            collectibles[i].gameObject.SetActive(((saved?.Collected ?? 0) & (1 << i)) == 0);

        State = Mode.Playing;
        route.positionCount = 0;
        look.Reset();
        UpdateMarkers();
        if (saved?.AfterExam == true) {
            examResult = saved.PassedExam;
            resultFromExam = true;
            State = Mode.Won;
        } else if (practice || Stage == Objectives.Length) {
            StartExam();
        } else if (!FreeRoam && saved == null) {
            State = Mode.Tram;
            look.Capture(false);
            gameObject.AddComponent<CampusTramIntro>().Begin(cameraView,Arrive,Demo);
        } else if (!Demo) look.Capture(true);
    }

    public void Arrive() {
        State = Mode.Playing;
        studied = false;
        if (!Demo) look.Capture(true);
        SaveCheckpoint();
        Toast("Таня · ОКГ, аудитория 101. Конспект уже в телефоне.");
    }

    public void Interact() {
        var target = NavigationTarget;
        if (State != Mode.Playing || !target.HasValue || Vector3.Distance(Student.position,target.Value) > 3) return;
        if (archive != null) {
            route.positionCount = 0;
            markers[0].gameObject.SetActive(false);
            State = Mode.ArchivePuzzle;
            look.Capture(false);
            Tone(760,.18f);
            return;
        }
        Stage = Objectives.Length;
        Score += 200;
        route.positionCount = 0;
        UpdateMarkers();
        SaveCheckpoint();
        Tone(760, .18f);
        State = Mode.Dialogue;
        look.Capture(false);
    }

    public void CommitDialogue(bool study) {
        if (State != Mode.Dialogue) return;
        if (Stage == Objectives.Length) {
            StartExam();
            return;
        }
        if (study) {
            Remaining -= 18;
            elapsed += 18;
            studied = true;
        }
        State = Mode.Playing;
        if (!Demo) look.Capture(true);
        SaveCheckpoint();
        Toast(studied ? "Конспект повторён. Подсказки откроются вместе с вопросами." : "Сразу в главный корпус. Аудитория 101.");
    }

    void SaveCheckpoint() {
        if (Demo || ExamPractice || FreeRoam) return;
        int collected = 0;
        for (int i = 0; i < collectibles.Count; i++)
            if (!collectibles[i].gameObject.activeSelf) collected |= 1 << i;
        checkpoint = new CampusCheckpoint {
            Stage = Stage, Score = Score, Remaining = Mathf.Clamp(Remaining,.01f,CampusTimeLimit),
            Lives = lives, Collected = collected, Studied = studied,
            AfterExam = awaitingArchive, PassedExam = examResult
        };
        checkpoint.Save();
    }
    void StartExam() {
        look.Capture(false);
        State = Mode.Exam;
        ambience.Pause();
        enabled = false;
        Student.gameObject.SetActive(false);
        var exam = gameObject.AddComponent<CampusExam>();
        examAttempts++;
        bool forceCaught = examAttempts == 1 && Array.IndexOf(Environment.GetCommandLineArgs(), "--campus-retry") >= 0;
        int ticket = ExamPractice ? practiceTicket++ + (StrictExam ? 2 : 0) : examAttempts - 1;
        exam.Begin(cameraView, FinishExam, LeaveExam, Demo, studied, volume, muted, ticket, StrictExam, forceCaught);
    }
    void RestoreCampus() {
        Student.gameObject.SetActive(true);
        RenderSettings.fog = true;
        ambience.UnPause();
        enabled = true;
    }
    void LeaveExam() {
        RestoreCampus();
        State = Mode.Menu;
        Save();
    }
    void FinishExam(ExamResult result) {
        examResult = result;
        resultFromExam = true;
        RestoreCampus();
        State = result.Won ? Mode.Won : Mode.Lost;
        if (result.Won) {
            Score += Mathf.CeilToInt(result.TimeLeft) * 3 + result.Answered * 40;
            if (!ExamPractice) {
                CampusCheckpoint.Clear();
                checkpoint = null;
            }
        }
        Tone(result.Won ? 880 : 120, .4f);
        Save();
    }
    public void RetryExam() {
        if (State == Mode.Lost && resultFromExam && !awaitingArchive) StartExam();
    }

    void BeginArchiveChoice() {
        awaitingArchive = true;
        archive = null;
        archiveStartScore = Score;
        archiveFeedback = 0;
        State = Mode.ArchiveChoice;
        controller.enabled = false;
        Student.SetPositionAndRotation(Objectives[0]+new Vector3(0,.1f,-1.1f),Quaternion.Euler(0,205,0));
        controller.enabled = true;
        look.Reset();
        look.Yaw = 180;
        look.Pitch = 12;
        look.Distance = 4;
        anyaInLobby.gameObject.SetActive(true);
        look.Capture(false);
    }

    public void PickArchiveRoute(bool backup) {
        if (State != Mode.ArchiveChoice) return;
        anyaInLobby.gameObject.SetActive(false);
        archive = new CampusArchive(backup,archiveOrder++);
        Remaining = backup ? 85 : 55;
        stamina = 100;
        exhausted = false;
        walkingSpeed = 0;
        hintCooldown = hintVisible = 0;
        timeWarning = false;
        route.positionCount = 0;
        State = Mode.Playing;
        UpdateMarkers();
        if (!Demo) look.Capture(true);
        Tone(590,.2f);
        Toast(backup ? "Резервный пункт снаружи, у цветников слева от входа." : "Терминал на стойке в холле. Ищи бирюзовую метку.");
    }

    public void SubmitArchive(int slot) {
        if (State != Mode.ArchivePuzzle || Remaining <= 0) return;
        var outcome = archive.Submit(slot);
        if (outcome == AnswerOutcome.Correct) {
            Tone(700,.18f);
            archiveFeedback = 0;
        } else if (outcome == AnswerOutcome.Incorrect) {
            Remaining = Mathf.Max(0,Remaining-CampusArchive.WrongPenalty);
            Tone(235,.2f);
            archiveFeedback = 2.5f;
        }
    }

    public void CompleteArchive(bool publish) {
        if (State != Mode.ArchivePuzzle || Remaining <= 0 || !archive.Verified) return;
        published = publish;
        Score += 150 + Mathf.CeilToInt(Remaining) * 2 + (archive.Errors == 0 ? 50 : 0);
        State = Mode.Won;
        if (!Demo) CampusCheckpoint.Clear();
        checkpoint = null;
        Tone(880,.4f);
        Save();
    }

    public void RetryArchive() {
        if (State != Mode.Lost || !awaitingArchive) return;
        Score = archiveStartScore;
        BeginArchiveChoice();
    }

    void UpdateMarkers() {
        var target = NavigationTarget;
        markers[0].gameObject.SetActive(!ExamPractice && target.HasValue);
        if (target.HasValue) markers[0].position = target.Value + Vector3.up * .04f;
    }

    void PauseFrom(Mode mode) {
        resumeMode = mode;
        State = Mode.Paused;
        look.Capture(false);
    }

    void Resume() {
        State = resumeMode;
        if (!Demo && State == Mode.Playing) look.Capture(true);
    }

    void Update(){
        if (State == Mode.Tram) return;
        if (State == Mode.Dialogue) {
            if (!Demo && (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Return))) CommitDialogue(true);
            if (!Demo && Stage == 0 && Input.GetKeyDown(KeyCode.Alpha2)) CommitDialogue(false);
            return;
        }
        if (State == Mode.ArchiveChoice) {
            if (!Demo && Input.GetKeyDown(KeyCode.Alpha1)) PickArchiveRoute(false);
            else if (!Demo && Input.GetKeyDown(KeyCode.Alpha2)) PickArchiveRoute(true);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) {
            if (State == Mode.Playing || State == Mode.ArchivePuzzle) PauseFrom(State);
            else if (State == Mode.Paused) Resume();
        }
        if (State == Mode.ArchivePuzzle) {
            TickArchive(Mathf.Min(Time.deltaTime,.1f));
            return;
        }
        if(State!=Mode.Playing){look.Capture(false);avatar.Animate(0,Time.deltaTime);return;}
        if (Input.GetKeyDown(KeyCode.M)) showMap = !showMap;
        float dt=Mathf.Min(Time.deltaTime,.1f);elapsed+=dt;if(!FreeRoam)Remaining=Mathf.Max(0,Remaining-dt);toastTime-=dt;invincible-=dt;hintCooldown-=dt;hintVisible-=dt;
        if(!FreeRoam&&Remaining<=0){State=Mode.Lost;Save();return;}
        if(!Demo)look.InputFrame();
        Vector3 input=Demo?AutoDirection:new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
        if(!Demo)input=Quaternion.Euler(0,look.Yaw,0)*Vector3.ClampMagnitude(input,1);
        if (stamina <= .5f) exhausted = true;
        else if (stamina >= 25) exhausted = false;
        bool sprint=(Input.GetKey(KeyCode.LeftShift)||Demo)&&!exhausted&&input.sqrMagnitude>.1f;
        stamina=Mathf.Clamp(stamina+(sprint?-22:14)*dt,0,100);float speed=sprint?7:4.5f;
        walkingSpeed = Mathf.MoveTowards(walkingSpeed, input.sqrMagnitude > .01f ? speed : 0, 25 * dt);
        var planar=Vector3.ClampMagnitude(input,1)*walkingSpeed;verticalSpeed=controller.isGrounded?-2:Mathf.Max(-25,verticalSpeed-20*dt);
        Vector3 before = Student.position;
        controller.Move((planar+Vector3.up*verticalSpeed)*dt);
        if(planar.sqrMagnitude>.1f)Student.rotation=Quaternion.Slerp(Student.rotation,Quaternion.LookRotation(planar),dt*12);
        Vector3 displacement = Student.position - before;
        float actualSpeed = dt > 0 ? new Vector2(displacement.x, displacement.z).magnitude / dt : 0;
        avatar.Animate(actualSpeed,dt);stepSound-=dt;
        if(actualSpeed>.25f&&stepSound<=0){
            if (!muted) audioSource.PlayOneShot(footsteps[nextFootstep++%footsteps.Length],sprint?.8f:.56f);
            stepSound=sprint?.25f:.38f;
        }
        if(Input.GetKeyDown(KeyCode.E)||AutoInteract)Interact();
        if (State != Mode.Playing) return;
        if(Input.GetKeyDown(KeyCode.H))ShowHint();
        if(hintVisible<=0)route.positionCount=0;
        else {
            routeRefresh -= dt;
            if (routeRefresh <= 0 && (Student.position-lastRouteStart).sqrMagnitude>4) RefreshRoute();
        }
        if (!FreeRoam && !awaitingArchive && !arrivalMessage && Student.position.z > 22) {
            arrivalMessage = true;
            Toast("Таня · Скинула преподавателю скрин расписания. Твоя аудитория справа.");
        }
        if (!FreeRoam && !timeWarning && Remaining < 15) {
            timeWarning = true;
            Tone(290,.27f);
            Toast(awaitingArchive ? "До закрытия терминала меньше 15 секунд." : "До закрытия ведомости меньше 15 секунд.");
        }
        UpdateGuard(dt);
        pedestrians.Tick(dt, Student.position);
        for (int i = 0; i < collectibles.Count; i++) {
            Transform note = collectibles[i];
            if (!note.gameObject.activeSelf) continue;
            note.Rotate(0,dt*75,0);
            if ((Student.position+Vector3.up-note.position).sqrMagnitude >= 1.44f) continue;
            note.gameObject.SetActive(false);
            Score += 50;
            Tone(700,.1f);
            Toast("Находка · "+CampusStory.FieldNotes[i]+"  +50");
        }
        for(int i=0;i<markers.Count;i++)if(markers[i].gameObject.activeSelf)markers[i].localScale=new Vector3(2.4f+Mathf.Sin(elapsed*3)*.1f,.04f,2.4f+Mathf.Sin(elapsed*3)*.1f);
    }

    void TickArchive(float dt) {
        Remaining = Mathf.Max(0,Remaining-dt);
        archiveFeedback -= dt;
        if (Remaining <= 0) { State = Mode.Lost; Save(); return; }
        if (Demo) return;
        if (archive.Verified) {
            if (Input.GetKeyDown(KeyCode.Alpha1)) CompleteArchive(true);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) CompleteArchive(false);
            return;
        }
        for (int slot = 0; slot < 3; slot++) {
            if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+slot))) continue;
            SubmitArchive(slot);
            break;
        }
    }
    void UpdateGuard(float dt){
        guardThink-=dt;float distance=Vector3.Distance(Student.position,guard.position);
        // Running draws attention. Ordinary walking lets students pass by the patrol.
        bool chase=false;
        if (chase && !guardAlert) Tone(245,.13f,.14f);
        guardAlert = chase;
        if(guardThink<=0){
            var target=chase?Student.position:patrol[patrolIndex];
            if(!chase&&Vector3.Distance(guard.position,target)<2)patrolIndex=(patrolIndex+1)%patrol.Length;
            guardPath=Navigation.Path(guard.position,chase?Student.position:patrol[patrolIndex]);guardNode=guardPath.Count>1?1:0;guardThink=.7f;
        }
        float speed=0;
        if(guardNode<guardPath.Count){
            var delta=guardPath[guardNode]-guard.position;delta.y=0;
            if(delta.magnitude<.4f)guardNode++;
            else {speed=chase?3.2f:1.65f;guardController.Move((delta.normalized*speed+Vector3.down*2)*dt);guard.rotation=Quaternion.Slerp(guard.rotation,Quaternion.LookRotation(delta),dt*8);}
        }
        guardAvatar.Animate(speed,dt);
        if(chase&&distance<1.15f){lives--;invincible=8;Score=Mathf.Max(0,Score-50);Tone(150,.25f);Toast("Охрана заметила бег · минус одна попытка");if(lives<=0){State=Mode.Lost;Save();}}
    }
    public void ShowHint(){
        if(State!=Mode.Playing||!NavigationTarget.HasValue||hintCooldown>0)return;
        if (!RefreshRoute()) {
            Toast("Маршрут сейчас недоступен. Цель отмечена на карте.");
            return;
        }
        int cost = Mathf.Min(Score,20);
        Score -= cost;
        hintVisible = 10;
        hintCooldown = 15;
        string destination = awaitingArchive ? "Маршрут к терминалу" : "Маршрут к аудитории 101";
        Toast(cost>0 ? destination+" · −"+cost+" очков" : destination);
    }
    bool RefreshRoute() {
        lastRouteStart = Student.position;
        routeRefresh = .6f;
        var path = Navigation.Path(lastRouteStart,NavigationTarget.Value);
        route.positionCount = path.Count;
        for(int i=0;i<path.Count;i++) route.SetPosition(i,path[i]+Vector3.up*.13f);
        return path.Count > 0;
    }
    void LateUpdate(){
        if (State == Mode.Tram) return;
        if (State == Mode.ArchiveChoice) {
            cameraView.transform.position = new Vector3(7.9f,2.55f,42.25f);
            cameraView.transform.LookAt(new Vector3(3.8f,1.42f,36.8f));
            return;
        }
        if (State == Mode.Won && awaitingArchive) {
            cameraView.transform.position = new Vector3(19,7,-26);
            cameraView.transform.LookAt(new Vector3(5,8,23));
            return;
        }
        if(State==Mode.Menu){
            float angle=Mathf.Sin(Time.time*.12f)*3;cameraView.transform.position=new Vector3(3+angle,10.5f,-37);cameraView.transform.LookAt(new Vector3(0,9.5f,26));return;
        }
        foreach(var r in studentRenderers)r.enabled=!look.FirstPerson;
        look.Apply(cameraView,Student.position+Vector3.up*1.85f);
    }
    void OnApplicationFocus(bool focus) {
        if (!focus && !Demo && (State == Mode.Playing || State == Mode.ArchivePuzzle)) PauseFrom(State);
    }
    void OnApplicationQuit(){Save();}
    void Save() {
        if (Demo) return;
        if (State == Mode.Won && !ExamPractice) {
            questBest = Mathf.Max(questBest, Score);
            PlayerPrefs.SetInt("KubGU.3D.Best", questBest);
            PlayerPrefs.SetInt("KubGU.3D.Completed", 1);
        }
        PlayerPrefs.SetFloat("KubGU.3D.Volume", volume);
        PlayerPrefs.SetInt("KubGU.3D.Muted", muted ? 1 : 0);
        PlayerPrefs.Save();
    }
    void Toast(string text){toast=text;toastTime=5;}
    void Tone(float hz,float seconds,float strength=.3f){
        if (muted) return;
        var key = (hz,seconds,strength);
        if (!effects.TryGetValue(key,out AudioClip clip)) {
            clip = CampusAudio.CreateTone("Campus sound",hz,seconds,strength);
            effects.Add(key,clip);
        }
        audioSource.PlayOneShot(clip);
    }
    void Styles(){if(title!=null)return;
        title=new GUIStyle(GUI.skin.label){fontSize=42,fontStyle=FontStyle.Bold,wordWrap=true};title.normal.textColor=Color.white;
        body=new GUIStyle(title){fontSize=20,fontStyle=FontStyle.Normal};small=new GUIStyle(body){fontSize=15};heading=new GUIStyle(body){fontSize=14,fontStyle=FontStyle.Bold};heading.normal.textColor=accent;
        button=CampusMenuStyle.Button(19);
        primaryButton=CampusMenuStyle.Button(21,true);
    }
    void Fill(Rect rect,Color color){var previous=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=previous;}
    void OnGUI(){
        Styles();float scale=Mathf.Min(Screen.width/1280f,Screen.height/800f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-800*scale)/2),Quaternion.identity,Vector3.one*scale);
        if(State==Mode.Tram) return;
        if(State==Mode.Playing){Hud();return;}
        if (State == Mode.Dialogue) { DrawDialogue(); return; }
        if (State == Mode.ArchiveChoice) { DrawArchiveChoice(); return; }
        if (State == Mode.ArchivePuzzle) { DrawArchivePuzzle(); return; }
        Fill(new Rect(40,55,465,690),ink);Fill(new Rect(40,55,4,690),accent);
        GUI.Label(new Rect(75,82,395,28),"КРАСНОДАР · СТАВРОПОЛЬСКАЯ, 149",heading);
        string screenTitle = State == Mode.Menu ? "КУБГУ\nПОСЛЕДНЯЯ\nПЕРЕСДАЧА" : State == Mode.Paused ? "ПАУЗА" :
            State == Mode.Won ? (ExamPractice ? "ТРЕНИРОВКА\nПРОЙДЕНА" : "ЭКЗАМЕН\nСДАН") : "ЕЩЁ ОДНА\nПОПЫТКА";
        GUI.Label(new Rect(75,116,395,161),screenTitle,title);
        if (State == Mode.Won) {
            var meme=CampusMemes.Picture("01");
            if(meme) GUI.DrawTexture(new Rect(770,145,330,466),meme,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(690,615,540,90),"Поставьте пожалуйста 5",new GUIStyle(title){fontSize=32});
        }
        if (State == Mode.Lost && resultFromExam && !examResult.Won) {
            Fill(new Rect(660,100,570,590),ink);
            GUI.Label(new Rect(680,120,530,90),"ты лишаешься\nкириков и газявы",
                new GUIStyle(title){fontSize=32,alignment=TextAnchor.MiddleCenter,wordWrap=true});
            var meme=CampusMemes.Picture("exam-failure");
            if(meme) GUI.DrawTexture(new Rect(710,230,470,430),meme,ScaleMode.ScaleToFit);
        }
        if (State == Mode.Menu) DrawMenu();
        else DrawSessionPanel();
        GUI.Label(new Rect(75,621,395,27),"ГРОМКОСТЬ",heading);volume=GUI.HorizontalSlider(new Rect(75,653,270,20),volume,0,1);muted=GUI.Toggle(new Rect(360,645,100,28),muted,"Тихо");audioSource.volume=volume;
        ambience.volume=muted?0:volume*.4f;
        GUI.Label(new Rect(75,697,280,30),"Рекорд истории  "+questBest,small);
        if (State == Mode.Menu && GUI.Button(new Rect(380,693,90,32),"Выход",button)) {
            Save();
            Application.Quit();
        }
        GUI.Label(new Rect(730,735,500,45),"Фасад по фотографиям КубГУ.\nРазмеры и игровые помещения — реконструкция.",small);
    }

    void DrawMenu() {
        GUI.Label(new Rect(75,292,395,76),"Таня пишет: автомат по ОКГ отменяется. Трамвай, главный корпус и экзамен с Джейсоном.",body);
        if (GUI.Button(new Rect(75,382,395,49), checkpoint != null ? "Продолжить историю" : "Начать историю",primaryButton)) {
            if (checkpoint != null) BeginRun(checkpoint);
            else Begin();
            return;
        }
        int row = 443;
        if (checkpoint != null) {
            if (GUI.Button(new Rect(75,row,395,41),"Начать заново",button)) { Begin(); return; }
            row += 49;
        }
        if (GUI.Button(new Rect(75,row,395,41),"Свободная прогулка",button)) { BeginRun(null,freeRoam:true); return; }
        if (GUI.Button(new Rect(75,row+49,395,41),"Тренировка экзамена",button)) {
            BeginPractice(strictPracticeSelected);
            return;
        }
        strictPracticeSelected = GUI.Toggle(new Rect(75,row+95,395,24),strictPracticeSelected,"Строгая тренировка · 150 секунд");
    }

    void DrawSessionPanel() {
        bool canRetry = State == Mode.Lost && resultFromExam && !awaitingArchive;
        bool retryArchive = State == Mode.Lost && awaitingArchive;
        string description;
        if (State == Mode.Paused) description = "Время остановлено.";
        else if (retryArchive) description = "Терминал отключился. Твой экзамен сдан. Таня ждёт у аудитории, чтобы попробовать снова.";
        else if (State == Mode.Won && awaitingArchive)
            description = published ? "В чате группы один за другим появляются скриншоты с оценками. Таня пишет: «Пять работ на месте»."
                : "Преподаватель забирает подписанную копию. У выхода Таня пишет: «Все пятеро в списке. В этот раз точно».";
        else if (!resultFromExam) description = lives <= 0 ? "Охрана остановила тебя у входа." : "Ведомость закрыли до твоего прихода.";
        else if (!examResult.Won) description = examResult.Suspicion >= 100
            ? "Преподаватель заметил шпаргалку. Работа не принята."
            : "Время на экзамене вышло. Работа не закончена.";
        else if (examResult.Answered >= 4) description = ExamPractice
            ? "Ты уверенно ответил на вопросы."
            : "Джейсон · Работа принята. Таня уже отправила в чат: «Живём, пчёлки».";
        else description = ExamPractice
            ? "Работа заполнена. Попробуй следующий билет самостоятельно."
            : examResult.DistractionUsed ? "Работу приняли. У выхода Таня смеётся: «Он ещё пять минут объяснял мне тот вопрос!»"
            : "«Работу принимаю, но тему повтори». Неявки исправили. У выхода уже ждёт Таня.";

        GUI.Label(new Rect(75,282,395,100),description,body);
        if (resultFromExam && State != Mode.Paused) {
            GUI.Label(new Rect(75,378,395,75),"Оценка  "+examResult.Grade+"  ·  Очки  "+Score+"  ·  Ответы  "+examResult.Answered+"/5"+
                "\nПодозрение  "+Mathf.RoundToInt(examResult.Suspicion)+"%  ·  Ошибки  "+examResult.WrongAnswers+
                "\nТелефон  "+Mathf.RoundToInt(examResult.CopyingSeconds)+" с  ·  Экзамен  "+Mathf.CeilToInt(examResult.Elapsed)+" с",small);
        }
        string action = State == Mode.Paused ? "Продолжить" : canRetry ? "Пересдать экзамен" :
            retryArchive ? "Повторить финал" :
            ExamPractice ? "Ещё одна тренировка" : "Новая история";
        if (GUI.Button(new Rect(75,459,395,49),action,primaryButton)) {
            if (canRetry) RetryExam();
            else if (retryArchive) RetryArchive();
            else if (State == Mode.Paused) Resume();
            else if (ExamPractice) BeginPractice(StrictExam);
            else Begin();
            return;
        }
        if (GUI.Button(new Rect(75,520,395,41),"В меню",button)) { State=Mode.Menu; Save(); }
    }

    void DrawDialogue() {
        StoryBeat beat = CampusStory.Beats[Stage];
        Fill(new Rect(120,474,1040,280),ink);
        Fill(new Rect(120,474,1040,4),accent);
        GUI.Label(new Rect(148,489,970,25),beat.Place.ToUpperInvariant(),heading);
        GUI.Label(new Rect(148,524,970,31),beat.Speaker,body);
        GUI.Label(new Rect(148,568,970,108),beat.Line,body);
        if (GUI.Button(new Rect(148,690,462,44),"1   "+beat.Action,primaryButton)) { CommitDialogue(true); return; }
        if (Stage == 0 && GUI.Button(new Rect(632,690,494,44),"2   Сразу к аудитории",button)) CommitDialogue(false);
    }

    void DrawArchiveChoice() {
        Fill(new Rect(110,422,1060,335),ink);
        Fill(new Rect(110,422,1060,4),accent);
        GUI.Label(new Rect(143,442,995,31),"ГЛАВА 3   /   ПОСЛЕДНЯЯ СТРОКА",heading);
        GUI.Label(new Rect(143,479,995,59),"Твоя работа принята. А где остальные?",title);
        string line = examResult.DistractionUsed
            ? "Таня · Пока он отвечал на мой вопрос, на экране пропали все пять работ. Твою оценку преподаватель уже записал на бумаге. Успеем вернуть весь список до отключения системы."
            : "Таня · Ведомость обнулилась во время выгрузки. Твою оценку преподаватель уже записал на бумаге, но ещё четыре работы исчезли. Помоги вернуть все пять.";
        GUI.Label(new Rect(143,550,985,72),line,body);
        GUI.Label(new Rect(148,641,466,40),"В холле · ближе · 55 с · самостоятельная сверка",small);
        GUI.Label(new Rect(662,641,468,40),"У цветников · дальше · 85 с · сверка с подсказками",small);
        if (GUI.Button(new Rect(143,684,478,47),"1   К стойке в холле",primaryButton)) { PickArchiveRoute(false); return; }
        if (GUI.Button(new Rect(654,684,478,47),"2   К резервному пункту",button)) PickArchiveRoute(true);
    }

    void DrawArchivePuzzle() {
        Fill(new Rect(145,98,990,602),ink);
        Fill(new Rect(145,98,990,4),accent);
        GUI.Label(new Rect(179,118,625,29),archive.FromBackup?"РЕЗЕРВНЫЙ ПУНКТ   /   ПОДПИСАННАЯ КОПИЯ":"СТОЙКА   /   ВОССТАНОВЛЕНИЕ ВЕДОМОСТИ",heading);
        GUI.Label(new Rect(925,121,175,38),Mathf.CeilToInt(Remaining)+" секунд",body);
        string progress = archive.Verified ? "СВЕРКА ПРОЙДЕНА   /   НАЙДЕНЫ 5 РАБОТ" : "ПРОВЕРКА  "+(archive.Step+1)+" / "+CampusArchive.Count;
        GUI.Label(new Rect(179,161,900,28),progress,heading);
        for (int i = 0; i < CampusArchive.Count; i++)
            Fill(new Rect(180+i*233,199,220,5),i<archive.Step?accent:new Color(.22f,.30f,.32f));
        if (archive.Verified) {
            GUI.Label(new Rect(179,231,900,65),"Пять работ восстановлены",title);
            GUI.Label(new Rect(179,320,900,88),"Таня · Подпись и контрольный код совпадают. Можем вернуть оценки всем прямо сейчас или передать подписанную копию преподавателю.",body);
            if (GUI.Button(new Rect(180,445,920,56),"1   Опубликовать ведомость",primaryButton)) { CompleteArchive(true); return; }
            if (GUI.Button(new Rect(180,519,920,56),"2   Передать копию преподавателю",button)) CompleteArchive(false);
        } else {
            var check = archive.Current;
            GUI.Label(new Rect(179,227,900,65),check.Title,title);
            GUI.Label(new Rect(179,305,900,64),check.Evidence,body);
            for (int i = 0; i < 3; i++) {
                GUI.enabled = !archive.Rejected(i);
                bool click = GUI.Button(new Rect(180,378+i*61,920,49),(i+1)+"   "+archive.Record(i),button);
                GUI.enabled = true;
                if (click) { SubmitArchive(i); return; }
            }
            if (archiveFeedback > 0) GUI.Label(new Rect(179,572,900,34),"Запись не совпадает · минус 5 секунд",body);
            else if (archive.FromBackup) GUI.Label(new Rect(179,575,900,34),"Таня · "+check.Hint,small);
        }
        GUI.Label(new Rect(179,642,900,28),"1–3 — выбрать запись     ·     Esc — пауза",small);
    }

    void Hud(){
        Fill(new Rect(25,25,440,133),ink);Fill(new Rect(25,25,4,133),accent);
        GUI.Label(new Rect(45,35,400,24),FreeRoam ? "КАМПУС" : awaitingArchive ? "ГЛАВА 3   /   ПОСЛЕДНЯЯ СТРОКА" : "ГЛАВА 1   /   ПОСЛЕДНЯЯ ПЕРЕСДАЧА",heading);
        GUI.Label(new Rect(45,68,395,40),FreeRoam ? "Свободная прогулка" : awaitingArchive ? "Восстановить ведомость" : GoalTitle,body);
        GUI.Label(new Rect(45,112,395,35),FreeRoam ? "Осмотрись на площади и в главном корпусе." :
            awaitingArchive ? (archive.FromBackup?"К резервному пункту у цветников.":"К стойке у главного входа.") : GoalDescription,small);
        Fill(new Rect(990,25,265,100),ink);
        GUI.Label(new Rect(1010,40,230,35),FreeRoam ? "ПРОГУЛКА" : "ДО ЗАКРЫТИЯ  "+Mathf.CeilToInt(Remaining)+" с",body);
        GUI.Label(new Rect(1010,80,230,28),FreeRoam ? "КубГУ · главный корпус" : "До экзамена · ОКГ",small);
        Fill(new Rect(25,694,820,78),ink);GUI.Label(new Rect(42,703,785,62),"WASD — ходьба · Shift — бег · E — действие · H — маршрут · M — карта\nМышь — обзор · V — смена вида · Tab — курсор · колёсико — масштаб · Esc — пауза",small);
        if (guardAlert) {
            Fill(new Rect(968,686,287,38),new Color(.34f,.10f,.07f,.94f));
            GUI.Label(new Rect(980,692,266,27),"Охрана заметила бег · сбавь шаг",small);
        }
        GUI.Label(new Rect(1010,723,230,22),exhausted ? "ВОССТАНОВЛЕНИЕ" : "ВЫНОСЛИВОСТЬ",heading);
        Fill(new Rect(1010,748,230,8),new Color(.05f,.11f,.14f));Fill(new Rect(1010,748,230*stamina/100,8),exhausted?new Color(.88f,.52f,.23f):accent);
        var target = NavigationTarget;
        if (FreeRoam || target.HasValue) {
            float dist = target.HasValue ? Vector3.Distance(Student.position,target.Value) : 0;
            string location = awaitingArchive ? (archive.FromBackup?"Резервный пункт":"Стойка в холле") : "Аудитория 101";
            if (showMap) {
                Fill(new Rect(990,137,265,267),ink);
                mapHud.Draw(new Rect(1008,148,229,229),cameraView.transform,Student.position,target,route);
                GUI.Label(new Rect(1008,378,240,23), FreeRoam ? "Карта кампуса   ·   M — скрыть" : location+"   ·   "+Mathf.RoundToInt(dist)+" м",small);
            }
            if (target.HasValue) {
                var screen=cameraView.WorldToViewportPoint(target.Value+Vector3.up*2.3f);
                if(screen.z>0&&screen.x>.14f&&screen.x<.76f&&screen.y>.15f&&screen.y<.79f) {
                    var r=new Rect(screen.x*1280-74,(1-screen.y)*800-15,148,34);
                    Fill(r,ink);GUI.Label(r,"◆  "+Mathf.RoundToInt(dist)+" м",body);
                } else if (dist >= 3) {
                    var direction = target.Value-Student.position;
                    float bearing = Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
                    float angle = Mathf.DeltaAngle(look.Yaw,bearing);
                    string arrow = Mathf.Abs(angle) < 10 ? "↑" : angle < 0 ? "←" : "→";
                    Fill(new Rect(520,29,240,36),ink);
                    GUI.Label(new Rect(533,32,220,29),arrow+"   "+location+"   ·   "+Mathf.RoundToInt(dist)+" м",small);
                }
                if(dist<3){Fill(new Rect(455,620,370,50),ink);GUI.Label(new Rect(480,629,340,35),awaitingArchive?"[ E ]  Открыть терминал":"[ E ]  Войти в аудиторию 101",body);}
            }
        }
        if(toastTime>0){Fill(new Rect(340,175,600,42),ink);GUI.Label(new Rect(355,181,570,34),toast,small);}
    }
    void OnDestroy(){
        mapHud?.Dispose();
        pedestrians?.Dispose();
        foreach(var m in materials) if(m) Destroy(m);
        foreach(var clip in effects.Values) if(clip) Destroy(clip);
        foreach(var clip in footsteps) if(clip) Destroy(clip);
        if (ambience && ambience.clip) Destroy(ambience.clip);
    }
}
}







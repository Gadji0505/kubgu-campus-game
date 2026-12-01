using System;
using System.Collections.Generic;
using UnityEngine;

namespace KubGU.ThreeD {
    /// <summary>Classroom presentation and input for the exam simulation.</summary>
    public sealed class CampusExam : MonoBehaviour {
        public ExamRules Rules { get; private set; }
        public bool AutoPlay { get; private set; }
        public bool Introducing => openingRemaining > 0;

        static readonly Vector3 Origin = new Vector3(0,0,210);
        static readonly Vector3 StudentEye = new Vector3(0,1.65f,6.05f);
        static readonly Color Ink = new Color(.025f,.07f,.10f,.96f);
        static readonly Color Safe = new Color(.34f,.95f,.75f);
        static readonly Color Danger = new Color(1f,.49f,.29f);
        const int ConeSegments = 32;
        const float DemoRiskSeconds = 1.28f;

        readonly PlayerLook look = new PlayerLook();
        readonly List<Material> materials = new List<Material>();
        readonly List<Transform> writing = new List<Transform>();
        readonly Vector3[] coneVertices = new Vector3[ConeSegments + 2];
        Action<ExamResult> completed;
        Action exitToMenu;
        Camera view;
        CameraClearFlags originalClearFlags;
        Color originalBackground;
        Transform room, teacher, note, hand;
        Transform rightShell, rearShell, ceilingShell;
        CampusAvatar teacherAvatar, anyaAvatar;
        TextMesh clockText;
        int lastClockSecond = -1;
        Renderer[] seatedRenderers;
        Mesh coneMesh;
        Material vision;
        Texture2D portrait;
        bool paused, copying, ended, questionOpen, studied, autoHonest, autoCaught, autoRisk, autoDistract;
        float finishDelay, nextAutoAnswer, feedbackTimer, openingRemaining = 20f;
        bool ticketChosen, phoneOpen, jasonArrived;
        float ticketWait;
        int offeredTicket;
        Transform oldProfessor;
        string feedback = "";
        float distractFeedbackTimer;
        GUIStyle title, body, small, button;
        AudioSource audioSource;
        AudioClip alert, correct, wrong, paper;
        bool lastVisible, lastWarning, mute;
        AudioClip professorSpeech,jasonSpeech;
        public bool TicketChosen => ticketChosen;
        public bool PhoneOpen => phoneOpen;
        public bool JasonArrived => jasonArrived;

        public void Begin(Camera camera, Action<ExamResult> finish, Action leave, bool auto, bool prepared, float volume, bool muted, int ticket, bool strict, bool forceCaught = false) {
            view = camera;
            completed = finish;
            exitToMenu = leave;
            AutoPlay = auto;
            studied = prepared;
            mute = muted;
            autoHonest = auto && Array.IndexOf(Environment.GetCommandLineArgs(), "--campus-honest") >= 0;
            autoCaught = auto && forceCaught;
            autoRisk = auto && !forceCaught && Array.IndexOf(Environment.GetCommandLineArgs(), "--campus-retry") >= 0;
            autoDistract = auto && Array.IndexOf(Environment.GetCommandLineArgs(), "--campus-distraction") >= 0;
            offeredTicket = ticket;
            Rules = new ExamRules(ticket,strict);
            portrait = ProfessorPortrait.Photo;
            lastVisible = Rules.Visible;
            nextAutoAnswer = 1.4f;
            room = new GameObject("Auditorium 101").transform;
            room.position = Origin;
            BuildRoom();
            CampusMemes.Gallery(room,true);
            oldProfessor=teacher;
            MakeVision();

            audioSource = room.gameObject.AddComponent<AudioSource>();
            audioSource.volume = volume;
            alert = CampusAudio.CreateTone("Exam warning", 185, .16f, .18f);
            correct = CampusAudio.CreateTone("Correct answer", 660, .17f, .23f);
            wrong = CampusAudio.CreateTone("Incorrect answer", 255, .2f, .20f);
            paper = CampusAudio.CreateRustle();
            professorSpeech=Resources.Load<AudioClip>("Voices/Professor");
            jasonSpeech=Resources.Load<AudioClip>("Voices/Jason");

            originalClearFlags = view.clearFlags;
            originalBackground = view.backgroundColor;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.06f,.105f,.14f);
            look.Yaw = 180;
            look.Pitch = 9;
            look.Distance = 3.1f;
            look.Capture(false);
            RenderSettings.fog = false;
            UpdateActors(0);
        }

        Material Mat(string label, Color color, float smoothness = .2f) {
            var material = new Material(Shader.Find("Standard")) { name = label, color = color };
            material.SetFloat("_Glossiness",smoothness);
            materials.Add(material);
            return material;
        }

        Transform Box(string name, Vector3 position, Vector3 size, Material material, bool solid = false) {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(room, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Destroy(box.GetComponent<Collider>());
            return box.transform;
        }

        TextMesh Label(string text, Vector3 position, float size, Color color, float yaw) {
            TextMesh label = CampusArchitecture.Label(text, Origin + position, size, color, room);
            label.transform.localRotation = Quaternion.Euler(0,yaw,0);
            Material material = label.GetComponent<Renderer>().sharedMaterial;
            CampusArchitecture.Materials.Remove(material);
            materials.Add(material);
            return label;
        }

        Transform Shell(string label) {
            var section = new GameObject(label).transform;
            section.SetParent(room,false);
            return section;
        }

        void BuildRoom() {
            var wall = Mat("Warm plaster",new Color(.73f,.72f,.61f));
            var trim = Mat("Blue wall trim",new Color(.09f,.25f,.27f));
            var floor = Mat("Wood floor",new Color(.36f,.29f,.20f));
            var floorLight = Mat("Wood parquet",new Color(.43f,.35f,.24f));
            var wood = Mat("Desk veneer",new Color(.51f,.33f,.17f));
            var white = Mat("Paper and window trim",new Color(.93f,.91f,.81f));
            var dark = Mat("Board",new Color(.035f,.15f,.13f));
            var teal = Mat("Chair paint",new Color(.08f,.33f,.39f));
            var glass = Mat("Window glass",new Color(.31f,.56f,.67f),.7f);
            var brass = Mat("Brass trim",new Color(.64f,.43f,.18f));
            var sticky = Mat("Reference note",new Color(1f,.76f,.16f));

            Box("Floor",new Vector3(0,-.14f,0),new Vector3(19,.22f,21),floor,true);
            for (int i = 0; i < 13; i++) {
                float z = -9.4f + i * 1.55f;
                Box("Parquet row",new Vector3(0,-.018f,z),new Vector3(18.8f,.025f,1.42f),i%2==0 ? floorLight : floor);
            }
            Box("Front wall",new Vector3(0,2.4f,-10),new Vector3(19,5,.3f),wall,true);
            Box("Left wall",new Vector3(-9.5f,2.4f,0),new Vector3(.3f,5,20.2f),wall,true);
            rightShell = Shell("Right wall / visible from inside");
            rearShell = Shell("Rear wall / visible from inside");
            ceilingShell = Shell("Ceiling / visible from inside");
            Box("Right wall",new Vector3(9.5f,2.4f,0),new Vector3(.3f,5,20.2f),wall,true).SetParent(rightShell,false);
            Box("Right wall trim",new Vector3(9.30f,.45f,0),new Vector3(.10f,.9f,20),trim).SetParent(rightShell,false);
            Box("Rear wall",new Vector3(0,2.4f,10.35f),new Vector3(19,5,.3f),wall,true).SetParent(rearShell,false);
            Box("Rear wall trim",new Vector3(0,.45f,10.14f),new Vector3(18.7f,.9f,.10f),trim).SetParent(rearShell,false);
            Box("Classroom door",new Vector3(6.1f,1.42f,10.12f),new Vector3(1.8f,2.84f,.13f),wood).SetParent(rearShell,false);
            Box("Door window",new Vector3(6.1f,1.99f,10.04f),new Vector3(.67f,.84f,.04f),glass).SetParent(rearShell,false);
            Label("ВЫХОД",new Vector3(6.1f,3.10f,10.08f),.14f,Safe,0).transform.SetParent(rearShell,false);
            Box("Ceiling",new Vector3(0,4.94f,.2f),new Vector3(19,.25f,20.4f),white,true).SetParent(ceilingShell,false);
            for (int i = -1; i <= 1; i++)
                Box("Ceiling light strip",new Vector3(0,4.77f,i*5),new Vector3(5.6f,.11f,.48f),white).SetParent(ceilingShell,false);
            Box("Front wall trim",new Vector3(0,.45f,-9.8f),new Vector3(18.8f,.9f,.09f),trim);
            Box("Window wall trim",new Vector3(-9.3f,.45f,0),new Vector3(.09f,.9f,20),trim);
            Box("Board frame",new Vector3(0,2.74f,-9.76f),new Vector3(10.35f,2.95f,.12f),wood);
            Box("Blackboard",new Vector3(0,2.74f,-9.66f),new Vector3(10.05f,2.69f,.13f),dark);
            Box("Chalk ledge",new Vector3(0,1.33f,-9.54f),new Vector3(9.8f,.08f,.28f),wood);
            Label("ПЕРЕСДАЧА   /   АУДИТОРИЯ 101\nОсновы компьютерной графики",
                new Vector3(0,3.08f,-9.56f),.19f,Color.white,180);
            Label("RGB    Z-BUFFER    ФРАКТАЛЫ",new Vector3(0,2.12f,-9.55f),.125f,Safe,180);
            Box("Classroom clock frame",new Vector3(6.7f,3.65f,-9.77f),new Vector3(1.35f,.78f,.12f),dark);
            clockText = Label("",new Vector3(6.7f,3.65f,-9.68f),.17f,Safe,180);

            for (int i = 0; i < 6; i++) {
                float z = -7.5f + i * 3;
                Box("Window surround",new Vector3(-9.26f,3,z),new Vector3(.1f,2.5f,2.22f),white);
                Box("Blue glass",new Vector3(-9.17f,3,z),new Vector3(.1f,2.17f,1.92f),glass);
                Box("Window bar",new Vector3(-9.10f,3,z),new Vector3(.05f,2.18f,.07f),white);
                Box("Window crossbar",new Vector3(-9.10f,3,z),new Vector3(.05f,.07f,1.92f),white);
                Box("Window sill",new Vector3(-9.12f,1.72f,z),new Vector3(.45f,.12f,2.34f),white);
            }

            Box("Teacher desk",new Vector3(5.5f,.52f,-7.7f),new Vector3(3.4f,1.05f,1.22f),wood);
            Box("Teacher desk top",new Vector3(5.5f,1.10f,-7.7f),new Vector3(3.55f,.13f,1.38f),trim);
            var fill = new GameObject("Front window fill");
            fill.transform.SetParent(room,false);
            fill.transform.localPosition = new Vector3(0,4.35f,-.3f);
            var fillLight = fill.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = 16;
            fillLight.intensity = 1.2f;
            fillLight.color = new Color(.93f,.96f,1f);
            for (int i = 0; i < 3; i++)
                Box("Book stack",new Vector3(6.35f,1.22f+i*.12f,-7.65f),new Vector3(.68f,.11f,.9f),i%2==0?brass:white);
            if (!Rules.Strict) {
                var anya = new Vector3(ExamRules.AnyaPosition.x,0,ExamRules.AnyaPosition.y);
                // Tanya sits at a student desk, keeping the examiner's table empty.
            }

            Color[] outfits = {new Color(.47f,.17f,.22f),new Color(.12f,.33f,.26f),new Color(.38f,.24f,.47f),new Color(.58f,.32f,.11f)};
            int classmate = 0;
            for (int row = 0; row < 4; row++) {
                for (int col = -1; col <= 1; col++) {
                    var desk = new Vector3(col*5,.95f,-1+row*3);
                    Box("Desk top",desk,new Vector3(3.3f,.16f,1.6f),wood);
                    foreach (float leg in new[]{-1.3f,1.3f})
                        Box("Desk leg",desk+new Vector3(leg,-.48f,0),new Vector3(.10f,.9f,1.1f),dark);
                    Box("Chair",desk+new Vector3(0,-.35f,1.15f),new Vector3(1.1f,.15f,1),teal);
                    Box("Chair back",desk+new Vector3(0,.2f,1.6f),new Vector3(1.1f,1.1f,.15f),teal);
                    if (row == 2 && col == 0) continue;
                    Box("Exam sheet",desk+new Vector3(.25f,.1f,0),new Vector3(.52f,.03f,.75f),white);
                    var classmateObject=SeatStudent("Classmate "+(++classmate),desk+new Vector3(0,-1.30f,1.25f),outfits[classmate%outfits.Length]);
                    if(row==0 && col==-1) {
                        classmateObject.name="Таня / первая студенческая парта";
                        anyaAvatar=classmateObject.GetComponent<CampusAvatar>();
                    }
                }
            }

            var seated = SeatStudent("Player at desk",new Vector3(0,-.35f,6.25f),new Color(.055f,.34f,.50f));
            seatedRenderers = seated.GetComponentsInChildren<Renderer>();
            Box("Player answer sheet",new Vector3(0,1.08f,5),new Vector3(.7f,.04f,1),white);
            note = Box("Student smartphone",new Vector3(.9f,1.12f,5.15f),new Vector3(.40f,.055f,.72f),dark);
            var screen = Box("Phone screen",new Vector3(.9f,1.155f,5.15f),new Vector3(.34f,.008f,.60f),glass);
            screen.SetParent(note,true);
            for (int i = 0; i < 5; i++)
                writing.Add(Box("Written answer",new Vector3(0,1.11f,4.7f+i*.12f),new Vector3(.45f,.015f,.014f),dark));
            hand = Box("Writing sleeve",new Vector3(.4f,1.2f,5.9f),new Vector3(.22f,.25f,.65f),teal);

            var person = new GameObject("Professor from reference photo");
            person.transform.SetParent(room,false);
            teacher = person.transform;
            teacherAvatar = person.AddComponent<CampusAvatar>();
            teacherAvatar.Make(professor:true);
        }

        GameObject SeatStudent(string name, Vector3 position, Color outfit) {
            var person = new GameObject(name);
            person.transform.SetParent(room,false);
            person.transform.SetLocalPositionAndRotation(position,Quaternion.Euler(0,180,0));
            var avatar = person.AddComponent<CampusAvatar>();
            avatar.Make(outfit:outfit);
            avatar.Sit();
            return person;
        }

        void MakeVision() {
            var cone = new GameObject("Professor field of view");
            cone.transform.SetParent(room,false);
            vision = new Material(Shader.Find("Sprites/Default"));
            materials.Add(vision);
            cone.AddComponent<MeshRenderer>().sharedMaterial = vision;
            coneMesh = new Mesh { name = "Clipped classroom view cone" };
            coneMesh.MarkDynamic();
            coneMesh.vertices = coneVertices;
            var triangles = new int[ConeSegments*3];
            var colors = new Color[coneVertices.Length];
            for (int i = 0; i < ConeSegments; i++) {
                triangles[i*3] = 0;
                triangles[i*3+1] = i+1;
                triangles[i*3+2] = i+2;
            }
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            coneMesh.colors = colors;
            coneMesh.triangles = triangles;
            cone.AddComponent<MeshFilter>().sharedMesh = coneMesh;
        }

        void Update() {
            if (Rules == null) return;
            if (ended) {
                finishDelay -= Time.unscaledDeltaTime;
                if (finishDelay <= 0) Finish(false);
                return;
            }
            if (!AutoPlay && Input.GetKeyDown(KeyCode.Escape)) {
                paused = !paused;
                look.Capture(!paused && !questionOpen);
            }
            if (paused) return;

            float dt = Mathf.Min(Time.deltaTime,.1f);
            if (!ticketChosen) {
                look.Capture(false);
                ticketWait+=dt;
                if (AutoPlay && ticketWait>2) ChooseTicket(offeredTicket);
                return;
            }
            if (Introducing) {
                openingRemaining -= dt;
                if(openingRemaining<8 && !jasonArrived) IntroduceJason();
                if(jasonArrived) {
                    teacher.localPosition=Vector3.Lerp(new Vector3(7,0,9),new Vector3(2.5f,0,-4),Mathf.Clamp01((8-openingRemaining)/6));
                    teacher.rotation=Quaternion.Euler(0,180,0);
                    teacherAvatar.Animate(2,dt);
                }
                if (!AutoPlay && Input.GetKeyDown(KeyCode.E)) { IntroduceJason(); openingRemaining = 0; }
                if(openingRemaining<=0 && !AutoPlay) look.Capture(true);
                return;
            }
            feedbackTimer -= dt;
            distractFeedbackTimer -= dt;
            if (AutoPlay) {
                if (autoDistract && !autoHonest && Rules.Elapsed >= 14) {
                    autoHonest = true;
                    nextAutoAnswer = Rules.Elapsed + 1.2f;
                }
                questionOpen = autoHonest;
                if (autoHonest && Rules.Elapsed >= nextAutoAnswer) {
                    SubmitAnswer(Rules.CurrentQuestion.Correct);
                    nextAutoAnswer += 1.7f;
                }
            } else if (Input.GetKeyDown(KeyCode.Q)) {
                SetQuestion(!questionOpen);
            }
            if (!AutoPlay && Input.GetKeyDown(KeyCode.P)) {
                phoneOpen = !phoneOpen;
                look.Capture(!phoneOpen && !questionOpen);
            }
            if (!AutoPlay && !questionOpen && !phoneOpen) look.InputFrame();
            if (!questionOpen && ((!AutoPlay && Input.GetKeyDown(KeyCode.F)) ||
                (autoDistract && Rules.Elapsed > DemoRiskSeconds && Rules.CanDistract))) {
                if (Rules.Distract()) Play(correct);
                else if (!Rules.Strict && !Rules.DistractionUsed) distractFeedbackTimer = 2f;
            }
            if (!AutoPlay && questionOpen) {
                for (int i = 0; i < 3; i++) {
                    if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) continue;
                    SubmitAnswer(i);
                    break;
                }
            }

            bool wasCopying = copying;
            if (AutoPlay && !autoHonest) {
                phoneOpen = autoCaught || (autoRisk && Rules.Elapsed < 1) || (!Rules.Visible && !Rules.TurningTowardPlayer);
                if (!autoCaught && !Rules.Visible && Rules.Elapsed >= nextAutoAnswer) {
                    SubmitAnswer(Rules.CurrentQuestion.Correct);
                    nextAutoAnswer = Rules.Elapsed+5;
                }
            }
            copying = phoneOpen;
            if (copying != wasCopying) Play(paper);
            Rules.Tick(dt,copying);
            if (!questionOpen && ((!lastWarning && Rules.TurningTowardPlayer) ||
                (!lastVisible && !lastWarning && Rules.Visible))) Play(alert);
            lastVisible = Rules.Visible;
            lastWarning = Rules.TurningTowardPlayer;
            UpdateActors(dt);
            if (Rules.Won || Rules.Lost) {
                ended = true;
                copying = false;
                questionOpen = false;
                finishDelay = 1.4f;
                note.gameObject.SetActive(false);
                look.Capture(false);
            }
        }

        void ChooseTicket(int number) {
            Rules = new ExamRules(number,Rules.Strict);
            ticketChosen = true;
            openingRemaining = 20;
            Play(professorSpeech);
        }

        void IntroduceJason() {
            if(jasonArrived) return;
            jasonArrived=true;
            audioSource.Stop();
            Play(jasonSpeech);
            oldProfessor.gameObject.SetActive(false);
            var person=new GameObject("Джейсон Хуанг / пародийный персонаж");
            person.transform.SetParent(room,false);
            teacher=person.transform;
            teacherAvatar=person.AddComponent<CampusAvatar>();
            teacherAvatar.MakeJensen();
            UpdateActors(0);
        }

        void DrawTickets() {
            Fill(new Rect(160,180,960,410),Ink);
            GUI.Label(new Rect(200,212,870,50),"ВЫТЯНИТЕ БИЛЕТ ПО ОКГ",title);
            GUI.Label(new Rect(200,276,870,50),"23 билета · 5 упрощённых вопросов с вариантами",body);
            for(int i=0;i<3;i++) {
                if(GUI.Button(new Rect(210+i*290,370,270,140),"Вытянуть билет",button))
                    ChooseTicket((offeredTicket+i*7+UnityEngine.Random.Range(0,23))%23);
            }
        }

        void DrawPhone() {
            Fill(new Rect(36,155,440,470),new Color(.025f,.028f,.035f,.99f));
            GUI.Label(new Rect(59,175,390,35),"ТЕЛЕФОН   ·   Конспект ОКГ",body);
            GUI.Label(new Rect(59,224,390,80),Rules.CurrentQuestion.Prompt,body);
            GUI.Label(new Rect(59,310,390,156),Rules.CurrentQuestion.Hint,body);
            GUI.Label(new Rect(59,484,390,55),"Ответ выбираешь сам в билете [Q]. Джейсон видит открытый телефон.",small);
            if(GUI.Button(new Rect(59,560,390,42),"Спрятать телефон [P]",button)) {
                phoneOpen=false;
                look.Capture(!questionOpen);
            }
        }

        void SetQuestion(bool open) {
            questionOpen = open;
            look.Capture(!open && !phoneOpen);
        }

        void SubmitAnswer(int option) {
            var outcome = Rules.Answer(option);
            if (outcome == AnswerOutcome.Ignored) return;
            feedbackTimer = 1.35f;
            feedback = outcome == AnswerOutcome.Correct ? "Верно · ответ записан" : "Неверно · минус 5 секунд";
            Play(outcome == AnswerOutcome.Correct ? correct : wrong);
        }

        void Play(AudioClip clip) {
            if (!mute && clip) audioSource.PlayOneShot(clip);
        }

        void UpdateActors(float dt) {
            teacher.localPosition = new Vector3(Rules.Teacher.x,0,Rules.Teacher.y);
            teacher.rotation = Quaternion.LookRotation(new Vector3(Rules.Forward.x,0,Rules.Forward.y));
            teacherAvatar.Animate(Rules.Walking?2:0,dt);
            if (anyaAvatar) anyaAvatar.RaiseHand(Mathf.Clamp01(Rules.DistractionRemaining * 2));
            int second = Mathf.CeilToInt(Rules.TimeLeft);
            if (lastClockSecond != second) {
                lastClockSecond = second;
                clockText.text = (second / 60).ToString("00") + ":" + (second % 60).ToString("00");
                clockText.color = second <= 15 ? Danger : Safe;
            }
            for (int i = 0; i < writing.Count; i++)
                writing[i].gameObject.SetActive(Rules.Progress >= (i+1)*20);
            note.gameObject.SetActive(copying);
            hand.localRotation = Quaternion.Euler(0,copying?Mathf.Sin(Rules.Elapsed*18)*12:0,0);
            DrawCone();
        }

        void LateUpdate() {
            if (Rules == null) return;
            if (Introducing) {
                Vector3 cinematic=teacher.localPosition+new Vector3(.72f,2.23f,-2.65f);
                cinematic.x=Mathf.Clamp(cinematic.x,-8.8f,8.8f);
                cinematic.z=Mathf.Clamp(cinematic.z,-9.4f,9.7f);
                view.transform.position = Origin+cinematic;
                view.transform.LookAt(teacher.position + Vector3.up*1.64f);
                Vector3 towardCamera=view.transform.position-teacher.position;
                towardCamera.y=0;
                teacher.rotation=Quaternion.LookRotation(towardCamera);
                return;
            }
            foreach (var renderer in seatedRenderers) renderer.enabled = !look.FirstPerson;
            look.Apply(view, Origin+StudentEye);
        }

        void DrawCone() {
            var start = teacher.localPosition + Vector3.up*.035f;
            coneVertices[0] = start;
            for (int i = 0; i <= ConeSegments; i++) {
                float angle = ExamRules.ViewAngle;
                var ray = Quaternion.Euler(0,-angle*.5f+angle*i/ConeSegments,0)*teacher.forward;
                float distance = ExamRules.ViewDistance;
                if (Mathf.Abs(ray.x) > .0001f) distance = Mathf.Min(distance, ((ray.x>0?9.35f:-9.35f)-start.x)/ray.x);
                if (Mathf.Abs(ray.z) > .0001f) distance = Mathf.Min(distance, ((ray.z>0?10.1f:-9.8f)-start.z)/ray.z);
                coneVertices[i+1] = start + ray*distance;
            }
            coneMesh.vertices = coneVertices;
            coneMesh.RecalculateBounds();
            vision.color = Rules.Visible ? new Color(1,.22f,.12f,.24f) :
                Rules.TurningTowardPlayer ? new Color(1,.52f,.10f,.23f) : new Color(1,.81f,.24f,.15f);
        }

        void Finish(bool abandon) {
            enabled = false;
            look.Capture(false);
            view.clearFlags = originalClearFlags;
            view.backgroundColor = originalBackground;
            if (abandon) exitToMenu?.Invoke();
            else completed?.Invoke(new ExamResult(Rules));
            Destroy(this);
        }

        void Styles() {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize=30,fontStyle=FontStyle.Bold };
            title.normal.textColor = Color.white;
            body = new GUIStyle(title) { fontSize=20,fontStyle=FontStyle.Normal,wordWrap=true };
            small = new GUIStyle(body) { fontSize=16 };
            button = CampusMenuStyle.Button(18);
        }

        void OnGUI() {
            if (Rules == null) return;
            Styles();
            float s = Mathf.Min(Screen.width/1280f,Screen.height/800f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-1280*s)/2,(Screen.height-800*s)/2),Quaternion.identity,Vector3.one*s);
            Fill(new Rect(25,20,1230,114),Ink);
            if (portrait && !jasonArrived) GUI.DrawTexture(new Rect(43,32,76,84),portrait,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(138,33,875,42),(Rules.Strict?"СТРОГИЙ РЕЖИМ":"ГЛАВА 2  /  ПЕРЕСДАЧА")+"  /  БИЛЕТ  "+(Rules.Variant%ExamQuestions.TicketCount+1),title);
            GUI.Label(new Rect(138,82,880,36),"P — телефон · Q — билет · 1–3 — ответ · V — камера · Esc — пауза",small);
            LabelColor(new Rect(1050,42,190,38),Mathf.CeilToInt(Rules.TimeLeft)+" секунд",title,Rules.TimeLeft<=15?Danger:Color.white);
            if(ticketChosen && Introducing) {
                Fill(new Rect(110,460,1060,160),Ink);
                GUI.Label(new Rect(135,480,1010,120),openingRemaining>8
                    ? "Преподаватель · Я сию минуту ухожу в отпуск, чтобы пройти GTA 6. Вместо меня экзамен проведёт лучший тестировщик китайских моделей — Джейсон Хуанг."
                    : "Джейсон Хуанг · Экзамен начинается. И запомните: я уважаю пчёлок.\n[E] Перейти к экзамену",body);
            }

            Fill(new Rect(25,645,1230,130),Ink);
            Meter(new Rect(45,656,540,55),"РАБОТА",Rules.Progress,Safe);
            Meter(new Rect(660,656,540,55),"ПОДОЗРЕНИЕ",Rules.Suspicion,Danger);
            string status = Introducing ? "Смена экзаменатора · E — перейти к экзамену" :
                Rules.Visible ? "Спрячь телефон · " + Rules.Action :
                Rules.TurningTowardPlayer ? "Скоро посмотрит на тебя · пора убрать телефон" :
                Rules.DistractionRemaining > 0 ? "Таня подняла руку · можно списывать" : "Можно списывать · " + Rules.Action;
            if (ended) status = Rules.Won ? "Работа принята" : Rules.TimeLeft <= 0 ? "Время закончилось" : "Преподаватель заметил телефон";
            LabelColor(new Rect(45,724,785,35),status,body,Rules.Visible&&!Rules.Won?Danger:Rules.TurningTowardPlayer?new Color(1,.76f,.37f):Safe);
            GUI.Label(new Rect(850,729,365,34),Rules.Alerted?"Насторожен · обходит быстрее":"Подозрение накапливается",small);
            if (!Rules.Strict && !questionOpen && !ended && !Introducing) {
                string help = Rules.DistractionUsed ? "Помощь Тани использована" :
                    Rules.CanDistract ? "[ F ]  Попросить Аню отвлечь" :
                    distractFeedbackTimer > 0 ? "Дождись, пока он посмотрит на тебя" : "Таня наготове · один раз";
                Fill(new Rect(899,146,356,37),Ink);
                LabelColor(new Rect(911,151,331,31),help,small,Rules.CanDistract?Safe:Color.white);
            }

            if (!ticketChosen) DrawTickets();
            else if (paused) DrawPause();
            else { if (questionOpen) DrawQuestion(); if (phoneOpen && !Introducing && !ended) DrawPhone(); }
        }

        void DrawQuestion() {
            ExamQuestion question = Rules.CurrentQuestion;
            Fill(new Rect(674,150,581,465),Ink);
            GUI.Label(new Rect(698,165,530,28),"ВОПРОС  "+(Rules.QuestionIndex+1)+" / "+ExamQuestions.Count+"    ·    Время идёт",small);
            GUI.Label(new Rect(698,198,530,63),question.Prompt,body);
            for (int i = 0; i < question.Answers.Length; i++) {
                bool previous = GUI.enabled;
                GUI.enabled = previous&&!Rules.OptionRejected(i);
                bool click = GUI.Button(new Rect(698,269+i*62,530,51),(i+1)+"   "+question.Answers[i],button);
                GUI.enabled = previous;
                if (click && !AutoPlay) { SubmitAnswer(i); return; }
            }
            if (feedbackTimer>0) GUI.Label(new Rect(698,528,530,35),feedback,small);
            if (!AutoPlay && GUI.Button(new Rect(698,567,530,33),"Свернуть вопросы  [Q]",button)) SetQuestion(false);
        }

        void DrawPause() {
            Fill(new Rect(388,224,504,302),Ink);
            GUI.Label(new Rect(422,249,430,45),"ПАУЗА НА ЭКЗАМЕНЕ",title);
            GUI.Label(new Rect(422,311,430,44),"Время остановлено.",body);
            if (GUI.Button(new Rect(422,368,432,49),"Продолжить",button)) {
                paused = false;
                look.Capture(!questionOpen);
            }
            if (GUI.Button(new Rect(422,432,432,49),"Вернуться в меню",button)) Finish(true);
        }

        void Meter(Rect rect, string label, float value, Color color) {
            GUI.Label(new Rect(rect.x,rect.y,rect.width,30),label+"  "+Mathf.RoundToInt(value)+"%",body);
            Fill(new Rect(rect.x,rect.y+39,rect.width,13),new Color(.24f,.33f,.36f));
            Fill(new Rect(rect.x,rect.y+39,rect.width*value/100,13),color);
            for (int i = 1; i < 5; i++)
                Fill(new Rect(rect.x+rect.width*i/5,rect.y+39,1,13),Ink);
        }

        static void Fill(Rect rect, Color color) {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static void LabelColor(Rect rect, string text, GUIStyle style, Color color) {
            var previous = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(rect,text,style);
            GUI.contentColor = previous;
        }

        void OnApplicationFocus(bool focus) {
            if (!focus && !AutoPlay) { paused = true; look.Capture(false); }
        }

        void OnDestroy() {
            look.Capture(false);
            if (room) Destroy(room.gameObject);
            if (coneMesh) Destroy(coneMesh);
            foreach (var material in materials) if (material) Destroy(material);
            if (alert) Destroy(alert);
            if (correct) Destroy(correct);
            if (wrong) Destroy(wrong);
            if (paper) Destroy(paper);
        }
    }
}


